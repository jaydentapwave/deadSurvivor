using UnityEngine;
using UnityEngine.UI;

// 결과 화면(V4): 승리·패배, 버틴 웨이브, 처치 수, 전투 시간, 로비로 버튼
public class UI_ResultView : MonoBehaviour
{
    [SerializeField] private Text outcomeText;
    [SerializeField] private Text wavesText;
    [SerializeField] private Text killsText;
    [SerializeField] private Text timeText;
    [SerializeField] private Button toLobbyButton;
    [SerializeField] private Color winColor = new(1f, 0.85f, 0.4f, 1f);
    [SerializeField] private Color loseColor = new(0.9f, 0.35f, 0.3f, 1f);

    public string Title => outcomeText.text;
    public string ClearedZonesText => wavesText.text;
    public Button ToLobbyButton => toLobbyButton;

    public void UpdateUI(RunOutcome outcome, bool abandoned, int cleared, int zones, int kills, float battleSeconds)
    {
        var isWin = outcome == RunOutcome.Win;
        outcomeText.text = isWin ? "승리" : abandoned ? "패배 — 포기" : "패배";
        outcomeText.color = isWin ? winColor : loseColor;
        wavesText.text = $"깬 구역 {cleared}/{zones}";
        killsText.text = $"처치 {kills}";
        var seconds = Mathf.FloorToInt(battleSeconds);
        timeText.text = $"전투 시간 {seconds / 60}:{seconds % 60:00}";
    }
}
