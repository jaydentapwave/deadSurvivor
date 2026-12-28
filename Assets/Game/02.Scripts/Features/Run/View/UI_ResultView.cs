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

    [SerializeField] private Text stones, experience, levels;
    [SerializeField] private Button retry;
    public string SoulText => stones.text;
    public string ButtonText => toLobbyButton.GetComponentInChildren<Text>(true).text;
    public Button RetryButton => retry;
    public string Title => outcomeText.text;
    public string ClearedZonesText => wavesText.text;
    public Button ToLobbyButton => toLobbyButton;

    public void ShowLabRecord(LabCatalog lab, int downed, string skills, string failure = null, ForestCastArt forest = null)
    {
        transform.Find("HelpBand").gameObject.SetActive(false);
        var box = (RectTransform)outcomeText.transform.parent;
        box.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 390);
        box.Find("Backdrop").gameObject.SetActive(false);
        CaravanUi.Panel(box.GetComponent<Image>(), CaravanUi.Slate);
        CaravanUi.Action(toLobbyButton, CaravanUi.Gold, CaravanUi.Ink);
        CaravanUi.Action(retry, CaravanUi.Tile, CaravanUi.Cream);
        CaravanUi.Trim(box, true);
        if (forest != null && box.Find("ExpeditionParty") == null)
        {
            var party = ExpeditionUi.Box(box, "ExpeditionParty", .15f, .80f, .85f, .96f);
            var heroes = lab.Rules.startExp;
            for (int i = 0; i < heroes.Length; i++)
            {
                var member = CaravanUi.Layer(party, "Member" + i, Color.white);
                member.type = Image.Type.Simple;
                member.sprite = forest.Member(heroes[i].characterId);
                member.preserveAspect = true;
                member.rectTransform.anchorMin = new Vector2((float)i / heroes.Length, 0);
                member.rectTransform.anchorMax = new Vector2((i + 1f) / heroes.Length, 1);
            }
        }
        outcomeText.font = UiTypography.Display;
        outcomeText.color = CaravanUi.Gold;
        wavesText.color = killsText.color = timeText.color = CaravanUi.Cream;
        stones.color = CaravanUi.Gold;
        experience.color = CaravanUi.Mint;
        levels.color = CaravanUi.Cream;
        killsText.text += "   " + lab.Text("recordDown", downed);
        levels.gameObject.SetActive(true);
        levels.text = (string.IsNullOrEmpty(failure) ? "" : failure + "\n") + lab.Text("recordSkills", skills);
        levels.rectTransform.sizeDelta = new Vector2(376, 68);
        levels.rectTransform.anchoredPosition = new Vector2(0, -80);
        var buttonRect = (RectTransform)toLobbyButton.transform;
        buttonRect.anchoredPosition = new Vector2(0, -139);
    }

    public void UpdateUI(RunOutcome outcome, bool abandoned, int cleared, int zones, int kills, float battleSeconds, int soulGain, int expGain, string leveled, SaveResult result, LabCatalog lab = null)
    {
        stones.text = $"영혼석 +{soulGain}";
        experience.text = $"경험치 +{expGain}";
        levels.text = result switch
        {
            SaveResult.SaveFailed => "저장하지 못했습니다",
            SaveResult.ReloadedExisting => "저장된 진행을 다시 불러왔습니다 — 이번 판 보상은 받지 못했습니다",
            _ => leveled.Length > 0 ? "레벨 업 " + leveled : ""
        };
        levels.gameObject.SetActive(levels.text.Length > 0);
        retry.gameObject.SetActive(result == SaveResult.SaveFailed);
        toLobbyButton.interactable = result != SaveResult.SaveFailed;
        var buttonRect = (RectTransform)toLobbyButton.transform;
        buttonRect.anchoredPosition = new Vector2(result == SaveResult.SaveFailed ? 65 : 0, buttonRect.anchoredPosition.y);
        toLobbyButton.GetComponentInChildren<Text>(true).text =
            outcome == RunOutcome.Win && result != SaveResult.ReloadedExisting ? "상점으로" : "지도로";
        var isWin = outcome == RunOutcome.Win;
        outcomeText.text = isWin ? "승리" : abandoned ? "패배 — 포기" : "패배";
        outcomeText.color = isWin ? winColor : loseColor;
        wavesText.text = $"깬 구역 {cleared}/{zones}";
        killsText.text = $"처치 {kills}";
        var seconds = Mathf.FloorToInt(battleSeconds);
        timeText.text = $"전투 시간 {seconds / 60}:{seconds % 60:00}";
        if (lab != null)
        {
            stones.text = lab.Text("gain", soulGain);
            experience.text = lab.Text("expGain", expGain);
            levels.text = leveled.Length > 0 ? lab.Text("levelGain", leveled) : "";
            outcomeText.text = lab.Text(isWin ? "won" : abandoned ? "abandoned" : "lost");
            wavesText.text = lab.Text("cleared", cleared, zones);
            killsText.text = lab.Text("kills", kills);
            timeText.text = lab.Text("duration", seconds / 60, seconds % 60);
            toLobbyButton.GetComponentInChildren<Text>(true).text = lab.Text("lab");
        }
    }
}
