using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 점수, 다음 조각 라벨, 게임오버 문구를 갱신한다. UI 오브젝트는 씬에 미리 만들어 둔다.
/// </summary>
public class Hud : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private Text scoreText;
    [SerializeField] private Text nextLabel;
    [SerializeField] private Transform nextPreview;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private float nextLabelOffset = 1.1f;

    private void OnEnable()
    {
        game.ScoreChanged += OnScoreChanged;
        game.StateChanged += OnStateChanged;
        OnScoreChanged(game.Score);
        OnStateChanged(game.State);
    }

    private void OnDisable()
    {
        game.ScoreChanged -= OnScoreChanged;
        game.StateChanged -= OnStateChanged;
    }

    private void LateUpdate()
    {
        // 화면 비율이 바뀌어도 라벨이 다음 조각 미리보기 위에 붙어 있게 한다.
        nextLabel.transform.position =
            worldCamera.WorldToScreenPoint(nextPreview.position + Vector3.up * nextLabelOffset);
    }

    private void OnScoreChanged(int score) => scoreText.text = $"Score: {score}";

    private void OnStateChanged(GameManager.GameState state) =>
        gameOverPanel.SetActive(state == GameManager.GameState.GameOver);
}
