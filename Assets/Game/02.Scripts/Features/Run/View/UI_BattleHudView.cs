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

    public Button WeaponToggle { get; private set; }
    private Text _weaponCaption;
    private string _basicLabel, _floatingLabel;

    public bool UsesPortraitCards { get; private set; }

    public Font EncounterCueFont => waveText.font;
    public Button SpeedButton => speedButton;
    public Button PauseButton => pauseButton;
    public IReadOnlyList<UI_MemberStatusView> MemberStatusViews => memberStatusViews;

    public void InitializeH1()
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
        top.GetComponent<UI_ZoneHudView>().InitializeH1();
        remainingText.color = CaravanUi.Gold;
        remainingText.font = UiTypography.Display;
        remainingText.fontSize = 16;
        CaravanUi.Panel(speedButton.GetComponent<Image>(), CaravanUi.Slate);
        CaravanUi.Panel(pauseButton.GetComponent<Image>(), CaravanUi.Slate);
        CaravanUi.Action(abandonButton, CaravanUi.Tile, CaravanUi.Coral);
        speedText.color = CaravanUi.Gold;
        pauseIcon.color = CaravanUi.Cream;
        UsesPortraitCards = LabProfile.Active is LabMode.Auto or LabMode.Command;
        bool selectByCard = LabProfile.Active == LabMode.Command;
        if (UsesPortraitCards)
        {
            CreateWeaponToggle((RectTransform)top);
            var layout = bottomPanel.GetComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.padding = new RectOffset(0, 0, 0, 9);
            layout.spacing = 6;
            bottomPanel.sizeDelta = new Vector2(0, 69 + UI_SkillButtonView.ActionHeight);
            bottomPanel.GetComponent<Image>().raycastTarget = selectByCard;
        }
        foreach (var card in memberStatusViews)
        {
            card.InitializeCaravan(UsesPortraitCards, selectByCard);
        }
    }

    private void CreateWeaponToggle(RectTransform top)
    {
        var image = CaravanUi.Layer(top, "WeaponToggle", CaravanUi.Teal);
        image.raycastTarget = true;
        var rect = image.rectTransform;
        rect.SetAsLastSibling();
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.sizeDelta = new Vector2(52, 38);
        // 좁은 화면에서는 중앙 구역 표시와 겹치지 않게 범위 버튼 아래로 옮긴다.
        rect.anchoredPosition = top.rect.width < 552 ? new Vector2(-130, -68) : new Vector2(-184, -26);
        WeaponToggle = image.gameObject.AddComponent<Button>();
        WeaponToggle.targetGraphic = image;

        _weaponCaption = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        var label = _weaponCaption.rectTransform;
        label.SetParent(rect, false);
        label.anchorMin = Vector2.zero;
        label.anchorMax = Vector2.one;
        label.offsetMin = label.offsetMax = Vector2.zero;
        _weaponCaption.raycastTarget = false;
        _weaponCaption.font = UiTypography.Strong;
        _weaponCaption.fontSize = 11;
        _weaponCaption.alignment = TextAnchor.MiddleCenter;
    }

    public void SetWeaponLabels(string basic, string floating)
    {
        _basicLabel = basic;
        _floatingLabel = floating;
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

    public void UpdateUI(int wave, int waveCount, int kills, int remaining, float speed, bool isPaused, bool floatingWeapons = true)
    {
        if (UsesPortraitCards)
        {
            _weaponCaption.text = floatingWeapons ? _floatingLabel : _basicLabel;
            _weaponCaption.color = floatingWeapons ? CaravanUi.Mint : CaravanUi.Cream;
            WeaponToggle.image.color = floatingWeapons ? CaravanUi.Teal : CaravanUi.Slate;
        }
        waveText.text = $"웨이브 {wave}/{waveCount}";
        killsText.text = $"처치 {kills}";
        remainingText.text = $"남은 적 {remaining}";
        pauseIcon.sprite = isPaused ? resumeSprite : pauseSprite;
        abandonButton.gameObject.SetActive(isPaused);
        speedText.text = $"×{speed:0.#}";
        pauseText.text = "";
    }
}
