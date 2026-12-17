# PJ 코드 길잡이

먼저 [BattlePreview.cs](../Assets/Scripts/Battle/BattlePreview.cs)의 `Update`와 [Battle.cs](../Assets/Scripts/Battle/Battle.cs)의 `AttackPlayer`를 나란히 열어 보자. 클릭한 순간에는 **목표 칸**, 판정할 때는 **실제 좌표**, 연출할 때는 **화면 위치**를 보면 된다. 아래 파일 표의 함수 링크는 이번 정리 시점의 줄 번호다.

## 1. 타이틀에서 전투까지

1. Title 씬의 시작 버튼은 OnClick에서 `Stage_change.ChangeStage → ComicPlayer.Play("Start", "stage_choice")`를 실행한다. 이미 본 만화면 바로 목적지로 간다.
2. 처음이면 Comic 씬의 `ComicPlayer.Start`가 만화와 다음 씬을 가져온다. 관람 여부는 이때 PlayerPrefs에 저장한다. `Finish`가 다음 씬을 연다.
3. 스테이지 그림을 놓으면 `DragIMG.OnEndDrag → OnPlacedTarget → GoToSTG.SelectStage / UI_tojo.ShowStage`가 선택 번호와 카드를 바꾼다. 출발 버튼은 `GoToSTG.PushGo`를 부른다. 조건을 통과하면 맵을 보관하고 시작 만화를 거쳐 SampleScene으로 간다.
4. `Map`은 실행 순서가 -100이다. `Map.Awake → GoToSTG.TakePendingMap`에서 선택한 맵을 가져온다. `Battle.Awake`는 저장한 강화와 캐릭터 데이터로 양쪽 전투 스탯을 만든다.
5. `Map.Start`가 타일을 생성한다. `Battle.Start → EnterActionSelection`이 화면을 준비하고 행동 버튼을 연다. `EnemyAi.Start → RefreshEnemyData`는 적 스킬을 준비한다. 같은 우선순위의 서로 다른 컴포넌트끼리는 Start 순서를 가정하지 않는다.

## 2. 검을 휘둘렀는데 적이 피했다면

- **선택** — `ChooseAttack → ChooseSword → ChooseWeapon → GetWeapon → EnterAttackSelection → BattlePreview.PlayerAttackPreview`. 다른 무기 버튼도 같은 선택 함수를 쓴다.
- **확정** — `BattlePreview.Update → RefreshAttackPreview → Battle.AttackPlayer`. 아이템 조준 중이면 먼저 그 입력을 처리하고 반환한다.
- **적 대응** — `StartEnemyAction → EnemyAi.Active → FindAbleSkill`. 목표에 닿는 기술이 있으면 공격 성향을 검사한다. 이동을 선택하면 `DistanceMove → TryMoveEnemy → Battle.MoveEnemy → Map.SetEnemyTile`에서 좌표가 먼저 바뀐다. 이동할 수 없으면 공격 후보를 다시 사용한다. 닿는 기술도 없고 이동도 못 하면 보유 기술에서 하나를 고른다.
- **내 공격** — `ApplyPlayerAttackDamage`가 지금 적이 서 있는 칸을 공격 칸 목록에서 찾고 명중률을 검사한다. `DamageEnemy → TakeDamage`가 HP를 깎고 `EnemyDamageShow`가 이동이 끝나길 기다려 숫자를 띄운다. 추가타도 HP는 미리 깎는다. 나중에 `BattleShow → FollowUpHit`에서 다시 깎으면 피해가 중복된다.
- **적 공격** — `PlayEnemyAttack`은 범위를 정하고 `EnemyAttackAni`를 시작한다. 이 코루틴은 한 프레임과 진행 중인 이동을 기다린 후 실제 플레이어 칸과 대조한다. 적 행동이 먼저 시작돼도 적 피해가 먼저 들어간다는 뜻은 아니다.
- **무기 효과** — `UpdateMagicStacksAfterAttack → PlayerSkills.RecordAttack`은 빗나가도 실행된다. `PlayerAttackShow`는 복사한 공격 범위를 사용한다. 적 이동이 끝나면 `BattleObjects.HitTiles → BattleShow.effectOn` 순으로 처리하고 전진 효과를 검사한다.

## 3. 일반 이동과 창 전진

| 구분 | 일반 이동 | 창 전진 |
|---|---|---|
| 시작 | ChooseMove → PlayerMovePreview → Update → CanMoveTo → MovePlayer | PlayerAttackShow → ShouldAdvance → TrySpearAdvance → SpearAdvanceAni |
| 좌표 변경 | 적이 대응하기 전에 SetPlayerTile | 공격한 뒤 사라지는 동작을 기다리고 SetPlayerTile |
| 도착 | TryApplyPlayerTileObject → BattleObjects.PlayerEnter | 같은 순서로 도착 효과 적용 |
| 적 행동 | 예측 성공 시 최종 칸, 실패 시 출발 칸을 목표로 요청 | 공격 때 이미 요청했으므로 추가 요청 없음 |
| 종료 요청 | AnimatePlayerMove → FinishAnim | BattleShow.WeaponeffectOn → FinishAnim |

**사과가 생기고 사라지는 순서**

- 전투 시작 때 Battle.Awake에서 BattleObjects.Setup을 호출한다. Map.Start가 타일을 만들고 TilesCreated로 알리면 PlaceInitialApples가 고정 사과부터 놓은 뒤 무작위 칸을 뽑는다.
- 창 공격 때 Battle.AttackPlayer에서 PlayerSkills.ShouldSpawnApple이 참이면 BattleObjects.SpawnApple이 사과를 추가한다.
- PlayerEnter는 사과를 먼저 지우고 HP가 부족할 때만 Battle.ObjectHealPlayer를 부른다. 같은 칸에 장치가 있으면 이어서 발동한다. 적은 사과를 먹지 않는다. 테스트 창에서는 겹친 사과부터 지운다.

웜홀은 입구에서 `PlayerEnter`를 부른 뒤 출구로 좌표를 바꾼다. 출구에서도 사과와 오브젝트를 처리하지만 또 다른 워프 결과는 무시한다. 창 전진은 `playerMoving`으로 진행 중임을 알려 공격 연출이 먼저 끝나도 다음 턴이 열리지 않게 한다.

## 4. 턴 종료와 승패

`FinishAnim → EndTurnAfterAnim → EndTurn`. 코루틴의 `yield return null`은 다음 프레임에 다시 확인하라는 뜻이다. 적 공격, 적 이동, 플레이어 이동 중 하나라도 진행 중이면 기다린다. 턴 수를 늘리고 아이템 효과, 타일 효과, 독을 순서대로 갱신한다. 독을 건 턴에는 피해가 없고 다음 턴 종료부터 적용된다.

| 턴 종료 시 상태 | 실행 경로 |
|---|---|
| 양쪽 생존 | EnterActionSelection |
| 플레이어만 사망 | Stage_change.ChangeStageTo → Game_Over |
| 적 사망, 다음 적 있음 | GoClear → Map.TryAdvanceEnemyPhase → 플레이어가 살아 있으면 다음 페이즈 준비, 동시 사망이면 Game_Over |
| 마지막 적 사망 | GoClear → ClearAfterDefeat. 동시 사망도 클리어 |

`ClearAfterDefeat`에서 먼저 `IsStageCleared`를 읽고 나서 `RecordStageClear`를 호출한다. 이번 결과는 `ClearManager.SetPendingResult`로 넘긴다. Stg4 최초 승리라면 엔딩 만화 다음에 크레딧도 거친다. 결과 화면의 `OnEnable → StageClear → GameSession.AddBeads`가 기본 보상과 첫 승리 추가 보상을 지급한다. **기록과 지급은 별도 저장**이므로 중간에 종료하면 기록만 남을 가능성이 있다. 이 중단 조건은 실행 검증하지 않았다.

## 5. 아이템, 강화와 저장

