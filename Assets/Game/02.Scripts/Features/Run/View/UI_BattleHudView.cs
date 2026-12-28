using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 전투 화면 상단의 웨이브·처치·남은 적·재생 조작과 하단 대원 카드.
public class UI_BattleHudView : MonoBehaviour
{
    [SerializeField] private RectTransform bottomPanel;
    [SerializeField] private Image pauseIcon;
    [SerializeField] private Sprite pauseSprite;
    [SerializeField] private Sprite resumeSprite;
    [SerializeField] private Text waveText;
    [SerializeField] private Text killsText;
    [SerializeField] private Text remainingText;
    [SerializeField] private Button speedButton;
    [SerializeField] private Text speedText;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Text pauseText;
    [SerializeField] private UI_MemberStatusView[] memberStatusViews;

    private RectTransform _pauseMenu;
    private UI_ZoneHudView _zone;
    private Text _location;

    public bool UsesPortraitCards { get; private set; }

    public Font EncounterCueFont => waveText.font;
    public Button SpeedButton => speedButton;
    public Button PauseButton => pauseButton;
    public IReadOnlyList<UI_MemberStatusView> MemberStatusViews => memberStatusViews;

    public void InitializeH1(bool forest = false)
    {
        var top = waveText.transform.parent;
        foreach (var bar in new[] { top, bottomPanel })
        {
            bar.GetComponent<Image>().color = Color.clear;
            var band = bar.GetComponentInChildren<UI_SafeAreaBleed>(true);
            if (band != null) band.GetComponent<Image>().enabled = false;
        }

        var counters = CaravanUi.Layer(top, "WavePanel", CaravanUi.Slate).rectTransform;
        counters.anchorMin = counters.anchorMax = Vector2.up;
        counters.sizeDelta = new Vector2(151, 32);
        counters.anchoredPosition = new Vector2(82, -24);
        waveText.rectTransform.anchoredPosition = new Vector2(48, -23);
        killsText.rectTransform.anchoredPosition = new Vector2(122, -23);
        if (LabProfile.Free) killsText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 32);
        waveText.alignment = killsText.alignment = TextAnchor.MiddleCenter;
        waveText.fontSize = killsText.fontSize = 11;
        waveText.font = killsText.font = UiTypography.Strong;
        speedText.font = UiTypography.Strong;
        waveText.color = CaravanUi.Cream;
        killsText.color = CaravanUi.Mint;

