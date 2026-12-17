// Battle이 넘긴 목표 칸으로 공격과 이동 중 하나를 정한다. 실제 위치 변경과 공격 실행은 다시 Battle에 요청한다.

using UnityEngine;
using System.Collections.Generic;

public class EnemyAi : MonoBehaviour
{
    // 테스트 창 '상황' 탭 토글 (이번 플레이 동안만)
    public static bool TestStayStill;          // 적 제자리 (이동 안 함)
    public static bool TestNoAttack;           // 적 공격 안 함
    public static EnemySkillData TestOnlySkill; // 이 스킬만 씀 (null이면 원래대로)

    [SerializeField] CharacterData characterData;
    public CharacterData StatsData => map != null && map.EnemyData != null
        ? map.EnemyData : characterData;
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
    internal List<EnemySkillData> Skills => enemySkills ??= LoadSkills();
    private readonly Dictionary<EnemySkillData, int> skillDirections
        = new Dictionary<EnemySkillData, int>();
    private void Start()
    {
        RefreshEnemyData();
    }

    public void RefreshEnemyData()
    {
        CharacterData selectedData = StatsData;
        moveRangePower = battle != null && battle.EnemyStats != null
            ? battle.EnemyStats.MoveRange : selectedData.moveRange;
        aggression = selectedData.aggression;
        distance = selectedData.distance;
        enemySkills = LoadSkills();
    }

    private List<EnemySkillData> LoadSkills()
    {
        CharacterData selectedData = StatsData;
        List<EnemySkillData> skills = EnemySkillDatabase.OfOwner(selectedData);
        if (skills.Count == 0 && characterData != null && selectedData != characterData)
            return EnemySkillDatabase.OfOwner(characterData);

        return skills;
    }
    // 플레이어가 행동을 확정할 때 호출된다. 목표 칸은 이동 예측 결과에 따라 실제 칸과 다를 수 있다.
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
            ableEnemySkills.RemoveAll(skill => skill != TestOnlySkill);
        if (TestNoAttack)
            ableEnemySkills.Clear();

        // 목표에 닿는 기술이 없으면 먼저 이동한다. 막히면 전체 기술 중 하나를 목표 방향으로 쓴다.
        if (ableEnemySkills.Count == 0)
        {
            bool moved = TryMoveEnemy(DistanceMove());
            if (!moved && enemySkills.Count > 0 && !TestNoAttack)
            {
                EnemySkillData fallbackSkill = ChooseSkillByWeight(enemySkills);
                battle.PlayEnemyAttack(fallbackSkill, PlayerDirection(), applyDamage: true);
            }
            return;
        }

        bool wantsToAttack = AggressionTest();
        if (!wantsToAttack && TryMoveEnemy(DistanceMove()))
            return;

        // 이동에 실패하면 후보가 하나여도 추첨한다. 기존 난수 호출 순서를 유지하기 위해서다.
        EnemySkillData chosenSkill;
        if (wantsToAttack && ableEnemySkills.Count == 1)
            chosenSkill = ableEnemySkills[0];
        else
            chosenSkill = ChooseSkillByWeight(ableEnemySkills);

        if (chosenSkill != null && skillDirections.TryGetValue(chosenSkill, out int direction))
            battle.PlayEnemyAttack(chosenSkill, direction, applyDamage: true);
    }

    int PlayerDirection() // 플레이어가 있는 쪽 (0 위, 1 아래, 2 오른쪽, 3 왼쪽)
    {
        int distanceX = playerX - enemyX;
        int distanceY = playerY - enemyY;

        if (Mathf.Abs(distanceX) <= Mathf.Abs(distanceY))
        {
            if (distanceY > 0)
                return 0;

            return 1;
        }

        if (distanceX > 0)
            return 2;

        return 3;
    }

    // 현재 위치에서 목표에 닿는 스킬과 방향을 함께 기록해 나중에 같은 방향으로 공격한다.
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
                        continue;

                    ableEnemySkills.Add(skill);
                    skillDirections[skill] = direction;
                    break;
                }

                if (skillDirections.ContainsKey(skill))
                    break;
            }
        }
    }

    bool AggressionTest()
    {
        int roll = Random.Range(0, 100);
        return roll < aggression;
    }

    private static readonly Vector2Int[] MoveDirections =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };

    // 같은 크기의 판에서는 탐색 공간을 재사용한다. 방문 여부를 지우면 이전 거리 값은 읽지 않는다.
    private readonly List<Vector2Int> reachableTiles = new List<Vector2Int>();
    private readonly List<Vector2Int> bestTiles = new List<Vector2Int>();
    private int[,] stepsFromStart;
    private bool[,] isVisited;

    // 가까운 칸부터 이동력만큼 탐색한다. 선호 거리와 차이가 가장 작은 후보 중 하나를 무작위로 고른다.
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

        // 발견한 칸을 목록 끝에 붙이고 앞에서부터 읽으면 별도의 대기열 없이 가까운 순서가 유지된다.
        for (int index = 0; index < reachableTiles.Count; index++)
        {
            Vector2Int startTile = reachableTiles[index];
            int currentDistance = stepsFromStart[startTile.x, startTile.y];
            if (currentDistance >= moveRangePower)
                continue;

            for (int directionsCount = 0; directionsCount < MoveDirections.Length; directionsCount++)
            {
                Vector2Int neighborTile = startTile + MoveDirections[directionsCount];
                
                if (!map.TryGetTile(neighborTile.x, neighborTile.y, out TileData tile))
                    continue;

                if (!tile.Visitable || !tile.CanEnemyGo || tile.OnPlayer)
                    continue;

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
                continue;

            if (difference < bestDifference)
            {
                bestDifference = difference;
                bestTiles.Clear();
            }

            bestTiles.Add(tile);
        }

        return bestTiles[Random.Range(0, bestTiles.Count)];
    }

    // ATP가 큰 기술일수록 추첨 구간이 넓다. 합계가 0이면 첫 기술을 사용한다.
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
            return false;

        int startX = map.EnemyTileX;
        int startY = map.EnemyTileY;

        if (destination.x == enemyX && destination.y == enemyY)
            return false;
       
        battle.MoveEnemy(destination.x, destination.y);

        enemyX = map.EnemyTileX;
        enemyY = map.EnemyTileY;

        return enemyX != startX || enemyY != startY;
    }
}
