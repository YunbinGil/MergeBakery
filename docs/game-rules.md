# Game rules

머지 드롭 퍼즐 코어의 규칙과 수치를 고치는 위치.

## 한 판의 흐름

시작 → 조각 드롭 → 같은 단계끼리 머지 → 점수 → 게임오버 → R 키로 재시작

## 조작

입력 액션 에셋 `Assets/Settings/MergeDropControls.inputactions`, 액션맵 `Gameplay`.

| 액션 | 기본 바인딩 | 동작 |
|---|---|---|
| `Aim` | `<Pointer>/position` | 드롭 위치를 좌우로 이동 (컨테이너 안쪽으로 제한) |
| `Drop` | `<Mouse>/leftButton`, `<Touchscreen>/primaryTouch/press` | 현재 조각을 떨어뜨림. 드롭 후 0.5초 쿨다운 |
| `Restart` | `<Keyboard>/r` | 게임오버 상태에서만 재시작 |

## 규칙

- 드롭되는 조각은 하위 `droppableTierCount`개 단계 중 무작위. 다음 조각은 오른쪽 `NEXT`에 표시하고, 미리보기 아래에 품목 이름(`name`, 특수 조각은 특수 조각 이름)을 띄운다. 현재 조각(드롭 위치 미리보기)에는 이름을 띄우지 않는다.
- 규칙 세트(`RuleSet`)에서 휘핑크림·오븐 굽기를 켜면 일반 조각 대신 특수 조각(휘핑크림·반죽)이 확률적으로 드롭 큐에 들어오고 NEXT에도 보인다. 규칙 세트가 비어 있으면 모든 변형 규칙이 꺼진 위 규칙 그대로다.
  - 휘핑크림: 확률 `whipCreamChance`, 직전 휘핑크림 뒤 `whipCreamMinGap`번 드롭 동안 나오지 않는다. 크기는 `whipCreamSizeTier` 단계(마카롱)와 같다.
  - 반죽: 확률 `doughChance`, 최대 `doughMaxStreak`개 연속. 크기는 드롭 가능 최대 단계(쿠키)와 같다.
  - 휘핑크림은 처음 닿은 일반 조각과 같은 단계의 일반 조각으로 바뀌고(크기도 그 단계를 따름), 닿아 있는 그 조각과 일반 규칙대로 머지된다. 반죽·최고 단계·다른 휘핑크림, 벽·바닥에만 닿으면 휘핑크림으로 남는다.
  - 반죽은 `bakeTime`초 뒤 구워져 `bakeMinTier`부터의 `bakeTierWeights` 가중치로 뽑은 단계(기본 쿠키·도넛·머핀·파이)의 일반 조각이 된다. 그 단계 크기로 `bakeInflateDuration`초 동안 부풀고, 구워지는 순간부터 `spawnGraceTime` 유예를 다시 받는다. 판매 중·게임오버 중에는 굽기가 멈춘다.
  - 굽기 전 반죽은 일반 조각·휘핑크림과 머지하지 않고, 판매할 수도 없다. 반죽끼리 닿으면 즉시 `doughMergeTier`(기본 파이)가 되고 그 단계의 `score`를 얻는다.
  - 반죽 위에는 남은 굽기 시간 원형 게이지가 보인다.
- 같은 단계 두 조각이 닿으면 두 중심의 중간에 한 단계 위 조각 하나가 생긴다. 두 조각의 평균 속도를 이어받는다.
- 최고 단계끼리는 합쳐지지 않는다.
- 머지로 만들어진 단계의 `score`만큼 점수를 얻는다.
- 조각 윗면이 빨간 경계선 위에 `gameOverDelay`(2초) 이상 머무르면 게임오버. 드롭·머지 직후 `spawnGraceTime`(1초) 동안은 판정에서 뺀다.
- 경계선 바로 위의 게이지가 판정 진행을 보여 준다.
  - 경계선 위에 조각이 없으면 숨긴다. 조각이 내려가면 바로 사라진다.
  - 경계선 위 조각이 모두 유예 중이면 빈 회색 게이지 (시간을 쌓지 않음).
  - 유예가 끝난 조각이 경계선 위에 있으면 빨간 부분이 `머문 시간 / gameOverDelay`만큼 찬다. 다 차면 게임오버.
- 게임오버 때 모든 조각의 물리가 멈추고, R로 재시작하면 조각과 점수가 초기화된다(씬 재로드 없음).
- 가게 평판(`RuleSet.shopReputation`, 영업 모드)이 켜지면 게임오버 대신 하트를 쓴다.
  - 하트 `startHearts`(3)개로 시작, 최대 `maxHearts`(3)개. 점수 아래에 하트 칸이 보인다.
  - 주문이 제한 시간을 넘기면 -1.
  - 경계선은 조각마다 따로 시간을 잰다. `gameOverDelay`를 넘긴 조각 하나만 점수 없이 지우고 -1. 다른 조각은 각자 시간을 이어 간다. 게이지는 가장 오래 머문 조각 기준.
  - 하트를 잃은 뒤 `heartLossGrace`(2초) 동안은 경계선 판정을 하지 않는다. 그동안 조각별 시간은 멈춰 있다가 이어진다 (0으로 되돌리지 않음). 게이지는 회색.
  - 하트를 잃으면 그 칸이 커졌다 흔들리며 빈 하트가 되고, 화면이 짧게 붉게 번쩍인다.
  - 0이 되면 폐점(게임오버, "폐점" 문구). R로 재시작하면 하트도 다시 찬다.

