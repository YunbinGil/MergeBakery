# Game rules

머지 드롭 퍼즐 코어의 규칙과 수치를 고치는 위치.

## 한 판의 흐름

타이틀(시작·게임 종료 버튼) ⇄ 모드 선택 → 조각 드롭 → 같은 단계끼리 머지 → 점수 → 게임오버(영업 모드는 폐점) → 같은 모드로 다시 하기(R 키·버튼) 또는 모드 선택으로

- 모드 선택 화면 오른쪽 위 물음표(?) 버튼으로 **룰지**(게임 설명서)를 연다. 8장이고 게임 화면 캡처와 번호 항목으로 설명한다: 1장 클래식, 2~5장 영업 모드(가게 운영·주문 판매·휘핑크림과 배달·휘핑 소나기), 6~7장 오븐(오븐 고장·오븐 예열), 8장 생쥐 출몰 (#94). 창 오른쪽에 **인덱스 탭** 4개(클래식·영업모드·오븐·쥐)가 붙어 있어 누르면 그 묶음의 첫 장으로 바로 가고, 지금 장이 속한 탭은 바깥으로 더 나와 있다. 창 아래 화살표로 장을 넘기고(첫 장은 이전, 마지막 장은 다음 버튼이 꺼짐) 장 번호(예: 2 / 8)가 보인다. 영업 모드 3장 마지막 항목은 일시정지 메뉴의 매장 문 닫기(영업 종료)다. 오른쪽 위 X·Esc·도움말 키(H)로 어느 장에서든 닫고, 다시 열면 1장부터다. 열려 있는 동안 뒤의 버튼은 눌리지 않는다. 룰지 문구는 이 문서와 [game-design.md](game-design.md)의 규칙에 맞추고, 규칙이 바뀌면 함께 고친다.
- 모드 선택 화면 왼쪽 위 뒤로 가기(◀) 버튼 또는 Esc로 타이틀 화면으로 돌아간다. 룰지가 열려 있으면 Esc는 룰지만 닫는다 (#72).
- 플레이 중에도 룰지를 볼 수 있다 (#72): 일시정지 버튼 왼쪽 도움말(?) 버튼 또는 도움말 키(H). 열면 일시정지되고 그 모드의 첫 장(클래식 1장, 영업 2장)부터 보인다 (장 수와 상관없이 탭이 그 모드 묶음이다). 닫으면(X·Esc·도움말 키) 바로 이어서 플레이한다. 일시정지 중에 도움말 키를 누르면 일시정지 패널 대신 룰지가 보이고, 닫으면 일시정지 패널로 돌아간다. 도움말 버튼은 일시정지 버튼처럼 판이 시작된 뒤 게임오버 전까지 보이고, 판매 중에는 눌리지 않는다 (판매 중 도움말 키도 무시). 도움말 버튼과 모드 선택 물음표 버튼에 마우스를 올리면 커서 근처에 "H키를 눌러 도움말 확인하기" 힌트창이 뜨고, 벗어나거나 누르면 사라진다.
- 화면이 통째로 바뀔 때(타이틀 ⇄ 모드 선택, 모드 선택 → 플레이, 게임오버 → 다시 하기·모드 선택, 일시정지 메뉴 → 다시 시작·모드 선택·타이틀)는 화면이 어두워졌다 밝아진다. 전환 중에는 클릭·키 입력을 받지 않는다.
- 판 위에 겹쳐 뜨는 게임오버(폐점) 패널과 일시정지 패널은 서서히 나타난다.
- 플레이 중 일시정지할 수 있다 (오른쪽 위 버튼 또는 Esc). 일시정지 중에는 물리·굽기·경계선 판정·주문 시간·하트 유예가 모두 멈추고 드롭할 수 없다. "하던 게임 계속하기" 버튼 또는 Esc로 이어 간다.
- 일시정지 패널 메뉴 (위에서 아래 순서):
  1. **하던 게임 계속하기**: 하던 판을 그대로 이어 간다 (Esc와 같음).
  2. **다시 시작**: 같은 모드로 처음부터 다시 한다 (점수·판 위 조각·주문·하트 초기화).
  3. **모드 선택**: 모드 선택 화면으로 간다.
  4. **타이틀로 돌아가기**: 확인 창("메인메뉴로 돌아가면 현재 플레이하던 판은 사라집니다. 그래도 돌아가시겠습니까?")에서 돌아가기를 누르면 타이틀 화면으로 간다. 계속 플레이는 창만 닫는다 (#110).
  - 2·3은 확인 창 없이 바로, 4는 확인 뒤에 하던 판을 버린다. 버린 판의 점수는 최고 점수에 반영하지 않는다 (최고 점수는 게임오버·폐점으로 끝난 판만 제출).
  - 일시정지 중 R은 아무것도 하지 않는다 (다시 시작은 버튼으로만).
  - 영업 모드에서는 패널 오른쪽 아래에 **매장 문 닫기** 버튼이 더 보인다 (#61). 누르면 확인 창이 뜨고, "마감하기"를 누르면 지금 매출 그대로 폐점(게임오버)해 최고 점수에 제출한다. 폐점 패널 문구는 스스로 문을 닫았다는 내용이다. 확인 창은 패널이 닫히면 함께 닫힌다.
- 일시정지 패널에서 효과음·배경음악 음량을 각각 0~100%로 조절한다. 기기에 저장되어 게임을 다시 켜도 유지된다. 소리 재생은 #22에서 이 값을 쓴다.
- 판매 중 외곽선 발광 (#75): 고를 수 있는 조각(`CanSelect`)은 조각 뒤 외곽선(기본 4도트 두께)이 진한 금색으로 깜빡이고(실제 시간 기준, 판매 중에도 움직임), 고른 조각은 계속 켜진다. 같은 단계를 이미 골랐으면 그 단계의 다른 조각은 꺼진다. 판매가 끝나면(판매·취소) 모두 꺼진다. 판매 중 조각이 생기거나 바뀌면 다시 칠한다.
- 판매 중에는 일시정지 버튼이 꺼지고, Esc는 판매 취소만 한다 (같은 Esc로 일시정지까지 되지 않음).

## 조작

입력 액션 에셋 `Assets/Settings/MergeDropControls.inputactions`, 액션맵 `Gameplay`.

| 액션 | 기본 바인딩 | 동작 |
|---|---|---|
| `Aim` | `<Pointer>/position` | 드롭 위치를 좌우로 이동 (컨테이너 안쪽으로 제한) |
| `Drop` | `<Mouse>/leftButton`, `<Touchscreen>/primaryTouch/press` | 현재 조각을 떨어뜨림. 드롭 후 0.5초 쿨다운 |
| `Restart` | `<Keyboard>/r` | 게임오버(폐점) 상태에서만 같은 모드로 다시 하기 (전환 효과 뒤 재시작) |
| `Pause` | `<Keyboard>/escape` | 플레이 중 일시정지, 일시정지 중 재개, 모드 선택 화면에서 타이틀로. 룰지가 열려 있으면 룰지만 닫는다 |
| `Help` | `<Keyboard>/h` | 룰지(도움말) 열기·닫기. 모드 선택·플레이·일시정지 중 (판매 중·게임오버 제외) |
| `Ladder` | `<Keyboard>/f1` | 디저트 단계 사다리 보임·숨김 (#75). 판이 시작된 뒤(플레이·판매·일시정지·게임오버)에만, 룰지가 열려 있거나 화면 전환 중이면 무시. 화면 버튼은 없다 |
| `Start` | `<Keyboard>/anyKey` | 타이틀 화면에서 모드 선택으로 (시작 버튼과 같음) |

판매 취소(Esc)는 아직 이 에셋이 아니라 `OrderCardsView` 코드에 있다.

## 규칙

- 플레이 화면 오른쪽 아래(Container 오른편, 배달 버튼 아래)에 **디저트 단계 사다리**를 둔다 (#75): 1단계부터 최고 단계까지 조각 그림과 이름을 한 줄에 3칸씩 ㄹ자(첫 줄 왼→오, 다음 줄 오→왼 …)로 늘어놓고, 그 아래에 그림과 이름이 다 올라가는 두꺼운 그림자 길(뒤집힌 S자, 줄 끝에서 반원으로 꺾임)을 깔아 순서를 보여 준다. 그림은 크기가 비슷하게(긴 변 1단계 64 → 최고 단계 72) 맞춘다. 칸 사이 화살표는 꺼 두었다 (`showArrows`). 판·칸·길은 씬에 미리 만들어 두고(실행 중에 그리지 않음), 단계 목록은 `PieceTierConfig`에서 읽는다. 단계가 바뀌면 `HUD/DessertLadder`의 `DessertLadderView` 인스펙터 메뉴 **사다리 다시 만들기**를 누른다. F1(`Ladder`)로 보임·숨김을 바꾸고, 그 값은 기기에 저장해 다음 판·다음 실행에도 유지한다 (PlayerPrefs `ui.dessertLadder`, 기본 보임). 단축키는 룰지 1장 머지 항목과 이 문서에서만 안내한다.
- 드롭되는 조각은 하위 `droppableTierCount`개 단계 중 무작위. 규칙 세트의 `dropTierWeights`(0번째 = 가장 낮은 단계)가 있으면 그 가중치로 뽑아 낮은 단계가 더 자주 나온다 (비어 있으면 균등, 클래식만 채워 둠). 다음 조각은 오른쪽 `NEXT`에 표시하고, 미리보기 아래에 품목 이름(`name`, 특수 조각은 특수 조각 이름)을 띄운다. 현재 조각(드롭 위치 미리보기)에는 이름을 띄우지 않는다.
- 규칙 세트(`RuleSet`)에서 휘핑크림·오븐 굽기를 켜면 일반 조각 대신 특수 조각(휘핑크림·반죽)이 확률적으로 드롭 큐에 들어오고 NEXT에도 보인다. 규칙 세트가 비어 있으면 모든 변형 규칙이 꺼진 위 규칙 그대로다.
  - 휘핑크림: 확률 `whipCreamChance`, 직전 휘핑크림 뒤 `whipCreamMinGap`번 드롭 동안 나오지 않는다. 크기는 `whipCreamSizeTier` 단계(마카롱)와 같다.
  - 반죽: 확률 `doughChance`, 최대 `doughMaxStreak`개 연속, 직전 반죽 뒤 `doughMinGap`번 드롭 동안은 나오지 않는다. 크기는 드롭 가능 최대 단계(쿠키)와 같다.
  - 휘핑크림은 처음 닿은 일반 조각과 같은 단계의 일반 조각으로 바뀌고(크기도 그 단계를 따름), 닿아 있는 그 조각과 일반 규칙대로 머지된다. 반죽·최고 단계·다른 휘핑크림, 벽·바닥에만 닿으면 휘핑크림으로 남는다.
  - 반죽은 `bakeTime`초 뒤 구워져 `bakeMinTier`부터의 `bakeTierWeights` 가중치로 뽑은 단계(기본 쿠키·도넛·머핀·파이)의 일반 조각이 된다. 그 단계 크기로 `bakeInflateDuration`초 동안 부풀고, 구워지는 순간부터 `spawnGraceTime` 유예를 다시 받는다. 판매 중·일시정지 중·게임오버 중에는 굽기가 멈춘다.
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
- 게임오버 때 모든 조각의 물리가 멈추고, R(또는 "다시 하기" 버튼)로 재시작하면 조각과 점수가 초기화된다(씬 재로드 없음). "모드 선택" 버튼은 조각과 점수를 비우고 모드 선택 화면으로 돌아간다.
- 가게 평판(`RuleSet.shopReputation`, 영업 모드)이 켜지면 게임오버 대신 하트를 쓴다.
  - 하트 `startHearts`(3)개로 시작, 최대 `maxHearts`(3)개. 화면 가운데 위(판 위쪽)에 하트 칸이 보인다.
  - 주문이 제한 시간을 넘기면 -1.
  - 경계선은 조각마다 따로 시간을 잰다. `gameOverDelay`를 넘긴 조각 하나만 점수 없이 지우고 -1. 다른 조각은 각자 시간을 이어 간다. 게이지는 가장 오래 머문 조각 기준.
  - 하트를 잃은 뒤 `heartLossGrace`(2초) 동안은 경계선 판정을 하지 않는다. 그동안 조각별 시간은 멈춰 있다가 이어진다 (0으로 되돌리지 않음). 게이지는 회색.
  - 하트를 잃으면 그 칸이 커졌다 흔들리며 빈 하트가 되고, 화면이 짧게 붉게 번쩍인다.
  - 0이 되면 폐점(게임오버, "영업 종료" 문구). R로 재시작하면 하트도 다시 찬다.
  - 하트가 남아 있어도 일시정지 메뉴의 매장 문 닫기로 스스로 폐점할 수 있다 (위 일시정지 패널 참고).

## 수치를 고치는 곳

| 항목 | 위치 |
|---|---|
| 단계별 이름(`name`)·크기(`radius`)·스프라이트(`sprite`)·색(`tint`)·점수(`score`), 드롭 가능 단계 수 | `Assets/Settings/PieceTierConfig.asset` (`PieceTierConfig`) — 단계 데이터는 여기 한곳에만 있다 |
| 게임오버 대기 시간, 판정 유예 시간 | 씬 `Game` 오브젝트의 `GameManager` |
| 드롭 높이·좌우 범위·쿨다운 | 씬 `Game` 오브젝트의 `Dropper` |
| NEXT 품목 이름의 미리보기 아래 거리 | 씬 `Game` 오브젝트의 `Hud` (`다음 조각 품목 이름` 항목). 글자 크기·색은 `HUD/NextName` 오브젝트 |
| 경계선 게이지의 높이 위치·배경색·유예 중 색 | 씬 `Game` 오브젝트의 `Hud` (`경계선 게이지` 항목). 채움 색·두께는 `HUD/DeadLineGauge` 오브젝트 |
| 마찰·탄성 | `Assets/Settings/PiecePhysics.physicsMaterial2D` |
| 모드별 변형 규칙, 특수 조각 확률·연속 방지, 모드 이름 | 모드마다 `RuleSet` 에셋 하나: 클래식 `Assets/Settings/ClassicRuleSet.asset`(오븐 굽기), 영업 `Assets/Settings/ShopRuleSet.asset`(휘핑크림·손님 주문·오븐 굽기·가게 평판, 하트 수·유예 시간·배달 점수 배수 포함). 모드 선택 화면 버튼과의 연결은 씬 `HUD` 캔버스의 `ModeSelectView` (`Modes` 항목) |
| 모드 선택 화면 배경·제목·버튼 크기와 색 | 씬 `HUD/ModeSelect` 오브젝트 |
| 룰지 장·항목 문구, 캡처 그림, 그림 위 동그라미 자리, 그림 크기 배율, 인덱스 탭 이름·첫 장 | `Assets/Settings/Rulebook.asset` (`RulebookContent`). 1~4장은 `AgentScripts/SetupRulebook55.cs`, 5~8장(영업 휘핑 소나기·오븐·쥐)과 탭은 `AgentScripts/SetupRulebookEvents94.cs`가 다시 쓴다 (문구·동그라미 자리가 스크립트에 있다). 장을 끼워 넣으면 탭의 `firstPage`도 같이 고친다 |
| 룰지 물음표 버튼·창(차양·제목 리본·X·이전/다음·장 번호), 인덱스 탭 위치·내미는 거리(`activeTabOffset`), 항목 배치 간격, 동그라미 여백, 화살표 휨 | 씬 `HUD/ModeSelect/RulebookButton`, `HUD/Rulebook`, 배치 값과 영업 모드 첫 장(`shopFirstPage`)은 `HUD` 캔버스의 `RulebookView`. 탭 다시 만들기는 `AgentScripts/SetupRulebookTabs94.cs`. 동그라미·화살표 색·도트 크기는 `Rulebook/Window/Marks`의 `PixelMarks` |
| 모드 선택 뒤로 가기 버튼, 플레이 중 도움말 버튼, 마우스를 올리면 뜨는 힌트창 | 씬 `HUD/ModeSelect/BackButton`, `HUD/HelpButton`, `HUD/HoverHint` (문구·커서와의 거리·여백은 각 버튼의 `HoverHint`). 다시 만들기는 `AgentScripts/SetupHelp72.cs` (`SetupRulebook55.cs`를 다시 실행했다면 그 뒤에 실행) |
| 룰지 캡처 그림 다시 찍기 | Play Mode에서 `AgentScripts/Shot55_Classic.cs`·`Shot55_Shop.cs`·`Shot55_Selling.cs`를 차례로 실행하며 각각 game_view(1920×1080)를 찍고 `python Tools/make_rulebook_captures.py <캡처 폴더>`. 5~8장 그림(#94)은 `AgentScripts/Shot94_*.cs`로 같은 방식으로 찍는다 (이름은 `Tools/make_rulebook_captures.py` 머리말) |
| 타이틀 화면 배경·게임 이름·시작 버튼 | 씬 `HUD/Title` 오브젝트 |
| 일시정지 버튼·패널 | 씬 `HUD/PauseButton`, `HUD/PausePanel` 오브젝트 (메뉴 버튼 `ResumeButton`·`RestartButton`·`ModeSelectButton`·`TitleButton`, 음량 줄 `SfxRow`·`BgmRow`). 다시 만들기는 `AgentScripts/SetupPauseMenu43.cs` |
| 게임오버(폐점) 패널의 "다시 하기"·"모드 선택" 버튼 | 씬 `HUD/GameOverPanel` 아래 `PlayAgainButton`, `ModeSelectButton` |
| 화면 전환 효과 시간(어두워짐·밝아짐)·색 | 씬 `HUD` 캔버스의 `ScreenTransition` |
| 겹쳐 뜨는 패널이 나타나는 시간 | `HUD/GameOverPanel`, `HUD/PausePanel`의 `FadeInPanel` |
| 디저트 단계 사다리 위치·칸 간격·그림 크기·길 색·여백·제목·글자 크기·색, 화살표 켜기 | 위치는 씬 `HUD/DessertLadder` (오른쪽 아래 기준), 나머지는 같은 오브젝트의 `DessertLadderView` `다시 만들기` 항목 → 인스펙터 메뉴 **사다리 다시 만들기**로 씬에 반영. 길 조각 그림은 `Tools/make_ui_sprites.py`. 오브젝트째 다시 만들기는 `AgentScripts/SetupDessertLadder75.cs` |
| 판매 발광 두께(1~8도트)·색·깜빡임 알파(최소·최대)·주기·고른 조각 알파 | `Assets/Settings/PieceTierConfig.asset`의 `판매 발광` 항목 (플레이 중에 바꿔도 바로 보임). 두께별 외곽선 그림은 단계별 `outlines` (`python Tools/make_piece_outlines.py` → `AgentScripts/SetupSellGlow75.cs`) |
| 하트 크기·간격·색, 감소 피드백 시간·번쩍임 색 | 씬 `HUD` 캔버스의 `HeartsView`. 하트 칸 위치는 `HUD/Hearts`, 폐점 문구는 `Game` 오브젝트의 `Hud` (`closedMessage`) |
| 특수 조각 이름·스프라이트·색, 휘핑크림 크기 단계 | `Assets/Settings/PieceTierConfig.asset`의 `특수 조각` 항목 |
| 머지 반응(그림이 튀어나오는 배율·시간·정점 시점) | `Assets/Prefabs/Piece.prefab`의 `Piece` (`머지 반응` 항목) |
| 카메라 흔들림(시작 단계, 세기·시간 최소·최대, 빈도) | 씬 `Main Camera`의 `CameraShake` |
| 드롭 가이드선 색·굵기·점 길이·간격·정렬 순서 | 씬 `Previews/DropGuide`의 `DropGuide` |

단계 값은 코드와 이 문서에 복사해 두지 않는다. 인스펙터에서 `PieceTierConfig.asset`을 열어 확인·수정한다.
배열 0번이 가장 작은 단계, 마지막이 최고 단계다.
지금은 베이커리 9단계(스프링클 ~ 웨딩케이크, 품목과 순서는 [game-design.md](game-design.md))이고 드롭 가능 단계 수는 4(스프링클 ~ 쿠키)다.

- `radius`가 원 충돌체와 스프라이트의 월드 크기를 정한다. 스프라이트는 지름이 `2 × radius`가 되도록 균일하게 스케일된다.
- 머지로 생긴 조각과 휘핑크림이 변한 조각은 부모 크기에서 `Piece.mergeInflateDuration`(0.12초) 동안 부풀어 이웃을 천천히 민다. 사방이 막혀 이웃이 밀리지 않아 큰 조각 안에 중심이 삼켜진 작은 조각은 `GameManager.ExpelSwallowed`가 밖으로 밀어내고(0.4초 안에 못 나오면 위쪽 빈자리로 옮김), 깊이 파고든 조각은 매 물리 스텝 판 안쪽 면 안으로 되민다(`Piece.ConfineTo`; 얕은 겹침 0.1 이하는 물리에 맡김). 벽·바닥은 Container 아래 `WallLeft`·`WallRight`·`Floor` 이름으로 찾는다. 실행 중 `Physics2D.positionIterations`는 8로 올린다.
- 충돌체는 기본이 원이다. 단계·특수 조각의 `shapeCollider`를 켜면 스프라이트 실루엣을 따르는 다각형 충돌체를 쓴다. 지금 켜진 것은 머핀·파이·홀케이크·웨딩케이크·반죽이다 (#48, #77). 머지·굽기·휘핑크림 변신으로 단계가 바뀌면 충돌체도 새 단계의 모양(원 또는 다각형)으로 바뀐다. 크기는 원과 똑같이 `radius`로 정한 스케일을 따른다.
  - 웨딩케이크는 층층이 좁아지는 모양이라 스프라이트 `8weddingCake`의 Physics Shape에 픽셀 테두리를 따라 직접 그린 윤곽(꼭짓점 22개)을 넣었다. 다시 넣으려면 `unity command script.eval --file AgentScripts/SetupWeddingCakePhysicsShape.cs` (Edit Mode).
  - 머핀·파이·홀케이크·반죽은 불투명 픽셀의 볼록 껍질(꼭짓점 24개 이하)을 넣었다. 그림 밖으로 나가지 않고, 오목한 곳이 없어 쌓일 때 끼거나 떨리지 않는다. 다시 넣으려면(`shapeCollider` 값도 함께 맞춤) `unity command script.eval --file AgentScripts/SetupShapeColliders77.cs` (Edit Mode).
  - 경계선 판정의 "조각 윗면"은 원이면 중심 + 반지름, 다각형이면 실루엣의 가장 높은 곳(회전 반영)이다. 판매 중 클릭도 이 충돌체로 고르므로 그림의 투명한 모서리를 누르면 고르지 않는다.
  - 드롭 가이드 선의 착지점은 지금도 원(`radius`)으로 계산한다. 다각형 조각은 실제 착지점과 1~2도트 차이가 날 수 있다.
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
