// 전투의 진행을 맡는다. BattlePreview가 행동을 확정하면 적의 대응을 요청하고, 연출이 끝나면 승패를 확인한다.

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class Battle : MonoBehaviour
{
    [Header("스크립트")]

    [SerializeField] private Stage_change stgch;
    [SerializeField] private SpriteAnimator spriteAnimator; 
    [SerializeField] private BattleShow battleShow;
    [SerializeField] private Map map;
    [SerializeField] private BattlePreview battlePreview;
    [SerializeField] private ItemManager itemManager;
    [SerializeField] private EnemyAi enemyAi;
    [SerializeField] private PhaseTwoBanner phaseTwoBanner;
    public CharacterStats PlayerStats { get; private set; }
    public CharacterStats EnemyStats { get; private set; }
    public ItemManager Items => itemManager;
    public WeaponData selectWeapon;
    [SerializeField] private ClearData clearData;
    [Header("오브젝트")]

    [SerializeField] private GameObject ActionUI;
    [SerializeField] private GameObject WeaponUI;
    [Header("트랜스폼")]

    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform enemyTranform;
    [SerializeField] private Transform mapsponerTransform;
    [Header("텍스트 매쉬 프로")]

    [SerializeField] private TMP_Text PHpTxt;
    [SerializeField] private TMP_Text EHpTxt;
    [SerializeField] private SkillInfoPanel enemySkillPanel;
    [SerializeField] private SkillInfoPanel playerSkillPanel;
    [SerializeField] private WeaponSkillInfo[] playerWeaponInfo;
    [Header("플레이어 스탯")]

    [SerializeField, Min(1)] private int fallbackPlayerHp = 10;
    public int PlayerMaxHp => PlayerStats.MaxHp;
    private int PlayerHp => PlayerStats.CurrentHp;
    public int moverange;
    [Header("플레이어 강화 효과")]

    [Header("플레이어 스킬")]

    private readonly MagicButtonView magicButton = new MagicButtonView();
    private readonly PlayerSkills playerSkills = new PlayerSkills();
    [Header("적 스탯")]

    private int EnemyHp => EnemyStats.CurrentHp;
    [SerializeField, Min(1)] private int fallbackEnemyHp = 10;
    [SerializeField, Range(0, 100)]
    [Tooltip("플레이어가 이동할 때 적이 이동 후 최종 위치를 예측할 확률(%)입니다.")]
    private int enemyMovePredictionPercent;
    [Header("기타")]
    [SerializeField] private int currentTurn = 0;
    [SerializeField] private Battle_Step currentStep = Battle_Step.SelectAction;
    public Battle_Step CurrentStep => currentStep;
    public enum Battle_Step
    {
        SelectAction = 0, // 행동 선택
        SelectDirection, // 이동 위치 또는 방향 선택
        SelectWeapon, // 무기 선택
        SelectAttack, // 선택한 무기의 공격 방향 또는 대상 칸 선택
        EnemySellect, //  AI 행동 선택
        TurnEnd, // 턴 종료
        PhaseTransition
    }
    public void Awake() // 저장된 강화단계를 읽고 플레이어 및 적의 전투용 스탯을 만듦.
    {
        CharacterData playerData = CharacterDatabase.Get(CharacterDatabase.PlayerKey);
        CharacterData enemyData = map != null ? map.EnemyData : null;
        if (enemyData == null && enemyAi != null)
            enemyData = enemyAi.StatsData;
        if (enemyData == null)
            enemyData = CharacterDatabase.Get(CharacterDatabase.EnemyKey);

        // 기존 데이터의 maxHp가 누락됐거나 시작 HP보다 작아도 초기화할 수 있게 함.
        int playerHp = Mathf.Max(1, playerData != null ? playerData.hp : fallbackPlayerHp);
        int basePlayerMaxHp = Upgrade.GetPlayerMaxHp(playerData, fallbackPlayerHp, 0);
        int playerMaxHp = GameSession.GetPlayerMaxHp(playerData, fallbackPlayerHp);
        int enemyHp = Mathf.Max(1, enemyData != null ? enemyData.hp : fallbackEnemyHp);
        int enemyMaxHp = Mathf.Max(enemyHp, enemyData != null ? enemyData.maxHp : 0);

        PlayerStats = new CharacterStats(
            Mathf.Clamp(playerMaxHp - (basePlayerMaxHp - playerHp), 1, playerMaxHp), playerMaxHp,
            GameSession.GetPlayerMoveRange(playerData, moverange));
        EnemyStats = new CharacterStats(
            enemyHp, enemyMaxHp, Mathf.Max(0, enemyData != null ? enemyData.moveRange : 0));
        moverange = PlayerStats.MoveRange;

        // Map.Start가 타일을 만든 직후 배치할 수 있도록 Awake에서 연결한다.
        objects = gameObject.AddComponent<BattleObjects>();
        objects.Setup(this, map);
    }

    private void Start() //HP 화면 표시, 행동 선택 시작
    {
        SetCharacterOrder(); // 그리는 순서: 타일 < 아이템·사과 < 적 < 플레이어 < 공격 이펙트

        // HP 꽃 (꽃잎 1장 = HP 1): 플레이어 노랑, 적은 스테이지 색 (MapData.enemyHpColor)
        playerFlowers = HpFlowers.Create(PHpTxt, new Color(0.94f, 0.89f, 0.53f));
        enemyFlowers = HpFlowers.Create(EHpTxt, map.EnemyHpColor);

        // 손맛 연출 (BattleJuice) + 숨쉬기 (JuiceBreath)
        juice = gameObject.AddComponent<BattleJuice>();
        juice.Setup(this, map, playerFlowers);

        BgmPlayer.PlayBgmByName(map.MapName); // 스테이지 보스 배경음 (Resources/Bgm/Stg1 ~ Stg4)

        // 판 칸 연출 (마우스 올린 칸, 클릭 테두리)
        BattleTileFx tileFx = gameObject.AddComponent<BattleTileFx>();
        tileFx.Setup(this, map, battlePreview);
        battlePreview.TileFx = tileFx;

        // 왼쪽 위 얼굴 아이콘 (평소 / 맞았을 때)
        portraits = gameObject.AddComponent<BattlePortraits>();
        portraits.Setup(map.MapName, battlePreview.MainCamera,
            spriteAnimator.GetComponent<SpriteRenderer>(), enemyTranform?.GetComponent<SpriteRenderer>());
        portraits.Skills = playerSkills; // 적 독 걸리면 얼굴·몸 연보라
        if (enemySkillPanel != null && enemyAi != null)
            enemySkillPanel.ShowEnemySkills(enemyAi.StatsData, enemyAi.Skills);
        if (playerSkillPanel != null && playerWeaponInfo != null)
            playerSkillPanel.ShowPlayerWeapons(playerWeaponInfo);

        spriteAnimator.gameObject.AddComponent<JuiceBreath>(); // 적은 Idle 애니메이션이 있어서 숨쉬기 안 붙임

        gameObject.AddComponent<BattleTooltip>().Setup(this, map, portraits, playerSkills);

        ShowPlayerHP();
        ShowEnemyHP();
        EnterActionSelection();
    }

    private void EnterActionSelection() // 전투 시작과 턴 종료 후에 행동 버튼을 다시 활성화한다.
    {
        ChangeStep(Battle_Step.SelectAction);
        WeaponUI.SetActive(false);
        ActionUI.SetActive(true);
    }

    public void ChooseMove() // 이동 버튼에서 호출한다. 압정에 묶여 있으면 행동 선택 단계에 머문다.
    {
        if (CurrentStep != Battle_Step.SelectAction)
            return;

        if (objects != null && objects.IsPinned) // 압정에 고정됨
        {
            ShowFloatText(spriteAnimator.transform, "압정에 고정됨!", new Color(0.4f, 0.4f, 0.45f));
            return;
        }

        itemManager?.CancelTargeting();
        ChangeStep(Battle_Step.SelectDirection);
        ActionUI.SetActive(false);
        battlePreview.PlayerMovePreview();
    }

    public void GoBack() // 뒤로가기: 이동 범위 보기 → 행동 선택, 무기 고르기 → 행동 선택, 공격 방향 고르기 → 무기 고르기
    {
        if (CurrentStep == Battle_Step.SelectDirection)
        {
            battlePreview.CleanPreviewColor();
            EnterActionSelection();
        }
        else if (CurrentStep == Battle_Step.SelectWeapon)
        {
            EnterActionSelection();
        }
        else if (CurrentStep == Battle_Step.SelectAttack)
        {
            battlePreview.CleanPreviewColor();
            selectWeapon = null;
            ChangeStep(Battle_Step.SelectWeapon);
            WeaponUI.SetActive(true);
            magicButton.Refresh(WeaponUI, playerSkills.MagicStacks); // 마도 스택 부족하면 회색
        }
    }

    public void ChooseAttack() // 공격 버튼을 누르면 아이템 조준을 취소하고 무기 선택 창을 연다.
    {
        if (CurrentStep != Battle_Step.SelectAction)
            return;

        itemManager?.CancelTargeting();
        ChangeStep(Battle_Step.SelectWeapon);
        ActionUI.SetActive(false);
        WeaponUI.SetActive(true);
        magicButton.Refresh(WeaponUI, playerSkills.MagicStacks); // 마도 스택 부족하면 회색
    }

    // 적의 이동 연출을 기다리지 않고 현재 타일로 판정한다. 적 공격의 피해는 EnemyAttackAni가 따로 처리한다.
    private void ApplyPlayerAttackDamage(List<Vector2Int> attackTiles)
    {

        Vector2Int enemyTile = new Vector2Int(map.EnemyTileX, map.EnemyTileY);

        for (int i = 0; i < attackTiles.Count; i++)
        {
            if (attackTiles[i] != enemyTile)
                continue;

            int hitChance = Mathf.Clamp(selectWeapon.hitP + PlayerStats.AccuracyBonus, 0, 100); // 명중률 검사
            if (TestAlwaysHit) // 테스트 창: 항상 명중
                hitChance = 100;
            if (hitChance < 100 && Random.Range(0, 100) >= hitChance)
            {
                StartCoroutine(TextAfterEnemyMove("빗나감!", new Color(0.4f, 0.4f, 0.45f))); // 명중률에서 빗나감
                break;
            }

            int damage = selectWeapon.weaponRD[i].damage + attackBonus; // 보급 공격력
            DamageEnemy(damage);

            if (EnemyHp > 0 && playerSkills.TryFollowUp(selectWeapon)) // 추가공격 (청새치)
            {
                EnemyStats.TakeDamage(damage); // HP는 지금 깎고, 숫자·흔들림은 청새치 휘두를 때 (FollowUpHit)
                followUpThisTurn = true;
                followUpDamage = damage;

                int maxHpUp = playerSkills.TryEatSushi(selectWeapon); // 최대 강화: 청새치 초밥 → 최대 HP 증가

                if (maxHpUp > 0)
                {
                    PlayerStats.AddMaxHeal(maxHpUp);
                    sushiThisTurn = maxHpUp;
                }
            }

            if (EnemyHp > 0) // 독
                playerSkills.ApplyPoison(selectWeapon); 
            break;
        }
    }

    // 방향을 확정하면 적의 대응을 먼저 시작한다. 적이 이동하면 바뀐 칸을 기준으로 명중을 검사한다.
    public void AttackPlayer()
    {
        if (CurrentStep != Battle_Step.SelectAttack)
            return;

        if (selectWeapon == null)
            return;

        List<Vector2Int> attackTiles = battlePreview.AttackTiles;
        Vector2Int direction = battlePreview.AttackDirection;

        followUpThisTurn = false;
        followUpDamage = 0;
        sushiThisTurn = 0;
        BattleRecord.Weapon(selectWeapon); // 테스트 창 기록: 무기 사용 횟수

        if (map.HasEnemyTile)
        {
            StartEnemyAction();
        }
        
        if (map.HasEnemyTile && !EnemyStats.IsDead)
        {
            ApplyPlayerAttackDamage(attackTiles);
        }

        ChangeStep(Battle_Step.TurnEnd);

        if (playerSkills.ShouldSpawnApple(selectWeapon)) // 창의 경우 사과를 생성함
        {
            objects.SpawnApple();
        }

        UpdateMagicStacksAfterAttack();

        // 공격 이펙트 + 창 전진 (적이 이동했으면 이동 끝나고)
        StartCoroutine(PlayerAttackShow(selectWeapon, new List<Vector2Int>(attackTiles), direction, battlePreview.MouseTile));

        battlePreview.CleanPreviewColor(); // 미리보기 색 지우기
    }

    // 공격이 빗나가도 스택은 갱신한다. 이번 공격으로 처음 한도에 도달했을 때만 준비 효과를 낸다.
    private void UpdateMagicStacksAfterAttack()
    {
        int stacksBefore = playerSkills.MagicStacks;

        playerSkills.RecordAttack(selectWeapon, GetWeapon(
            GameSession.GetUpgradeLevel(UpgradeType.Magic), WeaponType.Magic));

        if (stacksBefore < PlayerSkills.RequiredMagicStacks && playerSkills.MagicStacks >= PlayerSkills.RequiredMagicStacks)
        {
            // 마도 스택 가득: 보라색 번쩍 + 글자
            juice.Flash(spriteAnimator.transform, new Color(0.75f, 0.5f, 1f));
            ShowFloatText(spriteAnimator.transform, "마법 준비!", new Color(0.55f, 0.25f, 0.85f));
        }
    }

    // 공격 범위를 복사해 두므로 입력 미리보기를 지운 뒤에도 같은 칸에 효과를 낼 수 있다.
    private IEnumerator PlayerAttackShow(WeaponData weapon, List<Vector2Int> attackTiles, Vector2Int direction, Vector2Int mouseTile)
    {
        while (enemyMoving) // 이동이 먼저
            yield return null;

        objects.HitTiles(attackTiles); // 화약통 터짐, 레이저 켜기/끄기

        battleShow.SetFollowUp(followUpThisTurn, sushiThisTurn > 0); // 청새치 추가공격, 초밥 연출
        battleShow.effectOn(weapon, attackTiles, direction, mouseTile); // 공격 이펙트 실행

        if (playerSkills.ShouldAdvance(weapon)) // 창공격 전진
            TrySpearAdvance(direction);
    }

    private void TrySpearAdvance(Vector2Int direction) // ShouldAdvance가 허용한 경우 앞 한 칸을 검사한다.
    {
        if (PlayerHp <= 0 || Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1) //플레이어가 죽었거나, 방향이 잘못 되었을 때 실행 X
            return;

        int x = map.PlayerTileX + direction.x;
        int y = map.PlayerTileY + direction.y;
        if (!map.TryGetTile(x, y, out TileData tile) || // 목적지 타일이 존재하지 않음
            !tile.Visitable || !tile.CanPlayerGo || tile.OnEnemy || // 이동 할 수 없는 타일
            !map.TryGetTileWorldPosition(x, y, out Vector3 position) || // 타일의 월드 좌표 가져오기
            !playerTransform.TryGetComponent(out Player_SAndP player))
        {
            return; // 위 조건은 움직이지 못하게 하는 조건.
        }

        // 공격 애니메이션이 이번 턴의 종료를 처리한다.
        StartCoroutine(SpearAdvanceAni(x, y, player, player.GetPositionOnTile(position)));
    }

    private IEnumerator SpearAdvanceAni(int x, int y, Player_SAndP player, Vector3 moveTile) // 창 전진용 이동 애니메이션 (턴 종료는 공격 이펙트 쪽에서 함)
    {
        playerMoving = true;
        SfxPlayer.Play("PlayerMove", 0.8f);
        spriteAnimator.SetState("WalkingOff", true);
        yield return new WaitForSeconds(spriteAnimator.Duration);

        Vector3? warpDestination = null;
        if (map.SetPlayerTile(x, y))
        {
            playerTransform.position = moveTile;
            Landing(spriteAnimator.transform);
            if (TryApplyPlayerTileObject(x, y, out Vector3 warpWorld))
                warpDestination = player.GetPositionOnTile(warpWorld);
        }

        spriteAnimator.SetState("WalkingOn", true);
        yield return new WaitForSeconds(spriteAnimator.Duration);

        if (warpDestination.HasValue)
            yield return PlayPlayerWarpExit(warpDestination.Value);

        spriteAnimator.SetState("Idle", true);
        playerMoving = false;
    }

    // 일반 이동과 창 전진은 좌표와 효과부터 확정하고 나중에 출구 연출을 재생한다.
    private bool TryApplyPlayerTileObject(int x, int y, out Vector3 warpWorld)
    {
        if (!TryEnterPlayerTile(x, y, out Vector2Int exit, out warpWorld))
            return false;

        ApplyWarpExit(exit);
        return true;
    }

    // 착지 효과는 항상 실행한다. 반환값은 웜홀로 좌표까지 바뀐 경우에만 참이다.
    private bool TryEnterPlayerTile(int x, int y, out Vector2Int exit, out Vector3 exitWorld)
    {
        exitWorld = default;
        return objects.PlayerEnter(x, y, out exit) &&
               map.TryGetTileWorldPosition(exit.x, exit.y, out exitWorld) &&
               map.SetPlayerTile(exit.x, exit.y);
    }

    private void ApplyWarpExit(Vector2Int exit)
    {
        objects.PlayerEnter(exit.x, exit.y, out _); // 출구에서 요청한 추가 워프는 무시한다.
    }

    public void MovePlayer(int x, int y)  // BattlePreview가 클릭을 확정하면 착지 효과부터 처리한 뒤 적에게 목표를 전달한다.
    {
        if (CurrentStep != Battle_Step.SelectDirection)
            return;
        if (map == null || playerTransform == null || battlePreview == null)
            return;
        if (!battlePreview.CanMoveTo(x, y))
            return;

        Player_SAndP player = playerTransform.GetComponent<Player_SAndP>();
        if (player == null)
        {
            Debug.LogError("playerTransform에 Player_SAndP 컴포넌트 없음.");
            return;
        }

        if(!map.TryGetTileWorldPosition(x,y, out Vector3 worldPosition))
        {
            Debug.LogWarning("이동할 타일의 월드 좌표를 찾지 못했습니다.");
            return;
        }
        Vector2Int playerTileBeforeMove = new Vector2Int(map.PlayerTileX, map.PlayerTileY);
        if (!map.SetPlayerTile(x, y))
            return;


        // 사과 수집과 같은 칸의 오브젝트 효과를 한 번에 처리한다.
        bool warp = TryApplyPlayerTileObject(x, y, out Vector3 warpWorld);

        // 예측에 성공한 적은 웜홀까지 처리한 최종 칸을, 실패한 적은 출발 칸을 노린다.
        bool predictsMove = enemyMovePredictionPercent >= 100 ||
                            (enemyMovePredictionPercent > 0 && Random.Range(0, 100) < enemyMovePredictionPercent);
        StartEnemyAction(predictsMove
            ? new Vector2Int(map.PlayerTileX, map.PlayerTileY)
            : playerTileBeforeMove);
        ChangeStep(Battle_Step.TurnEnd); // 연출이 끝날 때까지 다음 입력을 받지 않는다.

        Vector3? exitPosition = null;
        if (warp)
            exitPosition = player.GetPositionOnTile(warpWorld);

        StartCoroutine(AnimatePlayerMove(player.GetPositionOnTile(worldPosition), exitPosition));
        battlePreview.CleanPreviewColor(); // 색칠한 컬러 되돌리기

    }
    private void StartEnemyAction() // 현재 플레이어 칸을 목표로 적 행동 시작
    {
        StartEnemyAction(new Vector2Int(map.PlayerTileX, map.PlayerTileY));
    }

    private void StartEnemyAction(Vector2Int targetTile)
    {
        ChangeStep(Battle_Step.EnemySellect);
        enemyAi.Active(targetTile);
    }
    public void MoveEnemy(int x, int y) // 적 좌표를 먼저 확정해야 같은 행동에서 플레이어의 공격이 맞는지 판단할 수 있다.
    {
        if (currentStep != Battle_Step.EnemySellect)
            return; 

        if (map == null || enemyTranform == null || battlePreview == null)
            return;
        if(!map.TryGetTile(x, y, out TileData tile))
        {
            Debug.Log("해당 타일 비었음");
            return;
        }
        if (!tile.CanEnemyGo)
            return;
        enemy_SAndP enemy = enemyTranform.GetComponent<enemy_SAndP>();
        if (enemy == null)
        {
            Debug.LogError("enemyTransform에 nemy_SAndP 컴포넌트 없음.");
            return;
        }

        if (!map.TryGetTileWorldPosition(x, y, out Vector3 worldPosition))
        {
            Debug.LogWarning("이동할 타일의 월드 좌표를 찾지 못했습니다.");
            return;
        }
        if (!map.SetEnemyTile(x, y))
            return;

        // 웜홀: 일단 웜홀까지 가고, 빈 칸으로 한 번 더
        Vector2Int warpTo;

        if (objects.EnemyEnter(x, y, out warpTo) && map.TryGetTileWorldPosition(warpTo.x, warpTo.y, out Vector3 warpWorld) && map.SetEnemyTile(warpTo.x, warpTo.y))
        {
            StartCoroutine(EnemyWarpAni(enemy.GetPositionOnTile(worldPosition), x, y, enemy.GetPositionOnTile(warpWorld), warpTo.x, warpTo.y));
            objects.TriggerTrap(x, y);
            objects.TriggerTrap(warpTo.x, warpTo.y);
            battlePreview.CleanPreviewColor();
            return;
        }

        StartCoroutine(EnemyMoveAni(enemy.GetPositionOnTile(worldPosition), x, y)); // 걸어가는 애니메이션 + 이동할 칸 색칠
        objects.TriggerTrap(x, y);

        battlePreview.CleanPreviewColor();

    }
    // ===== 적 애니메이션 =====
    // 적 컬렉션 상태 이름: Idle, Move(사라짐), MoveOn(나타남), Hit, Attack
    // 스킬 key와 같은 이름의 상태가 있으면 그 공격 애니메이션을 씀 (예: Glue_Prison)

    private bool enemyAttacking;  // 적 공격 애니메이션 재생 중 (맞는 애니메이션으로 안 끊음)
    private bool enemyAttackBusy; // 적 공격 정해짐 ~ 공격 애니메이션 끝 (턴 종료 기다림)
    private bool enemyMoving;     // 적 이동 애니메이션 중
    private bool playerMoving;    // 플레이어 이동 애니메이션 중

    private SpriteAnimator EnemyAnimator()
    {
        if (enemyTranform == null)
            return null;

        return enemyTranform.GetComponent<SpriteAnimator>();
    }

    private IEnumerator EnemyMoveAni(Vector3 target, int tileX, int tileY) // 플레이어처럼 사라졌다가 다음 칸에서 나타남
    {
        SfxPlayer.Play(map.MapName + "EnemyMove", 1f); // 스테이지별 적 이동 소리 (Stg3EnemyMove 등, 없으면 조용)

        enemyMoving = true;
        SpriteAnimator anim = EnemyAnimator();

        yield return null; // 같은 프레임에 미리보기 색이 지워져서 한 프레임 기다렸다 칠함
        battlePreview.PaintEnemyMove(tileX, tileY); // 이동할 칸 색칠

        if (anim != null && anim.HasState("Move")) // 사라지는 애니메이션
        {
            anim.SetState("Move", true);
            yield return new WaitForSeconds(anim.Duration);
        }

        enemyTranform.position = target;
        Landing(enemyTranform);

        if (anim != null && anim.HasState("MoveOn")) // 나타나는 애니메이션
        {
            anim.SetState("MoveOn", true);
            yield return new WaitForSeconds(anim.Duration);
        }

        battlePreview.ClearEnemyMove(tileX, tileY);

        if (anim != null && !enemyAttacking)
            anim.SetState("Idle", true);

        enemyMoving = false;
    }

    public void PlayEnemyAttack(EnemySkillData skill, int direction, bool applyDamage = false) // direction: 0 위, 1 아래, 2 오른쪽, 3 왼쪽
    {
        // 공격 칸 = 적 위치 + 스킬 범위를 공격 방향으로 돌린 칸
        List<Vector2Int> tiles = new List<Vector2Int>();

        Vector2Int facing = AttackCell.Direction(direction);
        foreach (AttackCell attackCell in skill.skillRD)
        {
            Vector2Int cell = attackCell.RotatedOffset(facing);
            tiles.Add(new Vector2Int(map.EnemyTileX + cell.x, map.EnemyTileY + cell.y));
        }

        enemyAttackBusy = true;
        StartCoroutine(EnemyAttackAni(skill, direction, tiles, applyDamage));
    }

    // 적이 노린 칸과 실제로 맞는 칸은 다를 수 있다. 이동이 끝난 뒤 플레이어의 최종 좌표를 검사한다.
    private IEnumerator EnemyAttackAni(EnemySkillData skill, int direction, List<Vector2Int> tiles, bool applyDamage)
    {
        yield return null; // 같은 프레임에 플레이어 이동이 시작되고 미리보기 색도 지워져서 한 프레임 기다림

        while (playerMoving || enemyMoving) // 이동이 먼저
            yield return null;

        // 공격 칸 경고: 두 번 깜빡이고 공격
        for (int blink = 0; blink < 2; blink++)
        {
            battlePreview.PaintEnemyAttack(tiles);
            yield return new WaitForSeconds(0.1f);
            battlePreview.ClearEnemyAttack(tiles);
            yield return new WaitForSeconds(0.08f);
        }

        SpriteAnimator anim = EnemyAnimator();

        // 스킬 key와 같은 이름의 상태가 있으면 그걸, 없으면 Attack
        string state = "Attack";

        if (anim != null && anim.HasState(skill.name))
            state = skill.name;

        bool hasAnim = anim != null && anim.HasState(state);
        float duration = 0.6f; // 공격 애니메이션 없을 때 빨간 칸 보여주는 시간

        if (hasAnim)
        {
            enemyAttacking = true;
            anim.SetState(state, true);
            duration = anim.Duration;
        }

        battlePreview.PaintEnemyAttack(tiles);
        SfxPlayer.Play(map.MapName + "EnemyAttack", 1.5f); // 스테이지별 적 공격 소리 (Stg1EnemyAttack 등)

        // 확정된 공격 범위와 이동이 끝난 플레이어의 타일을 비교한다.
        int damage = 0;
        if (applyDamage && map.HasPlayerTile)
        {
            int hitIndex = tiles.IndexOf(new Vector2Int(map.PlayerTileX, map.PlayerTileY));
            if (hitIndex >= 0)
            {
                damage = Mathf.Max(0, skill.skillRD[hitIndex].damage);
                PlayerStats.TakeDamage(damage);
            }
        }

        // 빨간 칸 위에 공격 이펙트 (EnemyEffectCollection에 스킬 key로 들어 있는 것만)
        float effectTime = battleShow.EnemyEffectOn(skill, direction);
        objects.HitTiles(tiles); // 적 공격도 화약통·레이저에 닿음
        duration = Mathf.Max(duration, effectTime);

        // 맞았으면 공격 애니메이션 나오는 동안 플레이어 피격 + 데미지 숫자
        bool playerHit = false;

        if (damage > 0)
        {
            ShowPlayerHP();
            ShowDamageText(spriteAnimator.transform, damage);
            juice.Hit(spriteAnimator.transform, enemyTranform, damage); // 히트스톱·흔들림·번쩍·밀림

            if (spriteAnimator.HasState("Hit"))
            {
                playerHit = true;
                spriteAnimator.SetState("Hit", true);
                duration = Mathf.Max(duration, spriteAnimator.Duration);
            }

            portraits.PlayerHit(duration); // 맞는 동안 맞은 얼굴
        }

        yield return new WaitForSeconds(duration);

        battlePreview.ClearEnemyAttack(tiles);

        if (hasAnim)
        {
            enemyAttacking = false;
            anim.SetState("Idle", true);
        }

        if (playerHit && spriteAnimator.State == "Hit")
            spriteAnimator.SetState("Idle", true);

        enemyAttackBusy = false;
    }

    private IEnumerator EnemyDamageShow(int damage) // 적 HP·피격·데미지 숫자 (적이 이동 중이면 이동 끝나고)
    {
        CharacterStats damagedEnemy = EnemyStats;
        yield return null;

        while (enemyMoving)
            yield return null;

        if (damagedEnemy != EnemyStats)
            yield break;

        ShowEnemyHP();

        if (damage <= 0)
            yield break;

        ShowDamageText(enemyTranform, damage);
        juice.Hit(enemyTranform, spriteAnimator.transform, damage); // 히트스톱·흔들림·번쩍·밀림
        SpriteAnimator anim = EnemyAnimator();

        if (anim == null || enemyAttacking || !anim.HasState("Hit"))
        {
            portraits.EnemyHit(0.6f); // 피격 애니가 없으면 0.6초 동안 맞은 얼굴
            yield break;
        }

        anim.SetState("Hit", true);
        portraits.EnemyHit(anim.Duration); // 피격 애니 나오는 동안 맞은 얼굴
        yield return new WaitForSeconds(anim.Duration);

        if (damagedEnemy == EnemyStats && anim.State == "Hit")
            anim.SetState("Idle", true);
    }

    // ===== 그리는 순서 =====
    // 타일 0~1, 아이템 2, 사과 5 → 적 6 → 플레이어 7 → 공격 이펙트 10 (BattleShow) → 데미지 숫자 (ui 레이어)

    private void SetCharacterOrder()
    {
        SpriteRenderer enemyRenderer = enemyTranform != null ? enemyTranform.GetComponent<SpriteRenderer>() : null;

        if (enemyRenderer != null) // 씬에서 ui 레이어라 플레이어·이펙트보다 위에 그려졌음
        {
            enemyRenderer.sortingLayerName = "Default";
            enemyRenderer.sortingOrder = 6;
        }

        SpriteRenderer playerRenderer = spriteAnimator != null ? spriteAnimator.GetComponent<SpriteRenderer>() : null;

        if (playerRenderer != null)
        {
            playerRenderer.sortingLayerName = "Default";
            playerRenderer.sortingOrder = 7;
        }
    }

    // ===== 데미지 숫자 =====

    [Header("데미지 숫자")]
    [SerializeField] private float damageTextSize = 4f;     // 글자 크기
    [SerializeField] private float damageTextHeight = 0f;   // 머리 위로 더 띄우는 거리 (그림 여백 때문에 높으면 음수로)
    [SerializeField] private Color damageTextColor = Color.red;
    [SerializeField, Range(0f, 1f)] private float damageTextOutline = 0.25f; // 흰 테두리 두께

    // ===== 청새치 초밥 =====

    private bool followUpThisTurn; // 이번 공격에서 청새치 추가공격이 나갔는지
    private int followUpDamage;    // 추가공격 데미지 (청새치 그림 나올 때 보여줌)

    public void FollowUpHit() // BattleShow가 청새치 휘두르는 순간 부름: 데미지 숫자 + 히트스톱·크게 흔들림 + 글자
    {
        if (followUpDamage <= 0)
            return;

        StartCoroutine(EnemyDamageShow(followUpDamage));
        juice.Shake(juice.bigShakeStrength); // 추가타는 항상 크게
        ShowFloatText(enemyTranform, "추가공격!", new Color(0.55f, 0.25f, 0.85f));
        SfxPlayer.Play("Sword", 1.2f);

        followUpDamage = 0;
    }
    private int sushiThisTurn;     // 이번 공격에서 초밥으로 늘어난 최대 HP (0이면 안 먹음)

    public IEnumerator EatSushiAni() // 초밥이 위에서 떨어지고 → 먹는 모션 → 최대 HP 표시 (BattleShow가 공격 이펙트 끝나고 부름)
    {
        playerMoving = true; // 턴 종료 기다리게

        Transform player = spriteAnimator.transform;
        Sprite sushiSprite = Resources.Load<Sprite>("Sushi/sushi");

        if (sushiSprite != null)
        {
            GameObject sushi = new GameObject("Sushi");
            SpriteRenderer sushiRenderer = sushi.AddComponent<SpriteRenderer>();
            sushiRenderer.sprite = sushiSprite;
            sushiRenderer.sortingOrder = 11; // 플레이어·이펙트보다 위

            float size = map.TileWidthSize * 0.5f / sushiSprite.bounds.size.x; // 칸의 반 크기
            sushi.transform.localScale = new Vector3(size, size, 1f);

            Vector3 end = player.position;
            Vector3 start = end + Vector3.up * map.TileHeightSize * 1.5f;
            float time = 0f;

            while (time < 0.4f) // 0.4초 동안 떨어짐
            {
                time += Time.deltaTime;
                sushi.transform.position = start + (end - start) * (time / 0.4f);
                yield return null;
            }

            Destroy(sushi);
        }

        if (spriteAnimator.HasState("Eating"))
        {
            spriteAnimator.SetState("Eating", true);
            yield return new WaitForSeconds(spriteAnimator.Duration);
            spriteAnimator.SetState("Idle", true);
        }

        ShowPlayerHP();
        ShowFloatText(player, "최대 HP +" + sushiThisTurn, new Color(0.1f, 0.6f, 0.2f));

        playerMoving = false;
    }

    private void ShowDamageText(Transform target, int damage) // 머리 위에 -5 같은 숫자 띄움
    {
        ShowFloatText(target, "-" + damage, damageTextColor);
    }

    // 인스펙터의 기존 설정은 이 컴포넌트에 두고 표시와 애니메이션만 맡긴다.
    private void ShowFloatText(Transform target, string message, Color color)
    {
        StartCoroutine(BattleFloatingText.Show(target, message, color,
            damageTextSize, damageTextHeight, damageTextOutline));
    }

    // 일반 이동은 목적지에, 웜홀 이동은 출구에 착지한다. 두 경우 모두 마지막 동작 뒤에 한 번만 턴 종료를 요청한다.
    private IEnumerator AnimatePlayerMove(Vector3 destination, Vector3? exitPosition)
    {
        playerMoving = true;
        SfxPlayer.Play("PlayerMove", 0.8f);
        spriteAnimator.SetState("WalkingOff", true);
        yield return new WaitForSeconds(spriteAnimator.Duration);

        playerTransform.position = destination;
        if (!exitPosition.HasValue)
            Landing(spriteAnimator.transform);

        spriteAnimator.SetState("WalkingOn", true);
        yield return new WaitForSeconds(spriteAnimator.Duration);

        if (exitPosition.HasValue)
            yield return PlayPlayerWarpExit(exitPosition.Value);

        spriteAnimator.SetState("Idle", true);
        playerMoving = false;
        FinishAnim();
    }

    public void FinishAnim() // 애니메이션 종료 
    {
        if (CurrentStep == Battle_Step.TurnEnd)
            StartCoroutine(EndTurnAfterAnim());
    }

    private IEnumerator EndTurnAfterAnim() // 적 이동·공격, 플레이어 이동 애니메이션 다 끝나고 턴 종료
    {
        while (enemyAttackBusy || enemyMoving || playerMoving)
            yield return null;

        if (CurrentStep == Battle_Step.TurnEnd)
            EndTurn();
    }

    private void EndTurn() // 지속 효과를 갱신한 뒤 사망 여부와 다음 행동을 정한다.
    {
        currentTurn++;
        BattleRecord.Turn(); // 테스트 창 기록: 턴 수
        PlayerStats.TickItemBuffs();
        objects.TickTurn(); // 압정·끈적이 남은 턴
        int poisonDamage = playerSkills.TickPoison();
        if (poisonDamage > 0 && map.HasEnemyTile && EnemyHp > 0)
            DamageEnemy(poisonDamage); // 버프 및 독 처리 

        // 적 사망을 먼저 검사한다. 동시 사망이면 GoClear에서 다음 페이즈가 있을 때만 패배한다.
        if (EnemyStats.IsDead)
        {
            GoClear();
            return;
        }

        if (PlayerStats.IsDead)
        {
            stgch.ChangeStageTo(Stage_change.Stg.Game_Over);
            return;
        }

        EnterActionSelection(); // 다시 처음부터
    }

    private void ChangeStep(Battle_Step nextStep) // 현재 입력 단계를 변경한다
    {
        currentStep = nextStep;
    }

    public int Moverange() // 이번 턴 이동력 (보급 +, 끈적이 -)
    {
        int range = PlayerStats.MoveRange + moveBonus;

        if (objects != null)
            range -= objects.MovePenalty;

        return Mathf.Max(1, range);
    }

    public void ChooseSword() => ChooseWeapon(UpgradeType.Sword, WeaponType.Sword);
    public void ChooseSpear() => ChooseWeapon(UpgradeType.Spear, WeaponType.Spear);
    public void ChooseGun() => ChooseWeapon(UpgradeType.Gun, WeaponType.Gun);
    public void ChooseMagic() => ChooseWeapon(UpgradeType.Magic, WeaponType.Magic);

    private void ChooseWeapon(UpgradeType upgradeType, WeaponType weaponType) // 무기 버튼 네 개가 이곳에서 강화 단계와 사용 조건을 확인한다.
    {
        if (CurrentStep != Battle_Step.SelectWeapon)
            return;

        if (weaponType == WeaponType.Magic &&
            playerSkills.MagicStacks < PlayerSkills.RequiredMagicStacks)
        {
            UiJuice.Toast($"마도 스택이 부족해요 ({playerSkills.MagicStacks}/{PlayerSkills.RequiredMagicStacks})");
            return;
        }

        int level = GameSession.GetUpgradeLevel(upgradeType);
        WeaponData weapon = GetWeapon(level, weaponType);
        if (weapon == null)
        {
            Debug.LogWarning($"무기 데이터를 찾을 수 없습니다: {weaponType}_{level}", this);
            return;
        }

        EnterAttackSelection(weapon);
    }

    private void EnterAttackSelection(WeaponData weapon) // 선택한 무기를 저장하고 공격 방향 선택 단계로 전환한다. 공격 범위를 미리 보여 준다.
    {
        selectWeapon = weapon;
        ChangeStep(Battle_Step.SelectAttack);
        WeaponUI.SetActive(false); // 무기 선택 사라짐
        battlePreview.PlayerAttackPreview(weapon); // 공격 미리보기
    }

    private static WeaponData GetWeapon(int level, WeaponType type) // 에셋 이름은 무기 종류와 강화 단계를 밑줄로 연결한 값이다.
    {
        return WeaponDatabase.Get($"{type}_{level}");
    }

    public bool TryApplyItem(ItemData item) // 아이템 (상태)
    {
        if (CurrentStep != Battle_Step.SelectAction || PlayerStats.IsDead)
            return false;

        switch (item.effectType)
        {
            case ItemEffectType.Bandage: // 반창고
                if (PlayerHp >= PlayerMaxHp)
                {
                    UiJuice.Toast("체력이 이미 가득 차 있어요");
                    return false;
                }
                PlayerStats.Heal(item.value);
                break;
            case ItemEffectType.Candy: // 사탕
                PlayerStats.AddMaxHeal(item.value);
                break;
            case ItemEffectType.Glasses: // 안경
                PlayerStats.AddAcc(item.value, item.duration);
                break;
            case ItemEffectType.PencilBoard: // 책받침
                PlayerStats.SetInvincibility(item.duration);
                break;
            default: // 실패 했을 시
                return false;
        }

        ShowPlayerHP(); // 플레이어 체력 갱신
        return true;
    }

    public string ItemFailReason(ItemData item, int x, int y) // 칸에 쓰는 아이템이 안 될 때 이유 (TryApplyItemAt이랑 같은 순서로 검사)
    {
        if (!map.TryGetTile(x, y, out TileData tile))
            return "거기엔 쓸 수 없어요";

        if (item.effectType == ItemEffectType.PostIt)
            return "플레이어와 적이 이동할 수 있는 빈 칸에 설치할 수 있어요";

        if (!tile.Visitable)
            return "없는 칸이에요";

        if (tile.OnPlayer || tile.OnEnemy)
            return "빈 칸에만 쓸 수 있어요";

        if (item.effectType == ItemEffectType.PaperPlane && !tile.CanPlayerGo)
            return "플레이어가 갈 수 없는 칸이에요";

        if (item.effectType == ItemEffectType.Eraser && !tile.CanEnemyGo)
            return "적이 갈 수 없는 칸이에요";

        if (item.effectType == ItemEffectType.Sharpener)
        {
            if (!tile.CanEnemyGo)
                return "적이 갈 수 없는 칸엔 못 깔아요";

            return "이미 함정이 있어요";
        }

        return "거기엔 쓸 수 없어요";
    }

    public bool TryApplyItemAt(ItemData item, int x, int y) // 아이템 (칸)
    {
        if (CurrentStep != Battle_Step.SelectAction || PlayerStats.IsDead || 
            !map.TryGetTile(x, y, out TileData tile))
            return false;

        if (item.effectType == ItemEffectType.PostIt) // 포스트잇
            return objects != null && objects.TryPlacePostIt(new Vector2Int(x, y));

        if (!tile.Visitable || tile.OnPlayer || tile.OnEnemy || 
            !map.TryGetTileWorldPosition(x, y, out Vector3 position))
            return false;

        switch (item.effectType)
        {
            case ItemEffectType.PaperPlane: //종이 비행기
                if (!tile.CanPlayerGo || !playerTransform.TryGetComponent(out Player_SAndP player) ||
                    !map.SetPlayerTile(x, y))
                    return false;

                playerTransform.position = player.GetPositionOnTile(position);

                // 종이비행기는 출구로 그림을 옮긴 다음에 출구 효과를 적용한다.
                if (TryEnterPlayerTile(x, y, out Vector2Int planeWarp, out Vector3 planeWarpPosition))
                {
                    playerTransform.position = player.GetPositionOnTile(planeWarpPosition);
                    ShowFloatText(spriteAnimator.transform, "웜홀!", new Color(0.55f, 0.25f, 0.85f));
                    ApplyWarpExit(planeWarp);
                }
                return true;
            case ItemEffectType.Eraser: // 지우개
                if (!map.HasEnemyTile || EnemyStats.IsDead || !tile.CanEnemyGo ||
                    !enemyTranform.TryGetComponent(out enemy_SAndP enemy) || !map.SetEnemyTile(x, y))
                    return false;

                enemy.transform.position = enemy.GetPositionOnTile(position);
                objects.TriggerTrap(x, y);

                // 웜홀 칸으로 보냈으면 한 번 더
                if (objects.EnemyEnter(x, y, out Vector2Int eraserWarp) &&
                    map.TryGetTileWorldPosition(eraserWarp.x, eraserWarp.y, out Vector3 eraserWarpPosition) &&
                    map.SetEnemyTile(eraserWarp.x, eraserWarp.y))
                {
                    enemy.transform.position = enemy.GetPositionOnTile(eraserWarpPosition);
                    ShowFloatText(enemyTranform, "웜홀!", new Color(0.55f, 0.25f, 0.85f));
                    objects.TriggerTrap(eraserWarp.x, eraserWarp.y);
                }
                return true;
            case ItemEffectType.Sharpener: 
                return tile.CanEnemyGo && objects.TryPlaceTrap(item, new Vector2Int(x, y), position,
                        Mathf.Min(map.TileWidthSize, map.TileHeightSize));
            default:
                return false;
        }
    }

    public void ApplyTrapDamage(int damage) // 함정 피해
    {
        if (EnemyStats.IsDead)
            return;

        DamageEnemy(damage);
    }

    public void CheckItemVictory() // 아이템 처리 후 적 죽었는지 확인
    {
        if (EnemyStats.IsDead)
            GoClear();
    }

    // ===== 판 위 오브젝트 (BattleObjects가 부름) =====

    private BattleObjects objects;
    private BattlePortraits portraits; // 얼굴 아이콘
    [HideInInspector] public int attackBonus; // 보급: 공격력 +
    [HideInInspector] public int moveBonus;   // 보급: 이동력 +

    public void ObjectText(bool onPlayer, string message, Color color)
    {
        ShowFloatText(onPlayer ? spriteAnimator.transform : enemyTranform, message, color);
    }

    public void ObjectHealPlayer(int amount)
    {
        if (amount > 0)
            PlayerStats.Heal(Mathf.Min(amount, PlayerMaxHp - PlayerHp));

        ShowPlayerHP();
    }

    public void ObjectDamagePlayer(int damage) // 화약통·레이저 피해
    {
        if (damage <= 0)
            return;

        PlayerStats.TakeDamage(damage);
        ShowPlayerHP();
        ShowDamageText(spriteAnimator.transform, damage);
        juice.Hit(spriteAnimator.transform, null, damage);
        portraits.PlayerHit(0.6f);
    }

    public void ObjectDamageEnemy(int damage)
    {
        if (damage <= 0 || EnemyStats.IsDead)
            return;

        DamageEnemy(damage);
    }

    public void ObjectShake()
    {
        juice.Shake(juice.bigShakeStrength);
    }

    private IEnumerator PlayPlayerWarpExit(Vector3 warpPosition)
    {
        ShowFloatText(spriteAnimator.transform, "웜홀!", new Color(0.55f, 0.25f, 0.85f));

        spriteAnimator.SetState("WalkingOff", true);
        yield return new WaitForSeconds(spriteAnimator.Duration);
        playerTransform.position = warpPosition;
        Landing(spriteAnimator.transform);
        spriteAnimator.SetState("WalkingOn", true);
        yield return new WaitForSeconds(spriteAnimator.Duration);
    }

    private IEnumerator EnemyWarpAni(Vector3 holePosition, int holeX, int holeY, Vector3 warpPosition, int warpX, int warpY)
    {
        yield return StartCoroutine(EnemyMoveAni(holePosition, holeX, holeY));
        enemyMoving = true; // 두 번 사이에 턴이 안 끝나게
        ShowFloatText(enemyTranform, "웜홀!", new Color(0.55f, 0.25f, 0.85f));
        yield return StartCoroutine(EnemyMoveAni(warpPosition, warpX, warpY));
    }

    // 연출

    private BattleJuice juice;
    private bool clearing; // 적 쓰러짐 연출 중 (클리어 두 번 안 가게)

    private void GoClear() // 다음 적이 있으면 전투를 이어 가고, 마지막 적이면 결과 화면을 준비한다.
    {
        if (clearing)
            return;

        if (map.TryAdvanceEnemyPhase())
        {
            if (PlayerStats.IsDead)
            {
                stgch.ChangeStageTo(Stage_change.Stg.Game_Over);
                return;
            }

            CharacterData phase = map.EnemyData;
            int hp = Mathf.Max(1, phase.hp);
            EnemyStats = new CharacterStats(hp, Mathf.Max(hp, phase.maxHp), Mathf.Max(0, phase.moveRange));
            playerSkills.ClearPoison();
            enemyAi.RefreshEnemyData();
            if (enemySkillPanel != null)
                enemySkillPanel.ShowEnemySkills(enemyAi.StatsData, enemyAi.Skills);
            EnemyAnimator()?.SetCollection(phase.enemyAnimations);
            ShowEnemyHP();
            if (map.MapName is "Stg2" or "Stg3" or "Stg4")
            {
                ChangeStep(Battle_Step.PhaseTransition);
                PlacePhaseTwoEnemyNearCenter();
                StartCoroutine(ShowPhaseTwoBanner());
                return;
            }

            EnterActionSelection();
            return;
        }

        clearing = true;
        StartCoroutine(ClearAfterDefeat());
    }

    private void PlacePhaseTwoEnemyNearCenter()
    {
        if (!enemyTranform.TryGetComponent(out enemy_SAndP enemy))
            return;

        Vector2 center = new Vector2((map.Width - 1) * 0.5f, (map.Height - 1) * 0.5f);
        Vector2Int destination = default;
        float closestDistance = float.PositiveInfinity;

        for (int x = map.Width - 1; x >= 0; x--)
        {
            for (int y = map.Height - 1; y >= 0; y--)
            {
                float distance = (new Vector2(x, y) - center).sqrMagnitude;
                if (distance >= closestDistance ||
                    !map.TryGetTile(x, y, out TileData tile) ||
                    !tile.Visitable || !tile.CanEnemyGo || tile.OnPlayer)
                    continue;

                destination = new Vector2Int(x, y);
                closestDistance = distance;
            }
        }

        if (!float.IsPositiveInfinity(closestDistance) &&
            map.TryGetTileWorldPosition(destination.x, destination.y, out Vector3 world) &&
            map.SetEnemyTile(destination.x, destination.y))
            enemyTranform.position = enemy.GetPositionOnTile(world);
    }

    private IEnumerator ShowPhaseTwoBanner()
    {
        if (phaseTwoBanner != null)
            yield return phaseTwoBanner.Play();

        EnterActionSelection();
    }

    // 마지막 적의 퇴장 후 진행 기록을 저장하고 결과 화면에 이번 승리 정보를 넘긴다.
    private IEnumerator ClearAfterDefeat()
    {
        yield return juice.DefeatAni(enemyTranform);
        string stageId = map.MapName;
        // 기록을 먼저 추가하면 첫 승리도 재도전으로 보이므로 이전 상태를 먼저 읽는다.
        bool isFirstClear = !GameSession.IsStageCleared(stageId);
        GameSession.RecordStageClear(stageId);
        ClearData result = map.StageClearData;
        if (result == null)
            result = clearData;

        if (result != null)
        {
            result.Record(Mathf.Max(1, currentTurn), PlayerHp, PlayerMaxHp);
            result.IsFirstClear = isFirstClear;
        }

        ClearManager.SetPendingResult(result);

        // 마지막 스테이지 처음 깨면: 엔딩 만화 → 크레딧 → 클리어 화면
        if (stageId == "Stg4" && isFirstClear)
        {
            CreditRoll.SetNext("stg_CLR");
            ComicPlayer.Play(map.MapName + "_End", "Credit");
            yield break;
        }

        ComicPlayer.Play(map.MapName + "_End", "stg_CLR"); // 처음 깨면 만화 (Stg1_End 등) 보고 클리어 화면
    }

    private void Landing(Transform body) // 착지: 찌그러짐 + 먼지
    {
        JuiceBreath breath = body.GetComponent<JuiceBreath>();

        if (breath != null)
            breath.Squash();

        SpriteRenderer bodyRenderer = body.GetComponent<SpriteRenderer>();
        Vector3 feet = body.position;

        if (bodyRenderer != null) // 그림 맨 아래 = 발
            feet = new Vector3(bodyRenderer.bounds.center.x, bodyRenderer.bounds.min.y, body.position.z);

        juice.Dust(feet);
    }

    private IEnumerator TextAfterEnemyMove(string message, Color color) // 적 이동 끝나고 적 머리 위에 글자
    {
        yield return null;

        while (enemyMoving)
            yield return null;

        ShowFloatText(enemyTranform, message, color);
    }

    // ===== 테스트 버튼용 (TestPanel) =====

    public void TestEnemyAttack(EnemySkillData skill, int direction) // 적이 이 스킬로 공격 (direction -1 = 플레이어 쪽)
    {
        if (enemyAttackBusy || enemyMoving)
            return;

        if (direction < 0)
        {
            int distanceX = map.PlayerTileX - map.EnemyTileX;
            int distanceY = map.PlayerTileY - map.EnemyTileY;

            if (Mathf.Abs(distanceX) <= Mathf.Abs(distanceY))
            {
                if (distanceY >= 0)
                    direction = 0;
                else
                    direction = 1;
            }
            else
            {
                if (distanceX > 0)
                    direction = 2;
                else
                    direction = 3;
            }
        }

        PlayEnemyAttack(skill, direction); // 모션 + 빨간 칸 + 이펙트만 (데미지 없음)
    }

    public void TestHealPlayer() // 플레이어 HP 가득
    {
        PlayerStats.Heal(PlayerStats.MaxHp);
        ShowPlayerHP();
    }

    public void TestEnemyHpOne() // 적 HP 1로
    {
        if (EnemyStats.CurrentHp > 1)
            EnemyStats.TakeDamage(EnemyStats.CurrentHp - 1);

        ShowEnemyHP();
    }

    public void TestKillEnemy() // 적 쓰러뜨리고 클리어 화면으로 (쓰러짐 연출 포함)
    {
        EnemyStats.TakeDamage(EnemyStats.CurrentHp);
        ShowEnemyHP();
        GoClear();
    }

    public void TestKillPlayer() // 플레이어 쓰러지고 게임오버 화면으로
    {
        PlayerStats.TakeDamage(PlayerStats.CurrentHp);
        ShowPlayerHP();
        stgch.ChangeStageTo(Stage_change.Stg.Game_Over);
    }

    public void TestInvincible() // 플레이어 무적 (999턴)
    {
        PlayerStats.SetInvincibility(999);
    }

    public void TestFillMagic() // 마도 스택 가득 (마법 바로 쓸 수 있게)
    {
        playerSkills.TestFillMagicStacks();
    }

    public static bool TestAlwaysHit; // 테스트 창: 플레이어 공격 항상 명중

    public BattleObjects Objects => objects; // 테스트 창 '상황' 탭이 오브젝트 놓기·지우기에 씀
    public Map BoardMap => map;

    public void TestSetHp(bool player, int hp) // HP 바로 정하기
    {
        if (player)
        {
            PlayerStats.TestSetHp(hp);
            ShowPlayerHP();
        }
        else
        {
            EnemyStats.TestSetHp(hp);
            ShowEnemyHP();
        }
    }

    public bool TestPlacePlayer(int x, int y) // 플레이어를 x,y로 바로 옮김 (애니메이션·오브젝트 효과 없음)
    {
        if (!map.TryGetTile(x, y, out TileData tile) || tile == null || !tile.Visitable || tile.OnEnemy)
            return false;

        if (!map.TryGetTileWorldPosition(x, y, out Vector3 world) || !map.SetPlayerTile(x, y))
            return false;

        Player_SAndP player = playerTransform.GetComponent<Player_SAndP>();
        if (player != null)
            playerTransform.position = player.GetPositionOnTile(world);

        battlePreview.CleanPreviewColor();
        return true;
    }

    public bool TestPlaceEnemy(int x, int y) // 적을 x,y로 바로 옮김
    {
        if (!map.TryGetTile(x, y, out TileData tile) || tile == null || !tile.Visitable || tile.OnPlayer)
            return false;

        if (!map.TryGetTileWorldPosition(x, y, out Vector3 world) || !map.SetEnemyTile(x, y))
            return false;

        enemy_SAndP enemy = enemyTranform.GetComponent<enemy_SAndP>();
        if (enemy != null)
            enemyTranform.position = enemy.GetPositionOnTile(world);

        battlePreview.CleanPreviewColor();
        return true;
    }

    public void TestSkipTurn() // 플레이어 행동 없이 적 차례로 넘김 (행동 고르는 중일 때만)
    {
        if (CurrentStep != Battle_Step.SelectAction)
            return;

        battlePreview.CleanPreviewColor();
        StartEnemyAction();
        ChangeStep(Battle_Step.TurnEnd);
        FinishAnim(); // 적 애니메이션 끝나면 턴 끝 (EndTurnAfterAnim이 기다림)
    }

    private HpFlowers playerFlowers; // HP 꽃 (글자 대신)
    private HpFlowers enemyFlowers;

    private void ShowPlayerHP() // 플레이어 체력 갱신
    {
        PHpTxt.text = $"HP = {PlayerHp}/{PlayerMaxHp}"; // 글자는 숨겨져 있음 (꽃으로 보여줌)

        if (playerFlowers != null)
            playerFlowers.Show(PlayerHp, PlayerMaxHp);
    }
    private void ShowEnemyHP() // 적 체력 갱신
    {
        EHpTxt.text = $"HP = {EnemyHp}";

        if (enemyFlowers != null)
            enemyFlowers.Show(EnemyHp, EnemyStats.MaxHp);
    }
    private void DamageEnemy(int damage) // 적 데미지
    {
        EnemyStats.TakeDamage(Mathf.Max(0, damage));
        StartCoroutine(EnemyDamageShow(damage)); // HP 표시·피격·데미지 숫자
    }
}
