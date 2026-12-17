// 적 행동 정하기: 목표 칸 보고 공격할지 이동할지 고름. 실제로 움직이고 때리는 건 Battle이 함

using UnityEngine;
using System.Collections.Generic;

public class EnemyAi : MonoBehaviour
{
    // 테스트 창 '상황' 탭 토글 (이번 플레이 동안만)
    public static bool TestStayStill;          // 적 제자리 (이동 안 함)
    public static bool TestNoAttack;           // 적 공격 안 함
    public static EnemySkillData TestOnlySkill; // 이 스킬만 씀 (null이면 원래대로)

    [SerializeField] CharacterData characterData;
    public CharacterData StatsData // 맵에 적 데이터 있으면 그거, 없으면 인스펙터 거
    {
        get
        {
            if (map != null && map.EnemyData != null)
            {
                return map.EnemyData;
            }
            return characterData;
        }
    }
    [SerializeField] Map map;
    [SerializeField] Battle battle;

    int moveRangePower;
    int aggression;
    int distance;
    
    int playerX;
    int playerY;

    int enemyX;
    int enemyY;


    List <EnemySkillData> enemySkills;
    List<EnemySkillData> ableEnemySkills = new List<EnemySkillData>();
    internal List<EnemySkillData> Skills
    {
        get
        {
            if (enemySkills == null)
            {
                enemySkills = LoadSkills(); // 처음 부를 때 불러옴
            }
            return enemySkills;
        }
    }
    private Dictionary<EnemySkillData, int> skillDirections
        = new Dictionary<EnemySkillData, int>();
    private void Start()
    {
        RefreshEnemyData();
    }

    public void RefreshEnemyData()
    {
        CharacterData selectedData = StatsData;
        moveRangePower = selectedData.moveRange;
        if (battle != null && battle.EnemyStats != null)
        {
            moveRangePower = battle.EnemyStats.MoveRange; // 전투 스탯 있으면 그거 씀
        }
        aggression = selectedData.aggression;
        distance = selectedData.distance;
        enemySkills = LoadSkills();
    }

    private List<EnemySkillData> LoadSkills()
    {
        CharacterData selectedData = StatsData;
        List<EnemySkillData> skills = EnemySkillDatabase.OfOwner(selectedData);
        if (skills.Count == 0 && characterData != null && selectedData != characterData)
        {
            return EnemySkillDatabase.OfOwner(characterData);
        }

        return skills;
    }
    // 플레이어가 행동 정하면 불림. 목표 칸은 이동 예측에 따라 실제 플레이어 칸이랑 다를 수 있음
    public void Active(Vector2Int targetTile)
    {
        aggression = StatsData.aggression; // 테스트 창에서 바꾼 값이 바로 들어가게 매번 읽음
        distance = StatsData.distance;

        playerX = targetTile.x;
        playerY = targetTile.y;

        enemyX = map.EnemyTileX;
        enemyY = map.EnemyTileY;

        FindAbleSkill();
        if (TestOnlySkill != null)
        {
            // 테스트로 고른 스킬만 남김
            for (int i = ableEnemySkills.Count - 1; i >= 0; i--)
            {
                if (ableEnemySkills[i] != TestOnlySkill)
                {
                    ableEnemySkills.RemoveAt(i);
                }
            }
        }
        if (TestNoAttack)
        {
            ableEnemySkills.Clear();
        }

        // 닿는 스킬 없으면 먼저 이동. 못 움직이면 가진 스킬 중 하나를 목표 쪽으로 씀
        if (ableEnemySkills.Count == 0)
        {
            bool moved = TryMoveEnemy(DistanceMove());
            if (!moved && enemySkills.Count > 0 && !TestNoAttack)
            {
                EnemySkillData fallbackSkill = ChooseSkillByWeight(enemySkills);
                battle.PlayEnemyAttack(fallbackSkill, PlayerDirection(), true);
            }
            return;
        }

        bool wantsToAttack = AggressionTest();
        if (!wantsToAttack && TryMoveEnemy(DistanceMove()))
        {
            return;
        }

        // 이동 못 했으면 스킬 하나여도 뽑기함 (랜덤 순서 그대로 두려고)
        EnemySkillData chosenSkill;
        if (wantsToAttack && ableEnemySkills.Count == 1)
        {
            chosenSkill = ableEnemySkills[0];
        }
        else
        {
            chosenSkill = ChooseSkillByWeight(ableEnemySkills);
        }

        int direction;
        if (chosenSkill != null && skillDirections.TryGetValue(chosenSkill, out direction))
        {
            battle.PlayEnemyAttack(chosenSkill, direction, true); // 찾을 때 기억한 방향으로 공격
        }
    }

    int PlayerDirection() // 플레이어가 있는 쪽 (0 위, 1 아래, 2 오른쪽, 3 왼쪽)
    {
        int distanceX = playerX - enemyX;
        int distanceY = playerY - enemyY;

        if (Mathf.Abs(distanceX) <= Mathf.Abs(distanceY))
        {
            if (distanceY > 0)
            {
                return 0;
            }

            return 1;
        }

        if (distanceX > 0)
        {
            return 2;
        }

        return 3;
    }