- **구매** — `StoreItemUi.Buy → GameSession.TryBuyItem → BeadWallet.TrySpend → SaveItemCount → SaveAndApply`. 수량과 잔액을 함께 저장한다.
- **장착과 사용** — `EquipSlotDrop.OnDrop → Inventory.EquipItem`. 전투에서는 `BattleItemUi.ClickItem → ItemManager.ItemUse`. 칸이 필요하면 `BattlePreview.Update → TryUseTarget → Battle.TryApplyItemAt`까지 기다린다. 성공 시 `Consume → Inventory.UseItem`에서 소모하고 SlotsChanged 이벤트로 화면을 갱신한다.
- **강화** — `EnchantManager.PushEnchant → Upgrade.TryUpgrade → GameSession.SaveUpgradeResult → SaveAndApply`. 해금, 비용과 규칙 검사를 통과해 추첨하면 성공과 실패 모두 비용을 낸다. 성공한 경우에만 단계가 오른다.
- **쓰기** — `SaveManager.Save`가 임시 파일을 쓰고 교체한다. 그 후 `GameSession`이 메모리 값을 바꾸고 필요한 경우 BeadsChanged를 보낸다. 강화 UI는 OnEnable에서 구독하고 OnDisable에서 해제한다.
- **읽기** — 세션에서 `GameSession.Data`를 처음 조회하면 `SaveManager.Load → JsonUtility.FromJson<SaveData>`를 거친다. 파일이 없으면 새 데이터로 시작한다. 손상된 파일을 자동 초기화하는 흐름은 없다. 저장 키는 `beads`, `PlayerMaxHp`, `Moverange`, `upgradeLevels`, `clearedStageIds`, `inventory`와 항목의 `key`, `count`다. 장착 슬롯은 이 목록에 없다.

## 6. 확인한 범위와 직접 관찰할 곳

Unity 6000.3.23f1 배치 모드에서 컴파일과 에디터 검사를 실행했다. 저장 코드는 경로를 Library 아래로 바꾼 별도 사본으로 빈 파일 경로, 잔액과 수량, 강화 단계, 중복 클리어 방지, 재로드를 확인했다. PlayerSkills의 창 전진 조건과 독, 마법 스택 및 Map의 페이즈 전환 여부를 검사했다. 실제 전투를 플레이해 연출과 승패를 확인한 것은 아니다.

- **중단점 연습** — AttackPlayer, ApplyPlayerAttackDamage, EnemyAttackAni의 TakeDamage에 중단점을 놓고 적 좌표와 양쪽 CurrentHp가 언제 바뀌는지 비교한다. 창 전진은 SpearAdvanceAni와 EndTurnAfterAnim에서 playerMoving을 본다.
- **연결** — 보관 폴더를 제외한 씬 10개와 프리팹 3개에서 누락된 스크립트는 0개다. 버튼 호출 58건의 대상과 함수 이름을 검사했다. 현재 전투는 비활성 구형 방향 버튼을 제거하고 마우스 입력을 사용한다.
- **주의** — ClearManager.ShowInfo는 텍스트 참조가 비면 표시 중 오류가 날 수 있다. 현재 stg_CLR의 네 참조는 연결돼 있다. F1 테스트 창의 구슬, 강화, 초기화는 실제 저장을 바꾼다. 테스트용 기술 고정은 적이 이동하지 못할 때 전체 기술을 사용하는 예외가 있다.
- **파일 표** — 현재 Assets 안의 C# 파일 104개를 정리했다. 기존 파일 23개는 [필요없음](../필요없음/README.md)에 원래 경로별로 보관했다.

## 7. 반복 작업을 줄인 곳

- BattlePreview는 마우스 방향을 한 번 구하고 공격 칸 순서대로 회전한다. 색을 복구할 때는 paintedTiles에 기록한 칸만 확인한다. Tile 프리팹의 빈 글자는 없앴다. 실제 숫자는 Battle.ShowFloatText가 만든다.
- EnemyAi.DistanceMove는 탐색 목록에 새 칸을 붙이며 앞에서부터 읽는다. 별도 큐와 목록에 같은 칸을 중복해서 넣을 필요가 없다. 맵 크기가 같으면 배열도 다시 쓴다.
- ItemManager.TargetingChanged는 조준을 시작하거나 취소할 때 BattleItemUi.RefreshGuide를 호출한다. 아이콘 색은 ItemHover가 포인터 진입과 이탈 때 바꾼다.
- TestPanel은 씬이 바뀔 때 Battle을 찾는다. ItemHoverAuto는 아이템마다 검색하던 버튼 목록을 한 번만 구해 공유한다.
- Unity 에디터에서 기존 코드와 대조한 적 이동 240건, 네 무기의 공격 방향과 칸 순서 400건이 일치했다. 안내 UI 선택, 교체, 재클릭 취소와 별도 취소도 확인했다. 실제 플레이의 시간과 메모리 사용량은 측정하지 않았다.

## 8. 구조를 합치거나 나눈 이유

| 수정하고 싶은 부분 | 먼저 열 파일 | 확인할 순서 |
|---|---|---|
| 체력과 버프 | CharacterStats.cs | Battle은 PlayerStats와 EnemyStats에 서로 다른 인스턴스를 만든다. 적 교체 시에도 새 인스턴스를 만든다. |
| 공격이 맞는 칸 | AttackCell.cs | EnemyAi가 기술을 고를 때와 Battle이 판정할 때, BattlePreview가 표시할 때 모두 RotatedOffset을 사용한다. |
| 착지와 워프 | Battle.cs | TryEnterPlayerTile이 입구 효과를 실행하고 출구를 확정한다. ApplyWarpExit가 출구를 처리한다. 종이비행기는 그 사이에 그림 위치도 바꾼다. |
| 사과 개수와 회복 | BattleObjects.cs | MapData에서 개수를, Resources/MapObjects/Apple.asset에서 회복량을 정한다. |
| 마도 스택 표시 | MagicButtonView.cs | PlayerSkills가 스택을 바꾸고 Battle이 무기 창을 열 때 Refresh를 호출한다. |
| 전투 문구 | BattleFloatingText.cs, BattleTooltip.cs | 머리 위에 떠오르는 숫자는 Show, 마우스로 가리킨 대상의 설명은 Update에서 따라간다. |
| 아이템 그림과 버튼 | ItemIconLayout.cs | 그림의 중심과 크기를 구한 다음 겹치는 버튼과 장식을 찾는다. 상점과 준비 화면의 줄 간격 기준은 각각 10과 0.5다. |
| 스테이지 번호 | DragIMG.cs | 그림의 1~4번을 GoToSTG가 출발용 2~5로, UI_tojo가 카드용 0~3으로 변환한다. 이 값들은 기존 씬에 저장된 열거형 번호다. |

**입력 주의** — SampleScene의 Player_SAndP에는 battle 참조가 비어 있다. OnMoveUp 등은 PlayerInput에서 이름으로 호출할 수 있어 유지했고, 참조가 없으면 반환한다. 현재 전투의 정상 이동 경로는 마우스 클릭이다. 기존 키보드 코루틴은 화면 위치만 바꾸므로 참조를 연결하는 것만으로는 턴과 타일 처리가 이어지지 않는다.

**검사 범위** — Unity 에디터에서 스탯 분리, 공격 칸 회전 484건, 마법 버튼 채움, 아이템 조회와 해금, 네 맵의 초기 배치와 사과 생성, 웜홀 설명과 좌표 이동, 네 스테이지 쪽지의 맵 연결을 확인했다. 실제 플레이 중의 프레임별 연출과 전투 전체를 재현한 검사는 아니다.

