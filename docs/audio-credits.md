# Audio credits

게임에 쓰는 오디오 파일의 출처와 라이선스. 규칙은 [sound-style-guide.md](sound-style-guide.md)를 따른다 (외부 소리는 CC0만).

## BGM

| 파일 | 쓰는 곳 | 원곡 | 작성자 | 출처 | 라이선스 |
|---|---|---|---|---|---|
| `Assets/Audio/Bgm/bgm_menu.ogg` | 타이틀, 모드 선택 | My Street (`my_street.ogg`) | congusbongus | [OpenGameArt](https://opengameart.org/content/my-street) | CC0 |
| `Assets/Audio/Bgm/bgm_play.ogg` | 클래식, 영업 (영업은 `SoundCatalog.shopBgmPitch` 배로 빠르게) | Dreamtune (`Dreamtune.ogg`) | Fupi | [OpenGameArt](https://opengameart.org/content/dreamtune) | CC0 |

- 두 파일은 원본 OGG를 이름만 바꿔 넣었다 (파일 크기가 원본과 같다). 가공은 게임 안 재생 속도(`shopBgmPitch`)뿐이다.

## 효과음

- `sfx_*`: [Tools/chip-sfx/generate.py](../Tools/chip-sfx/generate.py)로 직접 만든 소리. 파라미터는 그 파일에 있다.
- `tmp_*`: 같은 생성기로 만든 임시 소리. 실제 소리(CC0)로 바꾸면 이 표에 한 줄씩 더한다.
