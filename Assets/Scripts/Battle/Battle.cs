using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class Battle : MonoBehaviour
{
    [SerializeField] private Stage_change stgch;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform enemyTranform;
    [SerializeField] private SpriteAnimator spriteAnimator; 
    [SerializeField] private BattleShow battleShow;
    [SerializeField] private Map map;
    [SerializeField] private GameObject ActionUI;
    [SerializeField] private GameObject WeaponUI;
    [SerializeField] private Transform mapsponerTransform;
    [SerializeField] private BattlePreview battlePreview;
    [SerializeField] private ItemManager itemManager;
    public ItemManager Items => itemManager;
    public bool HasCollapsedTile => map.HasCollapsedTile; // 포스트잇 쓸 수 있는지 확인용
    [SerializeField] private Battle_Step currentStep = Battle_Step.SelectAction;
    [SerializeField] private TMP_Text PHpTxt;
    [SerializeField] private TMP_Text EHpTxt;
    [FormerlySerializedAs("PlayerHp")]
    [SerializeField, Min(1)] private int fallbackPlayerHp = 10;

    [Header("플레이어 강화 효과")]
    [SerializeField, Min(0)] private int hpBonusPerUpgrade = 2;
    [SerializeField, Min(0)] private int moveBonusPerUpgrade = 1;

    public PlayerStats PlayerStats { get; private set; }
    public EnemyStats EnemyStats { get; private set; }
    public int PlayerMaxHp => PlayerStats.MaxHp;

    private int PlayerHp => PlayerStats.CurrentHp;
    private int EnemyHp => EnemyStats.CurrentHp;

    private readonly PlayerSkills playerSkills = new PlayerSkills();
    [FormerlySerializedAs("EnemyHp")]
    [SerializeField, Min(1)] private int fallbackEnemyHp = 10;
    [SerializeField] private EnemyAi enemyAi;



    public WeaponData selectWeapon;

    public Battle_Step CurrentStep => currentStep;
    public int moverange;

    public enum Battle_Step
    {
        SelectAction = 0, // 행동 선택
        SelectDirection, // 이동 위치 또는 방향 선택
        SelectWeapon, // 무기 선택
        SelectAttack, // 공격 방식 선택
        EnemySellect, //  AI 행동 선택
        TurnEnd // 턴 종료
    }
    public void Awake()
    {
        CharacterData playerData = CharacterDatabase.Get(CharacterDatabase.PlayerKey);
        CharacterData enemyData = enemyAi != null ? enemyAi.StatsData : null;
        if (enemyData == null)
            enemyData = CharacterDatabase.Get(CharacterDatabase.EnemyKey);

        int healthBonus = GameSession.GetUpgradeLevel(UpgradeType.Health) * hpBonusPerUpgrade;
        int moveBonus = GameSession.GetUpgradeLevel(UpgradeType.MoveRange) * moveBonusPerUpgrade;

        // 기존 데이터의 maxHp가 누락됐거나 시작 HP보다 작아도 초기화할 수 있게 한다.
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

    private void Start()
    {
        ShowPlayerHP();
        ShowEnemyHP();
        EnterActionSelection();
    }

    private void EnterActionSelection()
    {
        ChangeStep(Battle_Step.SelectAction);
        WeaponUI.SetActive(false);
        ActionUI.SetActive(true);
    }

    public void ChooseMove()
    {
        if (CurrentStep != Battle_Step.SelectAction)
            return;

        itemManager?.CancelTargeting();
        ChangeStep(Battle_Step.SelectDirection);
        ActionUI.SetActive(false);
        battlePreview.PlayerMovePreview();
    }

    public void ChooseAttack()
    {
        if (CurrentStep != Battle_Step.SelectAction)
            return;

        itemManager?.CancelTargeting();
        ChangeStep(Battle_Step.SelectWeapon);
        ActionUI.SetActive(false);
        WeaponUI.SetActive(true);
    }

    private void ApplyPlayerAttackDamage(List<Vector2Int> attackTiles)
    {

        Vector2Int enemyTile = new Vector2Int(map.EnemyTileX, map.EnemyTileY);

        for (int i = 0; i < attackTiles.Count; i++)
        {
            if (attackTiles[i] != enemyTile)
                continue;

            int hitChance = Mathf.Clamp(selectWeapon.hitP + PlayerStats.AccuracyBonus, 0, 100);
            if (hitChance < 100 && Random.Range(0, 100) >= hitChance)
                break;

            int damage = selectWeapon.weaponRD[i].damage;
            DamageEnemy(damage + playerSkills.ConsumeSushiBonus());

            if (EnemyHp > 0 && playerSkills.TryFollowUp(selectWeapon))
                DamageEnemy(damage);

            if (EnemyHp > 0)
                playerSkills.ApplyPoison(selectWeapon);
            break;
        }
    }
    public void AttackPlayer()
    {
        if (CurrentStep != Battle_Step.SelectAttack)
            return;

        if (selectWeapon == null)
            return;

        List<Vector2Int> attackTiles = battlePreview.AttackTiles;
        Vector2Int direction = battlePreview.AttackDirection;

        if (map.HasEnemyTile)
        {
            StartEnemyAction();
        }
        
        if (map.HasEnemyTile && !EnemyStats.IsDead)
        {
            ApplyPlayerAttackDamage(attackTiles);
        }

        ChangeStep(Battle_Step.TurnEnd);

        if (playerSkills.ShouldSpawnApple(selectWeapon))
        {
            map.SpawnApple();
        }

        playerSkills.RecordAttack(selectWeapon, GetWeapon(
            GameSession.GetUpgradeLevel(UpgradeType.Magic), WeaponType.Magic));

        battleShow.effectOn(selectWeapon, attackTiles, direction, battlePreview.MouseTile);

        if (playerSkills.ShouldAdvance(selectWeapon))
            TrySpearAdvance(direction);

        battlePreview.CleanPreviewColor();
    }

    private void TrySpearAdvance(Vector2Int direction)
    {
        if (PlayerHp <= 0 || Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1)
            return;

        int x = map.PlayerTileX + direction.x;
        int y = map.PlayerTileY + direction.y;
        if (!map.TryGetTile(x, y, out TileData tile) ||
            !tile.Visitable || !tile.CanPlayerGo || tile.OnEnemy ||
            !map.TryGetTileWorldPosition(x, y, out Vector3 position) ||
            !playerTransform.TryGetComponent(out Player_SAndP player) ||
            !map.SetPlayerTile(x, y))
        {
            return;
        }

        CollectAppleAt(x, y);
        // 공격 애니메이션이 이번 턴의 종료를 처리한다.
        playerTransform.position = player.GetPositionOnTile(position);
    }

    private void CollectAppleAt(int x, int y)
    {
        if (map.TryCollectApple(x, y, out int healAmount) && PlayerHp < PlayerMaxHp)
        {
            PlayerStats.Heal(Mathf.Min(healAmount, PlayerMaxHp - PlayerHp));
            ShowPlayerHP();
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

        CollectAppleAt(x, y);

        StartEnemyAction();
        ChangeStep(Battle_Step.TurnEnd);

        MoveAni(player.GetPositionOnTile(worldPosition));
        battlePreview.CleanPreviewColor();

    }
    public void StartEnemyAction()
    {
        ChangeStep(Battle_Step.EnemySellect);
        enemyAi.Active();
    }
    public void MoveEnemy(int x, int y)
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
    public void MoveAni(Vector3 moveTile)
    {
        StartCoroutine(CoroutineMove(moveTile));
    }
    private IEnumerator CoroutineMove(Vector3 moveTile)
    {
        spriteAnimator.SetState("WalkingOff", true);
        yield return new WaitForSeconds(spriteAnimator.Duration);

        playerTransform.position = moveTile;
         
        spriteAnimator.SetState("WalkingOn", true);
        yield return new WaitForSeconds(spriteAnimator.Duration);

        spriteAnimator.SetState("Idle", true);
        FinishAnim();
    }
    // 이동과 공격 애니메이션 모두 이 지점에서 턴 정산을 시작한다.
    public void FinishAnim()
    {
        if (CurrentStep == Battle_Step.TurnEnd)
            EndTurn();
    }

    private void EndTurn()
    {
        PlayerStats.TickItemBuffs();
        int poisonDamage = playerSkills.TickPoison();
        if (poisonDamage > 0 && map.HasEnemyTile && EnemyHp > 0)
            DamageEnemy(poisonDamage);

        // 동시에 쓰러졌을 때는 기존대로 스테이지 클리어를 우선한다.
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

        EnterActionSelection();
    }

    private void ChangeStep(Battle_Step nextStep)
    {
        currentStep = nextStep;
    }

    public int Moverange() => PlayerStats.MoveRange;

    // Unity 버튼의 기존 OnClick 이름을 유지한다.
    public void ChooseSword() => ChooseWeapon(UpgradeType.Sword, WeaponType.Sword);
    public void ChooseSpear() => ChooseWeapon(UpgradeType.Spear, WeaponType.Spear);
    public void ChooseGun() => ChooseWeapon(UpgradeType.Gun, WeaponType.Gun);
    public void ChooseMagic() => ChooseWeapon(UpgradeType.Magic, WeaponType.Magic);

    private void ChooseWeapon(UpgradeType upgradeType, WeaponType weaponType)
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

    private void EnterAttackSelection(WeaponData weapon)
    {
        selectWeapon = weapon;
        ChangeStep(Battle_Step.SelectAttack);
        WeaponUI.SetActive(false);
        battlePreview.PlayerAttackPreview(weapon);
    }

    private static WeaponData GetWeapon(int level, WeaponType type)
    {
        return WeaponDatabase.Get($"{type}_{level}");
    }

    public bool TryApplyItem(ItemData item)
    {
        if (CurrentStep != Battle_Step.SelectAction || PlayerStats.IsDead)
            return false;

        switch (item.effectType)
        {
            case ItemEffectType.Bandage:
                if (PlayerHp >= PlayerMaxHp)
                    return false;
                PlayerStats.Heal(item.value);
                break;
            case ItemEffectType.Candy:
                PlayerStats.AddMaxHeal(item.value);
                break;
            case ItemEffectType.Glasses:
                PlayerStats.AddAcc(item.value, item.duration);
                break;
            case ItemEffectType.PencilBoard:
                PlayerStats.SetInvincibility(item.duration);
                break;
            default:
                return false;
        }

        ShowPlayerHP();
        return true;
    }

    public bool TryApplyItemAt(ItemData item, int x, int y)
    {
        if (CurrentStep != Battle_Step.SelectAction || PlayerStats.IsDead ||
            !map.TryGetTile(x, y, out TileData tile))
            return false;

        if (item.effectType == ItemEffectType.PostIt)
            return map.TryRestoreTile(x, y);

        if (!tile.Visitable || tile.OnPlayer || tile.OnEnemy ||
            !map.TryGetTileWorldPosition(x, y, out Vector3 position))
            return false;

        switch (item.effectType)
        {
            case ItemEffectType.PaperPlane:
                if (!tile.CanPlayerGo || !playerTransform.TryGetComponent(out Player_SAndP player) ||
                    !map.SetPlayerTile(x, y))
                    return false;

                playerTransform.position = player.GetPositionOnTile(position);
                CollectAppleAt(x, y);
                return true;
            case ItemEffectType.Eraser:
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

    public void ApplyTrapDamage(int damage)
    {
        if (EnemyStats.IsDead)
            return;

        DamageEnemy(damage);
    }

    public void CheckItemVictory()
    {
        if (EnemyStats.IsDead)
            stgch.ChangeStageTo(Stage_change.Stg.stg_CLR);
    }

    private void ShowPlayerHP()
    {
        PHpTxt.text = $"HP = {PlayerHp}/{PlayerMaxHp}";
    }
    private void ShowEnemyHP()
    {
        EHpTxt.text = $"HP = {EnemyHp}";
    }
    private void DamageEnemy(int damage)
    {
        EnemyStats.TakeDamage(Mathf.Max(0, damage));
        ShowEnemyHP();
    }
    public void AttackEnemy(int damage)
    {
        if (CurrentStep != Battle_Step.EnemySellect)
            return;

        PlayerStats.TakeDamage(Mathf.Max(0, damage));
        ShowPlayerHP();
    }
}