## 전투와 공통 데이터

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [Battle.cs](../Assets/Scripts/Battle/Battle.cs) | 전투의 진행을 맡는다. BattlePreview가 행동을 확정하면 적의 대응을 요청하고, 연출이 끝나면 승패를 확인한다. | [`Awake`](../Assets/Scripts/Battle/Battle.cs#L75) · [`Start`](../Assets/Scripts/Battle/Battle.cs#L103) · [`AttackPlayer`](../Assets/Scripts/Battle/Battle.cs#L243) · [`MovePlayer`](../Assets/Scripts/Battle/Battle.cs#L384) · [`EndTurn`](../Assets/Scripts/Battle/Battle.cs#L819) · [`GoClear`](../Assets/Scripts/Battle/Battle.cs#L1104) |
| [BattleObjects.cs](../Assets/Scripts/Battle/BattleObjects.cs) | Battle이 이동과 공격을 알리면 타일 위의 오브젝트 효과를 처리한다. 사과와 연필깎이 함정도 이곳에서 관리한다. | [`PlaceInitialApples`](../Assets/Scripts/Battle/BattleObjects.cs#L65) · [`SpawnApple`](../Assets/Scripts/Battle/BattleObjects.cs#L110) · [`TryPlaceTrap`](../Assets/Scripts/Battle/BattleObjects.cs#L146) · [`TriggerTrap`](../Assets/Scripts/Battle/BattleObjects.cs#L173) · [`PlayerEnter`](../Assets/Scripts/Battle/BattleObjects.cs#L415) · [`EnemyEnter`](../Assets/Scripts/Battle/BattleObjects.cs#L464) · [`HitTiles`](../Assets/Scripts/Battle/BattleObjects.cs#L592) · [`TickTurn`](../Assets/Scripts/Battle/BattleObjects.cs#L568) · [`TryGetObjectInfo`](../Assets/Scripts/Battle/BattleObjects.cs#L834) |
| [BattlePreview.cs](../Assets/Scripts/Battle/BattlePreview.cs) | 매 프레임 마우스 위치로 범위를 표시한다. 입력이 확정되면 Battle.AttackPlayer 또는 MovePlayer로 넘긴다. | [`Update`](../Assets/Scripts/Battle/BattlePreview.cs#L88) · [`PlayerAttackPreview`](../Assets/Scripts/Battle/BattlePreview.cs#L195) · [`CanMoveTo`](../Assets/Scripts/Battle/BattlePreview.cs#L263) |
| [PlayerSkills.cs](../Assets/Scripts/Battle/PlayerSkills.cs) | Battle이 공격할 때 무기 효과를 읽고, 전투 중 쌓이는 마법 스택과 독의 남은 턴을 관리한다. | [`ShouldAdvance`](../Assets/Scripts/Battle/PlayerSkills.cs#L44) · [`RecordAttack`](../Assets/Scripts/Battle/PlayerSkills.cs#L83) · [`TickPoison`](../Assets/Scripts/Battle/PlayerSkills.cs#L67) |
| [enemy_SAndP.cs](../Assets/Scripts/Battle/enemy_SAndP.cs) | 적의 크기와 위치를 맞춘다. Battle은 적을 움직일 때 GetPositionOnTile로 도착 위치를 구한다. | [`Start`](../Assets/Scripts/Battle/enemy_SAndP.cs#L13) · [`GetPositionOnTile`](../Assets/Scripts/Battle/enemy_SAndP.cs#L23) · [`SetPosition`](../Assets/Scripts/Battle/enemy_SAndP.cs#L30) · [`SetSize`](../Assets/Scripts/Battle/enemy_SAndP.cs#L47) |
| [GameDatabaseAttribute.cs](../Assets/Scripts/Common/GameDatabaseAttribute.cs) | 데이터 클래스에 표시 이름과 폴더를 지정한다. 생성 창과 시트 도구가 이 표시를 읽어 데이터 종류를 찾는다. | [`GameDatabaseAttribute`](../Assets/Scripts/Common/GameDatabaseAttribute.cs#L15) |
| [ISheetCell.cs](../Assets/Scripts/Common/ISheetCell.cs) | AttackCell과 WeaponEffect 같은 복합 값을 시트 한 칸의 문자열로 읽고 쓰기 위한 공통 약속이다. | `TryParse` · `ToCellText` |
| [Player_SAndP.cs](../Assets/Scripts/Player/Player_SAndP.cs) | 시작 위치와 크기를 맞추고, Battle이 요청한 타일 좌표를 플레이어가 서 있을 화면 위치로 바꾼다. | [`Start`](../Assets/Scripts/Player/Player_SAndP.cs#L38) · [`GetPositionOnTile`](../Assets/Scripts/Player/Player_SAndP.cs#L71) · [`TryMove`](../Assets/Scripts/Player/Player_SAndP.cs#L84) |
| [AttackCell.cs](../Assets/Scripts/Weapon/AttackCell.cs) | 공격 기준점에서 떨어진 거리와 한 칸의 피해량을 묶는다. 시트 가져오기와 공격 범위 계산에 쓰인다. | [`Direction`](../Assets/Scripts/Weapon/AttackCell.cs#L18) · [`RotatedOffset`](../Assets/Scripts/Weapon/AttackCell.cs#L30) · [`TryParse`](../Assets/Scripts/Weapon/AttackCell.cs#L43) · [`ToCellText`](../Assets/Scripts/Weapon/AttackCell.cs#L59) |
| [WeaponDatabase.cs](../Assets/Scripts/Weapon/WeaponDatabase.cs) | Battle이 종류와 강화 단계에 맞는 무기를 고를 수 있도록 Resources의 무기 목록을 제공한다. | [`Get`](../Assets/Scripts/Weapon/WeaponDatabase.cs#L31) |
| [WeaponEffect.cs](../Assets/Scripts/Weapon/WeaponEffect.cs) | 무기 효과 종류와 수치를 묶는다. 시트 문자열을 변환하고 PlayerSkills가 효과 값을 읽는다. | [`TryParse`](../Assets/Scripts/Weapon/WeaponEffect.cs#L17) · [`ToCellText`](../Assets/Scripts/Weapon/WeaponEffect.cs#L44) · [`Label`](../Assets/Scripts/Weapon/WeaponEffect.cs#L50) |

## 적과 캐릭터

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [CharacterData.cs](../Assets/Scripts/Character/CharacterData.cs) | 캐릭터 능력치와 스킬 표시 정보를 담는다. 전투 초기화와 적 행동 선택에 사용한다. | [`GetSkillPresentationOrder`](../Assets/Scripts/Character/CharacterData.cs#L44) · [`GetSkillPresentation`](../Assets/Scripts/Character/CharacterData.cs#L58) |
| [CharacterDatabase.cs](../Assets/Scripts/Character/CharacterDatabase.cs) | 캐릭터 에셋을 이름으로 찾아 전투 초기화에 제공한다. 플레이를 새로 시작하면 이전 목록을 비운다. | [`Get`](../Assets/Scripts/Character/CharacterDatabase.cs#L36) |
| [EnemyAi.cs](../Assets/Scripts/Enemy/EnemyAi.cs) | Battle이 넘긴 목표 칸으로 공격과 이동 중 하나를 정한다. 실제 위치 변경과 공격 실행은 다시 Battle에 요청한다. | [`Active`](../Assets/Scripts/Enemy/EnemyAi.cs#L60) · [`FindAbleSkill`](../Assets/Scripts/Enemy/EnemyAi.cs#L124) · [`DistanceMove`](../Assets/Scripts/Enemy/EnemyAi.cs#L173) · [`ChooseSkillByWeight`](../Assets/Scripts/Enemy/EnemyAi.cs#L242) |
| [EnemySkillData.cs](../Assets/Scripts/Enemy/EnemySkill/EnemySkillData.cs) | 적 스킬의 범위와 칸별 피해를 담는다. EnemyAi가 범위를 검사하고 Battle이 맞은 칸의 피해를 적용한다. | `skillRD` · `ATP` |
| [EnemySkillDatabase.cs](../Assets/Scripts/Enemy/EnemySkill/EnemySkillDatabase.cs) | EnemyAi가 현재 적의 스킬을 요청하면 Resources에서 읽어 둔 목록을 소유자별로 걸러 준다. | [`Get`](../Assets/Scripts/Enemy/EnemySkill/EnemySkillDatabase.cs#L32) · [`OfOwner`](../Assets/Scripts/Enemy/EnemySkill/EnemySkillDatabase.cs#L53) |

## 맵과 아이템

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [ItemData.cs](../Assets/Scripts/Item/Data/ItemData.cs) | 아이템의 가격과 사용 효과를 담는다. 상점은 구매 조건을, ItemManager는 대상 칸이 필요한지 확인한다. | `NeedsTile` · `price` |
| [ItemDatabase.cs](../Assets/Scripts/Item/Data/ItemDatabase.cs) | 아이템 에셋을 이름으로 찾는다. ItemManager가 장착 칸의 이름을 실제 데이터로 바꿀 때 호출한다. | [`Get`](../Assets/Scripts/Item/Data/ItemDatabase.cs#L37) · [`FindByIcon`](../Assets/Scripts/Item/Data/ItemDatabase.cs#L49) · [`Unlocked`](../Assets/Scripts/Item/Data/ItemDatabase.cs#L70) |
| [Inventory.cs](../Assets/Scripts/Item/Inventory.cs) | 준비 화면의 장착 칸과 보유 수량 조회를 맡는다. 수량 변경은 GameSession에 전달한다. | [`EquipItem`](../Assets/Scripts/Item/Inventory.cs#L27) · [`DequipItem`](../Assets/Scripts/Item/Inventory.cs#L46) · [`UseItem`](../Assets/Scripts/Item/Inventory.cs#L54) |
| [ItemManager.cs](../Assets/Scripts/Item/ItemManager.cs) | 전투 중 BattleItemUi가 선택한 슬롯을 처리한다. 효과가 적용되면 Inventory에서 아이템을 차감한다. | [`ItemUse`](../Assets/Scripts/Item/ItemManager.cs#L55) · [`TryUseTarget`](../Assets/Scripts/Item/ItemManager.cs#L103) · [`Consume`](../Assets/Scripts/Item/ItemManager.cs#L122) |
| [Map.cs](../Assets/Scripts/Map/Map.cs) | GoToSTG에서 선택한 맵을 받아 전투판을 만든다. Battle과 EnemyAi가 이곳의 좌표와 이동 가능 여부를 조회한다. | [`Awake`](../Assets/Scripts/Map/Map.cs#L111) · [`TryChooseStartTile`](../Assets/Scripts/Map/Map.cs#L217) · [`Start`](../Assets/Scripts/Map/Map.cs#L200) · [`SetPlayerTile`](../Assets/Scripts/Map/Map.cs#L241) · [`SetEnemyTile`](../Assets/Scripts/Map/Map.cs#L265) · [`TryAdvanceEnemyPhase`](../Assets/Scripts/Map/Map.cs#L66) |
| [MapData.cs](../Assets/Scripts/Map/MapData.cs) | Map이 읽는 전투판 설정이다. 에디터에서 GenerateTiles로 칸 데이터를 준비한다. | [`GenerateTiles`](../Assets/Scripts/Map/MapData.cs#L62) |
| [MapObjectData.cs](../Assets/Scripts/Map/MapObjectData.cs) | BattleObjects가 배치하고 발동시키는 오브젝트의 종류별 설정이다. 피해량이나 지속 시간은 이 에셋에서 조정한다. | `objectType` · `supplyRewards` |
| [TileData.cs](../Assets/Scripts/Map/TileData.cs) | Map이 관리하는 한 칸의 좌표와 점유 상태다. BattlePreview와 EnemyAi가 이동 후보를 검사할 때 읽는다. | `Visitable` · `CanEnemyGo` · `OnPlayer` |

## 능력치와 저장, 강화

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [EnchantManager.cs](../Assets/Scripts/Forge/EnchantManager.cs) | 강화 화면에서 선택한 항목의 비용과 효과를 표시하고, 강화 버튼을 누르면 Upgrade에 처리를 요청한다. | [`SelectUpgrade`](../Assets/Scripts/Forge/EnchantManager.cs#L81) · [`PushEnchant`](../Assets/Scripts/Forge/EnchantManager.cs#L207) |
| [Upgrade.cs](../Assets/Scripts/Forge/Upgrade.cs) | EnchantManager가 요청한 강화를 검사한다. 조건이 맞으면 GameSession에 새 레벨과 잔액을 넘긴다. | [`TryUpgrade`](../Assets/Scripts/Forge/Upgrade.cs#L106) · [`GetRules`](../Assets/Scripts/Forge/Upgrade.cs#L194) |
| [CharacterStats.cs](../Assets/Scripts/Save/CharacterStats.cs) | Battle이 피해와 회복을 적용할 때 쓰는 공통 전투 상태다. 턴이 끝나면 아이템 효과의 남은 시간을 줄인다. | [`TakeDamage`](../Assets/Scripts/Save/CharacterStats.cs#L43) · [`Heal`](../Assets/Scripts/Save/CharacterStats.cs#L53) · [`TickItemBuffs`](../Assets/Scripts/Save/CharacterStats.cs#L107) |
| [GameSession.cs](../Assets/Scripts/Save/GameSession.cs) | 현재 플레이의 저장 내용을 보관한다. 상점과 강화 화면, 전투 결과가 이곳을 통해 SaveManager에 변경을 맡긴다. | [`CanBuyItem`](../Assets/Scripts/Save/GameSession.cs#L65) · [`TryBuyItem`](../Assets/Scripts/Save/GameSession.cs#L69) · [`SaveUpgradeResult`](../Assets/Scripts/Save/GameSession.cs#L128) · [`RecordStageClear`](../Assets/Scripts/Save/GameSession.cs#L193) · [`SaveAndApply`](../Assets/Scripts/Save/GameSession.cs#L217) |
| [SaveManager.cs](../Assets/Scripts/Save/SaveManager.cs) | GameSession이 사용하는 save.json을 읽고 쓴다. SaveData와 SavedItem의 필드 이름은 JSON의 키로 쓰인다. | [`Load`](../Assets/Scripts/Save/SaveManager.cs#L36) · [`Save`](../Assets/Scripts/Save/SaveManager.cs#L60) |
| [BeadWallet.cs](../Assets/Scripts/Shop/BeadWallet.cs) | GameSession이 구슬을 더하거나 지불할 때 잔액을 계산한다. 저장은 호출한 쪽에서 처리한다. | [`BeadWallet`](../Assets/Scripts/Shop/BeadWallet.cs#L10) · [`Add`](../Assets/Scripts/Shop/BeadWallet.cs#L18) · [`TrySpend`](../Assets/Scripts/Shop/BeadWallet.cs#L27) |

## 화면과 연출

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [SpriteAnimationCollection.cs](../Assets/Scripts/Animation/SpriteAnimationCollection.cs) | SpriteAnimator가 상태 이름으로 요청한 애니메이션을 찾아 준다. 그림 묶음이 바뀌면 조회 정보를 갱신한다. | [`OnEnable`](../Assets/Scripts/Animation/SpriteAnimationCollection.cs#L38) · [`OnValidate`](../Assets/Scripts/Animation/SpriteAnimationCollection.cs#L39) · [`Get`](../Assets/Scripts/Animation/SpriteAnimationCollection.cs#L41) |
| [SpriteAnimationData.cs](../Assets/Scripts/Animation/SpriteAnimationData.cs) | SpriteAnimator가 재생할 그림 배열과 초당 프레임 수, 반복 여부를 담는다. | `sprites` · `framesPerSecond` |
| [SpriteAnimator.cs](../Assets/Scripts/Animation/SpriteAnimator.cs) | Battle 등이 상태를 지정하면 해당 그림 묶음을 선택한다. Update에서 시간이 지날 때마다 다음 그림을 표시한다. | [`SetState`](../Assets/Scripts/Animation/SpriteAnimator.cs#L40) · [`Play`](../Assets/Scripts/Animation/SpriteAnimator.cs#L58) · [`Update`](../Assets/Scripts/Animation/SpriteAnimator.cs#L71) |
| [BattleJuice.cs](../Assets/Scripts/Battle/BattleJuice.cs) | Battle이 타격과 착지를 알리면 흔들림과 섬광, 먼지 등을 재생한다. 실제 HP 계산은 Battle이 맡는다. | [`Setup`](../Assets/Scripts/Battle/BattleJuice.cs#L47) · [`Hit`](../Assets/Scripts/Battle/BattleJuice.cs#L57) · [`HitStop`](../Assets/Scripts/Battle/BattleJuice.cs#L191) · [`DefeatAni`](../Assets/Scripts/Battle/BattleJuice.cs#L418) |
| [BattlePortraits.cs](../Assets/Scripts/Battle/BattlePortraits.cs) | Battle이 연결한 얼굴 아이콘을 피격과 상태 변화에 맞춰 갱신한다. 마우스가 가리키는 캐릭터도 찾는다. | [`LateUpdate`](../Assets/Scripts/Battle/BattlePortraits.cs#L34) · [`Setup`](../Assets/Scripts/Battle/BattlePortraits.cs#L68) · [`TryGetHoveredCharacter`](../Assets/Scripts/Battle/BattlePortraits.cs#L85) · [`HitsCharacter`](../Assets/Scripts/Battle/BattlePortraits.cs#L123) |
| [BattleShow.cs](../Assets/Scripts/Battle/BattleShow.cs) | Battle이 확정한 공격 범위에 효과를 그린다. 플레이어 연출을 마치면 Battle.FinishAnim으로 진행을 돌려준다. | [`effectOn`](../Assets/Scripts/Battle/BattleShow.cs#L49) · [`WeaponeffectOn`](../Assets/Scripts/Battle/BattleShow.cs#L192) · [`EnemyEffectOn`](../Assets/Scripts/Battle/BattleShow.cs#L292) |
| [BattleTileFx.cs](../Assets/Scripts/Battle/BattleTileFx.cs) | Battle이 시작할 때 붙이는 컴포넌트다. 마우스로 가리킨 칸과 클릭 성공 여부를 테두리로 표시한다. | [`Setup`](../Assets/Scripts/Battle/BattleTileFx.cs#L21) · [`Update`](../Assets/Scripts/Battle/BattleTileFx.cs#L37) · [`IsPlayerChoosing`](../Assets/Scripts/Battle/BattleTileFx.cs#L90) · [`TryMouseTile`](../Assets/Scripts/Battle/BattleTileFx.cs#L107) |
| [JuiceBreath.cs](../Assets/Scripts/Battle/JuiceBreath.cs) | Battle이 플레이어 그림에 붙인다. LateUpdate에서 숨쉬기와 눌림 효과를 크기에 반영한다. | [`Squash`](../Assets/Scripts/Battle/JuiceBreath.cs#L16) · [`LateUpdate`](../Assets/Scripts/Battle/JuiceBreath.cs#L21) |
| [BgmPlayer.cs](../Assets/Scripts/Common/BgmPlayer.cs) | 씬 변경 이벤트나 Battle의 요청에 따라 배경음악을 선택하고 재생한다. | [`Begin`](../Assets/Scripts/Common/BgmPlayer.cs#L28) · [`OnSceneLoaded`](../Assets/Scripts/Common/BgmPlayer.cs#L38) · [`PlayFor`](../Assets/Scripts/Common/BgmPlayer.cs#L43) · [`PlayByName`](../Assets/Scripts/Common/BgmPlayer.cs#L60) |
| [GameFont.cs](../Assets/Scripts/Common/GameFont.cs) | 새 씬이 로드될 때 글꼴을 적용한다. 에디터 도구도 이곳의 폰트 경로를 사용한다. | [`Init`](../Assets/Scripts/Common/GameFont.cs#L55) · [`OnSceneLoaded`](../Assets/Scripts/Common/GameFont.cs#L61) |
| [GameSound.cs](../Assets/Scripts/Common/GameSound.cs) | 전투와 UI가 이름으로 요청한 효과음을 재생한다. 씬이 바뀌면 버튼 클릭 소리도 연결한다. | [`Play`](../Assets/Scripts/Common/GameSound.cs#L49) · [`AddClickSounds`](../Assets/Scripts/Common/GameSound.cs#L246) |
| [JuiceSettings.cs](../Assets/Scripts/Common/JuiceSettings.cs) | 화면 효과와 소리의 조절 값을 모아 둔다. 테스트 패널에서 값을 바꾸거나 기본값으로 되돌린다. | [`JuiceSettings`](../Assets/Scripts/Common/JuiceSettings.cs#L44) · [`Fields`](../Assets/Scripts/Common/JuiceSettings.cs#L49) · [`ResetAll`](../Assets/Scripts/Common/JuiceSettings.cs#L54) · [`ToText`](../Assets/Scripts/Common/JuiceSettings.cs#L85) |
| [BattleItemUi.cs](../Assets/Scripts/UI/BattleItemUi.cs) | 전투 슬롯 클릭을 ItemManager에 넘긴다. SlotsChanged 이벤트가 오면 사용 가능한 슬롯을 다시 표시한다. | [`ClickItem`](../Assets/Scripts/UI/BattleItemUi.cs#L71) · [`RefreshSlots`](../Assets/Scripts/UI/BattleItemUi.cs#L86) |
| [ButtonJuice.cs](../Assets/Scripts/UI/ButtonJuice.cs) | Unity의 포인터 이벤트에 따라 버튼의 크기와 기울기를 바꾸고 비활성화할 때 복원한다. | [`Awake`](../Assets/Scripts/UI/ButtonJuice.cs#L21) · [`OnDisable`](../Assets/Scripts/UI/ButtonJuice.cs#L34) · [`OnPointerEnter`](../Assets/Scripts/UI/ButtonJuice.cs#L51) · [`OnPointerExit`](../Assets/Scripts/UI/ButtonJuice.cs#L66) |
| [ClearData.cs](../Assets/Scripts/UI/ClearData.cs) | 스테이지별 보상과 해금 설정을 담는다. Battle이 남긴 이번 전투 결과는 ClearManager가 읽는다. | [`GetUpgradeLevelCap`](../Assets/Scripts/UI/ClearData.cs#L36) · [`Record`](../Assets/Scripts/UI/ClearData.cs#L53) |
| [ClearManager.cs](../Assets/Scripts/UI/ClearManager.cs) | 결과 화면이 열리면 Battle이 넘긴 결과를 받아 구슬을 지급하고 해금 정보를 표시한다. | [`SetPendingResult`](../Assets/Scripts/UI/ClearManager.cs#L32) · [`OnEnable`](../Assets/Scripts/UI/ClearManager.cs#L34) · [`StageClear`](../Assets/Scripts/UI/ClearManager.cs#L50) · [`ShowInfo`](../Assets/Scripts/UI/ClearManager.cs#L59) |
| [ComicData.cs](../Assets/Scripts/UI/Comic/ComicData.cs) | ComicPlayer가 읽는 페이지와 컷 정보다. ComicDataEditor에서 화면에 보여 줄 영역을 편집한다. | `pages` · `cuts` |
| [ComicPlayer.cs](../Assets/Scripts/UI/Comic/ComicPlayer.cs) | 타이틀과 스테이지에서 요청한 만화를 보여 준다. 관람 기록을 확인한 뒤 지정된 씬으로 이동한다. | [`Play`](../Assets/Scripts/UI/Comic/ComicPlayer.cs#L51) · [`Start`](../Assets/Scripts/UI/Comic/ComicPlayer.cs#L88) · [`NextCut`](../Assets/Scripts/UI/Comic/ComicPlayer.cs#L272) · [`Finish`](../Assets/Scripts/UI/Comic/ComicPlayer.cs#L415) |
| [CreditRoll.cs](../Assets/Scripts/UI/CreditRoll.cs) | 엔딩이나 타이틀에서 요청한 크레딧을 스크롤하고 끝나면 지정한 씬으로 돌아간다. | [`Play`](../Assets/Scripts/UI/CreditRoll.cs#L61) · [`SetNext`](../Assets/Scripts/UI/CreditRoll.cs#L67) · [`Finish`](../Assets/Scripts/UI/CreditRoll.cs#L338) |
| [DragIMG.cs](../Assets/Scripts/UI/DragIMG.cs) | 스테이지 그림을 끌어 목표에 놓으면 GoToSTG에 선택 번호를 전달하고 UI_tojo의 표시를 바꾼다. | [`OnEndDrag`](../Assets/Scripts/UI/DragIMG.cs#L82) · [`OnPlacedTarget`](../Assets/Scripts/UI/DragIMG.cs#L98) |
| [EquipSlotDrop.cs](../Assets/Scripts/UI/EquipSlotDrop.cs) | Unity의 OnDrop 이벤트에서 받은 아이템을 Inventory에 장착하고 해제 버튼으로 칸을 비운다. | [`Start`](../Assets/Scripts/UI/EquipSlotDrop.cs#L15) · [`OnDrop`](../Assets/Scripts/UI/EquipSlotDrop.cs#L23) · [`Unequip`](../Assets/Scripts/UI/EquipSlotDrop.cs#L67) · [`ShowSlot`](../Assets/Scripts/UI/EquipSlotDrop.cs#L74) |
| [Floaty.cs](../Assets/Scripts/UI/Floaty.cs) | UiJuice가 타이틀에 붙인다. 매 프레임 시작 위치를 기준으로 종이가 가볍게 움직이게 한다. | [`Start`](../Assets/Scripts/UI/Floaty.cs#L18) · [`Update`](../Assets/Scripts/UI/Floaty.cs#L30) |
| [FollowPlayerUI.cs](../Assets/Scripts/UI/FollowPlayerUI.cs) | 플레이어가 움직인 다음 LateUpdate에서 플레이어 위치에 맞게 UI 패널을 옮긴다. | [`Awake`](../Assets/Scripts/UI/FollowPlayerUI.cs#L13) · [`LateUpdate`](../Assets/Scripts/UI/FollowPlayerUI.cs#L19) |
| [GoToSTG.cs](../Assets/Scripts/UI/GoToSTG.cs) | 준비 화면에서 입장 조건을 확인하고 선택한 MapData를 다음 전투의 Map.Awake에 넘긴다. | [`SelectStage`](../Assets/Scripts/UI/GoToSTG.cs#L57) · [`PushGo`](../Assets/Scripts/UI/GoToSTG.cs#L63) · [`TakePendingMap`](../Assets/Scripts/UI/GoToSTG.cs#L40) |
| [HpFlowers.cs](../Assets/Scripts/UI/HpFlowers.cs) | Battle이 전달한 체력을 꽃잎 수로 표시한다. 체력이 바뀔 때와 낮을 때의 효과도 맡는다. | [`Create`](../Assets/Scripts/UI/HpFlowers.cs#L29) · [`Show`](../Assets/Scripts/UI/HpFlowers.cs#L58) · [`SetBlink`](../Assets/Scripts/UI/HpFlowers.cs#L139) · [`Update`](../Assets/Scripts/UI/HpFlowers.cs#L144) |
| [InfoHellper.cs](../Assets/Scripts/UI/InfoHellper.cs) | 펼치기와 접기 버튼이 호출되면 안내 이미지와 버튼 표시를 전환한다. | [`PushSpread`](../Assets/Scripts/UI/InfoHellper.cs#L12) · [`Pushfolded`](../Assets/Scripts/UI/InfoHellper.cs#L13) · [`SetExpanded`](../Assets/Scripts/UI/InfoHellper.cs#L15) |
| [ItemHover.cs](../Assets/Scripts/UI/ItemHover.cs) | 포인터가 아이템에 들어오거나 나갈 때 색상을 바꾸고 ItemTooltip에 표시와 숨김을 요청한다. | [`CaptureInitialColor`](../Assets/Scripts/UI/ItemHover.cs#L22) · [`Awake`](../Assets/Scripts/UI/ItemHover.cs#L28) · [`OnPointerEnter`](../Assets/Scripts/UI/ItemHover.cs#L36) · [`OnPointerExit`](../Assets/Scripts/UI/ItemHover.cs#L57) |
| [ItemHoverAuto.cs](../Assets/Scripts/UI/ItemHoverAuto.cs) | 씬이 로드되면 아이템 그림과 버튼을 찾아 마우스 반응을 담당할 ItemHover를 연결한다. | [`Start`](../Assets/Scripts/UI/ItemHoverAuto.cs#L13) · [`OnSceneLoaded`](../Assets/Scripts/UI/ItemHoverAuto.cs#L20) · [`AttachAll`](../Assets/Scripts/UI/ItemHoverAuto.cs#L25) · [`CoverButton`](../Assets/Scripts/UI/ItemHoverAuto.cs#L85) |
| [ItemTooltip.cs](../Assets/Scripts/UI/ItemTooltip.cs) | ItemHover 등이 넘긴 설명을 표시한다. 창이 열린 동안 마우스를 따라가며 위치를 갱신한다. | [`Show`](../Assets/Scripts/UI/ItemTooltip.cs#L28) · [`ShowText`](../Assets/Scripts/UI/ItemTooltip.cs#L55) · [`Hide`](../Assets/Scripts/UI/ItemTooltip.cs#L74) · [`Make`](../Assets/Scripts/UI/ItemTooltip.cs#L83) |
| [PaperJuice.cs](../Assets/Scripts/UI/PaperJuice.cs) | 화면 요소가 떨어지거나 흔들리는 동안 코루틴으로 위치와 크기를 바꾸고 원래 상태로 되돌린다. | [`Save`](../Assets/Scripts/UI/PaperJuice.cs#L16) · [`GoBack`](../Assets/Scripts/UI/PaperJuice.cs#L27) · [`OnDisable`](../Assets/Scripts/UI/PaperJuice.cs#L34) · [`Begin`](../Assets/Scripts/UI/PaperJuice.cs#L44) |
| [PhaseTwoBanner.cs](../Assets/Scripts/UI/PhaseTwoBanner.cs) | Battle이 다음 페이즈를 시작할 때 Play를 호출해 전환 안내를 보여 준다. | [`Play`](../Assets/Scripts/UI/PhaseTwoBanner.cs#L14) |
| [PhotoCornerFit.cs](../Assets/Scripts/UI/PhotoCornerFit.cs) | 씬이 열릴 때 아이템 그림을 찾아 사진 모서리 장식을 그림 크기에 맞춘다. | [`Begin`](../Assets/Scripts/UI/PhotoCornerFit.cs#L30) · [`OnSceneLoaded`](../Assets/Scripts/UI/PhotoCornerFit.cs#L37) · [`FitAll`](../Assets/Scripts/UI/PhotoCornerFit.cs#L42) · [`MakeCorner`](../Assets/Scripts/UI/PhotoCornerFit.cs#L87) |
| [RandomImage.cs](../Assets/Scripts/UI/RandomImage.cs) | Start에서 후보 목록 중 하나를 골라 같은 오브젝트의 Image에 표시한다. | [`Start`](../Assets/Scripts/UI/RandomImage.cs#L11) · [`ShowRandomImage`](../Assets/Scripts/UI/RandomImage.cs#L16) |
| [ReadyItemDrag.cs](../Assets/Scripts/UI/ReadyItemDrag.cs) | 준비 화면에서 아이템을 끌 때 장착 위치를 보여 준다. 놓은 칸의 EquipSlotDrop이 장착을 처리한다. | [`Awake`](../Assets/Scripts/UI/ReadyItemDrag.cs#L21) · [`OnBeginDrag`](../Assets/Scripts/UI/ReadyItemDrag.cs#L31) · [`OnDrag`](../Assets/Scripts/UI/ReadyItemDrag.cs#L58) · [`OnEndDrag`](../Assets/Scripts/UI/ReadyItemDrag.cs#L72) |
| [ReadyItemUI.cs](../Assets/Scripts/UI/ReadyItemUI.cs) | 준비 화면이 시작되면 보유 아이템을 확인하고 표시할 칸의 순서를 정리한다. | [`CheakInventory`](../Assets/Scripts/UI/ReadyItemUI.cs#L19) · [`SortSlots`](../Assets/Scripts/UI/ReadyItemUI.cs#L39) |
| [SettingsButtonRaycastFilter.cs](../Assets/Scripts/UI/SettingsButtonRaycastFilter.cs) | Unity가 클릭 대상을 찾을 때 우선 버튼과 설정 창의 상태를 보고 클릭을 통과시킬지 정한다. | [`IsRaycastLocationValid`](../Assets/Scripts/UI/SettingsButtonRaycastFilter.cs#L11) |
| [ShopBeadUi.cs](../Assets/Scripts/UI/ShopBeadUi.cs) | 매 프레임 GameSession 잔액을 읽어 표시 숫자가 실제 구슬 수에 도달할 때까지 움직인다. | [`Update`](../Assets/Scripts/UI/ShopBeadUi.cs#L14) |
| [ShopBookLayout.cs](../Assets/Scripts/UI/ShopBookLayout.cs) | Apply가 호출되면 상점의 상품과 버튼을 책 모양 화면에 맞게 배치한다. | [`ButtonText`](../Assets/Scripts/UI/ShopBookLayout.cs#L143) · [`SetTilt`](../Assets/Scripts/UI/ShopBookLayout.cs#L164) · [`Place`](../Assets/Scripts/UI/ShopBookLayout.cs#L171) · [`Text`](../Assets/Scripts/UI/ShopBookLayout.cs#L189) |
| [ShopLockedHide.cs](../Assets/Scripts/UI/ShopLockedHide.cs) | 씬 로드 이벤트에서 해금 조건을 확인해 잠긴 상품과 그 상품의 클릭 영역을 함께 숨긴다. | [`Begin`](../Assets/Scripts/UI/ShopLockedHide.cs#L21) · [`OnSceneLoaded`](../Assets/Scripts/UI/ShopLockedHide.cs#L28) · [`CoverButtons`](../Assets/Scripts/UI/ShopLockedHide.cs#L121) · [`HideLocked`](../Assets/Scripts/UI/ShopLockedHide.cs#L33) |
| [SkillInfoEntry.cs](../Assets/Scripts/UI/SkillInfoEntry.cs) | SkillInfoPanel이 넘긴 기술 한 개의 이름과 피해량, 명중률, 설명과 범위 그림을 표시한다. | `Setup` |
| [SkillInfoPanel.cs](../Assets/Scripts/UI/SkillInfoPanel.cs) | Battle이 전투를 준비하거나 적이 바뀔 때 무기와 적 기술 목록을 SkillInfoEntry로 채운다. | [`ShowPlayerWeapons`](../Assets/Scripts/UI/SkillInfoPanel.cs#L15) · [`ShowEnemySkills`](../Assets/Scripts/UI/SkillInfoPanel.cs#L35) · [`Clear`](../Assets/Scripts/UI/SkillInfoPanel.cs#L56) |
| [SoundSettingsUi.cs](../Assets/Scripts/UI/SoundSettingsUi.cs) | 씬 로드 시 설정 창에 음량 조절 UI를 연결한다. 슬라이더 변경을 효과음과 배경음 설정에 반영한다. | [`OnSceneLoaded`](../Assets/Scripts/UI/SoundSettingsUi.cs#L31) · [`ChangeSfx`](../Assets/Scripts/UI/SoundSettingsUi.cs#L172) · [`ChangeBgm`](../Assets/Scripts/UI/SoundSettingsUi.cs#L179) |
| [Stage_change.cs](../Assets/Scripts/UI/Stage_change.cs) | 타이틀과 전투에서 요청한 목적지로 이동한다. | [`ChangeStageTo`](../Assets/Scripts/UI/Stage_change.cs#L24) · [`ChangeStage`](../Assets/Scripts/UI/Stage_change.cs#L31) |
| [StoreItemUi.cs](../Assets/Scripts/UI/StoreItemUi.cs) | 상품을 고르면 상세 정보를 보여 준다. Buy 버튼은 GameSession에 구매를 요청한다. | [`ShowDetail`](../Assets/Scripts/UI/StoreItemUi.cs#L41) · [`Buy`](../Assets/Scripts/UI/StoreItemUi.cs#L76) |
| [UI_tojo.cs](../Assets/Scripts/UI/UI_tojo.cs) | 스테이지 선택 버튼과 DragIMG가 요청한 카드와 안내 화면을 열거나 닫는다. | [`UI_tojoda`](../Assets/Scripts/UI/UI_tojo.cs#L24) · [`ShowStage`](../Assets/Scripts/UI/UI_tojo.cs#L36) · [`ShowStageCard`](../Assets/Scripts/UI/UI_tojo.cs#L51) |
| [UiJuice.cs](../Assets/Scripts/UI/UiJuice.cs) | 씬 로드 이벤트에서 화면별 연출을 준비한다. 다른 UI도 이곳에 강조 효과나 짧은 안내 문구를 요청한다. | [`OnSceneLoaded`](../Assets/Scripts/UI/UiJuice.cs#L41) · [`Toast`](../Assets/Scripts/UI/UiJuice.cs#L319) · [`Punch`](../Assets/Scripts/UI/UiJuice.cs#L276) |
| [WeaponSkillInfo.cs](../Assets/Scripts/UI/WeaponSkillInfo.cs) | 무기 정보 화면이 켜지면 범위 그림을 갱신한다. 피해량을 표시할 문자열도 만든다. | [`OnEnable`](../Assets/Scripts/UI/WeaponSkillInfo.cs#L14) · [`GetRangeSprite`](../Assets/Scripts/UI/WeaponSkillInfo.cs#L21) · [`RefreshRangeImage`](../Assets/Scripts/UI/WeaponSkillInfo.cs#L28) · [`FormatDamage`](../Assets/Scripts/UI/WeaponSkillInfo.cs#L39) |
| [BattleFloatingText.cs](../Assets/Scripts/Battle/BattleFloatingText.cs) | Battle이 전달한 피해량과 상태 문구를 캐릭터 머리 위에 표시한다. HP와 판정은 변경하지 않는다. | [`Show`](../Assets/Scripts/Battle/BattleFloatingText.cs#L10) |
| [BattleTooltip.cs](../Assets/Scripts/UI/BattleTooltip.cs) | Battle.Start가 연결한 캐릭터와 타일의 상태를 읽어 마우스 아래 설명을 고른다. | [`Setup`](../Assets/Scripts/UI/BattleTooltip.cs#L16) · [`Update`](../Assets/Scripts/UI/BattleTooltip.cs#L52) · [`TryGetCharacterStatusTooltip`](../Assets/Scripts/UI/BattleTooltip.cs#L160) · [`TryTileText`](../Assets/Scripts/UI/BattleTooltip.cs#L106) |
| [MagicButtonView.cs](../Assets/Scripts/UI/MagicButtonView.cs) | Battle이 무기 창을 열 때 현재 마도 스택을 받아 버튼 색과 채움 막대를 그린다. | [`Refresh`](../Assets/Scripts/UI/MagicButtonView.cs#L14) · [`CallsChooseMagic`](../Assets/Scripts/UI/MagicButtonView.cs#L38) · [`UpdateFill`](../Assets/Scripts/UI/MagicButtonView.cs#L49) |
| [ItemIconLayout.cs](../Assets/Scripts/UI/ItemIconLayout.cs) | 상점, 준비 화면, 툴팁에서 아이템 칸을 정렬하고 아이콘을 덮는 버튼과 장식을 찾을 때 쓰는 공통 계산이다. | [`MeasureIcon`](../Assets/Scripts/UI/ItemIconLayout.cs#L12) · [`CoversIcon`](../Assets/Scripts/UI/ItemIconLayout.cs#L20) · [`CompareItems`](../Assets/Scripts/UI/ItemIconLayout.cs#L44) · [`CompareSlots`](../Assets/Scripts/UI/ItemIconLayout.cs#L35) |

## 에디터와 테스트

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [EnchantManagerEditor.cs](../Assets/Editor/EnchantManagerEditor.cs) | 플레이 중 EnchantManager 인스펙터에 강화 단계 편집 기능을 추가한다. 저장 버튼은 실제 강화 기록을 바꾼다. | [`OnInspectorGUI`](../Assets/Editor/EnchantManagerEditor.cs#L17) · [`SaveLevel`](../Assets/Editor/EnchantManagerEditor.cs#L65) |
| [ForgeTestBeadsMenu.cs](../Assets/Editor/ForgeTestBeadsMenu.cs) | 에디터 메뉴에서 테스트 잔액을 설정한다. 예약된 요청은 플레이 모드 진입 이벤트에서 처리한다. | [`ForgeTestBeadsMenu`](../Assets/Editor/ForgeTestBeadsMenu.cs#L14) · [`ApplyPendingGrant`](../Assets/Editor/ForgeTestBeadsMenu.cs#L19) · [`CanSetBeads`](../Assets/Editor/ForgeTestBeadsMenu.cs#L29) · [`SetBeads`](../Assets/Editor/ForgeTestBeadsMenu.cs#L32) |
| [BalanceBackup.cs](../Assets/Scripts/Common/BalanceBackup.cs) | 테스트 중 수정할 에셋의 원래 값을 Keep으로 기억한다. RestoreAll은 기억한 에셋을 복원한다. | [`Begin`](../Assets/Scripts/Common/BalanceBackup.cs#L14) · [`Keep`](../Assets/Scripts/Common/BalanceBackup.cs#L21) · [`RestoreAll`](../Assets/Scripts/Common/BalanceBackup.cs#L27) |
| [BattleRecord.cs](../Assets/Scripts/Common/BattleRecord.cs) | Battle이 알리는 턴과 무기 사용 등을 기록한다. 테스트 패널이 결과를 읽어 전투별 통계를 보여 준다. | [`Turn`](../Assets/Scripts/Common/BattleRecord.cs#L35) · [`Watch`](../Assets/Scripts/Common/BattleRecord.cs#L58) · [`Finish`](../Assets/Scripts/Common/BattleRecord.cs#L102) |
| [AnimationCollectionCreator.cs](../Assets/Scripts/Editor/AnimationCollectionCreator.cs) | 에디터의 생성 메뉴에서 SpriteAnimationCollection 에셋을 만들어 선택한다. | [`Create`](../Assets/Scripts/Editor/AnimationCollectionCreator.cs#L12) |
| [ComicDataEditor.cs](../Assets/Scripts/Editor/ComicDataEditor.cs) | ComicData 인스펙터에서 페이지와 컷 영역을 편집한다. ComicPlayer가 저장한 영역을 따라 화면을 움직인다. | [`OnInspectorGUI`](../Assets/Scripts/Editor/ComicDataEditor.cs#L20) · [`DrawPage`](../Assets/Scripts/Editor/ComicDataEditor.cs#L136) · [`ToScreen`](../Assets/Scripts/Editor/ComicDataEditor.cs#L185) · [`Corner`](../Assets/Scripts/Editor/ComicDataEditor.cs#L190) |
| [DataCreatorWindow.cs](../Assets/Scripts/Editor/DataCreatorWindow.cs) | 에디터 메뉴에서 등록된 데이터 종류와 키를 고르면 해당 폴더에 새 에셋을 만든다. | [`Open`](../Assets/Scripts/Editor/DataCreatorWindow.cs#L23) · [`OnEnable`](../Assets/Scripts/Editor/DataCreatorWindow.cs#L28) · [`OnProjectChange`](../Assets/Scripts/Editor/DataCreatorWindow.cs#L34) · [`Refresh`](../Assets/Scripts/Editor/DataCreatorWindow.cs#L40) |
| [DatabaseCreatorWindow.cs](../Assets/Scripts/Editor/DatabaseCreatorWindow.cs) | 에디터에서 데이터 구조를 정의해 C# 파일을 만들거나 기존 클래스에 필드를 추가한다. | [`Create`](../Assets/Scripts/Editor/DatabaseCreatorWindow.cs#L624) · [`AppendFields`](../Assets/Scripts/Editor/DatabaseCreatorWindow.cs#L717) |
| [EnumCreatorWindow.cs](../Assets/Scripts/Editor/EnumCreatorWindow.cs) | 에디터 메뉴에서 열거형을 만들거나 기존 소스 끝에 값을 추가한다. 기존 순서는 에셋에 저장된 숫자와 연결된다. | [`CreateEnum`](../Assets/Scripts/Editor/EnumCreatorWindow.cs#L268) · [`AppendEntries`](../Assets/Scripts/Editor/EnumCreatorWindow.cs#L296) |
| [GameFontSetup.cs](../Assets/Scripts/Editor/GameFontSetup.cs) | 에디터 시작 또는 메뉴 실행 때 폰트 에셋을 준비하고 TextMesh Pro 기본 글꼴을 설정한다. | [`OnEditorLoad`](../Assets/Scripts/Editor/GameFontSetup.cs#L17) · [`Setup`](../Assets/Scripts/Editor/GameFontSetup.cs#L29) |
| [GameFontStaticBaker.cs](../Assets/Scripts/Editor/GameFontStaticBaker.cs) | 에디터 메뉴에서 필요한 글자를 폰트에 미리 구워 실행 중 글꼴 에셋의 변경을 줄인다. | [`Bake`](../Assets/Scripts/Editor/GameFontStaticBaker.cs#L26) |
| [GoogleSheetImporter.cs](../Assets/Scripts/Editor/GoogleSheetImporter.cs) | 에디터 메뉴에서 시트 내용을 읽어 데이터 에셋에 반영하고 입력용 표도 내보낸다. | [`ImportAll`](../Assets/Scripts/Editor/GoogleSheetImporter.cs#L38) · [`ImportRows`](../Assets/Scripts/Editor/GoogleSheetImporter.cs#L255) · [`ParseCsv`](../Assets/Scripts/Editor/GoogleSheetImporter.cs#L862) |
| [GoogleSheetSettings.cs](../Assets/Scripts/Editor/GoogleSheetSettings.cs) | GoogleSheetImporter가 참조하는 시트 연결 설정이다. GetOrCreate로 기존 설정을 찾거나 새로 만든다. | [`GetOrCreate`](../Assets/Scripts/Editor/GoogleSheetSettings.cs#L34) · [`AddOtherSheet`](../Assets/Scripts/Editor/GoogleSheetSettings.cs#L49) |
| [MapDataEditor.cs](../Assets/Scripts/Editor/MapDataEditor.cs) | MapData 인스펙터에서 타일 생성 버튼을 누르면 맵의 칸 데이터를 갱신한다. | [`OnInspectorGUI`](../Assets/Scripts/Editor/MapDataEditor.cs#L11) |
| [SpriteAnimationExtractor.cs](../Assets/Scripts/Editor/SpriteAnimationExtractor.cs) | 에디터 창에서 시트의 그림을 분리하고 애니메이션 에셋을 만든다. | [`CreateAllAssets`](../Assets/Scripts/Editor/SpriteAnimationExtractor.cs#L114) · [`Extract`](../Assets/Scripts/Editor/SpriteAnimationExtractor.cs#L462) |
| [SpriteAnimationPreview.cs](../Assets/Scripts/Editor/SpriteAnimationPreview.cs) | 인스펙터에서 SpriteAnimationData의 현재 프레임을 골라 재생 모습을 미리 그린다. | [`CurrentFrame`](../Assets/Scripts/Editor/SpriteAnimationPreview.cs#L8) · [`Draw`](../Assets/Scripts/Editor/SpriteAnimationPreview.cs#L17) · [`RequiresConstantRepaint`](../Assets/Scripts/Editor/SpriteAnimationPreview.cs#L55) · [`HasPreviewGUI`](../Assets/Scripts/Editor/SpriteAnimationPreview.cs#L56) |
| [SpriteAnimatorEditor.cs](../Assets/Scripts/Editor/SpriteAnimatorEditor.cs) | SpriteAnimator 인스펙터에서 애니메이션을 미리 재생한다. 씬 저장이나 창 종료 때 미리보기를 정리한다. | [`OnInspectorGUI`](../Assets/Scripts/Editor/SpriteAnimatorEditor.cs#L25) · [`CollectAnimations`](../Assets/Scripts/Editor/SpriteAnimatorEditor.cs#L78) · [`StartPreview`](../Assets/Scripts/Editor/SpriteAnimatorEditor.cs#L111) · [`StopPreview`](../Assets/Scripts/Editor/SpriteAnimatorEditor.cs#L126) |
| [TestPanel.cs](../Assets/Scripts/UI/TestPanel.cs) | 테스트 창의 탭을 그리고 Battle과 GameSession에 조작을 요청한다. 구슬, 강화, 아이템과 초기화는 실제 저장에 반영된다. | [`OnGUI`](../Assets/Scripts/UI/TestPanel.cs#L57) · [`BattleTab`](../Assets/Scripts/UI/TestPanel.cs#L480) · [`SetUpgrade`](../Assets/Scripts/UI/TestPanel.cs#L193) |
| [TestPanelPlan.cs](../Assets/Scripts/UI/TestPanelPlan.cs) | TestPanel의 나머지 탭과 단축키를 맡는다. 밸런스 설정 묶음은 이번 실행 중 메모리에 보관한다. | [`Update`](../Assets/Scripts/UI/TestPanelPlan.cs#L625) · [`SituationTab`](../Assets/Scripts/UI/TestPanelPlan.cs#L491) · [`SavePreset`](../Assets/Scripts/UI/TestPanelPlan.cs#L829) · [`LoadPreset`](../Assets/Scripts/UI/TestPanelPlan.cs#L847) |

## 생성 도구 형식으로 남겨 둔 정의

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [EnemySkillEffectType.cs](../Assets/Scripts/Common/Enums/EnemySkillEffectType.cs) | EnemySkillData의 효과 종류다. 현재 선언된 값은 None이다. | — |
| [WeaponEffectType.cs](../Assets/Scripts/Common/Enums/WeaponEffectType.cs) | PlayerSkills가 무기 효과를 읽을 때 비교하는 종류다. 독 피해와 지속 시간도 각각 구별한다. | — |
| [WeaponType.cs](../Assets/Scripts/Common/Enums/WeaponType.cs) | 검, 창, 총, 마법을 구별한다. Battle.GetWeapon이 이 이름으로 에셋 키를 만든다. | — |
| [WeaponData.cs](../Assets/Scripts/Weapon/WeaponData.cs) | 무기 한 단계의 명중률, 범위, 피해와 효과 목록을 담는다. Battle과 PlayerSkills가 함께 읽는다. | `weaponRD` · `weaponEffects` |
