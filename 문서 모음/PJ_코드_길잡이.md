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

**사과 생기고 없어지는 순서** (BattleObjects, 김은빈)

- 전투 시작: Battle.Awake에서 BattleObjects.Setup 부름. Map.Start가 타일 다 만들고 TilesCreated 알려주면 PlaceInitialApples가 고정 사과 먼저 놓고 랜덤 칸 뽑음
- 창 공격: Battle.AttackPlayer에서 PlayerSkills.ShouldSpawnApple이 true면 BattleObjects.SpawnApple로 사과 추가
- 밟을 때: PlayerEnter에서 사과 먼저 지우고, HP 모자랄 때만 Battle.ObjectHealPlayer 부름. 같은 칸에 장치 있으면 그것도 발동. 적은 사과 안 먹음. 테스트 창에서 지우면 겹친 사과부터 지움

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

- **구매** (김은빈) — `StoreItemUi.Buy → GameSession.TryBuyItem → BeadWallet.TrySpend → SaveItemCount → SaveAndApply`. 개수랑 구슬 같이 저장함
- **장착, 사용** (김은빈) — 준비 화면에서 끌어다 놓으면 `EquipSlotDrop.OnDrop → Inventory.EquipItem`. 전투에선 `BattleItemUi.ClickItem → ItemManager.ItemUse`. 칸 골라야 하는 아이템이면 `BattlePreview.Update → TryUseTarget → Battle.TryApplyItemAt`까지 기다림. 성공하면 `Consume → Inventory.UseItem`으로 하나 줄이고 SlotsChanged로 UI 다시 그림
- **강화** — `EnchantManager.PushEnchant → Upgrade.TryUpgrade → GameSession.SaveUpgradeResult → SaveAndApply`. 해금, 비용과 규칙 검사를 통과해 추첨하면 성공과 실패 모두 비용을 낸다. 성공한 경우에만 단계가 오른다.
- **쓰기** — `SaveManager.Save`가 임시 파일을 쓰고 교체한다. 그 후 `GameSession`이 메모리 값을 바꾸고 필요한 경우 BeadsChanged를 보낸다. 강화 UI는 OnEnable에서 구독하고 OnDisable에서 해제한다.
- **읽기** — 세션에서 `GameSession.Data`를 처음 조회하면 `SaveManager.Load → JsonUtility.FromJson<SaveData>`를 거친다. 파일이 없으면 새 데이터로 시작한다. 손상된 파일을 자동 초기화하는 흐름은 없다. 저장 키는 `beads`, `PlayerMaxHp`, `Moverange`, `upgradeLevels`, `clearedStageIds`, `inventory`와 항목의 `key`, `count`다. 장착 슬롯은 이 목록에 없다.

## 6. 확인한 범위와 직접 관찰할 곳

Unity 6000.3.23f1 배치 모드에서 컴파일과 에디터 검사를 실행했다. 저장 코드는 경로를 Library 아래로 바꾼 별도 사본으로 빈 파일 경로, 잔액과 수량, 강화 단계, 중복 클리어 방지, 재로드를 확인했다. PlayerSkills의 창 전진 조건과 독, 마법 스택 및 Map의 페이즈 전환 여부를 검사했다. 실제 전투를 플레이해 연출과 승패를 확인한 것은 아니다.

- **중단점 연습** — AttackPlayer, ApplyPlayerAttackDamage, EnemyAttackAni의 TakeDamage에 중단점을 놓고 적 좌표와 양쪽 CurrentHp가 언제 바뀌는지 비교한다. 창 전진은 SpearAdvanceAni와 EndTurnAfterAnim에서 playerMoving을 본다.
- **연결** — 보관 폴더를 제외한 씬 10개와 프리팹 3개에서 누락된 스크립트는 0개다. 버튼 호출 58건의 대상과 함수 이름을 검사했다. 현재 전투는 비활성 구형 방향 버튼을 제거하고 마우스 입력을 사용한다.
- **주의** — ClearManager.ShowInfo는 텍스트 참조가 비면 표시 중 오류가 날 수 있다. 현재 stg_CLR의 네 참조는 연결돼 있다. F1 테스트 창의 구슬, 강화, 초기화는 실제 저장을 바꾼다. 테스트용 기술 고정은 적이 이동하지 못할 때 전체 기술을 사용하는 예외가 있다.
- **파일 표** — 현재 Assets 안의 C# 파일 104개를 정리했다. 기존 파일 23개는 [필요없음](../필요없음/README.md)에 원래 경로별로 보관했다.

## 7. 반복 작업 줄인 곳 (김은빈 코드)

- BattlePreview: 마우스 방향 한 번만 구하고 공격 칸 순서대로 돌림. 색 되돌릴 때는 칠했던 칸(paintedTiles)만 봄. 데미지 숫자는 Battle.ShowFloatText가 띄움 (Tile 프리팹 빈 글자는 없앰)
- EnemyAi.DistanceMove: BFS 할 때 찾은 칸을 목록 뒤에 붙이고 앞에서부터 읽음 (큐 따로 안 씀). 판 크기 같으면 배열 다시 안 만듦
- ItemManager.TargetingChanged: 칸 고르기 시작하거나 취소할 때 BattleItemUi.RefreshGuide 부름. 아이콘 회색은 ItemHoverTint가 마우스 올리고 뺄 때 바꿈
- TestPanel은 씬 바뀔 때만 Battle 찾음. ItemHoverAuto는 버튼 목록 한 번만 찾아서 같이 씀
- 에디터에서 원래 코드랑 비교: 적 이동 240번, 무기 4개 공격 방향이랑 칸 순서 400번 다 같았음. 아이템 칸 고르기, 바꾸기, 다시 눌러서 취소도 확인함. 실제 플레이 시간이랑 메모리는 안 재봄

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

## 9. 12/17 김은빈 코드 정리

장채호 정리(cfcea1a) 다음에 김은빈이 짠 스크립트만 한 번 더 정리함. 장채호 스크립트는 안 건드림 (이름 바뀐 것만 같이 바꿈)

**이름 바꾼 것** (이름이 비슷해서 헷갈렸던 거)

| 전 이름 | 바뀐 이름 | 하는 일 |
|---|---|---|
| GameSound | SfxPlayer | 효과음 (`SfxPlayer.Play("이름")`) |
| GameSound.volume | SfxPlayer.sfxVolume | 효과음 크기 |
| BgmPlayer.volume | BgmPlayer.bgmVolume | 배경음 크기 |
| BgmPlayer.Play / PlayByName | BgmPlayer.PlayBgm / PlayBgmByName | 배경음 틀기 |
| ItemTooltip | HoverTooltip | 마우스 옆 설명 창 (아이템, 오브젝트, 캐릭터 다 씀) |
| ItemTooltip.ShowText | HoverTooltip.ShowObject | 아이템 말고 다른 거 설명 띄울 때 |
| ItemHover | ItemHoverTint | 아이템에 마우스 올리면 회색으로 + 툴팁 |

- 넷 다 씬, 프리팹에 안 붙어 있고 코드로만 불러서 인스펙터 값 안 날아감
- 설정창 소리 크기 저장 이름(SfxVolume, BgmVolume)은 그대로라 저장된 값도 그대로

**문법 정리**