## 수치를 고치는 곳

| 항목 | 위치 |
|---|---|
| 단계별 이름(`name`)·크기(`radius`)·스프라이트(`sprite`)·색(`tint`)·점수(`score`), 드롭 가능 단계 수 | `Assets/Settings/PieceTierConfig.asset` (`PieceTierConfig`) — 단계 데이터는 여기 한곳에만 있다 |
| 게임오버 대기 시간, 판정 유예 시간 | 씬 `Game` 오브젝트의 `GameManager` |
| 드롭 높이·좌우 범위·쿨다운 | 씬 `Game` 오브젝트의 `Dropper` |
| NEXT 품목 이름의 미리보기 아래 거리 | 씬 `Game` 오브젝트의 `Hud` (`다음 조각 품목 이름` 항목). 글자 크기·색은 `HUD/NextName` 오브젝트 |
| 경계선 게이지의 높이 위치·배경색·유예 중 색 | 씬 `Game` 오브젝트의 `Hud` (`경계선 게이지` 항목). 채움 색·두께는 `HUD/DeadLineGauge` 오브젝트 |
| 마찰·탄성 | `Assets/Settings/PiecePhysics.physicsMaterial2D` |
| 모드별 변형 규칙, 특수 조각 확률·연속 방지, 모드 이름 | 모드마다 `RuleSet` 에셋 하나: 클래식 `Assets/Settings/ClassicRuleSet.asset`(오븐 굽기), 영업 `Assets/Settings/ShopRuleSet.asset`(휘핑크림·손님 주문·가게 평판, 하트 수·유예 시간 포함). 시작 화면 버튼과의 연결은 씬 `HUD` 캔버스의 `ModeSelectView` (`Modes` 항목) |
| 시작 화면 배경·제목·버튼 크기와 색 | 씬 `HUD/ModeSelect` 오브젝트 |
| 하트 크기·간격·색, 감소 피드백 시간·번쩍임 색 | 씬 `HUD` 캔버스의 `HeartsView`. 하트 칸 위치는 `HUD/Hearts`, 폐점 문구는 `Game` 오브젝트의 `Hud` (`closedMessage`) |
| 특수 조각 이름·스프라이트·색, 휘핑크림 크기 단계 | `Assets/Settings/PieceTierConfig.asset`의 `특수 조각` 항목 |

단계 값은 코드와 이 문서에 복사해 두지 않는다. 인스펙터에서 `PieceTierConfig.asset`을 열어 확인·수정한다.
배열 0번이 가장 작은 단계, 마지막이 최고 단계다.
지금은 베이커리 9단계(스프링클 ~ 웨딩케이크, 품목과 순서는 [game-design.md](game-design.md))이고 드롭 가능 단계 수는 4(스프링클 ~ 쿠키)다.

- `radius`가 원 충돌체와 스프라이트의 월드 크기를 정한다. 스프라이트는 지름이 `2 × radius`가 되도록 균일하게 스케일된다.
- `sprite`는 원형 스프라이트여야 한다. 지금은 모든 단계가 2D Sprite 패키지의 기본 `Circle`이고, `tint`로 단계를 구분한다. 최종 아트를 넣으면 `tint`를 흰색으로 둔다.
- `name`은 품목 이름이다. 인스펙터 배열 항목 이름으로 보이고, 화면에서는 NEXT 미리보기 아래에 표시된다.
- 에셋을 베이커리 9단계로 다시 맞추려면 `unity command script eval --file AgentScripts/ApplyBakeryLadder.cs` (Edit Mode). 단계 0~8의 값은 두고 그 위 단계를 지운 뒤, 이름과 드롭 가능 단계 수 4를 넣는다.
- 비어 있는 `sprite`를 기본 원으로 채우려면 `unity command script eval --file AgentScripts/AssignTierSprites.cs` (Edit Mode).
- 특수 조각 외형(이름·기본 원·색)과 휘핑크림 크기 단계 2를 다시 넣으려면 `unity command script eval --file AgentScripts/AssignSpecialPieceLooks.cs` (Edit Mode).

코드에서 각 규칙을 맡는 곳은 [code-structure.md](code-structure.md)에 있다.

## 씬 다시 만들기

씬 오브젝트·프리팹·입력 에셋은 `AgentScripts/BuildScene.cs`가 만든다 (Edit Mode에서 실행).

```
unity command script run --file AgentScripts/BuildScene.cs --entry BuildScene.All
```

`PieceTierConfig.asset`이 있어야 한다(빌더는 만들지 않고 연결만 한다). 물리 머티리얼은 재사용하고, 씬 오브젝트·프리팹·입력 에셋은 다시 만든다.

씬 전체를 다시 만들지 않고 경계선 게이지만 (다시) 만들려면:

```
unity command script run --file AgentScripts/BuildScene.cs --entry BuildScene.AddDeadLineGauge
```

NEXT 품목 이름만 (다시) 만들려면:

```
unity command script run --file AgentScripts/BuildScene.cs --entry BuildScene.AddNextName
```
