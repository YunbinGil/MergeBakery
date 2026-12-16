// Play Mode (#22): 사운드. 이벤트마다 맞는 클립이 SoundPlayer의 AudioSource에서 재생되는지, BGM 전환·팡파레 덕킹·음량 설정 반영.
// 테스트가 끝나면 최고 점수·음량을 원래 값으로 되돌린다.
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
var game = Object.FindFirstObjectByType<GameManager>();
var dropper = Object.FindFirstObjectByType<Dropper>();
var player = Object.FindFirstObjectByType<SoundPlayer>();
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { Debug.Log("T22 " + (ok ? "OK " : "FAIL ") + what); if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

int bestClassic = PlayerPrefs.GetInt(BestScores.KeyOf(classic), 0);
int bestShop = PlayerPrefs.GetInt(BestScores.KeyOf(shop), 0);
float sfxBefore = SoundVolume.Sfx, bgmBefore = SoundVolume.Bgm;
SoundVolume.Set(SoundVolume.Channel.Sfx, 1f);
SoundVolume.Set(SoundVolume.Channel.Bgm, 1f);

var sources = (System.Collections.Generic.List<AudioSource>)typeof(SoundPlayer).GetField("sfxSources", F).GetValue(player);
var bgm = (AudioSource)typeof(SoundPlayer).GetField("bgmSource", F).GetValue(player);
var recent = (System.Collections.IDictionary)typeof(SoundPlayer).GetField("recentPlays", F).GetValue(player);
void Clear() { foreach (var s in sources) { s.Stop(); s.clip = null; } recent.Clear(); }
AudioSource Src(string clip) => sources.FirstOrDefault(s => s.isPlaying && s.clip != null && s.clip.name == clip);
bool Played(string clip) => Src(clip) != null;
int CountPlaying(string clip) => sources.Count(s => s.isPlaying && s.clip != null && s.clip.name == clip);

try
{
    // 0) 타이틀: 메뉴 BGM
    Debug.Log("T22 step 0");
    game.ShowTitle();
    await Secs(0.1f);
    Check(bgm.isPlaying && bgm.clip.name == "bgm_menu" && bgm.pitch == 1f, $"title bgm {bgm.clip?.name}");

    // 1) 클래식 시작: 클래식 BGM
    Debug.Log("T22 step 1");
    game.StartGame(classic);
    await Secs(0.1f);
    Check(!Played("sfx_shop-bell"), "classic start: no door bell");
    Check(bgm.isPlaying && bgm.clip.name == "bgm_play" && bgm.pitch == 1f, $"classic bgm {bgm.clip?.name} x{bgm.pitch}");
    float bgmVol = bgm.volume;

    // 2) 드롭: 칩 + 실제 질감, 피치는 살짝 흔들림
    Debug.Log("T22 step 2");
    Clear();
    await Secs(0.6f);
    Check(dropper.DropAt(0f), "drop accepted");
    var drop = Src("sfx_drop");
    Check(drop != null && Played("tmp_drop-layer"), "drop chip + layer");
    Check(drop != null && Mathf.Abs(drop.pitch - 1f) <= 0.061f, $"drop pitch jitter {drop?.pitch:0.000}");
    game.Restart();
    await Secs(0.1f);

    // 3) 머지: 결과 단계 3 → 장음계 세 번째 (미, 반음 4개)
    Debug.Log("T22 step 2b");
    // 2b) 충돌: 떨어져 바닥에 부딪히면 충돌음. 작은 조각은 높게, 큰 조각은 낮게.
    AudioSource Assigned(string clip) => sources.FirstOrDefault(s => s.clip != null && s.clip.name == clip);
    Clear();
    game.SpawnPiece(0, new Vector2(-1.5f, 2f));
    await Wait.Until(() => Assigned("sfx_impact") != null, 4000);
    var small = Assigned("sfx_impact");
    Check(small != null && small.pitch > 1.1f, $"small piece impact pitch {small?.pitch:0.00}");
    game.Restart();
    await Secs(0.1f);
    Clear();
    game.SpawnPiece(6, new Vector2(0f, 2f));
    await Wait.Until(() => Assigned("sfx_impact") != null, 4000);
    var big = Assigned("sfx_impact");
    Check(big != null && big.pitch < 1f, $"big piece impact pitch {big?.pitch:0.00}");
    // 머지된 충돌은 충돌음 없이 머지음만
    game.Restart();
    await Secs(0.1f);
    int impacts = 0;
    System.Action<Piece, float> countImpact = (p, v) => impacts++;
    game.PieceImpact += countImpact;
    game.SpawnPiece(2, new Vector2(0f, -2f));
    game.SpawnPiece(2, new Vector2(0.05f, -1.9f));
    await Secs(0.1f);
    game.PieceImpact -= countImpact;
    Check(impacts == 0, $"merge contact makes no impact event ({impacts})");
    game.Restart();
    await Secs(0.1f);

    Debug.Log("T22 step 3");
    Clear();
    game.SpawnPiece(2, new Vector2(0f, -2f));
    game.SpawnPiece(2, new Vector2(0.05f, -1.9f));
    await Wait.Until(() => Played("sfx_merge"), 3000);
    var merge = Src("sfx_merge");
    Check(merge != null && Mathf.Abs(merge.pitch - Mathf.Pow(2f, 4f / 12f)) < 0.001f, $"merge tier3 pitch {merge?.pitch:0.000}");
    var layerSrc = sources.FirstOrDefault(s => s.clip != null && s.clip.name == "tmp_merge-layer");
    Check(layerSrc != null && layerSrc.pitch == 1f, "merge layer unpitched");
    Check(Mathf.Approximately(SoundCatalog.MergePitch(1), 1f) && Mathf.Abs(SoundCatalog.MergePitch(7) - Mathf.Pow(2f, 11f / 12f)) < 0.001f,
        "merge scale 1..7 = do..ti");
    game.Restart();
    await Secs(0.1f);

    // 4) 웨딩케이크: 팡파레 + BGM 덕킹 후 복귀
    Debug.Log("T22 step 4");
    Clear();
    game.SpawnPiece(7, new Vector2(0f, -1.5f));
    game.SpawnPiece(7, new Vector2(0.05f, -1.3f));
    await Wait.Until(() => Played("sfx_wedding-fanfare"), 3000);
    Check(Played("sfx_wedding-fanfare") && !Played("sfx_merge"), "wedding fanfare instead of merge");
    await Secs(0.3f);
    Check(bgm.volume < bgmVol * 0.5f, $"bgm ducked {bgm.volume:0.000}/{bgmVol:0.000}");
    await Secs(2.2f);
    Check(Mathf.Abs(bgm.volume - bgmVol) < 0.001f, $"bgm restored {bgm.volume:0.000}");
    game.Restart();
    await Secs(0.1f);

    // 5) 반죽끼리 → 파이 전용 소리
    Debug.Log("T22 step 5");
    Clear();
    game.SpawnPiece(DropSpec.Dough, new Vector2(0f, -2f));
    game.SpawnPiece(DropSpec.Dough, new Vector2(0.05f, -1.9f));
    await Wait.Until(() => Played("sfx_dough-pie"), 3000);
    Check(Played("sfx_dough-pie") && !Played("sfx_merge"), "dough + dough → pie sound");
    game.Restart();
    await Secs(0.1f);

    // 6) 굽기 완료: 오븐 띵 + 발현 단계의 부풀기
    Debug.Log("T22 step 6");
    Clear();
    string puff = null;
    System.Action<int> onBaked = tier => puff = "sfx_bake-puff-" + Mathf.Clamp(tier - 3, 0, 3);
    game.DoughBaked += onBaked;
    game.SpawnPiece(DropSpec.Dough, new Vector2(0f, -2f));
    await Wait.Until(() => puff != null, 10000);
    game.DoughBaked -= onBaked;
    Check(Played("tmp_oven-ding") && puff != null && Played(puff), $"oven ding + {puff}");
    game.Restart();
    await Secs(0.1f);

    // 7) 경계선 경고: 반복되고 간격이 줄어듦 → 게임오버 소리
    Debug.Log("T22 step 7");
    Clear();
    var warnTimes = new System.Collections.Generic.List<float>();
    var stuck = game.SpawnPiece(3, new Vector2(0f, 4.5f));
    stuck.Body.bodyType = RigidbodyType2D.Kinematic;
    stuck.Body.linearVelocity = Vector2.zero;
    bool wasPlaying = false;
    float startT = Time.time;
    while (game.State == GameManager.GameState.Playing)
    {
        bool now = Played("sfx_deadline-warning");
        if (now && !wasPlaying) warnTimes.Add(Time.time);
        wasPlaying = now;
        await Secs(0.02f);
        if (warnTimes.Count > 40 || Time.time - startT > 20f) break;
    }
    var gaps = warnTimes.Zip(warnTimes.Skip(1), (a, b) => b - a).ToList();
    Check(warnTimes.Count >= 3, $"warning repeats ({warnTimes.Count})");
    Check(gaps.Count >= 2 && gaps.Last() < gaps.First(), $"warning speeds up ({string.Join(",", gaps.Select(g => g.ToString("0.00")))})");
    Check(game.State == GameManager.GameState.GameOver && Played("sfx_game-over") && !Played("sfx_shop-closed"), "classic game over sound");

    // 8) 영업 시작: 영업 BGM, 판매 흐름 소리
    Debug.Log("T22 step 8");
    Clear();
    game.StartGame(shop);
    await Secs(0.1f);
    Check(Played("sfx_shop-bell"), "shop start: door bell (#24)");
    Check(bgm.isPlaying && bgm.clip.name == "bgm_play" && Mathf.Approximately(bgm.pitch, 1.15f), $"shop bgm {bgm.clip?.name} x{bgm.pitch}");
    Clear();
    game.BeginSelling(0);
    Check(Played("sfx_sell-start"), "sell start");
    Clear();
    game.CancelSelling();
    Check(Played("sfx_sell-cancel"), "sell cancel");

    // 고르기·해제·다 고름·판매 완료 (주문 품목을 판에 만들어 둔다)
    var order = game.Orders[0];
    var made = new System.Collections.Generic.List<Piece>();
    for (int i = 0; i < order.ItemCount; i++)
    {
        var p = game.SpawnPiece(order.TierAt(i), new Vector2(-2f + i * 2f, -2f));
        p.Body.bodyType = RigidbodyType2D.Kinematic;
        made.Add(p);
    }
    await Secs(0.1f);
    game.BeginSelling(0);
    Clear();
    game.ToggleSelect(made[0]);
    Check(Played(order.ItemCount == 1 ? "sfx_sell-ready" : "sfx_piece-select"), "select (or ready when 1 item)");
    Clear();
    game.ToggleSelect(made[0]);
    Check(Played("sfx_piece-deselect"), "deselect");
    foreach (var p in made) game.ToggleSelect(p);
    Check(game.CanSell, "all selected");
    Clear();
    game.Sell();
    // #24: 판매음은 조각이 카드에 다 담겨 손님이 받아 갈 때 (OrderCardsView.OrderHandedOver).
    Check(!Played("sfx_coin") && !Played("sfx_sell-cancel"), "no sound at sell press (no cancel sound)");
    await Secs(0.9f);
    Check(Played("sfx_coin") && !Played("sfx_sell-cancel"), "sold when handed over");
    await Secs(0.7f);
    Check(Played("sfx_new-order"), "new order after sale");

    // 9) 주문 시간 임박: 한 번만
    Debug.Log("T22 step 9");
    Clear();
    var remainingProp = typeof(CustomerOrder).GetProperty("Remaining");
    var hurryOrder = game.Orders.First(o => o.TimeLimit > 10f);
    remainingProp.SetValue(hurryOrder, 9.5f);
    await Secs(0.3f);
    // 재촉음은 0.15초라 이미 끝났을 수 있다: 재생에 쓰인 소스 수로 센다 (Clear가 클립을 비움).
    Check(sources.Count(s => s.clip != null && s.clip.name == "sfx_order-hurry") == 1, "order hurry once");

    // 10) 주문 실패: 따로 소리 없이 하트 감소음, 뒤에 새 주문
    Debug.Log("T22 step 10");
    Clear();
    remainingProp.SetValue(game.Orders[1], 0.05f);
    await Secs(0.2f);
    Check(Played("sfx_heart-lost") && game.Hearts == 2, $"order fail → heart lost sound (hearts {game.Hearts})");
    await Secs(0.6f);
    Check(Played("sfx_new-order"), "new order after fail");

    // 11) 배달: 배달음 + 하트 회복음
    Debug.Log("T22 step 11");
    var cake = game.SpawnPiece(8, new Vector2(0f, -2f));
    cake.Body.bodyType = RigidbodyType2D.Kinematic;
    await Secs(0.1f);
    Clear();
    Check(game.Deliver(), "deliver");
    Check(Played("tmp_delivered"), "delivered sound");
    await Secs(0.45f);
    Check(Played("sfx_heart-gained"), "heart gained after delivery");

    // 12) 휘핑크림 변신
    Debug.Log("T22 step 12");
    Clear();
    var target = game.SpawnPiece(1, new Vector2(2f, -2.5f));
    target.Body.bodyType = RigidbodyType2D.Kinematic;
    game.SpawnPiece(DropSpec.WhipCream, new Vector2(2f, -1.6f));
    await Wait.Until(() => Played("tmp_whip-cream"), 3000);
    Check(Played("tmp_whip-cream"), "whip cream sound");

    // 13) 일시정지 열기·닫기
    Debug.Log("T22 step 13");
    await Secs(0.3f);
    Clear();
    Check(game.Pause() && Played("sfx_pause-open"), "pause open");
    Clear();
    Check(game.Resume() && Played("sfx_pause-close"), "pause close");

    // 14) 공통 버튼 클릭음 (자기 소리 있는 버튼은 빠짐)
    Debug.Log("T22 step 14");
    var clickButtons = (System.Collections.Generic.List<Button>)typeof(SoundPlayer).GetField("clickButtons", F).GetValue(player);
    var silentButtons = (Button[])typeof(SoundPlayer).GetField("silentButtons", F).GetValue(player);
    Check(clickButtons.Count > 0 && !clickButtons.Intersect(silentButtons).Any(), $"click buttons {clickButtons.Count}, silent {silentButtons.Length}");
    Clear();
    var hudPlayAgain = (Button)new SerializedObject(Object.FindFirstObjectByType<Hud>()).FindProperty("playAgainButton").objectReferenceValue;
    hudPlayAgain.onClick.Invoke();
    Check(Played("sfx_button"), "button click");
    await Secs(0.8f);

    // 15) 동시 재생 제한: 같은 소리는 짧은 간격에 2개까지
    Debug.Log("T22 step 15");
    Clear();
    var cat = (SoundCatalog)typeof(SoundPlayer).GetField("catalog", F).GetValue(player);
    for (int i = 0; i < 5; i++) player.Play(cat.pieceSelect);
    Check(CountPlaying("sfx_piece-select") == cat.maxSameClip, $"same clip limit {CountPlaying("sfx_piece-select")}");

    // 16) 음량: BGM·효과음 설정이 바로 반영
    Debug.Log("T22 step 16");
    float full = bgm.volume;
    SoundVolume.Set(SoundVolume.Channel.Bgm, 0.5f);
    Check(Mathf.Abs(bgm.volume - full * 0.5f) < 0.001f, $"bgm volume setting {bgm.volume:0.000}");
    SoundVolume.Set(SoundVolume.Channel.Sfx, 0f);
    Clear();
    player.Play(cat.button);
    Check(!Played("sfx_button"), "sfx muted at 0");
    SoundVolume.Set(SoundVolume.Channel.Sfx, 1f);

    // 17) 폐점: 하트를 모두 잃으면 폐점 소리
    Debug.Log("T22 step 17");
    game.Restart();
    await Secs(0.1f);
    for (int i = 0; i < 3 && game.State != GameManager.GameState.GameOver; i++)
    {
        Clear();
        remainingProp.SetValue(game.Orders[0], 0.05f);
        await Secs(0.2f);
        if (game.State != GameManager.GameState.GameOver) await Secs(2.1f);
    }
    Check(game.State == GameManager.GameState.GameOver && Played("sfx_shop-closed") && !Played("sfx_game-over"), "shop closed sound");

    // 18) 신기록 징글
    Debug.Log("T22 step 18");
    PlayerPrefs.SetInt(BestScores.KeyOf(classic), 0);
    game.StartGame(classic);
    await Secs(0.1f);
    game.SpawnPiece(2, new Vector2(0f, -2f));
    game.SpawnPiece(2, new Vector2(0.05f, -1.9f));
    await Secs(0.5f);
    var s2 = game.SpawnPiece(3, new Vector2(0f, 4.5f));
    s2.Body.bodyType = RigidbodyType2D.Kinematic;
    await Wait.Until(() => game.State == GameManager.GameState.GameOver, 20000);
    Check(game.IsNewRecord, "new record");
    await Secs(1.3f);
    Check(Played("sfx_new-record"), "new record jingle after end sound");

    // 19) 모드 선택으로: 메뉴 BGM
    Debug.Log("T22 step 19");
    game.ShowModeSelect();
    await Secs(0.1f);
    Check(bgm.clip.name == "bgm_menu" && bgm.pitch == 1f, "mode select → menu bgm, pitch reset");
}
finally
{
    PlayerPrefs.SetInt(BestScores.KeyOf(classic), bestClassic);
    PlayerPrefs.SetInt(BestScores.KeyOf(shop), bestShop);
    SoundVolume.Set(SoundVolume.Channel.Sfx, sfxBefore);
    SoundVolume.Set(SoundVolume.Channel.Bgm, bgmBefore);
    PlayerPrefs.Save();
}
return (fails == 0 ? "ALL PASS: " : $"{fails} FAIL: ") + log;