- `?.`, `??`, `var`, 삼항 연산자(`? :`), 람다(`=>`로 만드는 함수), `readonly` → if, for, foreach로 풀어 씀
- if, for 밑에 한 줄만 있어도 중괄호 다 붙임
- Sort 할 때 람다 대신 비교 함수 따로 만듦 (예: ShopLockedHide.CompareSlot, TestPanel.CompareSkill)
- 슬라이더 퍼센트 글자는 SliderPercent 컴포넌트로 뺌 (SoundSettingsUi.cs 맨 밑)
- 에디터 툴(GoogleSheetImporter, DatabaseCreatorWindow 등)은 `var`, `?.`, `??`만 고침. LINQ랑 람다는 에디터 창 그리는 데 많이 써서 남겨둠
- 파일 맨 위 설명 주석은 한 줄로 짧게 바꿈 (아래 표 설명도 같은 거)

**확인한 것**

- Unity 6000.3.23f1 배치 모드 컴파일: 에러, 경고 0
- 윈도우 빌드 성공 → build.zip (Build 폴더)
- 실제로 플레이해서 전투 다 해본 건 아님

## 전투와 공통 데이터

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [Battle.cs](../Assets/Scripts/Battle/Battle.cs) | 전투의 진행을 맡는다. BattlePreview가 행동을 확정하면 적의 대응을 요청하고, 연출이 끝나면 승패를 확인한다. | [`Awake`](../Assets/Scripts/Battle/Battle.cs#L75) · [`Start`](../Assets/Scripts/Battle/Battle.cs#L103) · [`AttackPlayer`](../Assets/Scripts/Battle/Battle.cs#L243) · [`MovePlayer`](../Assets/Scripts/Battle/Battle.cs#L384) · [`EndTurn`](../Assets/Scripts/Battle/Battle.cs#L816) · [`GoClear`](../Assets/Scripts/Battle/Battle.cs#L832) |
| [BattleObjects.cs](../Assets/Scripts/Battle/BattleObjects.cs) | 판 위 오브젝트 (사과, 장치) 놓기, 발동, 지우기. 이동하면 Battle이 PlayerEnter / EnemyEnter 부름 | [`PlaceInitialApples`](../Assets/Scripts/Battle/BattleObjects.cs#L76) · [`SpawnApple`](../Assets/Scripts/Battle/BattleObjects.cs#L141) · [`TryPlaceTrap`](../Assets/Scripts/Battle/BattleObjects.cs#L186) · [`TriggerTrap`](../Assets/Scripts/Battle/BattleObjects.cs#L217) · [`PlayerEnter`](../Assets/Scripts/Battle/BattleObjects.cs#L517) · [`EnemyEnter`](../Assets/Scripts/Battle/BattleObjects.cs#L568) · [`HitTiles`](../Assets/Scripts/Battle/BattleObjects.cs#L700) · [`TickTurn`](../Assets/Scripts/Battle/BattleObjects.cs#L676) · [`TryGetObjectInfo`](../Assets/Scripts/Battle/BattleObjects.cs#L946) |
| [BattlePreview.cs](../Assets/Scripts/Battle/BattlePreview.cs) | 마우스 올린 칸 보고 이동 / 공격 범위 미리보기. 누르면 Battle.AttackPlayer나 MovePlayer로 넘김 | [`Update`](../Assets/Scripts/Battle/BattlePreview.cs#L90) · [`PlayerAttackPreview`](../Assets/Scripts/Battle/BattlePreview.cs#L233) · [`CanMoveTo`](../Assets/Scripts/Battle/BattlePreview.cs#L312) |
| [PlayerSkills.cs](../Assets/Scripts/Battle/PlayerSkills.cs) | Battle이 공격할 때 무기 효과를 읽고, 전투 중 쌓이는 마법 스택과 독의 남은 턴을 관리한다. | [`ShouldAdvance`](../Assets/Scripts/Battle/PlayerSkills.cs#L44) · [`RecordAttack`](../Assets/Scripts/Battle/PlayerSkills.cs#L83) · [`TickPoison`](../Assets/Scripts/Battle/PlayerSkills.cs#L67) |
| [enemy_SAndP.cs](../Assets/Scripts/Battle/enemy_SAndP.cs) | 적의 크기와 위치를 맞춘다. Battle은 적을 움직일 때 GetPositionOnTile로 도착 위치를 구한다. | [`Start`](../Assets/Scripts/Battle/enemy_SAndP.cs#L13) · [`GetPositionOnTile`](../Assets/Scripts/Battle/enemy_SAndP.cs#L23) · [`SetPosition`](../Assets/Scripts/Battle/enemy_SAndP.cs#L20) · [`SetSize`](../Assets/Scripts/Battle/enemy_SAndP.cs#L19) |
| [GameDatabaseAttribute.cs](../Assets/Scripts/Common/GameDatabaseAttribute.cs) | 데이터 클래스 위에 붙이는 표시 (이름, 폴더). 데이터 만들기 창이랑 시트 가져오기가 이걸 보고 찾음 | [`GameDatabaseAttribute`](../Assets/Scripts/Common/GameDatabaseAttribute.cs#L15) |
| [ISheetCell.cs](../Assets/Scripts/Common/ISheetCell.cs) | AttackCell, WeaponEffect처럼 값 여러 개를 시트 한 칸 글자로 바꾸고 읽을 때 쓰는 약속 | `TryParse` · `ToCellText` |
| [Player_SAndP.cs](../Assets/Scripts/Player/Player_SAndP.cs) | 시작 위치와 크기를 맞추고, Battle이 요청한 타일 좌표를 플레이어가 서 있을 화면 위치로 바꾼다. | [`Start`](../Assets/Scripts/Player/Player_SAndP.cs#L38) · [`GetPositionOnTile`](../Assets/Scripts/Player/Player_SAndP.cs#L71) · [`TryMove`](../Assets/Scripts/Player/Player_SAndP.cs#L84) |
| [AttackCell.cs](../Assets/Scripts/Weapon/AttackCell.cs) | 공격 칸 하나: 기준점에서 얼마나 떨어졌는지 + 데미지 | [`Direction`](../Assets/Scripts/Weapon/AttackCell.cs#L18) · [`RotatedOffset`](../Assets/Scripts/Weapon/AttackCell.cs#L30) · [`TryParse`](../Assets/Scripts/Weapon/AttackCell.cs#L49) · [`ToCellText`](../Assets/Scripts/Weapon/AttackCell.cs#L65) |
| [WeaponDatabase.cs](../Assets/Scripts/Weapon/WeaponDatabase.cs) | 무기 목록. 종류랑 강화 단계로 무기 찾음 | [`Get`](../Assets/Scripts/Weapon/WeaponDatabase.cs#L35) |
| [WeaponEffect.cs](../Assets/Scripts/Weapon/WeaponEffect.cs) | 무기 효과 하나: 종류 + 숫자 (PlayerSkills가 읽음) | [`TryParse`](../Assets/Scripts/Weapon/WeaponEffect.cs#L17) · [`ToCellText`](../Assets/Scripts/Weapon/WeaponEffect.cs#L44) · [`Label`](../Assets/Scripts/Weapon/WeaponEffect.cs#L50) |

## 적과 캐릭터

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [CharacterData.cs](../Assets/Scripts/Character/CharacterData.cs) | 캐릭터 능력치와 스킬 표시 정보를 담는다. 전투 초기화와 적 행동 선택에 사용한다. | [`GetSkillPresentationOrder`](../Assets/Scripts/Character/CharacterData.cs#L44) · [`GetSkillPresentation`](../Assets/Scripts/Character/CharacterData.cs#L58) |
| [CharacterDatabase.cs](../Assets/Scripts/Character/CharacterDatabase.cs) | 캐릭터 데이터 이름으로 찾기 (전투 시작할 때 씀) | [`Get`](../Assets/Scripts/Character/CharacterDatabase.cs#L42) |
| [EnemyAi.cs](../Assets/Scripts/Enemy/EnemyAi.cs) | 적 행동 정하기: 목표 칸 보고 공격할지 이동할지 고름. 실제로 움직이고 때리는 건 Battle이 함 | [`Active`](../Assets/Scripts/Enemy/EnemyAi.cs#L84) · [`FindAbleSkill`](../Assets/Scripts/Enemy/EnemyAi.cs#L95) · [`DistanceMove`](../Assets/Scripts/Enemy/EnemyAi.cs#L225) · [`ChooseSkillByWeight`](../Assets/Scripts/Enemy/EnemyAi.cs#L302) |
| [EnemySkillData.cs](../Assets/Scripts/Enemy/EnemySkill/EnemySkillData.cs) | 적 스킬 하나: 범위 + 칸마다 데미지 (EnemyAi가 범위 보고, Battle이 데미지 넣음) | `skillRD` · `ATP` |
| [EnemySkillDatabase.cs](../Assets/Scripts/Enemy/EnemySkill/EnemySkillDatabase.cs) | 적 스킬 목록. OfOwner(적)로 그 적 스킬만 가져옴 | [`Get`](../Assets/Scripts/Enemy/EnemySkill/EnemySkillDatabase.cs#L36) · [`OfOwner`](../Assets/Scripts/Enemy/EnemySkill/EnemySkillDatabase.cs#L59) |

## 맵과 아이템

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [ItemData.cs](../Assets/Scripts/Item/Data/ItemData.cs) | 아이템 하나: 가격, 효과, 칸 골라야 하는지 등 | `NeedsTile` · `price` |
| [ItemDatabase.cs](../Assets/Scripts/Item/Data/ItemDatabase.cs) | 아이템 데이터 이름으로 찾기 (ItemManager가 장착 칸 아이템 찾을 때 씀) | [`Get`](../Assets/Scripts/Item/Data/ItemDatabase.cs#L39) · [`FindByIcon`](../Assets/Scripts/Item/Data/ItemDatabase.cs#L53) · [`Unlocked`](../Assets/Scripts/Item/Data/ItemDatabase.cs#L76) |
| [Inventory.cs](../Assets/Scripts/Item/Inventory.cs) | 장착 칸 + 가진 개수 확인 (개수 바꾸는 건 GameSession) | [`EquipItem`](../Assets/Scripts/Item/Inventory.cs#L33) · [`DequipItem`](../Assets/Scripts/Item/Inventory.cs#L58) · [`UseItem`](../Assets/Scripts/Item/Inventory.cs#L66) |
| [ItemManager.cs](../Assets/Scripts/Item/ItemManager.cs) | 전투에서 아이템 쓰기 (BattleItemUi에서 누른 칸). 쓰면 Inventory에서 하나 줄임 | [`ItemUse`](../Assets/Scripts/Item/ItemManager.cs#L79) · [`TryUseTarget`](../Assets/Scripts/Item/ItemManager.cs#L141) · [`Consume`](../Assets/Scripts/Item/ItemManager.cs#L122) |
| [Map.cs](../Assets/Scripts/Map/Map.cs) | GoToSTG에서 선택한 맵을 받아 전투판을 만든다. Battle과 EnemyAi가 이곳의 좌표와 이동 가능 여부를 조회한다. | [`Awake`](../Assets/Scripts/Map/Map.cs#L111) · [`TryChooseStartTile`](../Assets/Scripts/Map/Map.cs#L217) · [`Start`](../Assets/Scripts/Map/Map.cs#L200) · [`SetPlayerTile`](../Assets/Scripts/Map/Map.cs#L182) · [`SetEnemyTile`](../Assets/Scripts/Map/Map.cs#L185) · [`TryAdvanceEnemyPhase`](../Assets/Scripts/Map/Map.cs#L66) |
| [MapData.cs](../Assets/Scripts/Map/MapData.cs) | Map이 읽는 전투판 설정이다. 에디터에서 GenerateTiles로 칸 데이터를 준비한다. | [`GenerateTiles`](../Assets/Scripts/Map/MapData.cs#L62) |
| [MapObjectData.cs](../Assets/Scripts/Map/MapObjectData.cs) | BattleObjects가 배치하고 발동시키는 오브젝트의 종류별 설정이다. 피해량이나 지속 시간은 이 에셋에서 조정한다. | `objectType` · `supplyRewards` |
| [TileData.cs](../Assets/Scripts/Map/TileData.cs) | Map이 관리하는 한 칸의 좌표와 점유 상태다. BattlePreview와 EnemyAi가 이동 후보를 검사할 때 읽는다. | `Visitable` · `CanEnemyGo` · `OnPlayer` |

## 능력치와 저장, 강화

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [EnchantManager.cs](../Assets/Scripts/Forge/EnchantManager.cs) | 강화 화면에서 선택한 항목의 비용과 효과를 표시하고, 강화 버튼을 누르면 Upgrade에 처리를 요청한다. | [`SelectUpgrade`](../Assets/Scripts/Forge/EnchantManager.cs#L81) · [`PushEnchant`](../Assets/Scripts/Forge/EnchantManager.cs#L207) |
| [Upgrade.cs](../Assets/Scripts/Forge/Upgrade.cs) | EnchantManager가 요청한 강화를 검사한다. 조건이 맞으면 GameSession에 새 레벨과 잔액을 넘긴다. | [`TryUpgrade`](../Assets/Scripts/Forge/Upgrade.cs#L106) · [`GetRules`](../Assets/Scripts/Forge/Upgrade.cs#L194) |
| [CharacterStats.cs](../Assets/Scripts/Save/CharacterStats.cs) | Battle이 피해와 회복을 적용할 때 쓰는 공통 전투 상태다. 턴이 끝나면 아이템 효과의 남은 시간을 줄인다. | [`TakeDamage`](../Assets/Scripts/Save/CharacterStats.cs#L43) · [`Heal`](../Assets/Scripts/Save/CharacterStats.cs#L53) · [`TickItemBuffs`](../Assets/Scripts/Save/CharacterStats.cs#L107) |
| [GameSession.cs](../Assets/Scripts/Save/GameSession.cs) | 현재 플레이의 저장 내용을 보관한다. 상점과 강화 화면, 전투 결과가 이곳을 통해 SaveManager에 변경을 맡긴다. | [`CanBuyItem`](../Assets/Scripts/Save/GameSession.cs#L65) · [`TryBuyItem`](../Assets/Scripts/Save/GameSession.cs#L69) · [`SaveUpgradeResult`](../Assets/Scripts/Save/GameSession.cs#L128) · [`RecordStageClear`](../Assets/Scripts/Save/GameSession.cs#L193) · [`SaveAndApply`](../Assets/Scripts/Save/GameSession.cs#L99) |
| [SaveManager.cs](../Assets/Scripts/Save/SaveManager.cs) | GameSession이 사용하는 save.json을 읽고 쓴다. SaveData와 SavedItem의 필드 이름은 JSON의 키로 쓰인다. | [`Load`](../Assets/Scripts/Save/SaveManager.cs#L36) · [`Save`](../Assets/Scripts/Save/SaveManager.cs#L60) |
| [BeadWallet.cs](../Assets/Scripts/Shop/BeadWallet.cs) | GameSession이 구슬을 더하거나 지불할 때 잔액을 계산한다. 저장은 호출한 쪽에서 처리한다. | [`BeadWallet`](../Assets/Scripts/Shop/BeadWallet.cs#L6) · [`Add`](../Assets/Scripts/Shop/BeadWallet.cs#L18) · [`TrySpend`](../Assets/Scripts/Shop/BeadWallet.cs#L27) |

## 화면과 연출

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [SpriteAnimationCollection.cs](../Assets/Scripts/Animation/SpriteAnimationCollection.cs) | 상태 이름(Idle, WalkingOn 등)으로 애니메이션 찾아줌. 그림 묶음 바뀌면 목록 다시 만듦 | [`OnEnable`](../Assets/Scripts/Animation/SpriteAnimationCollection.cs#L38) · [`OnValidate`](../Assets/Scripts/Animation/SpriteAnimationCollection.cs#L43) · [`Get`](../Assets/Scripts/Animation/SpriteAnimationCollection.cs#L48) |
| [SpriteAnimationData.cs](../Assets/Scripts/Animation/SpriteAnimationData.cs) | 애니메이션 하나: 그림들 + 초당 몇 장 + 반복할지 | `sprites` · `framesPerSecond` |
| [SpriteAnimator.cs](../Assets/Scripts/Animation/SpriteAnimator.cs) | SetState("이름")로 애니메이션 고르면 Update에서 시간 지날 때마다 다음 그림으로 바꿈 | [`SetState`](../Assets/Scripts/Animation/SpriteAnimator.cs#L40) · [`Play`](../Assets/Scripts/Animation/SpriteAnimator.cs#L85) · [`Update`](../Assets/Scripts/Animation/SpriteAnimator.cs#L110) |
| [BattleJuice.cs](../Assets/Scripts/Battle/BattleJuice.cs) | 손맛 연출: 맞을 때 화면 흔들림, 번쩍임, 먼지 같은 거 (HP 깎는 건 Battle) | [`Setup`](../Assets/Scripts/Battle/BattleJuice.cs#L47) · [`Hit`](../Assets/Scripts/Battle/BattleJuice.cs#L57) · [`HitStop`](../Assets/Scripts/Battle/BattleJuice.cs#L63) · [`DefeatAni`](../Assets/Scripts/Battle/BattleJuice.cs#L418) |
| [BattlePortraits.cs](../Assets/Scripts/Battle/BattlePortraits.cs) | Battle이 연결한 얼굴 아이콘을 피격과 상태 변화에 맞춰 갱신한다. 마우스가 가리키는 캐릭터도 찾는다. | [`LateUpdate`](../Assets/Scripts/Battle/BattlePortraits.cs#L34) · [`Setup`](../Assets/Scripts/Battle/BattlePortraits.cs#L68) · [`TryGetHoveredCharacter`](../Assets/Scripts/Battle/BattlePortraits.cs#L85) · [`HitsCharacter`](../Assets/Scripts/Battle/BattlePortraits.cs#L123) |
| [BattleShow.cs](../Assets/Scripts/Battle/BattleShow.cs) | 공격 범위에 무기 이펙트 띄움. 플레이어 연출 끝나면 Battle.FinishAnim 부름 | [`effectOn`](../Assets/Scripts/Battle/BattleShow.cs#L51) · [`WeaponeffectOn`](../Assets/Scripts/Battle/BattleShow.cs#L194) · [`EnemyEffectOn`](../Assets/Scripts/Battle/BattleShow.cs#L294) |
| [BattleTileFx.cs](../Assets/Scripts/Battle/BattleTileFx.cs) | 전투 시작할 때 Battle이 붙임. 마우스 올린 칸이랑 클릭한 칸 테두리 표시 | [`Setup`](../Assets/Scripts/Battle/BattleTileFx.cs#L21) · [`Update`](../Assets/Scripts/Battle/BattleTileFx.cs#L37) · [`IsPlayerChoosing`](../Assets/Scripts/Battle/BattleTileFx.cs#L90) · [`TryMouseTile`](../Assets/Scripts/Battle/BattleTileFx.cs#L107) |
| [JuiceBreath.cs](../Assets/Scripts/Battle/JuiceBreath.cs) | 플레이어 그림에 붙음. 숨쉬는 것처럼 크기 살짝 바꿈 (LateUpdate) | [`Squash`](../Assets/Scripts/Battle/JuiceBreath.cs#L16) · [`LateUpdate`](../Assets/Scripts/Battle/JuiceBreath.cs#L21) |
| [BgmPlayer.cs](../Assets/Scripts/Common/BgmPlayer.cs) | 배경음: 씬 바뀌면 그 씬 곡 틀고, 전투에선 스테이지 곡 틂 | [`Begin`](../Assets/Scripts/Common/BgmPlayer.cs#L28) · [`OnSceneLoaded`](../Assets/Scripts/Common/BgmPlayer.cs#L38) · [`PlayFor`](../Assets/Scripts/Common/BgmPlayer.cs#L35) · [`PlayByName`](../Assets/Scripts/Common/BgmPlayer.cs#L60) |
| [GameFont.cs](../Assets/Scripts/Common/GameFont.cs) | 씬 열릴 때마다 글자 폰트 바꿈 (폰트 경로는 에디터 툴도 씀) | [`Init`](../Assets/Scripts/Common/GameFont.cs#L63) · [`OnSceneLoaded`](../Assets/Scripts/Common/GameFont.cs#L69) |
| [SfxPlayer.cs](../Assets/Scripts/Common/SfxPlayer.cs) | 효과음: SfxPlayer.Play("이름")로 틂. 씬 바뀌면 버튼 클릭 소리도 붙임 | [`Play`](../Assets/Scripts/Common/SfxPlayer.cs#L53) · [`AddClickSounds`](../Assets/Scripts/Common/SfxPlayer.cs#L258) |
| [JuiceSettings.cs](../Assets/Scripts/Common/JuiceSettings.cs) | 손맛 연출 숫자 모음 (흔들림 세기, 히트스톱 시간 등). 테스트 창에서 바꾸거나 기본값으로 돌림 | [`JuiceSettings`](../Assets/Scripts/Common/JuiceSettings.cs#L8) · [`Fields`](../Assets/Scripts/Common/JuiceSettings.cs#L49) · [`ResetAll`](../Assets/Scripts/Common/JuiceSettings.cs#L46) · [`ToText`](../Assets/Scripts/Common/JuiceSettings.cs#L85) |
| [BattleItemUi.cs](../Assets/Scripts/UI/BattleItemUi.cs) | 전투 슬롯 클릭을 ItemManager에 넘긴다. SlotsChanged 이벤트가 오면 사용 가능한 슬롯을 다시 표시한다. | [`ClickItem`](../Assets/Scripts/UI/BattleItemUi.cs#L71) · [`RefreshSlots`](../Assets/Scripts/UI/BattleItemUi.cs#L24) |
| [ButtonJuice.cs](../Assets/Scripts/UI/ButtonJuice.cs) | 버튼 손맛: 마우스 올리면 커지고 누르면 기울어짐 (꺼지면 원래대로) | [`Awake`](../Assets/Scripts/UI/ButtonJuice.cs#L21) · [`OnDisable`](../Assets/Scripts/UI/ButtonJuice.cs#L34) · [`OnPointerEnter`](../Assets/Scripts/UI/ButtonJuice.cs#L51) · [`OnPointerExit`](../Assets/Scripts/UI/ButtonJuice.cs#L66) |
| [ClearData.cs](../Assets/Scripts/UI/ClearData.cs) | 스테이지별 보상과 해금 설정을 담는다. Battle이 남긴 이번 전투 결과는 ClearManager가 읽는다. | [`GetUpgradeLevelCap`](../Assets/Scripts/UI/ClearData.cs#L36) · [`Record`](../Assets/Scripts/UI/ClearData.cs#L53) |
| [ClearManager.cs](../Assets/Scripts/UI/ClearManager.cs) | 결과 화면이 열리면 Battle이 넘긴 결과를 받아 구슬을 지급하고 해금 정보를 표시한다. | [`SetPendingResult`](../Assets/Scripts/UI/ClearManager.cs#L32) · [`OnEnable`](../Assets/Scripts/UI/ClearManager.cs#L34) · [`StageClear`](../Assets/Scripts/UI/ClearManager.cs#L45) · [`ShowInfo`](../Assets/Scripts/UI/ClearManager.cs#L46) |
| [ComicData.cs](../Assets/Scripts/UI/Comic/ComicData.cs) | 만화 데이터: 페이지 + 컷 (컷 영역은 ComicDataEditor에서 정함) | `pages` · `cuts` |
| [ComicPlayer.cs](../Assets/Scripts/UI/Comic/ComicPlayer.cs) | 만화 틀기. 다 보면 정해둔 씬으로 감 (봤던 만화는 건너뜀) | [`Play`](../Assets/Scripts/UI/Comic/ComicPlayer.cs#L51) · [`Start`](../Assets/Scripts/UI/Comic/ComicPlayer.cs#L88) · [`NextCut`](../Assets/Scripts/UI/Comic/ComicPlayer.cs#L247) · [`Finish`](../Assets/Scripts/UI/Comic/ComicPlayer.cs#L373) |
| [CreditRoll.cs](../Assets/Scripts/UI/CreditRoll.cs) | 크레딧 올라가는 화면. 끝나면 정해둔 씬으로 돌아감 | [`Play`](../Assets/Scripts/UI/CreditRoll.cs#L61) · [`SetNext`](../Assets/Scripts/UI/CreditRoll.cs#L67) · [`Finish`](../Assets/Scripts/UI/CreditRoll.cs#L303) |
| [DragIMG.cs](../Assets/Scripts/UI/DragIMG.cs) | 스테이지 그림을 끌어 목표에 놓으면 GoToSTG에 선택 번호를 전달하고 UI_tojo의 표시를 바꾼다. | [`OnEndDrag`](../Assets/Scripts/UI/DragIMG.cs#L82) · [`OnPlacedTarget`](../Assets/Scripts/UI/DragIMG.cs#L91) |
| [EquipSlotDrop.cs](../Assets/Scripts/UI/EquipSlotDrop.cs) | 장착 칸: 아이템 끌어다 놓으면(OnDrop) 장착, 누르면 해제 | [`Start`](../Assets/Scripts/UI/EquipSlotDrop.cs#L15) · [`OnDrop`](../Assets/Scripts/UI/EquipSlotDrop.cs#L23) · [`Unequip`](../Assets/Scripts/UI/EquipSlotDrop.cs#L67) · [`ShowSlot`](../Assets/Scripts/UI/EquipSlotDrop.cs#L20) |
| [Floaty.cs](../Assets/Scripts/UI/Floaty.cs) | 타이틀 종이 둥둥 떠다니게 (UiJuice가 붙임) | [`Start`](../Assets/Scripts/UI/Floaty.cs#L18) · [`Update`](../Assets/Scripts/UI/Floaty.cs#L30) |
| [FollowPlayerUI.cs](../Assets/Scripts/UI/FollowPlayerUI.cs) | 플레이어가 움직인 다음 LateUpdate에서 플레이어 위치에 맞게 UI 패널을 옮긴다. | [`Awake`](../Assets/Scripts/UI/FollowPlayerUI.cs#L13) · [`LateUpdate`](../Assets/Scripts/UI/FollowPlayerUI.cs#L19) |
| [GoToSTG.cs](../Assets/Scripts/UI/GoToSTG.cs) | 준비 화면에서 입장 조건을 확인하고 선택한 MapData를 다음 전투의 Map.Awake에 넘긴다. | [`SelectStage`](../Assets/Scripts/UI/GoToSTG.cs#L57) · [`PushGo`](../Assets/Scripts/UI/GoToSTG.cs#L63) · [`TakePendingMap`](../Assets/Scripts/UI/GoToSTG.cs#L40) |
| [HpFlowers.cs](../Assets/Scripts/UI/HpFlowers.cs) | HP를 꽃잎 개수로 보여줌. 깎일 때, 얼마 안 남았을 때 연출도 여기서 | [`Create`](../Assets/Scripts/UI/HpFlowers.cs#L29) · [`Show`](../Assets/Scripts/UI/HpFlowers.cs#L58) · [`SetBlink`](../Assets/Scripts/UI/HpFlowers.cs#L139) · [`Update`](../Assets/Scripts/UI/HpFlowers.cs#L144) |
| [InfoHellper.cs](../Assets/Scripts/UI/InfoHellper.cs) | 펼치기와 접기 버튼이 호출되면 안내 이미지와 버튼 표시를 전환한다. | [`PushSpread`](../Assets/Scripts/UI/InfoHellper.cs#L12) · [`Pushfolded`](../Assets/Scripts/UI/InfoHellper.cs#L13) · [`SetExpanded`](../Assets/Scripts/UI/InfoHellper.cs#L15) |
| [ItemHoverTint.cs](../Assets/Scripts/UI/ItemHoverTint.cs) | 아이템에 마우스 올리면 회색으로 + 툴팁(HoverTooltip) 띄움, 빼면 원래대로 | [`CaptureInitialColor`](../Assets/Scripts/UI/ItemHoverTint.cs#L22) · [`Awake`](../Assets/Scripts/UI/ItemHoverTint.cs#L28) · [`OnPointerEnter`](../Assets/Scripts/UI/ItemHoverTint.cs#L36) · [`OnPointerExit`](../Assets/Scripts/UI/ItemHoverTint.cs#L64) |
| [ItemHoverAuto.cs](../Assets/Scripts/UI/ItemHoverAuto.cs) | 씬 열릴 때마다 아이템 그림 찾아서 ItemHoverTint 붙임 | [`Start`](../Assets/Scripts/UI/ItemHoverAuto.cs#L13) · [`OnSceneLoaded`](../Assets/Scripts/UI/ItemHoverAuto.cs#L20) · [`AttachAll`](../Assets/Scripts/UI/ItemHoverAuto.cs#L17) · [`CoverButton`](../Assets/Scripts/UI/ItemHoverAuto.cs#L105) |
| [HoverTooltip.cs](../Assets/Scripts/UI/HoverTooltip.cs) | 마우스 옆에 뜨는 설명 창 (아이템, 오브젝트, 캐릭터 다 이거 씀). 마우스 따라다님 | [`Show`](../Assets/Scripts/UI/HoverTooltip.cs#L28) · [`ShowText`](../Assets/Scripts/UI/HoverTooltip.cs#L55) · [`Hide`](../Assets/Scripts/UI/HoverTooltip.cs#L74) · [`Make`](../Assets/Scripts/UI/HoverTooltip.cs#L37) |
| [PaperJuice.cs](../Assets/Scripts/UI/PaperJuice.cs) | 종이 떨어지기, 흔들리기 같은 UI 연출 (코루틴, 끝나면 원래대로) | [`Save`](../Assets/Scripts/UI/PaperJuice.cs#L16) · [`GoBack`](../Assets/Scripts/UI/PaperJuice.cs#L27) · [`OnDisable`](../Assets/Scripts/UI/PaperJuice.cs#L34) · [`Begin`](../Assets/Scripts/UI/PaperJuice.cs#L44) |
| [PhaseTwoBanner.cs](../Assets/Scripts/UI/PhaseTwoBanner.cs) | Battle이 다음 페이즈를 시작할 때 Play를 호출해 전환 안내를 보여 준다. | [`Play`](../Assets/Scripts/UI/PhaseTwoBanner.cs#L14) |
| [PhotoCornerFit.cs](../Assets/Scripts/UI/PhotoCornerFit.cs) | 씬 열릴 때 사진 모서리 장식을 아이템 그림 크기에 맞춤 | [`Begin`](../Assets/Scripts/UI/PhotoCornerFit.cs#L30) · [`OnSceneLoaded`](../Assets/Scripts/UI/PhotoCornerFit.cs#L37) · [`FitAll`](../Assets/Scripts/UI/PhotoCornerFit.cs#L34) · [`MakeCorner`](../Assets/Scripts/UI/PhotoCornerFit.cs#L102) |
| [RandomImage.cs](../Assets/Scripts/UI/RandomImage.cs) | Start에서 후보 목록 중 하나를 골라 같은 오브젝트의 Image에 표시한다. | [`Start`](../Assets/Scripts/UI/RandomImage.cs#L11) · [`ShowRandomImage`](../Assets/Scripts/UI/RandomImage.cs#L14) |
| [ReadyItemDrag.cs](../Assets/Scripts/UI/ReadyItemDrag.cs) | 준비 화면 아이템 끌기 (놓는 건 EquipSlotDrop이 함) | [`Awake`](../Assets/Scripts/UI/ReadyItemDrag.cs#L21) · [`OnBeginDrag`](../Assets/Scripts/UI/ReadyItemDrag.cs#L31) · [`OnDrag`](../Assets/Scripts/UI/ReadyItemDrag.cs#L58) · [`OnEndDrag`](../Assets/Scripts/UI/ReadyItemDrag.cs#L74) |
| [ReadyItemUI.cs](../Assets/Scripts/UI/ReadyItemUI.cs) | 준비 화면: 가진 아이템 보여주고 순서 정리 | [`CheakInventory`](../Assets/Scripts/UI/ReadyItemUI.cs#L16) · [`SortSlots`](../Assets/Scripts/UI/ReadyItemUI.cs#L35) |
| [SettingsButtonRaycastFilter.cs](../Assets/Scripts/UI/SettingsButtonRaycastFilter.cs) | Unity가 클릭 대상을 찾을 때 우선 버튼과 설정 창의 상태를 보고 클릭을 통과시킬지 정한다. | [`IsRaycastLocationValid`](../Assets/Scripts/UI/SettingsButtonRaycastFilter.cs#L11) |
| [ShopBeadUi.cs](../Assets/Scripts/UI/ShopBeadUi.cs) | 상점 구슬 숫자. 바뀌면 숫자가 올라가거나 내려가면서 맞춰짐 | [`Update`](../Assets/Scripts/UI/ShopBeadUi.cs#L14) |
| [ShopBookLayout.cs](../Assets/Scripts/UI/ShopBookLayout.cs) | 상점 상품이랑 버튼을 책 모양에 맞게 놓음 (Apply) | [`ButtonText`](../Assets/Scripts/UI/ShopBookLayout.cs#L133) · [`SetTilt`](../Assets/Scripts/UI/ShopBookLayout.cs#L83) · [`Place`](../Assets/Scripts/UI/ShopBookLayout.cs#L88) · [`Text`](../Assets/Scripts/UI/ShopBookLayout.cs#L93) |
| [ShopLockedHide.cs](../Assets/Scripts/UI/ShopLockedHide.cs) | 상점에서 아직 안 풀린 상품 숨김 (버튼도 같이) | [`Begin`](../Assets/Scripts/UI/ShopLockedHide.cs#L21) · [`OnSceneLoaded`](../Assets/Scripts/UI/ShopLockedHide.cs#L28) · [`CoverButtons`](../Assets/Scripts/UI/ShopLockedHide.cs#L138) · [`HideLocked`](../Assets/Scripts/UI/ShopLockedHide.cs#L25) |
| [SkillInfoEntry.cs](../Assets/Scripts/UI/SkillInfoEntry.cs) | SkillInfoPanel이 넘긴 기술 한 개의 이름과 피해량, 명중률, 설명과 범위 그림을 표시한다. | `Setup` |
| [SkillInfoPanel.cs](../Assets/Scripts/UI/SkillInfoPanel.cs) | Battle이 전투를 준비하거나 적이 바뀔 때 무기와 적 기술 목록을 SkillInfoEntry로 채운다. | [`ShowPlayerWeapons`](../Assets/Scripts/UI/SkillInfoPanel.cs#L15) · [`ShowEnemySkills`](../Assets/Scripts/UI/SkillInfoPanel.cs#L35) · [`Clear`](../Assets/Scripts/UI/SkillInfoPanel.cs#L17) |
| [SoundSettingsUi.cs](../Assets/Scripts/UI/SoundSettingsUi.cs) | 설정창 소리 크기 슬라이더 (효과음, 배경음). 바꾸면 바로 적용되고 저장됨 | [`OnSceneLoaded`](../Assets/Scripts/UI/SoundSettingsUi.cs#L31) · [`ChangeSfx`](../Assets/Scripts/UI/SoundSettingsUi.cs#L172) · [`ChangeBgm`](../Assets/Scripts/UI/SoundSettingsUi.cs#L179) |
| [Stage_change.cs](../Assets/Scripts/UI/Stage_change.cs) | 타이틀과 전투에서 요청한 목적지로 이동한다. | [`ChangeStageTo`](../Assets/Scripts/UI/Stage_change.cs#L24) · [`ChangeStage`](../Assets/Scripts/UI/Stage_change.cs#L27) |
| [StoreItemUi.cs](../Assets/Scripts/UI/StoreItemUi.cs) | 상점 상품 누르면 설명 보여줌. 사기 버튼 누르면 GameSession으로 삼 | [`ShowDetail`](../Assets/Scripts/UI/StoreItemUi.cs#L43) · [`Buy`](../Assets/Scripts/UI/StoreItemUi.cs#L86) |
| [UI_tojo.cs](../Assets/Scripts/UI/UI_tojo.cs) | 스테이지 선택 버튼과 DragIMG가 요청한 카드와 안내 화면을 열거나 닫는다. | [`UI_tojoda`](../Assets/Scripts/UI/UI_tojo.cs#L24) · [`ShowStage`](../Assets/Scripts/UI/UI_tojo.cs#L32) · [`ShowStageCard`](../Assets/Scripts/UI/UI_tojo.cs#L44) |
| [UiJuice.cs](../Assets/Scripts/UI/UiJuice.cs) | 화면마다 UI 손맛 연출 붙임. 안내 문구(Toast)도 여기서 띄움 | [`OnSceneLoaded`](../Assets/Scripts/UI/UiJuice.cs#L41) · [`Toast`](../Assets/Scripts/UI/UiJuice.cs#L319) · [`Punch`](../Assets/Scripts/UI/UiJuice.cs#L196) |
| [WeaponSkillInfo.cs](../Assets/Scripts/UI/WeaponSkillInfo.cs) | 무기 정보 화면이 켜지면 범위 그림을 갱신한다. 피해량을 표시할 문자열도 만든다. | [`OnEnable`](../Assets/Scripts/UI/WeaponSkillInfo.cs#L14) · [`GetRangeSprite`](../Assets/Scripts/UI/WeaponSkillInfo.cs#L21) · [`RefreshRangeImage`](../Assets/Scripts/UI/WeaponSkillInfo.cs#L16) · [`FormatDamage`](../Assets/Scripts/UI/WeaponSkillInfo.cs#L39) |
| [BattleFloatingText.cs](../Assets/Scripts/Battle/BattleFloatingText.cs) | Battle이 전달한 피해량과 상태 문구를 캐릭터 머리 위에 표시한다. HP와 판정은 변경하지 않는다. | [`Show`](../Assets/Scripts/Battle/BattleFloatingText.cs#L10) |
| [BattleTooltip.cs](../Assets/Scripts/UI/BattleTooltip.cs) | Battle.Start가 연결한 캐릭터와 타일의 상태를 읽어 마우스 아래 설명을 고른다. | [`Setup`](../Assets/Scripts/UI/BattleTooltip.cs#L16) · [`Update`](../Assets/Scripts/UI/BattleTooltip.cs#L52) · [`TryGetCharacterStatusTooltip`](../Assets/Scripts/UI/BattleTooltip.cs#L160) · [`TryTileText`](../Assets/Scripts/UI/BattleTooltip.cs#L106) |
| [MagicButtonView.cs](../Assets/Scripts/UI/MagicButtonView.cs) | Battle이 무기 창을 열 때 현재 마도 스택을 받아 버튼 색과 채움 막대를 그린다. | [`Refresh`](../Assets/Scripts/UI/MagicButtonView.cs#L14) · [`CallsChooseMagic`](../Assets/Scripts/UI/MagicButtonView.cs#L38) · [`UpdateFill`](../Assets/Scripts/UI/MagicButtonView.cs#L34) |
| [ItemIconLayout.cs](../Assets/Scripts/UI/ItemIconLayout.cs) | 상점, 준비 화면, 툴팁에서 아이템 칸을 정렬하고 아이콘을 덮는 버튼과 장식을 찾을 때 쓰는 공통 계산이다. | [`MeasureIcon`](../Assets/Scripts/UI/ItemIconLayout.cs#L12) · [`CoversIcon`](../Assets/Scripts/UI/ItemIconLayout.cs#L20) · [`CompareItems`](../Assets/Scripts/UI/ItemIconLayout.cs#L44) · [`CompareSlots`](../Assets/Scripts/UI/ItemIconLayout.cs#L35) |

## 에디터와 테스트

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [EnchantManagerEditor.cs](../Assets/Editor/EnchantManagerEditor.cs) | 플레이 중 EnchantManager 인스펙터에 강화 단계 편집 기능을 추가한다. 저장 버튼은 실제 강화 기록을 바꾼다. | [`OnInspectorGUI`](../Assets/Editor/EnchantManagerEditor.cs#L17) · [`SaveLevel`](../Assets/Editor/EnchantManagerEditor.cs#L61) |
| [ForgeTestBeadsMenu.cs](../Assets/Editor/ForgeTestBeadsMenu.cs) | 에디터 메뉴에서 테스트 잔액을 설정한다. 예약된 요청은 플레이 모드 진입 이벤트에서 처리한다. | [`ForgeTestBeadsMenu`](../Assets/Editor/ForgeTestBeadsMenu.cs#L8) · [`ApplyPendingGrant`](../Assets/Editor/ForgeTestBeadsMenu.cs#L19) · [`CanSetBeads`](../Assets/Editor/ForgeTestBeadsMenu.cs#L29) · [`SetBeads`](../Assets/Editor/ForgeTestBeadsMenu.cs#L24) |
| [BalanceBackup.cs](../Assets/Scripts/Common/BalanceBackup.cs) | 테스트 창에서 밸런스 바꾸기 전 원래 값 저장(Keep), RestoreAll로 되돌림 | [`Begin`](../Assets/Scripts/Common/BalanceBackup.cs#L14) · [`Keep`](../Assets/Scripts/Common/BalanceBackup.cs#L21) · [`RestoreAll`](../Assets/Scripts/Common/BalanceBackup.cs#L16) |
| [BattleRecord.cs](../Assets/Scripts/Common/BattleRecord.cs) | 전투 기록 (턴 수, 무기 쓴 횟수 등). 테스트 창 기록 탭에서 보여줌 | [`Turn`](../Assets/Scripts/Common/BattleRecord.cs#L35) · [`Watch`](../Assets/Scripts/Common/BattleRecord.cs#L64) · [`Finish`](../Assets/Scripts/Common/BattleRecord.cs#L70) |
| [AnimationCollectionCreator.cs](../Assets/Scripts/Editor/AnimationCollectionCreator.cs) | 에디터 메뉴: SpriteAnimationCollection 새로 만들기 | [`Create`](../Assets/Scripts/Editor/AnimationCollectionCreator.cs#L12) |
| [ComicDataEditor.cs](../Assets/Scripts/Editor/ComicDataEditor.cs) | ComicData 인스펙터에서 페이지, 컷 영역 정하는 툴 (ComicPlayer가 이 영역 따라 화면 옮김) | [`OnInspectorGUI`](../Assets/Scripts/Editor/ComicDataEditor.cs#L20) · [`DrawPage`](../Assets/Scripts/Editor/ComicDataEditor.cs#L36) · [`ToScreen`](../Assets/Scripts/Editor/ComicDataEditor.cs#L185) · [`Corner`](../Assets/Scripts/Editor/ComicDataEditor.cs#L190) |
| [DataCreatorWindow.cs](../Assets/Scripts/Editor/DataCreatorWindow.cs) | 에디터 창: 데이터 종류 고르고 이름 쓰면 그 폴더에 새 데이터 만들어줌 | [`Open`](../Assets/Scripts/Editor/DataCreatorWindow.cs#L23) · [`OnEnable`](../Assets/Scripts/Editor/DataCreatorWindow.cs#L28) · [`OnProjectChange`](../Assets/Scripts/Editor/DataCreatorWindow.cs#L34) · [`Refresh`](../Assets/Scripts/Editor/DataCreatorWindow.cs#L30) |
| [DatabaseCreatorWindow.cs](../Assets/Scripts/Editor/DatabaseCreatorWindow.cs) | 에디터 창: 데이터 구조 적으면 C# 파일 만들어주거나 있는 클래스에 변수 추가 | [`Create`](../Assets/Scripts/Editor/DatabaseCreatorWindow.cs#L308) · [`AppendFields`](../Assets/Scripts/Editor/DatabaseCreatorWindow.cs#L384) |
| [EnumCreatorWindow.cs](../Assets/Scripts/Editor/EnumCreatorWindow.cs) | 에디터 창: enum 새로 만들거나 끝에 값 추가 (중간에 끼우면 저장된 값 바뀌어서 끝에만 넣음) | [`CreateEnum`](../Assets/Scripts/Editor/EnumCreatorWindow.cs#L148) · [`AppendEntries`](../Assets/Scripts/Editor/EnumCreatorWindow.cs#L199) |
| [GameFontSetup.cs](../Assets/Scripts/Editor/GameFontSetup.cs) | 에디터 켤 때 폰트 에셋 준비하고 TextMesh Pro 기본 폰트로 정함 | [`OnEditorLoad`](../Assets/Scripts/Editor/GameFontSetup.cs#L17) · [`Setup`](../Assets/Scripts/Editor/GameFontSetup.cs#L25) |
| [GameFontStaticBaker.cs](../Assets/Scripts/Editor/GameFontStaticBaker.cs) | 쓰는 글자들 폰트에 미리 넣어둠 (폰트 파일이 계속 바뀌는 거 막으려고) | [`Bake`](../Assets/Scripts/Editor/GameFontStaticBaker.cs#L26) |
| [GoogleSheetImporter.cs](../Assets/Scripts/Editor/GoogleSheetImporter.cs) | 구글 시트 내용 가져와서 데이터에 넣음. 시트에 쓸 표도 만들어줌 | [`ImportAll`](../Assets/Scripts/Editor/GoogleSheetImporter.cs#L38) · [`ImportRows`](../Assets/Scripts/Editor/GoogleSheetImporter.cs#L277) · [`ParseCsv`](../Assets/Scripts/Editor/GoogleSheetImporter.cs#L998) |
| [GoogleSheetSettings.cs](../Assets/Scripts/Editor/GoogleSheetSettings.cs) | 시트 주소 설정 (GoogleSheetImporter가 씀). 없으면 GetOrCreate가 새로 만듦 | [`GetOrCreate`](../Assets/Scripts/Editor/GoogleSheetSettings.cs#L34) · [`AddOtherSheet`](../Assets/Scripts/Editor/GoogleSheetSettings.cs#L49) |
| [MapDataEditor.cs](../Assets/Scripts/Editor/MapDataEditor.cs) | MapData 인스펙터에서 타일 생성 버튼을 누르면 맵의 칸 데이터를 갱신한다. | [`OnInspectorGUI`](../Assets/Scripts/Editor/MapDataEditor.cs#L11) |
| [SpriteAnimationExtractor.cs](../Assets/Scripts/Editor/SpriteAnimationExtractor.cs) | 에디터 창: 스프라이트 시트 그림 잘라서 애니메이션 데이터 만들어줌 | [`CreateAllAssets`](../Assets/Scripts/Editor/SpriteAnimationExtractor.cs#L125) · [`Extract`](../Assets/Scripts/Editor/SpriteAnimationExtractor.cs#L536) |
| [SpriteAnimationPreview.cs](../Assets/Scripts/Editor/SpriteAnimationPreview.cs) | SpriteAnimationData 인스펙터에서 움직이는 거 미리보기 | [`CurrentFrame`](../Assets/Scripts/Editor/SpriteAnimationPreview.cs#L8) · [`Draw`](../Assets/Scripts/Editor/SpriteAnimationPreview.cs#L20) · [`RequiresConstantRepaint`](../Assets/Scripts/Editor/SpriteAnimationPreview.cs#L64) · [`HasPreviewGUI`](../Assets/Scripts/Editor/SpriteAnimationPreview.cs#L65) |
| [SpriteAnimatorEditor.cs](../Assets/Scripts/Editor/SpriteAnimatorEditor.cs) | SpriteAnimator 인스펙터에서 애니메이션 미리 틀어보기 (씬 저장하거나 창 닫으면 멈춤) | [`OnInspectorGUI`](../Assets/Scripts/Editor/SpriteAnimatorEditor.cs#L25) · [`CollectAnimations`](../Assets/Scripts/Editor/SpriteAnimatorEditor.cs#L60) · [`StartPreview`](../Assets/Scripts/Editor/SpriteAnimatorEditor.cs#L85) · [`StopPreview`](../Assets/Scripts/Editor/SpriteAnimatorEditor.cs#L81) |
| [TestPanel.cs](../Assets/Scripts/UI/TestPanel.cs) | 테스트 창 (F1). 구슬, 강화, 아이템, 초기화는 진짜 저장 파일에도 들어감 | [`OnGUI`](../Assets/Scripts/UI/TestPanel.cs#L57) · [`BattleTab`](../Assets/Scripts/UI/TestPanel.cs#L117) · [`SetUpgrade`](../Assets/Scripts/UI/TestPanel.cs#L181) |
| [TestPanelPlan.cs](../Assets/Scripts/UI/TestPanelPlan.cs) | 테스트 창 나머지 탭이랑 단축키. 밸런스 설정 묶음(A/B/C)은 게임 끄면 사라짐 | [`Update`](../Assets/Scripts/UI/TestPanelPlan.cs#L763) · [`SituationTab`](../Assets/Scripts/UI/TestPanelPlan.cs#L603) · [`SavePreset`](../Assets/Scripts/UI/TestPanelPlan.cs#L1050) · [`LoadPreset`](../Assets/Scripts/UI/TestPanelPlan.cs#L1001) |

## 생성 도구 형식으로 남겨 둔 정의

| 파일 | 읽을 때 기억할 역할 | 주요 함수 또는 필드 |
|---|---|---|
| [EnemySkillEffectType.cs](../Assets/Scripts/Common/Enums/EnemySkillEffectType.cs) | EnemySkillData의 효과 종류다. 현재 선언된 값은 None이다. | — |
| [WeaponEffectType.cs](../Assets/Scripts/Common/Enums/WeaponEffectType.cs) | PlayerSkills가 무기 효과를 읽을 때 비교하는 종류다. 독 피해와 지속 시간도 각각 구별한다. | — |
| [WeaponType.cs](../Assets/Scripts/Common/Enums/WeaponType.cs) | 검, 창, 총, 마법을 구별한다. Battle.GetWeapon이 이 이름으로 에셋 키를 만든다. | — |
| [WeaponData.cs](../Assets/Scripts/Weapon/WeaponData.cs) | 무기 한 단계의 명중률, 범위, 피해와 효과 목록을 담는다. Battle과 PlayerSkills가 함께 읽는다. | `weaponRD` · `weaponEffects` |