    // 지금 자리에서 목표에 닿는 스킬 찾기 (방향도 같이 기억해서 그 방향으로 공격)
    void FindAbleSkill()
    {
        ableEnemySkills.Clear();
        skillDirections.Clear();

        int targetX = playerX - enemyX;
        int targetY = playerY - enemyY;

        foreach (EnemySkillData skill in enemySkills)
        {
            for (int direction = 0; direction < 4; direction++)
            {
                Vector2Int facing = AttackCell.Direction(direction);
                foreach (AttackCell attackCell in skill.skillRD)
                {
                    Vector2Int rotatedCell = attackCell.RotatedOffset(facing);

                    if (rotatedCell.x != targetX || rotatedCell.y != targetY)
                    {
                        continue;
                    }

                    ableEnemySkills.Add(skill);
                    skillDirections[skill] = direction;
                    break;
                }

                if (skillDirections.ContainsKey(skill))
                {
                    break;
                }
            }
        }
    }

    bool AggressionTest()
    {
        int roll = Random.Range(0, 100);
        return roll < aggression;
    }

    private static Vector2Int[] MoveDirections =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };

    // BFS용 목록, 배열 (판 크기 같으면 다시 안 만들고 씀)
    private List<Vector2Int> reachableTiles = new List<Vector2Int>();
    private List<Vector2Int> bestTiles = new List<Vector2Int>();
    private int[,] stepsFromStart;
    private bool[,] isVisited;

    // BFS로 이동력만큼 갈 수 있는 칸 찾고, distance(선호 거리)랑 제일 가까운 칸 중 하나 랜덤으로 고름
    Vector2Int DistanceMove()
    {
        reachableTiles.Clear();
        bestTiles.Clear();
        if (isVisited == null || isVisited.GetLength(0) != map.Width || isVisited.GetLength(1) != map.Height)
        {
            stepsFromStart = new int[map.Width, map.Height];
            isVisited = new bool[map.Width, map.Height];
        }
        else
        {
            System.Array.Clear(isVisited, 0, isVisited.Length);
        }

        reachableTiles.Add(new Vector2Int(enemyX, enemyY));
        isVisited[enemyX, enemyY] = true;
        stepsFromStart[enemyX, enemyY] = 0;

        // 찾은 칸을 목록 뒤에 붙이고 앞에서부터 읽음 (큐 대신, 가까운 칸부터 봄)
        for (int index = 0; index < reachableTiles.Count; index++)
        {
            Vector2Int startTile = reachableTiles[index];
            int currentDistance = stepsFromStart[startTile.x, startTile.y];
            if (currentDistance >= moveRangePower)
            {
                continue;
            }

            for (int directionsCount = 0; directionsCount < MoveDirections.Length; directionsCount++)
            {
                Vector2Int neighborTile = startTile + MoveDirections[directionsCount];
                
                if (!map.TryGetTile(neighborTile.x, neighborTile.y, out TileData tile))
                {
                    continue;
                }

                if (!tile.Visitable || !tile.CanEnemyGo || tile.OnPlayer)
                {
                    continue;
                }

                if (!isVisited[neighborTile.x, neighborTile.y])
                {
                    stepsFromStart[neighborTile.x, neighborTile.y] = currentDistance + 1;
                    isVisited[neighborTile.x, neighborTile.y] = true;
                    reachableTiles.Add(neighborTile);
                }
            }
        }

        int bestDifference = int.MaxValue;

        foreach (Vector2Int tile in reachableTiles)
        {
            int distanceToPlayer = Mathf.Abs(playerX - tile.x)
                                 + Mathf.Abs(playerY - tile.y);
            int difference = Mathf.Abs(distanceToPlayer - distance);

            if (difference > bestDifference)
            {
                continue;
            }

            if (difference < bestDifference)
            {
                bestDifference = difference;
                bestTiles.Clear();
            }

            bestTiles.Add(tile);
        }

        return bestTiles[Random.Range(0, bestTiles.Count)];
    }

    // ATP 큰 스킬일수록 잘 뽑힘. ATP 합이 0이면 첫 번째 스킬
    private EnemySkillData ChooseSkillByWeight(List<EnemySkillData> list)
    {
        int totalWeight = 0;
        int cumulativeWeight = 0;

        for (int i = 0; i < list.Count; i++)
        {
            totalWeight += list[i].ATP;
        }
        
        int roll = Random.Range(0, totalWeight);

        for (int i = 0; i < list.Count; i++)
        {
            cumulativeWeight += list[i].ATP;
            
            if (roll < cumulativeWeight)
            {
                return list[i];
            }
        }
        return list[0];
    }
    private bool TryMoveEnemy(Vector2Int destination)
    {
        if (TestStayStill) // 테스트: 제자리
        {
            return false;
        }

        int startX = map.EnemyTileX;
        int startY = map.EnemyTileY;

        if (destination.x == enemyX && destination.y == enemyY)
        {
            return false;
        }
       
        battle.MoveEnemy(destination.x, destination.y);

        enemyX = map.EnemyTileX;
        enemyY = map.EnemyTileY;

        return enemyX != startX || enemyY != startY;
    }
}
