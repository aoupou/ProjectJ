# 삭제 후보 보관함

이 폴더는 Unity 프로젝트 루트에 있다. Assets 밖이므로 스크립트 컴파일과 Resources 로드에서 제외된다. 복원할 때는 필요한 파일과 같은 이름의 .meta를 함께 원래 경로에 옮긴다. 하위 경로는 이전 구조를 그대로 따른다.

| 위치 | 보관 이유 |
|---|---|
| Assets/Scripts, Assets/NoUse/Enums | 현재 씬과 코드에서 쓰지 않는 예전 전투, 버튼, 테스트 코드, 빈 컴포넌트와 타일 글자 생성 도구 |
| Assets/Resources/HpFlower/Items | Test로 시작하는 시험용 아이템 6개. 정식 8종은 프로젝트에 남겼다. 예전 저장에 시험용 키가 있다면 수량은 파일에 남지만 해당 에셋을 복원하기 전에는 표시되지 않는다. |
| Assets/Resources/Tests, Assets/Resources/TEsteTEsts | 비어 있던 폴더의 메타 정보 |
| Assets/_현재안쓰임 | 구형 스테이지 맵 3개와 옛 이미지, 소리 |
| Assets/_Recovery, Assets/NoUse/Recovery | 복구 씬 5개. 원본 보존을 위해 내부 연결을 바꾸지 않았다. 복구 시 옛 컴포넌트도 같이 필요할 수 있다. |
| Assets/NoUse | 미사용 프리팹과 이미지, 소리. stage_choice에서 참조하는 Sprites/Tile.png는 기존 위치에 남겼다. |

## 복원할 때

- 구형 전투 구성은 Old_Battle, Turn_UI, change_tile_color 등 서로 의존한다. 현재 SampleScene에서 지운 구형 방향 패널과 컴포넌트는 Git 변경 이력에서 확인한다.
- TileDamageTextSetup은 타일마다 빈 글자를 만들던 도구다. 복원해도 현재 BattlePreview는 해당 글자를 읽지 않는다.
- aiTest와 연결된 기술들은 현재 EnemyAi의 대체 데이터라서 옮기지 않았다.
- 이 보관함 자체를 삭제하면 이곳에만 남은 이전 작업 사본과 복구 씬이 사라진다.

- PlayerStats와 EnemyStats는 CharacterStats로 통합했다. 두 예전 클래스는 현재 sealed인 CharacterStats를 상속할 수 없으므로 파일만 다시 넣으면 컴파일되지 않는다.
- character_HP와 CharacterStatHook은 이전 하트 UI용이다. Scroll_UI는 현재 씬에서 호출하는 버튼이 없어 해당 컴포넌트와 함께 제외했다.
- 이전 Old_Battle은 예전 Player_SAndP 이벤트에 의존한다. 복원하려면 같은 버전의 관련 코드도 필요하다.

## 보관한 스크립트

- [AttackDirectionPreview.cs](Assets/Scripts/Battle/AttackDirectionPreview.cs)
- [bullet.cs](Assets/Scripts/Battle/bullet.cs)
- [change_tile_color.cs](Assets/Scripts/Battle/change_tile_color.cs)
- [create_bullet.cs](Assets/Scripts/Battle/create_bullet.cs)
- [Old_Battle.cs](Assets/Scripts/Heritage/Old_Battle.cs)
- [PlayerAttack.cs](Assets/Scripts/Player/PlayerAttack.cs)
- [Player_Weapon.cs](Assets/Scripts/Player/Player_Weapon.cs)
- [InformationItemUi.cs](Assets/Scripts/UI/InformationItemUi.cs)
- [Setting.cs](Assets/Scripts/UI/Title/Setting.cs)
- [Start_Buttom.cs](Assets/Scripts/UI/Title/Start_Buttom.cs)
- [exit.cs](Assets/Scripts/UI/Title/exit.cs)
- [Turn_UI.cs](Assets/Scripts/UI/Turn_UI.cs)
- [clear.cs](Assets/Scripts/UI/clear.cs)
- [shop_Click.cs](Assets/Scripts/UI/shop_Click.cs)
- [Test.cs](Assets/Scripts/Common/Test.cs)
- [TileDamageTextSetup.cs](Assets/Scripts/Editor/TileDamageTextSetup.cs)
- [Aggression.cs](Assets/NoUse/Enums/Aggression.cs)
- [character_HP.cs](Assets/Scripts/Player/character_HP.cs)
- [CharacterStatHook.cs](Assets/Scripts/Character/CharacterStatHook.cs)
- [EnemyStats.cs](Assets/Scripts/Save/EnemyStats.cs)
- [PlayerStats.cs](Assets/Scripts/Save/PlayerStats.cs)
- [Scroll_UI.cs](Assets/Scripts/UI/Scroll_UI.cs)

[MapApples.cs](Assets/Scripts/Map/MapApples.cs)는 사과 배치와 수집을 BattleObjects에 합쳐서 보관했다. 복원하면 기능이 중복된다.
