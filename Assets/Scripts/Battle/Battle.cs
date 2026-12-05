using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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
    public PlayerStats PlayerStats { get; private set; }
    public EnemyStats EnemyStats { get; private set; }
    public ItemManager Items => itemManager;
    public WeaponData selectWeapon;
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
    [Header("플레이어 스탯")]

    [SerializeField, Min(1)] private int fallbackPlayerHp = 10;
    public int PlayerMaxHp => PlayerStats.MaxHp;
    private int PlayerHp => PlayerStats.CurrentHp;
    public int moverange;
    [Header("플레이어 강화 효과")]

    [SerializeField, Min(0)] private int hpBonusPerUpgrade = 2;
    [SerializeField, Min(0)] private int moveBonusPerUpgrade = 1;
    [Header("플레이어 스킬")]

    private readonly PlayerSkills playerSkills = new PlayerSkills();
    [Header("적 스탯")]

    private int EnemyHp => EnemyStats.CurrentHp;
    [SerializeField, Min(1)] private int fallbackEnemyHp = 10;
    [Header("기타")]

    public bool HasCollapsedTile => map.HasCollapsedTile; // 포스트잇 쓸 수 있는지 확인용
    [SerializeField] private Battle_Step currentStep = Battle_Step.SelectAction;
    public Battle_Step CurrentStep => currentStep;
    public enum Battle_Step
    {
        SelectAction = 0, // 행동 선택
        SelectDirection, // 이동 위치 또는 방향 선택
        SelectWeapon, // 무기 선택
        SelectAttack, // 공격 방식 선택
        EnemySellect, //  AI 행동 선택
        TurnEnd // 턴 종료
    }
    public void Awake() // 저장된 강화단계를 읽고 플레이어 및 적의 전투용 스탯을 만듦.
    {
        CharacterData playerData = CharacterDatabase.Get(CharacterDatabase.PlayerKey);
        CharacterData enemyData = map != null ? map.EnemyData : null;
        if (enemyData == null && enemyAi != null)
            enemyData = enemyAi.StatsData;
        if (enemyData == null)
            enemyData = CharacterDatabase.Get(CharacterDatabase.EnemyKey);

        int healthBonus = GameSession.GetUpgradeLevel(UpgradeType.Health) * hpBonusPerUpgrade;
        int moveBonus = GameSession.GetUpgradeLevel(UpgradeType.MoveRange) * moveBonusPerUpgrade;

        // 기존 데이터의 maxHp가 누락됐거나 시작 HP보다 작아도 초기화할 수 있게 함.
        int playerHp = Mathf.Max(1, playerData != null ? playerData.hp : fallbackPlayerHp);
        int playerMaxHp = Mathf.Max(playerHp, playerData != null ? playerData.maxHp : 0);
        int enemyHp = Mathf.Max(1, enemyData != null ? enemyData.hp : fallbackEnemyHp);
        int enemyMaxHp = Mathf.Max(enemyHp, enemyData != null ? enemyData.maxHp : 0);

        PlayerStats = new PlayerStats(
            playerHp + healthBonus, playerMaxHp + healthBonus,
            Mathf.Max(0, playerData != null ? playerData.moveRange : moverange) + moveBonus);
        EnemyStats = new EnemyStats(
            enemyHp, enemyMaxHp, Mathf.Max(0, enemyData != null ? enemyData.moveRange : 0));
        moverange = PlayerStats.MoveRange;
    }

    private void Start() //HP 화면 표시, 행동 선택 시작
    {
        ShowPlayerHP();
        ShowEnemyHP();
        EnterActionSelection();
    }

    private void EnterActionSelection() //상태를  셀렉액션으로 바꾸고, 무기선택창 닫고, 액션 선택창 열기
    {
        ChangeStep(Battle_Step.SelectAction);
        WeaponUI.SetActive(false);
        ActionUI.SetActive(true);
    }

    public void ChooseMove() // 이동 버튼을 눌렀을 시 실행. 샐렉 디렉션으로 바꾸고, 이동 범위를 보여줌
    {
        if (CurrentStep != Battle_Step.SelectAction)
            return;

        itemManager?.CancelTargeting();
        ChangeStep(Battle_Step.SelectDirection);
        ActionUI.SetActive(false);
        battlePreview.PlayerMovePreview(); // 배틀 프리뷰의 이동범위 보여주는 코드
    }

    public void ChooseAttack() // 어택 버튼을 눌렀을 시 실행. 셀렉 웨폰으로 바꾸고, 무기 선택창 열기
    {
        if (CurrentStep != Battle_Step.SelectAction)
            return;

        itemManager?.CancelTargeting();
        ChangeStep(Battle_Step.SelectWeapon);
        ActionUI.SetActive(false);
        WeaponUI.SetActive(true);
    }

    private void ApplyPlayerAttackDamage(List<Vector2Int> attackTiles) // 적 행동이 끝난 뒤 적의 칸이 플레이어 공격범위 내에 있는지 확인. 조건이랑, 명중률 검사도 함.
    {

        Vector2Int enemyTile = new Vector2Int(map.EnemyTileX, map.EnemyTileY);

        for (int i = 0; i < attackTiles.Count; i++)
        {
            if (attackTiles[i] != enemyTile)
                continue;

            int hitChance = Mathf.Clamp(selectWeapon.hitP + PlayerStats.AccuracyBonus, 0, 100); // 명중률 검사
            if (hitChance < 100 && Random.Range(0, 100) >= hitChance)
                break;

            int damage = selectWeapon.weaponRD[i].damage;
            DamageEnemy(damage + playerSkills.ConsumeSushiBonus());

            if (EnemyHp > 0 && playerSkills.TryFollowUp(selectWeapon)) // 추가공격
                DamageEnemy(damage);

            if (EnemyHp > 0) // 독
                playerSkills.ApplyPoison(selectWeapon); 
            break;
        }
    }
    public void AttackPlayer() // 공격 확정 후 적 행동, 플레이어 피해 판정, 턴 전환 및 무기 스킬·이펙트 처리
    {
        if (CurrentStep != Battle_Step.SelectAttack)
            return;

        if (selectWeapon == null)
            return;

        List<Vector2Int> attackTiles = battlePreview.AttackTiles;
        Vector2Int direction = battlePreview.AttackDirection;

        if (map.HasEnemyTile)
        {
            StartEnemyAction(); // 적 액션 시작
        }
        
        if (map.HasEnemyTile && !EnemyStats.IsDead)
        {
            ApplyPlayerAttackDamage(attackTiles); // 데미지 주는 함수
        }

        ChangeStep(Battle_Step.TurnEnd); // 턴엔드로 바꿈

        if (playerSkills.ShouldSpawnApple(selectWeapon)) // 창의 경우 사과를 생성함
        {
            map.SpawnApple();
        }

        playerSkills.RecordAttack(selectWeapon, GetWeapon(
            GameSession.GetUpgradeLevel(UpgradeType.Magic), WeaponType.Magic));

        battleShow.effectOn(selectWeapon, attackTiles, direction, battlePreview.MouseTile); // 공격 이펙트 실행

        if (playerSkills.ShouldAdvance(selectWeapon)) // 창공격 전진
            TrySpearAdvance(direction);

        battlePreview.CleanPreviewColor(); // 미리보기 색 없얘기
    }

    private void TrySpearAdvance(Vector2Int direction) // 창 공격 할 때 전진시도 (창 레벨 2 이상 일때부터 실행)
    {
        if (PlayerHp <= 0 || Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1) //플레이어가 죽었거나, 방향이 잘못 되었을 때 실행 X
            return;

        int x = map.PlayerTileX + direction.x;
        int y = map.PlayerTileY + direction.y;
        if (!map.TryGetTile(x, y, out TileData tile) || // 목적지 타일이 존재하지 않음
            !tile.Visitable || !tile.CanPlayerGo || tile.OnEnemy || // 이동 할 수 없는 타일
            !map.TryGetTileWorldPosition(x, y, out Vector3 position) || // 타일의 월드 좌표 가져오기
            !playerTransform.TryGetComponent(out Player_SAndP player) ||  // 컴포넌트 가져오기
            !map.SetPlayerTile(x, y)) // 플레이어 위치 변경
        {
            return; // 위 조건은 움직이지 못하게 하는 조건.
        }

        CollectAppleAt(x, y);
        // 공격 애니메이션이 이번 턴의 종료를 처리한다.
        playerTransform.position = player.GetPositionOnTile(position);
    }

    private void CollectAppleAt(int x, int y) // 나중에 오브젝트 관련 코드로 수정할 예정
    {
        if (map.TryCollectApple(x, y, out int healAmount) && PlayerHp < PlayerMaxHp)
        {
            PlayerStats.Heal(Mathf.Min(healAmount, PlayerMaxHp - PlayerHp)); // HP회복시킴
            ShowPlayerHP(); // 플레이어 HP 갱신
        }
    }

    public void MovePlayer(int x, int y)  // 플레이어를 x,y로 옮겨주는 코드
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
            Debug.LogWarning("월드 포지션 없음 ㅅㄱ");
            return;
        }
        if (!map.SetPlayerTile(x, y))
            return;

        CollectAppleAt(x, y); // 이것도 수정할 예정

        StartEnemyAction(); // 적 행동 시작
        ChangeStep(Battle_Step.TurnEnd); // 턴엔드

        MoveAni(player.GetPositionOnTile(worldPosition)); // 애니메이션 실행
        battlePreview.CleanPreviewColor(); // 색칠한 컬러 되돌리기

    }
    public void StartEnemyAction() // 애너미의 코드 실행
    {
        ChangeStep(Battle_Step.EnemySellect);
        enemyAi.Active();
    }
    public void MoveEnemy(int x, int y) // 적 움직이는 코드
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
            Debug.LogWarning("월드 포지션 없음 ㅅㄱ");
            return;
        }
        if (!map.SetEnemyTile(x, y))
            return;
        enemy.transform.position = enemy.GetPositionOnTile(worldPosition);
        itemManager?.TriggerTrap(x, y);

        battlePreview.CleanPreviewColor();

    }
    public void MoveAni(Vector3 moveTile) // 코루틴 실행
    {
        StartCoroutine(CoroutineMove(moveTile));
    }
    private IEnumerator CoroutineMove(Vector3 moveTile) //애니메이션 종료 후 캐릭터 옮기는 코드
    {
        spriteAnimator.SetState("WalkingOff", true);
        yield return new WaitForSeconds(spriteAnimator.Duration);

        playerTransform.position = moveTile;
         
        spriteAnimator.SetState("WalkingOn", true);
        yield return new WaitForSeconds(spriteAnimator.Duration);

        spriteAnimator.SetState("Idle", true);
        FinishAnim();
    }
    public void FinishAnim() // 애니메이션 종료 
    {
        if (CurrentStep == Battle_Step.TurnEnd)
            EndTurn();
    }

    private void EndTurn() // 턴 종료 후 여러 해야 할 것들 실행
    {
        PlayerStats.TickItemBuffs();
        int poisonDamage = playerSkills.TickPoison();
        if (poisonDamage > 0 && map.HasEnemyTile && EnemyHp > 0)
            DamageEnemy(poisonDamage); // 버프 및 독 처리 

        // 동시에 쓰러졌을 때는 스테이지 클리어를 우선시
        if (EnemyStats.IsDead)
        {
            stgch.ChangeStageTo(Stage_change.Stg.stg_CLR);
            return;
        }

        if (PlayerStats.IsDead)
        {
            stgch.ChangeStageTo(Stage_change.Stg.Game_Over);
            return;
        }

        EnterActionSelection(); // 다시 처음부터
    }

    private void ChangeStep(Battle_Step nextStep) // 배틀 스탭 바꾸는 놈
    {
        currentStep = nextStep;
    }

    public int Moverange() => PlayerStats.MoveRange; // 이동력 가져오는 놈

    //버튼이랑 연계해서 편하게 관리할 수 있게 해주는 친구들(이러면 코드 여러개 작성할 필요 X)
    public void ChooseSword() => ChooseWeapon(UpgradeType.Sword, WeaponType.Sword);
    public void ChooseSpear() => ChooseWeapon(UpgradeType.Spear, WeaponType.Spear);
    public void ChooseGun() => ChooseWeapon(UpgradeType.Gun, WeaponType.Gun);
    public void ChooseMagic() => ChooseWeapon(UpgradeType.Magic, WeaponType.Magic);

    private void ChooseWeapon(UpgradeType upgradeType, WeaponType weaponType) // 무기 데이터 가져오는 친구
    {
        if (CurrentStep != Battle_Step.SelectWeapon)
            return;

        if (weaponType == WeaponType.Magic &&
            playerSkills.MagicStacks < PlayerSkills.RequiredMagicStacks)
        {
            Debug.Log($"마도 스택 부족 ({playerSkills.MagicStacks}/{PlayerSkills.RequiredMagicStacks})");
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

    private void EnterAttackSelection(WeaponData weapon) // 선택한 무기를 저장하고 셀렉 액션으로 전환해주는 친구 공격 미리보기 실행해줌 
    {
        selectWeapon = weapon;
        ChangeStep(Battle_Step.SelectAttack);
        WeaponUI.SetActive(false); // 무기 선택 사라짐
        battlePreview.PlayerAttackPreview(weapon); // 공격 미리보기
    }

    private static WeaponData GetWeapon(int level, WeaponType type) // 웨폰 데이터 가져오는 놈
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
                    return false;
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

    public bool TryApplyItemAt(ItemData item, int x, int y) // 아이템 (칸)
    {
        if (CurrentStep != Battle_Step.SelectAction || PlayerStats.IsDead || 
            !map.TryGetTile(x, y, out TileData tile))
            return false;

        if (item.effectType == ItemEffectType.PostIt) // 포스트잇
            return map.TryRestoreTile(x, y);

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
                CollectAppleAt(x, y);
                return true;
            case ItemEffectType.Eraser: // 지우개
                if (!map.HasEnemyTile || EnemyStats.IsDead || !tile.CanEnemyGo ||
                    !enemyTranform.TryGetComponent(out enemy_SAndP enemy) || !map.SetEnemyTile(x, y))
                    return false;

                enemy.transform.position = enemy.GetPositionOnTile(position);
                itemManager?.TriggerTrap(x, y);
                return true;
            case ItemEffectType.Sharpener: 
                return tile.CanEnemyGo && itemManager != null &&
                    itemManager.TryPlaceTrap(item, new Vector2Int(x, y), position,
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

    public void CheckItemVictory() // 아이템 처리 후 적 죽었는지 확ㅇ니
    {
        if (EnemyStats.IsDead)
            stgch.ChangeStageTo(Stage_change.Stg.stg_CLR);
    }

    private void ShowPlayerHP() // 플레이어 체력 갱신
    {
        PHpTxt.text = $"HP = {PlayerHp}/{PlayerMaxHp}";
    }
    private void ShowEnemyHP() // 적 체력 갱신
    {
        EHpTxt.text = $"HP = {EnemyHp}";
    }
    private void DamageEnemy(int damage) // 적 데미지
    {
        EnemyStats.TakeDamage(Mathf.Max(0, damage));
        ShowEnemyHP();
    }
    public void AttackEnemy(int damage) // 적 공격
    {
        if (CurrentStep != Battle_Step.EnemySellect)
            return;

        PlayerStats.TakeDamage(Mathf.Max(0, damage));
        ShowPlayerHP();
    }
}