        var stage = CaravanUi.Layer(top, "StagePanel", CaravanUi.Slate).rectTransform;
        stage.anchorMin = stage.anchorMax = new Vector2(.5f, 1);
        stage.sizeDelta = new Vector2(118, 47);
        stage.anchoredPosition = new Vector2(0, -26);
        top.GetComponent<UI_ZoneHudView>().InitializeH1(forest);
        if (forest)
        {
            counters.gameObject.SetActive(false);
            waveText.enabled = killsText.enabled = remainingText.enabled = false;
            stage.sizeDelta = new Vector2(152, 32);
            stage.anchoredPosition = new Vector2(0, -21);
            CaravanUi.Trim(stage, true);
            CaravanUi.Trim(speedButton.transform);
            CaravanUi.Trim(pauseButton.transform);
        }
        remainingText.color = CaravanUi.Gold;
        remainingText.font = UiTypography.Display;
        remainingText.fontSize = 16;
        CaravanUi.Panel(speedButton.GetComponent<Image>(), CaravanUi.Slate);
        CaravanUi.Panel(pauseButton.GetComponent<Image>(), CaravanUi.Slate);
        CaravanUi.Action(abandonButton, CaravanUi.Tile, CaravanUi.Coral);
        if (forest && LabProfile.Free) BuildPauseMenu(top.GetComponent<UI_ZoneHudView>());
        speedText.color = CaravanUi.Gold;
        pauseIcon.color = CaravanUi.Cream;
        UsesPortraitCards = LabProfile.Free;
        // Keep the front lane above the cards without moving the combat projection.
        int faceSize = forest ? 28 : 40;
        int margin = forest ? 4 : 9;
        if (UsesPortraitCards)
        {
            var layout = bottomPanel.GetComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.padding = new RectOffset(0, 0, 0, margin);
            layout.spacing = 6;
            bottomPanel.sizeDelta = new Vector2(0, margin + UI_MemberStatusView.CardHeight(faceSize));
            bottomPanel.GetComponent<Image>().raycastTarget = UsesPortraitCards;
        }
        foreach (var card in memberStatusViews)
        {
            card.InitializeCaravan(UsesPortraitCards, UsesPortraitCards, faceSize);
        }
    }

    private void BuildPauseMenu(UI_ZoneHudView zone)
    {
        if (_pauseMenu != null) return;
        _zone = zone;
        _pauseMenu = ExpeditionUi.Box(transform, "PauseMenu", 0, 0, 1, 1);
        var veil = _pauseMenu.gameObject.AddComponent<Image>();
        veil.color = new Color(.025f, .031f, .066f, .61f);
        veil.raycastTarget = true;
        var menu = ForestWindow.Panel(_pauseMenu, "Window", "dialog", .306f, .307f, .694f, .769f);
        ForestWindow.Title(menu.transform, "일시정지", .773f, .89f);
        _location = ExpeditionUi.Label(menu.transform, "", .1f, .514f, .9f, .692f);
        _location.resizeTextMaxSize = 12;
        _location.color = ForestWindow.Sand;
        var resume = ExpeditionUi.Button(menu.transform, "Resume", "계속하기", .13f, .29f, .87f, .512f,
            pauseButton.onClick.Invoke);
        ForestWindow.Action(resume, "finish", 15);
        abandonButton.transform.SetParent(menu.transform, false);
        ForestWindow.Place((RectTransform)abandonButton.transform, .22f, .075f, .78f, .239f);
        ForestWindow.Action(abandonButton, "back", 11);
        var abandon = abandonButton.GetComponentInChildren<Text>(true);
        abandon.text = "원정 포기";
        abandon.color = CaravanUi.Coral;
        _pauseMenu.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (UsesPortraitCards) return;
        var maxItems = 0;
        foreach (var member in memberStatusViews)
        {
            var count = 0;
            foreach (var item in member.BattleItemViews)
            {
                if (item.gameObject.activeSelf)
                {
                    count++;
                }
            }
            maxItems = Mathf.Max(maxItems, count);
        }
        var rows = Mathf.Max(1, Mathf.CeilToInt(maxItems / 4f));
        var height = Mathf.Max(64, 37 + rows * 19 - 1 + 4);
        bottomPanel.sizeDelta = new Vector2(0, height);
    }

    [SerializeField] private Button abandonButton;
    public Button AbandonButton => abandonButton;
    public string EnemiesText => remainingText.text;

    public void UpdateUI(int wave, int waveCount, int kills, int remaining, float speed, bool isPaused, int lootCount = -1)
    {
        waveText.text = $"웨이브 {wave}/{waveCount}";
        killsText.text = lootCount < 0 ? $"처치 {kills}" : $"처치 {kills}\n전리품 {lootCount}";
        remainingText.text = $"남은 적 {remaining}";
        pauseIcon.sprite = isPaused ? resumeSprite : pauseSprite;
        abandonButton.gameObject.SetActive(isPaused);
        if (_pauseMenu != null)
        {
            if (isPaused)
            {
                _location.text = _zone.Label;
                if (!_pauseMenu.gameObject.activeSelf)
                {
                    _pauseMenu.SetAsLastSibling();
#if UNITY_EDITOR
                    var tools = transform.Find("PauseCheats");
                    if (tools != null) tools.SetAsLastSibling();
#endif
                }
            }
            _pauseMenu.gameObject.SetActive(isPaused);
        }
        speedText.text = $"×{speed:0.#}";
        pauseText.text = "";
    }
}
