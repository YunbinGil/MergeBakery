# Code structure

`Assets/Scripts/`의 역할 나눔과, [game-design.md](game-design.md)의 변형 규칙이 들어갈 자리. 규칙과 수치는 [game-rules.md](game-rules.md)에 있다.

## 역할

| 역할 | 타입 | 종류 | 하는 일 |
|---|---|---|---|
| 단계 데이터 | `PieceTierConfig` | ScriptableObject | 단계별 `name`·`radius`·`sprite`·`tint`·`score`·`shapeCollider`, 드롭 가능 단계 수, 특수 조각 외형과 크기 단계. 외형·크기·이름·충돌체 모양(`ApplyLook`, `RadiusOf`, `NameOf`, `UsesShapeCollider`) |
| 드롭 입력 | `Dropper` | MonoBehaviour | 조준·드롭 입력, 쿨다운, 드롭 자리 막힘 검사, 현재·다음 조각 미리보기. 다음 조각이 바뀌면 `NextChanged` 이벤트. 가이드선용으로 미리보기 상태(`IsPreviewVisible`, `PreviewPosition`, `CurrentRadius`) |
| 규칙 세트 | `RuleSet` | ScriptableObject | 모드 이름(`ModeName`)과 최고 점수 저장 키(`BestScoreKey`: `classic`, `shop`), 한 판에 켤 변형 규칙(휘핑크림·손님 주문·오븐 굽기·가게 평판)과 특수 조각 드롭 확률·연속 방지, 주문 수·가중치·시간·보너스 배수, 굽기 시간·발현 가중치·반죽끼리 머지 단계·부풀기 시간, 시작·최대 하트와 하트를 잃은 뒤 판정 유예, 배달 점수 배수. 모드마다 에셋 하나(`ClassicRuleSet`, `ShopRuleSet`). `GameManager.Rules` |
| 조각 정의 | `PieceKind`, `DropSpec` | enum, 구조체 | 조각 종류(일반·휘핑크림·반죽) + 단계 (특수 조각은 단계 -1) |
| 드롭 조각 뽑기 | `DropPicker` | 일반 클래스 (`Dropper`가 소유) | 다음에 떨어질 조각(`DropSpec`)을 규칙 세트에 따라 고른다. 연속 방지 기록을 가진다 |
| 조각 | `Piece` | MonoBehaviour | 종류(`Kind`)·단계에 맞는 외형·충돌체·질량. 충돌체는 원, `PieceTierConfig.UsesShapeCollider`가 켜진 조각(머핀·파이·홀케이크·웨딩케이크·반죽)은 스프라이트 Physics Shape를 1픽셀 오차로 단순화한 `PolygonCollider2D`(`UsesShapeCollider`, 처음 필요할 때 붙임, 단순화한 모양은 스프라이트별로 캐시하고 플레이 시작마다 비움). 외형이 바뀔 때마다(`ApplySpec`) 원·다각형을 다시 고른다. 경계선 판정용 위쪽 끝(`TopY`). 휘핑크림이 일반 조각으로 바뀜(`BecomeTier`). 반죽의 남은 굽기 시간(`BakeRemaining`, `BakeRemainingRatio`), 구워져 일반 조각이 되며 부풀기(`Bake`). 다른 조각과 닿으면 `GameManager`에 머지 요청. 그림(SpriteRenderer)은 자식 `Visual`에 있고 크기 스케일은 루트에 둔다(충돌체가 따라가게). 머지로 생기면 `PlayMergePop`으로 그림만 커졌다 돌아온다(배율·시간은 프리팹 인스펙터, 물리·판정은 그대로). 판매 발광(`SetSellGlow`: `Off`·`Selectable` 깜빡임·`Selected` 켜짐)은 `Visual` 아래 `SellGlow` 렌더러(Sprite-Unlit-Default 재질, 정렬 순서가 그림보다 1 작아 뒤에 그림)에 `PieceTierConfig.OutlineOf`의 외곽선(설정한 두께의 그림)을 쓴다. 두께·색·알파·주기는 켜져 있는 동안 매 프레임 `PieceTierConfig`에서 읽어 플레이 중 인스펙터 변경이 바로 보인다. 외형이 바뀌면 외곽선 그림을 바꾸고 끈다 |
| 머지 판정 | `MergeRule` | static 클래스 | 두 조각이 머지되는지, 결과 단계는 무엇인지 (반죽끼리 → 파이, 굽기 전 반죽과 다른 조각은 머지 안 함). 휘핑크림이 바뀔 대상인지(`TryGetWhipCreamTarget`) |
| 오븐 굽기 | `OvenBaker` | 일반 클래스 (`GameManager`가 소유) | 반죽의 굽기 시간 진행(`Tick`), 발현 단계 가중치 뽑기(`PickTier`), 반죽끼리 머지 단계. 규칙 세트가 없으면 `RuleSet` 기본값 |
| 점수 | `ScoreKeeper` | 일반 클래스 (`GameManager`가 소유) | 무엇에 몇 점인지(머지 점수, 주문 보너스 `AddOrderBonus`, 웨딩케이크 배달 점수 `AddDeliveryScore`), 점수 누적과 변경 알림 |
| 최고 점수 | `BestScores` | static 클래스 | 모드별 최고 점수를 기기(`PlayerPrefs`, 키 `BestScore.<BestScoreKey>`)에 저장하고 읽는다(`Get`). 판이 끝날 때 `Submit`: 기록보다 높을 때만 저장하고 신기록으로 알림 (같은 점수는 신기록 아님) |
| 손님 주문 | `OrderBoard`, `CustomerOrder` | 일반 클래스 (`GameManager`가 소유, 손님 주문이 켜졌을 때만) | 주문 슬롯(위 카드부터), 주문 뽑기(품목 1~3개, 가중치), 제한 시간(`Tick`)과 실패 알림, 판매한 슬롯 교체(`Replace`) |
| 게임오버 판정 | `DeadLineJudge` | 일반 클래스 (`GameManager`가 소유) | 경계선 위에 머문 시간을 재서 판정. 기본 규칙은 판 전체 타이머(`Tick` → 게임오버), 영업 모드는 조각별 타이머(`TickPerPiece` → 넘긴 조각 하나)와 하트를 잃은 직후 유예(`Hold`, 조각별 시간은 멈춤). 진행 상황(`Status`, `Progress`)을 읽기 전용으로 내보냄 |
| 가게 평판 | `ShopReputation` | 일반 클래스 (`GameManager`가 소유, 가게 평판이 켜졌을 때만) | 영업 모드 하트 수(`Hearts`, `MaxHearts`), 하트 잃기(`Lose`)와 판정 유예 시간(`GraceRemaining`), 배달로 하트 회복(`Recover`, 최대까지). 0이 됐는지만 알려 주고 폐점은 `GameManager`가 한다 |
| 조율 | `GameManager` | MonoBehaviour | 판 상태, 판 위 조각 목록, 조각 생성·삭제, 머지 실행, 게임오버·재시작, 웨딩케이크 배달(`Deliver`), 판이 끝날 때 최고 점수 제출(`BestScore`, `IsNewRecord`, `BestScoreOf`). 타이틀(`GameState.Title`), 판을 비우고 모드 선택 대기(`ShowModeSelect` → `GameState.Ready`), 판을 비우고 타이틀로(`ShowTitle` → `GameState.Title`), 모드의 규칙 세트로 시작(`StartGame`), 일시정지·재개(`Pause`, `Resume` → `GameState.Paused`) |
| 화면 흐름 | `ScreenFlow` | MonoBehaviour (HUD 캔버스) | 화면 사이 이동(`ToModeSelect`, `ToTitle`, `StartMode`, `PlayAgain`, `Pause`, `Resume`; 일시정지 중에도 `PlayAgain`·`ToModeSelect`·`ToTitle`로 하던 판을 버리고 나감)과 키 입력(입력 에셋 `Gameplay/Restart`: 게임오버에서만 다시 하기, `Gameplay/Pause`: 일시정지·재개). 화면이 통째로 바뀌는 이동은 `ScreenTransition`을 거친다. 판매를 Esc로 취소한 그 프레임에는 일시정지하지 않는다 |
| 전환 효과 | `ScreenTransition` | MonoBehaviour (HUD 캔버스) | 맨 위 덮개(`TransitionOverlay`)로 어두워졌다(0.25초) 가장 어두울 때 화면을 바꾸고 밝아진다(0.25초). 전환 중(`IsBusy`)엔 덮개가 입력을 막는다. `unscaledDeltaTime` |
| 겹쳐 뜨는 화면 나타나기 | `FadeInPanel` | MonoBehaviour (패널) | 켜질 때마다 `CanvasGroup` 알파를 0 → 1 (0.3초). 게임오버(폐점) 패널과 일시정지 패널에 붙는다 |
| 타이틀 화면 | `TitleView` | MonoBehaviour (HUD 캔버스) | 타이틀 일러스트(`Assets/Sources/titleBackground.jpeg`, 로고 포함)와 아래쪽 시작 버튼. 버튼이나 아무 키(입력 에셋 `Gameplay/Start`) → `ScreenFlow.ToModeSelect`. 설정 창이 열려 있거나 그 프레임에 닫혔으면(`SettingsView.BlocksStartKey`) 키로 시작하지 않는다. `Title`일 때만 보인다 |
| 설정 | `SettingsView` | MonoBehaviour (HUD 캔버스) | 타이틀 오른쪽 위 설정 버튼으로 여는 설정 창(`Title/SettingsPanel`): 효과음·배경음악 슬라이더 → `SoundVolume.Set`, 화면 줄 창모드·전체화면 버튼 → `DisplayMode.SetFullScreen` (고른 쪽 오른쪽 위에 `ui_check` 배지), 해상도 드롭다운(`TMP_Dropdown`) → `DisplayMode.SetWindowSize` (모니터에 들어가는 창모드 해상도만 나열, 전체화면일 때는 꺼 둠), 닫기 버튼과 Esc(입력 에셋 `Gameplay/Pause`). 열 때마다 저장값으로 맞춘다. `Title`일 때만 열리고 다른 상태가 되면 닫힌다 (#67, #83) |
| 타이틀 그림 맞춤 | `TitleBackgroundFit` | MonoBehaviour (타이틀 `Background`) | 로고가 잘리지 않게 AspectRatioFitter 방식을 고른다: 그림보다 넓은 화면은 꽉 채우고 위를 맞춰 아래만 자르고, `minFillAspect`(1.3)보다 좁은 화면은 그림 전체를 넣고 남는 곳을 타이틀 루트 Image(letterbox)로 칠한다 (#26) |
| 모드 선택 화면 | `ModeSelectView` | MonoBehaviour (HUD 캔버스) | 모드 버튼(클래식·영업)마다 규칙 세트를 연결. 버튼 글자는 모드 이름 + 켜진 변형 규칙 + 그 모드의 최고 점수 (화면이 켜질 때마다 다시 읽음). 화면 전체에 베이커리 내부 그림을 깔아 판을 가린다. 누르면 `ScreenFlow.StartMode`. `Ready`일 때만 보인다 |
| 룰지 | `RulebookView` | MonoBehaviour (HUD 캔버스) | 모드 선택 화면 오른쪽 위 물음표 버튼, 플레이 중 일시정지 버튼 왼쪽 도움말 버튼, 도움말 키(Gameplay/Help)로 여는 게임 설명서 창. `RulebookContent`의 장을 보여 주고 이전·다음 버튼(첫 장·마지막 장에서는 꺼짐)과 장 번호("2 / 4"), X로 닫기. 항목은 "번호. 요약" + 들여 쓴 설명 + 옆 캡처 그림으로 배치하고(그림은 왼쪽·오른쪽, 항목 사이 간격은 남는 높이에 맞춤), 설명의 `<link>` 말과 그림 위 자리에 동그라미, 둘 사이에 화살표를 `PixelMarks`로 그린다. `Ready`에서는 1장부터, `Playing`에서는 일시정지(ScreenFlow.Pause)하고 그 모드의 첫 장부터 열어 닫을 때 재개, `Paused`에서는 일시정지 패널 위에 연다. 그 밖의 상태가 되면 닫힌다. 열고 닫을 때 `OpenChanged`로 알려 `PauseView`가 그동안 패널을 숨긴다 |
| 마우스 힌트 | `HoverHint` | MonoBehaviour (버튼) | 버튼에 마우스를 올리면 캔버스에 하나 있는 힌트창(판 + 글자)을 글자 크기에 맞춰 커서 오른쪽 아래에 띄우고 커서를 따라간다 (캔버스 밖으로 나가면 왼쪽·위로 뒤집고, 그래도 넘치면 캔버스 안으로 밀어 넣음). 힌트창은 검정 70% 판 + 흰 글씨. 벗어나거나 누르거나 버튼이 꺼지거나 누를 수 없게 되면 숨긴다. 도움말 버튼·모드 선택 물음표 버튼에 붙어 있다 |
| 룰지 내용 | `RulebookContent` | ScriptableObject (`Assets/Settings/Rulebook.asset`) | 장(제목, 항목들)과 항목(요약, 설명, 캡처 그림과 크기 배율, 그림 위 동그라미 자리(그림에 대한 비율), 그림 왼쪽 여부, 화살표 여부) |
| 강조 표시 | `PixelMarks` | MaskableGraphic (룰지 창) | 손으로 두른 듯한 동그라미(`AddEllipse`, 끝이 시작점을 조금 지나침)와 휘어진 화살표(`AddArrow`)를 UI 도트(4단위) 격자의 한 도트 굵기 픽셀 선으로 그린다. 대각선 계단에서 겹치는 꺾임 도트는 뺀다 |
| 일시정지 | `PauseView` | MonoBehaviour (HUD 캔버스) | 오른쪽 위 일시정지 버튼(판이 시작된 뒤 게임오버 전까지 보이고, 플레이 중일 때만 누를 수 있음)과 일시정지 패널 메뉴(하던 게임 계속하기 → `ScreenFlow.Resume`, 다시 시작 → `PlayAgain`, 모드 선택 → `ToModeSelect`, 타이틀로 돌아가기 → `ToTitle`), 효과음·배경음악 슬라이더 → `SoundVolume.Set` (패널을 열 때 저장값으로 맞춤) |
| 화면 모드 | `DisplayMode` | static 클래스 | 전체화면·창모드를 기기(`PlayerPrefs`, 키 `display.fullscreen`, 기본 전체화면)에 저장하고 적용한다(`IsFullScreen`, `SetFullScreen`), 바뀌면 `Changed`. 전체화면은 항상 1920×1080의 `FullScreenWindow`(모니터 해상도를 따르지 않음). 창모드 해상도는 `Resolutions`(16:9·16:10·21:9·4:3, 세로 없음)에서 고르고(`SetWindowSize`, `WindowSize`, 키 `display.resolution`, 바뀌면 `ResolutionChanged`), 모니터보다 큰 것은 `AvailableResolutions`에서 뺀다. 고르지 않았거나 쓸 수 없으면 모니터의 85% 안에 들어가는 가장 큰 16:9 창(1920×1080 → 1600×900 → 1280×720 → 960×540). 플레이어를 켤 때 저장값을 적용한다. 에디터 Game 뷰에는 적용하지 않고 값만 저장 (#67, #83) |
| 음량 | `SoundVolume` | static 클래스 | 효과음·BGM 음량(0~1)을 기기(`PlayerPrefs`, 키 `volume.sfx`·`volume.bgm`, 기본 1)에 저장하고 읽는다(`Sfx`, `Bgm`, `Get`, `Set`), 바뀌면 `Changed`. 값만 들고 있고, `SoundPlayer`가 읽어 적용한다 |
| 사운드 데이터 | `SoundCatalog` | ScriptableObject (`Assets/Settings/SoundCatalog.asset`) | 순간별 효과음(칩 클립 + 드롭·머지에 겹치는 실제 소리 레이어)과 BGM 세 곡(메뉴·클래식·영업), 음량 순서(보상 > 경고 > 머지 > 드롭·UI > BGM), 드롭 피치·음량 흔들기, 같은 클립 동시 재생 제한, 경계선 경고 간격, 주문 임박 기준, 팡파레 덕킹. 머지 피치는 결과 단계마다 장음계 한 칸(`MergePitch`). 규칙은 [sound-style-guide.md](sound-style-guide.md) |
| 소리 재생 | `SoundPlayer` | MonoBehaviour (`SoundPlayer` 오브젝트) | `GameManager`·`Dropper` 이벤트를 듣고 `SoundCatalog`의 소리를 낸다. 효과음은 AudioSource 풀, BGM은 화면·모드에 맞춰 바꾼다(타이틀·모드 선택 → 메뉴, 판 → 모드 곡). 경계선 경고는 `DeadLineProgress`로 간격을 줄이며 반복, 주문 임박은 `Orders`의 남은 시간으로 한 번. 판매 소리는 `SellingChanged` 때 직전 상태와 비교해 고른다. 씬의 모든 버튼에 클릭음을 붙이되 자기 소리가 있는 버튼(`silentButtons`: 주문 카드·판매·배달·일시정지·계속하기)은 뺀다. `SoundVolume`을 반영. 지연 재생은 실제 시간이라 시간이 멈춰도 난다 |
| 파티클 데이터 | `ParticleFxConfig` | ScriptableObject (`Assets/Settings/ParticleFx.asset`) | 도트 크기(조각 도트 단위), 정렬 순서, 머지 묶음(가장 낮은·높은 결과 단계 두 개를 두고 결과 단계로 보간 `MergeBurst`), 단계별 색(`ColorsOf`), 웨딩케이크 완성 묶음·반짝이, 굽기 완료 부스러기·김. 묶음마다 개수·속도·도트 크기·수명·중력 배율·시작 반지름·위쪽 치우침. 색 규칙은 [art-style-guide.md](art-style-guide.md) "파티클" |
| 파티클 | `ParticleFx` | MonoBehaviour (`ParticleFx` 오브젝트, 재질 `Assets/Settings/ParticleFx.mat`) | `GameManager`의 `Merged`·`DoughBaked`를 듣고 그 자리에 네모 도트 파티클을 터뜨린다. 머지는 결과 단계가 높을수록 크게, 결과가 웨딩케이크면 큰 꽃가루 + 뒤따르는 반짝이, 굽기 완료는 구워진 단계 색 부스러기 + 김. 묶음마다 자식 `ParticleSystem` 하나(중력 배율이 달라서). 자식 다섯 개는 Edit Mode의 "파티클 시스템 다시 만들기"로 씬에 미리 만들어 두고 실행 중에는 Emit만 한다 (#84). 흰 도트 텍스처는 재질에 넣은 `Assets/Sprites/FX/particle_dot.png`. 정렬 순서는 만들 때 `ParticleFxConfig`에서 읽으므로 바꾸면 다시 만든다. `Restarted`나 타이틀·모드 선택으로 가면 남은 파티클을 지운다(`Clear`). 시간 기준이라 판매·일시정지 중엔 멈춘다 |
| 카메라 흔들림 | `CameraShake` | MonoBehaviour (Main Camera) | `Merged`의 결과 단계가 `minTier`(기본 6, 파이) 이상이면 흔든다. 세기(조각 도트 수)·시간은 `minTier` → 최고 단계로 보간, 일정 빈도로 반대쪽으로 튀며 줄어든다. 흔들림은 조각 도트 격자에 맞추고, URP가 이 카메라를 그리는 동안(`beginCameraRendering`~`endCameraRendering`)만 위치를 옮겨 조준 입력·좌표 변환은 늘 흔들리지 않은 카메라를 읽는다. `Restarted`·타이틀·모드 선택이면 멈춘다 |
| 화면 비율 맞춤 | `CameraFit` | MonoBehaviour (Main Camera) | 16:9 기준 화면(Orthographic Size 6 × 16:9) 전체가 늘 보이게 카메라 크기를 맞춘다: 16:9보다 좁으면(16:10, 4:3, 세로) 위아래를 넓혀 보고, 넓으면(21:9) 양옆을 더 본다. HUD 캔버스는 CanvasScaler Expand(기준 1920×1080)라 월드와 같은 비율로 줄어 월드에 붙는 UI(주문 카드·다음 조각·굽기 게이지)와 맞는다. 넓어진 화면을 `WorldBackground`가 못 덮으면 나무 타일(`bg_countertop_tile_above`·`_below`)을 둘레에 깐다. 해상도가 바뀌면 다시 맞춘다 (#26) |
| 드롭 가이드선 | `DropGuide` | MonoBehaviour (`Previews/DropGuide`, SpriteRenderer) | 현재 조각 미리보기가 보일 때(`Dropper.IsPreviewVisible`) 미리보기 아래에서 현재 조각 크기의 원을 아래로 굴려(`CircleCast`, 트리거 제외) 처음 닿는 곳까지 세로 점선을 그린다. 점선 텍스처는 코드에서 만들고 Tiled로 늘린다. 조각 도트 격자에 맞추고, 받침(-10)과 조각(1) 사이(-5)에 그린다 |
| 화면 | `Hud` | MonoBehaviour | 점수와 최고 점수(기록과 현재 점수 중 큰 쪽, 모드 선택 전엔 점수 패널째 숨김, 점수가 길어지면 패널 너비를 글자에 맞춤), 게임오버 패널의 이번 점수(크게)·최고 점수·"신기록!", "다음" 라벨과 품목 이름, 게임오버 패널(영업 모드는 "폐점" 문구, "다시 하기 (R)"·"모드 선택" 버튼 → `ScreenFlow`), 경계선 게이지 |
| 하트 | `HeartsView` | MonoBehaviour (HUD 캔버스) | 화면 가운데 위 하트 칸(최대 하트 수만큼). 하트를 잃으면 그 칸이 커졌다 흔들리며 빈 하트가 되고 화면이 짧게 붉게 번쩍임. 회복하면 그 칸이 하얗게 커졌다가 꽉 찬 하트로 돌아옴. 하트 칸은 룰셋 최대 하트 수 중 가장 큰 값만큼 Edit Mode의 "하트 칸 다시 만들기"로 씬에 미리 만들어 두고, 판의 최대 하트 수만큼만 켠다 (#84). 그림은 `ui_heart`. 가게 평판이 꺼져 있으면 숨김 |
| 배달 버튼 | `DeliveryButtonView` | MonoBehaviour (HUD 캔버스) | 오른쪽 위 "웨딩케이크 배달" 버튼. 글자 위에 배달원 그림(`ui_courier`, 누를 수 없으면 흐리게). 판에 웨딩케이크가 있을 때만(`CanDeliver`) 누를 수 있고, 받을 보상(`DeliveryScore`, `DeliveryGivesHeart`, `ScoreName`: "매출 +315 + 하트 1" / "매출 +315")을 보여 준다. 누르면 `GameManager.Deliver`. 가게 평판이 꺼져 있으면 숨김 |
| 굽기 게이지 | `BakeGaugeView` | MonoBehaviour (HUD 캔버스) | 굽기 전 반죽마다 위에 남은 굽기 시간 원형 게이지 (링이 줄어들며 연한 황금색 → 짙은 캐러멜색). 링 스프라이트는 코드에서 만든다 |
| 주문 카드·판매 입력 | `OrderCardsView` | MonoBehaviour (HUD 캔버스) | Container 왼편에 주문 카드(남은 시간, 품목 조각 그림 가로 3칸과 고른 품목의 체크 배지, 별 아이콘 + 보상 `GameManager.OrderBonusOf`, 판매 버튼). 카드 클릭 → 판매 시작·취소, 판 클릭 → 조각 고르기, Esc → 취소. 손님 주문이 꺼져 있으면 숨김. 카드의 `CanvasGroup`과 new! 그림자 글자는 Edit Mode의 "카드 연출 부품 다시 만들기"로 미리 만든다 (#84). 실행 중에 만드는 것은 판매 순간의 일회성 연출(사라지는 카드 복제, 날아가는 조각, 보상 글자)뿐 |
| 이벤트 타이머 | `EventTimers` | 일반 클래스 (`GameManager`가 소유, `GameManager.Timers`) | 특수 이벤트(#79)의 시간 기준 타이머(`After`, `Every`, `Cancel`). 플레이 중일 때만 흐르므로 판매·일시정지·앞발 드래그 중에는 함께 멈추고, 판이 끝나면(다시 시작·모드 선택·타이틀) 모두 지운다. 타이머가 없으면 아무것도 하지 않는다 (#89) |
| 앞발 드래그 | `PieceDragController` | MonoBehaviour (`PieceDrag` 오브젝트) | 판의 조각을 집어 오븐에 넣는 공통 조작. 호출하는 쪽이 `GameManager.SetDragFilter`로 집을 수 있는 조각을 정하면(판이 끝나면 지워짐) 그 조각은 외곽선이 깜빡인다(판매 발광과 같은 방식, `GameManager.LateUpdate`). 누르면 `DragPaw`(`ui_paw`)가 뻗어 와 조각을 잡고(`GameManager.BeginPieceDrag`: `GameState.Dragging`, 시간 정지, 조각은 판 목록·물리에서 빠짐) 포인터를 따라간다. 오븐(`OvenView.Contains`) 위에서 놓으면 오븐 입구로 끌려 들어가 줄어들며 `EndPieceDrag(true)`로 사라지고, 다른 곳이나 Esc면 집었던 자리로 돌아가 `EndPieceDrag(false)`. 결과는 `GameManager.PieceDragEnded(조각, 오븐에 넣었는지)`로 알리고 그 시점에 시간은 이미 흐른다. 앞발이 빠지는 연출은 그 뒤 이어 간다. `Dropper`는 집을 수 있는 조각을 누른 클릭을 드롭하지 않는다(`IsGrabbableAt`). 연출은 실제 시간 (#89) |
| 오븐 | `OvenView` | MonoBehaviour (`Oven` 오브젝트, 판 오른쪽 옆 월드) | 오븐 상태 표시(`SetState`: 평소 / 고장 / 예열 중 / 쿨다운). 평소·예열 중엔 옅은 연기, 고장엔 검은 연기 + 말풍선(`SetBubbleContent`로 그림·글자 교체), 상태마다 색을 곱한다. 연기 파티클 시스템·말풍선은 씬에 미리 만들어 두고 켜고 끄기만 한다. 앞발 드래그의 놓는 자리(`Contains`, `InsertPoint`)이고 끌고 올 때 살짝 밝아진다(`SetHover`). 판이 시작되기 전엔 숨김, 새 판이 시작되면 평소 상태. 상태가 정해지는 규칙은 각 이벤트가 맡는다 (#89) |
| 오븐 고장 | `OvenBreakdown` | MonoBehaviour (`OvenBreakdown` 오브젝트) | 위기 이벤트 (#90). `RuleSet.OvenBreakdown`이 켜진 판에서 시작 60~90초 사이(`BreakdownMinDelay/MaxDelay`) 무작위로 한 번 고장 → `Break`: `GameManager.SetBakingHalted(true)`(반죽 굽기·반죽끼리 머지 정지, `Dropper`가 `DropPicker.DoughChanceScale`을 `BrokenDoughChanceScale`(0.5)로 낮춰 반죽이 나올 확률 절반), `SetDragFilter`로 수리용 쿠키(`RepairTier`)만 집게 하고, 오븐 말풍선은 쿠키 그림 + "DRAG", 알림 "오븐 고장!". 못 고치고 `ShowerDelay`초가 지나면 `Shower`: `SpawnDebris`로 반죽 `ShowerCount`개가 판 위쪽 가로 한 줄에서 쏟아지고 `ShowerInterval`초마다 반복(그을린 색, `Piece.IsDebris`: 굽기·머지 없음, 경계선 판정은 받음, 게이지 없음). 쿠키를 오븐에 넣으면(`PieceDragEnded`) `GameManager.BeginMinigame`(`GameState.Minigame`, 시간 정지) + `OvenTempGame`(바늘 왕복 `NeedlePeriod`초, 초록 `NeedleGreenRatio`, 클릭으로 판정, 실제 시간). 성공 → `Repair`: 소나기 반죽만 `ClearDebris`, 굽기 재개, 알림 "오븐 수리 완료!", 다시 60~90초 뒤 고장 예약. 실패 → 쿠키만 사라지고 고장 유지. 고장 중에만 드래그 필터를 쥔다 (#93 예열이 평소 필터를 쥐고, 수리되면 되돌려 건다) |
| 생쥐 출몰 | `MouseRaid`, `MouseClickTarget` | MonoBehaviour (`MouseRaid` 오브젝트 + HUD 이미지 `HUD/Mouse`(`MouseClickTarget`)·`MouseCarried`·`MouseStompPaw`) | 위기 이벤트 (#91). `RuleSet.MouseRaid`가 켜진 판에서 `MouseMinDelay/MaxDelay`(45~75초)마다 `Appear`: `PickTarget`이 일반 조각(`IsPrey`: 반죽·휘핑크림·소나기 반죽·머지 중 제외) 중 단계가 가장 높은 것(같으면 벽에 더 가까운 것)을 고르고, 없으면 그 회차를 건너뛰고 다시 예약. 알림 `MouseAppears`("생쥐다!"·찍찍) → `Approach`(`MouseApproachSeconds`, 대상 쪽 판 바깥에서 달려와 조각 위치를 따라감) → `GameManager.BeginSnatch`로 조각을 판 목록·물리에서 빼고 `Drag`(`MouseDragSeconds`, 출구 쪽으로 달리며 가로로 끌고 감, `MoveSnatched`; 조각 그림은 `carried` 이미지로 복사해 UI 위에 그리고 원래 그림은 숨김) → 못 쫓으면 `Escape`(`escapeSpeed`로 빠르게 화면 밖까지, 클릭 불가) 후 `EndSnatch(false)`로 조각 소멸(점수·하트 그대로). 생쥐 이미지를 누르면(`MouseClickTarget`의 `IPointerDownHandler` → `Scare`; 누를 수 있는 동안만 raycastTarget이라 아래 UI를 막음) `EndSnatch(true, 끌려가던 자리를 벽 안쪽으로 맞춘 곳)`로 조각이 남고 `Stomp`: `stompPaw`(`ui_paw` 9-slice)가 앞발 드래그처럼 화면 밖 고정점(`pawAnchorViewport`)에서 팔 길이·기울기를 맞추며 `stompDown`초 만에 뻗어 와 쳐(`Stomped` 이벤트: 카메라 흔들림·`SoundPlayer`의 쿵 소리, `StartWave`: 생쥐 둘레로 `waveSpeed`로 퍼지는 원형 파동이 닿는 조각에 `waveLift` 위쪽 속도를 더해 물리로 떠올랐다 내려앉게 함) `stompHold` 동안 생쥐를 가리고 `stompUp`에 빠지며 `squashSprite`가 드러남 → `Flee`(놀란 그림 후 달리기로 화면 밖까지). 월드 위치는 `LateUpdate`에서 카메라로 캔버스에 옮겨 그린다 (그림 크기 `spriteScale` 0.75). `IsMouseAt`을 `Dropper`·`PieceDragController`가 봐서 생쥐 클릭은 드롭·집기로 쓰지 않는다. 생쥐는 `Time.deltaTime`·플레이 중에만 움직여 판매·일시정지·드래그·미니게임 동안 멈춘다. 판 비우기(`ClearBoard`)는 물린 조각도 지운다 |
| 오븐 예열 | `OvenPreheat` | MonoBehaviour (`OvenPreheat` 오브젝트) | 액티브 스킬 (#93). `RuleSet.OvenPreheat`가 켜진 판에서 `SetDragFilter(IsStarter)`로 켤 수 있을 때(오븐 `Normal`·예열 중/쿨다운 아님)만 도넛~홀케이크(`PreheatTimeOf` > 0)가 빛나고 집힌다. 오븐에 넣으면(`PieceDragEnded`) `Begin`: `Timers.After(예열 시간)` + `OvenState.Preheating`, 오븐 옆 풀무(`Oven/Bellows`)가 켜지고 클릭하면 `Pump`(`EventTimers.Reduce`로 `BellowsCut`초 단축, 총 `BellowsMaxCutRatio`까지, 시간 정지 없음; `Dropper`는 `IsBellowsAt` 클릭을 드롭으로 쓰지 않음). 완료 `Complete`: `PreheatBakeDuration`(5초) 동안 `GameManager.SetInstantBaking(true)`(판의 반죽을 `BakeAllDoughNow`로 굽고, 매 프레임 새 반죽도 구움; 소나기 반죽 제외) → 끝나면 쿨다운 `PreheatCooldown`(`OvenState.Cooldown`). 오븐이 `Broken`이 되면 예열 취소(쿨다운은 계속, 수리해 `Normal`이 되면 쿨다운이 남았을 때 다시 `Cooldown`). 고장 이벤트가 필터를 덮어쓰고 수리 뒤 `OvenView.StateChanged`에서 다시 건다. 남은 시간·쿨다운 글자는 `OvenView.SetStatusText`(고장이 아닐 때 오븐 말풍선에 "HEAT 12s" 등을 한 줄로 띄움, `statusFontSize`)와 `OvenView.SetGauge`(`Visual/StatusGauge`: 예열·바로 굽기가 줄어드는 게이지, 예열엔 풀무 한계 눈금), 쿨다운은 `OvenView.SetCooldownOverlay`(`Visual/CooldownOverlay`: 오븐 몸통을 덮은 푸른 막 메쉬를 매 프레임 부채꼴로 다시 만들어 12시부터 시계 방향으로 걷음) |
| 이벤트 알림 | `EventAnnouncer` | MonoBehaviour (`HUD/EventBanner`) | `Announce(EventAlert)`: 화면 중앙 큰 글씨(굵게 + #3B3030 그림자, 120)가 커졌다 제 크기로 머물다 사라지고(실제 시간, 일시정지 때만 멈춤), 항목이 켜 두었으면 `CameraShake.ShakeDots`로 흔들고, `Announced`로 `SoundPlayer`에 알려 `SoundCatalog.AlertOf` 소리를 낸다. 종류별 글씨·색·흔들림은 인스펙터 표 (#89) |
| 디저트 단계 사다리 | `DessertLadderView` | MonoBehaviour (`HUD/DessertLadder`) | 화면 오른쪽 아래 판(`Panel`)에 `PieceTierConfig`의 단계마다 조각 그림(`sprite`·`tint`, 긴 변 `iconMinSize`→`iconMaxSize`로 비슷한 크기)과 이름을 한 줄 3칸 ㄹ자로 놓고, 그 아래 그림자 길(가로 띠 + 줄 끝 반원, 뒤집힌 S자)을 깐다. 칸 사이 화살표(`ui_icon_arrow_right`를 돌려 씀)는 `showArrows`로 켜며 기본은 꺼짐. 판·칸·길은 씬에 미리 만들어 두고 실행 중에는 그리지 않는다: 인스펙터 메뉴 "사다리 다시 만들기"(`Rebuild`, 에디터 전용)가 지우고 다시 만들어 판 크기를 맞추고 씬을 저장한다. 길은 `ui_ladder_band`(가로로 늘림)·`ui_ladder_turn`·`ui_ladder_cap`(좌우로 뒤집어 씀)을 겹치지 않게 맞대 놓는다. 입력 에셋 `Gameplay/Ladder`(F1) → `LadderVisibility.Toggle` (판이 시작되기 전·화면 전환 중·룰지가 열린 동안은 무시). `HasStarted && LadderVisibility.IsShown`일 때만 `Panel`을 켠다. 이 오브젝트는 키를 받으려고 늘 켜 둔다 (#75) |
| 사다리 보임 저장 | `LadderVisibility` | static 클래스 | 디저트 단계 사다리 보임 여부를 PlayerPrefs(`ui.dessertLadder`, 기본 보임)에 저장하고 바뀌면 `Changed` |
| UI 클릭 판정 | `UiPointer` | static 클래스 | 화면 위치에 UI가 있는지. 판 클릭(드롭, 조각 고르기)이 UI 클릭과 겹치지 않게 |

- 일반 클래스로 둔 역할은 씬·프리팹에 컴포넌트를 추가하지 않는다. 인스펙터에서 고치는 값(`spawnGraceTime`, `gameOverDelay`, 드롭 범위·쿨다운)은 지금처럼 `GameManager`·`Dropper`에 있고, 판정 때 넘겨준다.
- `MergeRule`·`DeadLineJudge`는 판정만 한다. 조각을 만들고 지우거나 상태를 바꾸는 일은 `GameManager`가 한다.
- 외부에서 쓰는 `GameManager`의 API(`Score`, `State`, `Pieces`, `Config`, `SpawnPiece`, `Restart`, 이벤트)는 정리 전과 같다. 게이지용으로 `DeadLineStatus`, `DeadLineProgress`, `DeadLine`이, 규칙 세트용으로 `Rules`, `SpawnPiece(DropSpec, …)`가, 손님 주문용으로 `OrdersEnabled`, `Orders`, 판매(`BeginSelling`, `CancelSelling`, `ToggleSelect`, `CanSelect`, `CanSell`, `Sell`, `SellingSlot`, `SelectedPieces`), 상태 `GameState.Selling`, 이벤트 `OrdersChanged`, `SellingChanged`, `OrderCompleted`, `OrderFailed`가, 모드용으로 상태 `GameState.Ready`와 `StartGame(RuleSet)`이, 화면 흐름용으로 상태 `GameState.Title`·`GameState.Paused`·`GameState.Dragging`과 `HasStarted`, `IsPaused`, `ShowModeSelect`, `ShowTitle`, `Pause`, `Resume`이, 가게 평판용으로 `ReputationEnabled`, `Hearts`, `MaxHearts`, `InHeartLossGrace`, 이벤트 `HeartsChanged`, `HeartLost`가, 웨딩케이크 배달용으로 `CanDeliver`, `DeliveryGivesHeart`, `DeliveryScore`, `Deliver`, 이벤트 `HeartGained`, `Delivered`가, 최고 점수용으로 `BestScore`, `IsNewRecord`, `BestScoreOf(RuleSet)`가, 사운드·파티클용으로 이벤트 `Merged`(결과 단계, 반죽끼리였는지, 결과 조각이 생긴 자리), `WhipCreamChanged`, `DoughBaked`(발현 단계, 구워진 조각의 자리), `PieceImpact`(조각, 충돌 속도. `Piece`가 머지 없이 부딪힐 때 `ReportImpact`로 알림)와 `Dropper.Dropped`가, 주문 카드 보상 표시용으로 `OrderBonusOf(CustomerOrder)`가, 모드별 점수 이름(영업 "매출", 클래식 "혈당")용으로 `ScoreName`이 더해졌다.
- 실행하면 `GameState.Title`(타이틀)에서 시작하고, `ShowModeSelect`로 `GameState.Ready`(모드 선택)가 된다. 둘 다 `HasStarted`가 false라 판이 비어 있고, `IsPlaying`이 false라 드롭·머지·경계선 판정·굽기·주문 시간이 쉬고, R 재시작도 먹지 않으며, 손님 주문·가게 평판은 꺼져 있다(`OrdersEnabled`, `ReputationEnabled`).
- `ShowModeSelect`는 게임오버 뒤나 일시정지 중 모드 선택으로 돌아갈 때도 쓴다: 판의 조각을 지우고 점수를 0으로 되돌린다. 규칙 세트는 다음 `StartGame`에서 바뀐다. `ShowTitle`도 같고 상태만 `Title`이다.
- 최고 점수는 `EndGame`(게임오버·폐점)에서만 제출한다. 그래서 일시정지 메뉴의 다시 시작(`Restart`)·모드 선택(`ShowModeSelect`)·타이틀(`ShowTitle`)로 버린 판은 기록되지 않는다.
- 일시정지(`GameState.Paused`)는 플레이 중에만 들어간다(판매 중엔 안 됨). 판매와 같은 방식으로 `Time.timeScale`을 0으로 두고 원래 값을 기억했다가 `Resume`에서 되돌린다. 다른 화면으로 갈 때(`StartGame`, `Restart`, `ShowModeSelect`, `ShowTitle`)는 판매·일시정지로 멈춘 시간을 먼저 되돌린다.
- R 재시작 키는 `GameManager`에서 `ScreenFlow`로 옮겼다 (전환 효과를 거치게).
- `StartGame`은 규칙 세트를 바꾸고, 처음 쓸 때 그때 규칙으로 만들어 둔 `OrderBoard`·`OvenBaker`를 버린 뒤 `Restart`로 판을 연다. `Restart`(R)는 규칙 세트를 그대로 두므로 같은 모드가 이어진다. `Dropper`는 재시작 때 규칙 세트가 바뀌었으면 `DropPicker`를 새로 만든다.
- 판매 중 조각 표시는 `GameManager.RefreshSelectionLook`이 한곳에서 정한다: 밝기(`SetBrightness`)와 외곽선(`SetSellGlow`). 판매 시작·고르기·끝날 때, 판매 중에 조각이 생기거나 바뀔 때(`RefreshSelectionLookIfSelling`) 부른다 (#75).
- 판매 중(`GameState.Selling`)에는 `Time.timeScale`을 0으로 두어 물리·주문 시간이 멈추고, `IsPlaying`이 false라 드롭·머지·경계선 판정·굽기가 쉰다.
- 반죽은 `GameManager.SpawnPiece`가 만들 때 굽기 타이머를 시작한다. 구워지는 순간 `Piece.Bake`가 생성 시각을 다시 정해 `spawnGraceTime` 유예를 다시 받고, 잠들어 있던 몸체를 깨워 이미 닿아 있던 조각과의 머지·휘핑크림 변신이 바로 일어나게 한다.

## 한 판의 흐름

```
타이틀 시작 버튼·아무 키 ──▶ TitleView ──▶ ScreenFlow.ToModeSelect ──(ScreenTransition)──▶ GameManager.ShowModeSelect (Title → Ready)
타이틀 설정 버튼 ──▶ SettingsView.Open (Title일 때만) ──음량 슬라이더──▶ SoundVolume.Set / 창모드·전체화면──▶ DisplayMode.SetFullScreen / 해상도 드롭다운──▶ DisplayMode.SetWindowSize / 닫기·Esc ──▶ Close
물음표·도움말 버튼·Help 키 ──▶ RulebookView.Open (Ready 1장 / Playing은 일시정지 뒤 모드 첫 장 / Paused는 패널 위) ──이전·다음──▶ ShowPage ──▶ 항목 배치 + PixelMarks 동그라미·화살표 / X ──▶ Close. StateChanged(Ready·Paused가 아님) ──▶ Close. Esc(ScreenFlow) ──▶ 룰지가 열려 있으면 Close, 아니면 Ready에서 ToTitle
모드 선택 버튼 ──▶ ModeSelectView ──▶ ScreenFlow.StartMode ──(ScreenTransition)──▶ GameManager.StartGame(모드의 RuleSet) ──▶ Restart (Ready → Playing, 모드 선택 화면 숨김)
일시정지 버튼·Esc ──▶ PauseView·ScreenFlow ──▶ GameManager.Pause (Playing → Paused, 시간 정지) / 계속하기 버튼·Esc ──▶ GameManager.Resume
일시정지 메뉴 ──"다시 시작"──▶ ScreenFlow.PlayAgain ──(ScreenTransition)──▶ GameManager.Restart (같은 모드, 최고 점수 제출 없음)
             ──"모드 선택"──▶ ScreenFlow.ToModeSelect ──(ScreenTransition)──▶ GameManager.ShowModeSelect (판 비움, Ready)
             ──"타이틀로 돌아가기"──▶ ScreenFlow.ToTitle ──(ScreenTransition)──▶ GameManager.ShowTitle (판 비움, Title)
             ──음량 슬라이더──▶ SoundVolume.Set (PlayerPrefs 저장)
게임오버(폐점) 패널 (FadeInPanel로 나타남) ──"다시 하기"·R──▶ ScreenFlow.PlayAgain ──(ScreenTransition)──▶ GameManager.Restart (같은 모드)
                                         ──"모드 선택"──▶ ScreenFlow.ToModeSelect ──(ScreenTransition)──▶ GameManager.ShowModeSelect (판 비움, Ready)
Dropper ──(DropPicker.Pick: GameManager.Rules에 따라 DropSpec)──▶ GameManager.SpawnPiece
Piece 충돌 ──▶ GameManager.RequestMerge ──(MergeRule)──▶ 두 조각 삭제 + 결과 조각 생성 ──▶ ScoreKeeper.AddMergeScore
주문 카드 클릭 ──▶ OrderCardsView ──▶ GameManager.BeginSelling (Selling, 시간 정지)
  판 클릭 ──▶ OrderCardsView.SelectPieceAt ──▶ GameManager.ToggleSelect ──▶ SellingChanged ──▶ 카드·조각 밝기
  판매 버튼 ──▶ GameManager.Sell ──▶ 조각 삭제, ScoreKeeper.AddOrderBonus, OrderBoard.Replace, OrderCompleted (Playing으로)
GameManager.Update ──(OrderBoard.Tick)──▶ 시간 초과면 OrderFailed (슬롯엔 새 주문)
GameManager.Update ──(OvenBaker.Tick → PickTier)──▶ Piece.Bake (일반 조각, 0.3초 부풀기, 유예 다시) — 경계선 판정보다 먼저
GameManager.Update ──(DeadLineJudge.Tick)──▶ EndGame (기본 규칙)
GameManager.Update ──(ShopReputation 유예 중이면 DeadLineJudge.Hold, 아니면 TickPerPiece)──▶ 넘긴 조각 하나 삭제(점수 없음) + 하트 -1 (영업 모드)
OrderFailed (영업 모드) ──▶ 하트 -1
배달 버튼 ──▶ DeliveryButtonView ──▶ GameManager.Deliver ──▶ 가장 먼저 생긴 웨딩케이크 삭제, ScoreKeeper.AddDeliveryScore, 하트 3 미만이면 ShopReputation.Recover ──▶ HeartsChanged·HeartGained ──▶ HeartsView 회복 피드백
DeliveryButtonView.LateUpdate ──(GameManager.CanDeliver·DeliveryGivesHeart)──▶ 버튼 켜짐·보상 글자 (플레이 중일 때만 켜짐: 판매 중·폐점 뒤엔 꺼짐)
하트 -1 ──▶ ShopReputation.Lose (2초 판정 유예) ──▶ HeartsChanged·HeartLost ──▶ HeartsView 피드백, 0이면 EndGame (폐점)
GameManager.OrdersChanged·SellingChanged ──▶ OrderCardsView: 품목·판매 버튼 (남은 시간·위치는 LateUpdate)
Hud.LateUpdate ──(GameManager.DeadLineStatus·DeadLineProgress)──▶ 경계선 게이지
BakeGaugeView.LateUpdate ──(GameManager.Pieces의 반죽 BakeRemainingRatio)──▶ 반죽 위 굽기 게이지
Dropper.NextChanged (드롭·재시작·처음 채울 때) ──▶ Hud: NEXT 품목 이름 글자 (매 프레임 읽지 않음, 위치만 LateUpdate에서 미리보기에 맞춤)
EndGame (게임오버·폐점) ──▶ BestScores.Submit (기록보다 높으면 저장, IsNewRecord) ──▶ StateChanged ──▶ Hud: 이번 점수·최고 점수·신기록
Dropper.Dropped·GameManager 이벤트(Merged, WhipCreamChanged, DoughBaked, PieceImpact, StateChanged, SellingChanged, OrderCompleted, OrderFailed, HeartLost, Delivered, Restarted) ──▶ SoundPlayer ──(SoundCatalog, SoundVolume)──▶ 효과음·BGM
GameManager 이벤트(Merged, DoughBaked, Restarted, StateChanged) ──▶ ParticleFx ──(ParticleFxConfig)──▶ 머지·웨딩케이크·굽기 완료 파티클
GameManager.Merged ──▶ 새 조각 Piece.PlayMergePop (그림만 튀어나왔다 돌아옴)
GameManager 이벤트(Merged, Restarted, StateChanged) ──▶ CameraShake ──▶ 그릴 때만 Main Camera 위치 흔들기
Dropper 미리보기 상태 ──▶ DropGuide ──(CircleCast)──▶ 떨어질 자리까지 점선
ScoreChanged ──▶ Hud: 점수와 최고 (max(BestScore, 현재 점수), 저장은 판이 끝날 때만)
다시 하기 ──▶ GameManager.Restart (BestScore를 이 모드의 기록으로 다시 읽음) ──▶ DeadLineJudge·ScoreKeeper·ShopReputation·OrderBoard 초기화, Restarted ──▶ Dropper 큐·DropPicker 연속 방지 초기화 (규칙 세트가 바뀌었으면 DropPicker 새로)
```

## 변형 규칙이 들어갈 자리

"구현됨"이 없는 항목은 아직 구현하지 않았다. 각 타입의 `<remarks>`와 `GameManager`의 주석에 같은 내용이 있다.
(게임오버 진행 표시는 이슈 #5에서 구현했다: `DeadLineJudge.Status`·`Progress` → `Hud`의 경계선 게이지.)

| 변형 규칙 | 들어갈 곳 |
|---|---|
| 휘핑크림 출현·연속 방지 | `DropPicker.Pick` — 구현됨 (#7). 켜기·확률은 `RuleSet` |
| 휘핑크림이 처음 닿은 조각의 단계로 변함 | 구현됨 (#8). `MergeRule.TryGetWhipCreamTarget` 판정 → `GameManager.RequestMerge`가 `Piece.BecomeTier`로 단계만 바꾼다. 머지는 계속 닿아 있는 다음 접촉 콜백이 일반 판정으로 처리 |
| 반죽 출현·연속 방지 | `DropPicker.Pick` — 구현됨 (#7). 켜기·확률은 `RuleSet` |
| 반죽과 일반 조각 비머지, 반죽끼리 → 파이 | 구현됨 (#10). `MergeRule.TryGetResult` (파이 단계는 `RuleSet.doughMergeTier`) |
| 반죽 굽기 타이머·발현 | 구현됨 (#10). `OvenBaker`(시간 진행·가중치 뽑기) + `Piece.Bake`(일반 조각, 부풀기, 유예) + `BakeGaugeView`(남은 시간 게이지). 굽기 전 반죽은 휘핑크림 대상에서 빠지고 판매도 할 수 없다 (일반 조각만 대상) |
| 손님 주문 (뽑기·제한 시간·판매·보너스) | 구현됨 (#9). `OrderBoard`(주문) + `GameManager` 판매 API + `OrderCardsView`(입력·표시). 판 위 어떤 경로로 생긴 조각이든 판매할 수 있어 반죽(#10) 쪽에 따로 연결할 것은 없다 |
| 모드 구성 (클래식: 오븐 굽기, 영업: 휘핑크림·손님 주문·오븐 굽기) | 구현됨 (#11). `ClassicRuleSet`·`ShopRuleSet` 에셋 + `ModeSelectView` → `GameManager.StartGame` |
| 영업 모드 하트 (게임오버 대신 하트 -1, 그 조각만 삭제, 주문 실패 -1, 판정 유예, 0이면 폐점) | 구현됨 (#12). `ShopReputation`(하트·유예) + `DeadLineJudge.TickPerPiece`·`Hold` + `GameManager`(삭제·폐점) + `HeartsView`(표시·감소 피드백). 켜기·수치는 `RuleSet` |
| 웨딩케이크 배달 (배달 점수, 하트 회복) | 구현됨 (#13). `GameManager.Deliver`(조각 목록 앞쪽 = 가장 먼저 생긴 웨딩케이크 하나) + `ScoreKeeper.AddDeliveryScore`(웨딩케이크 score × `RuleSet.deliveryScoreMultiplier`) + `ShopReputation.Recover` + `DeliveryButtonView`(버튼) + `HeartsView`(회복 피드백). 판매 중에는 배달하지 않는다 |
| 모드별 최고 점수 (모드 선택 버튼, 플레이 중 BEST, 게임오버 화면 신기록) | 구현됨 (#14). `BestScores`(`PlayerPrefs`) + `RuleSet.bestScoreKey` + `GameManager.EndGame`(제출) + `Hud`·`ModeSelectView`(표시). 온라인 리더보드는 범위 밖 |
