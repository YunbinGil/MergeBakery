# Code structure

`Assets/Scripts/`의 역할 나눔과, [game-design.md](game-design.md)의 변형 규칙이 들어갈 자리. 규칙과 수치는 [game-rules.md](game-rules.md)에 있다.

## 역할

| 역할 | 타입 | 종류 | 하는 일 |
|---|---|---|---|
| 단계 데이터 | `PieceTierConfig` | ScriptableObject | 단계별 `name`·`radius`·`sprite`·`tint`·`score`, 드롭 가능 단계 수. 외형 적용(`ApplyLook`) |
| 드롭 입력 | `Dropper` | MonoBehaviour | 조준·드롭 입력, 쿨다운, 드롭 자리 막힘 검사, 현재·다음 조각 미리보기 |
| 드롭 단계 뽑기 | `DropPicker` | 일반 클래스 (`Dropper`가 소유) | 다음에 떨어질 단계를 고른다 |
| 조각 | `Piece` | MonoBehaviour | 단계에 맞는 외형·충돌체·질량. 다른 조각과 닿으면 `GameManager`에 머지 요청 |
| 머지 판정 | `MergeRule` | static 클래스 | 두 조각이 머지되는지, 결과 단계는 무엇인지 |
| 점수 | `ScoreKeeper` | 일반 클래스 (`GameManager`가 소유) | 무엇에 몇 점인지, 점수 누적과 변경 알림 |
| 게임오버 판정 | `DeadLineJudge` | 일반 클래스 (`GameManager`가 소유) | 경계선 위에 머문 시간을 재서 게임오버인지 판정. 진행 상황(`Status`, `Progress`)을 읽기 전용으로 내보냄 |
| 조율 | `GameManager` | MonoBehaviour | 판 상태, 판 위 조각 목록, 조각 생성·삭제, 머지 실행, 게임오버·재시작 |
| 화면 | `Hud` | MonoBehaviour | 점수, NEXT 라벨, 게임오버 패널, 경계선 게이지 |

- 일반 클래스로 둔 역할은 씬·프리팹에 컴포넌트를 추가하지 않는다. 인스펙터에서 고치는 값(`spawnGraceTime`, `gameOverDelay`, 드롭 범위·쿨다운)은 지금처럼 `GameManager`·`Dropper`에 있고, 판정 때 넘겨준다.
- `MergeRule`·`DeadLineJudge`는 판정만 한다. 조각을 만들고 지우거나 상태를 바꾸는 일은 `GameManager`가 한다.
- 외부에서 쓰는 `GameManager`의 API(`Score`, `State`, `Pieces`, `Config`, `SpawnPiece`, `Restart`, 이벤트)는 정리 전과 같다. 게이지용으로 `DeadLineStatus`, `DeadLineProgress`, `DeadLine`이 더해졌다.

## 한 판의 흐름

```
Dropper ──(DropPicker.Pick)──▶ GameManager.SpawnPiece
Piece 충돌 ──▶ GameManager.RequestMerge ──(MergeRule)──▶ 두 조각 삭제 + 결과 조각 생성 ──▶ ScoreKeeper.AddMergeScore
GameManager.Update ──(DeadLineJudge.Tick)──▶ EndGame
Hud.LateUpdate ──(GameManager.DeadLineStatus·DeadLineProgress)──▶ 경계선 게이지
Restart 입력 ──▶ GameManager.Restart ──▶ DeadLineJudge·ScoreKeeper 초기화, Restarted ──▶ Dropper 큐 초기화
```

## 변형 규칙이 들어갈 자리

아직 구현하지 않았다. 각 타입의 `<remarks>`와 `GameManager`의 주석에 같은 내용이 있다.
(게임오버 진행 표시는 이슈 #5에서 구현했다: `DeadLineJudge.Status`·`Progress` → `Hud`의 경계선 게이지.)

| 변형 규칙 | 들어갈 곳 |
|---|---|
| 휘핑크림 출현·연속 방지 | `DropPicker.Pick` (반환값을 "조각 종류 + 단계"로 넓힘) |
| 휘핑크림이 처음 닿은 조각의 단계로 변함 | `MergeRule` (변한 뒤 일반 판정) |
| 반죽 출현·연속 방지 | `DropPicker.Pick` |
| 반죽과 일반 조각 비머지, 반죽끼리 → 파이 | `MergeRule` |
| 반죽 굽기 타이머·발현 | `Piece` 쪽 새 역할 (조각 종류가 생긴 뒤) |
| 주문 완료 판정 | `GameManager.RequestMerge`에서 결과 조각이 생긴 직후 |
| 주문 보너스, 배달 점수 | `ScoreKeeper`에 점수 종류별 메서드 추가 |
| 영업 모드 하트 (게임오버 대신 하트 -1, 그 조각만 삭제) | `DeadLineJudge` (조각별 타이머) + `GameManager.Update` |
