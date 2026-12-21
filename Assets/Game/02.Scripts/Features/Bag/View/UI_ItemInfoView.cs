using UnityEngine;
using UnityEngine.UI;

// 아이템 설명과 수치 변화 미리보기(기획서 C절 V3). 미리보기는 간략 3줄 + "추가 변화 n개", 상세 보기 버튼으로 전체(스크롤)
public class UI_ItemInfoView : MonoBehaviour
{
    [SerializeField] private ScrollRect descriptionScroll;
    [SerializeField] private Text descriptionText;
    [SerializeField] private Text previewText;
    [SerializeField] private Button detailButton;
    [SerializeField] private Text detailButtonText;
    private UI_ItemIconView _iconView;

    public Button DetailButton => detailButton;

    private Text _inspectionStats;
    private GameObject _statCard;
    private Image _prepPreview;

    public void UpdateLabShopInfo(string description, string message, string stats)
    {
        detailButton.gameObject.SetActive(false);
        previewText.GetComponentInParent<ScrollRect>(true).gameObject.SetActive(false);
        var background = GetComponent<Image>();
        CaravanUi.Panel(background, CaravanUi.Slate);
        background.raycastTarget = false;
        foreach (var rect in new[] { (RectTransform)descriptionScroll.transform, descriptionScroll.viewport })
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(3, 3);
            rect.offsetMax = new Vector2(-3, -3);
        }

        descriptionText.supportRichText = true;
        descriptionText.resizeTextForBestFit = false;
        descriptionText.fontSize = 12;
        descriptionText.lineSpacing = .95f;
        descriptionText.color = CaravanUi.Cream;
        descriptionText.alignment = TextAnchor.UpperLeft;
        descriptionText.raycastTarget = false;
        if (_inspectionStats == null)
        {
            AddScrollIndicator();
            var group = descriptionScroll.content.GetComponent<VerticalLayoutGroup>();
            group.spacing = 4;
            group.padding = new RectOffset(2, 3, 3, 6);
            _statCard = new GameObject("StatsCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            _statCard.transform.SetParent(descriptionScroll.content, false);
            var cardImage = _statCard.GetComponent<Image>();
            CaravanUi.Panel(cardImage, CaravanUi.Ink);
            cardImage.raycastTarget = false;
            var cardLayout = _statCard.GetComponent<VerticalLayoutGroup>();
            cardLayout.padding = new RectOffset(5, 5, 5, 5);
            cardLayout.childControlHeight = true;
            cardLayout.childControlWidth = true;
            cardLayout.childForceExpandHeight = false;
            _inspectionStats = Instantiate(descriptionText, _statCard.transform, false);
            _inspectionStats.name = "MemberStats";
            _inspectionStats.color = CaravanUi.Cream;
        }
        string content = string.IsNullOrEmpty(message) ? description :
            $"<b><color=#FFAB92>{message}</color></b>\n\n{description}";
        if (descriptionText.text != content || _inspectionStats.text != stats)
        {
            descriptionText.text = content;
            descriptionText.gameObject.SetActive(!string.IsNullOrEmpty(content));
            _inspectionStats.text = stats;
            _statCard.SetActive(!string.IsNullOrEmpty(stats));
            LayoutRebuilder.ForceRebuildLayoutImmediate(descriptionScroll.content);
            descriptionScroll.verticalNormalizedPosition = 1;
        }
        gameObject.SetActive(true);
    }

    // 긴 비교표에서만 남은 분량을 표시한다. 드래그는 기존 설명 영역에서 받는다.
    private void AddScrollIndicator()
    {
        var track = CaravanUi.Layer(transform, "ScrollTrack", CaravanUi.Ink);
        var rect = track.rectTransform;
        rect.anchorMin = Vector2.right;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-5, 7);
        rect.offsetMax = new Vector2(-2, -7);
        var thumb = CaravanUi.Layer(rect, "ScrollThumb", CaravanUi.Mint);
        var indicator = track.gameObject.AddComponent<Scrollbar>();
        indicator.transition = Selectable.Transition.None;
        indicator.navigation = new Navigation { mode = Navigation.Mode.None };
        indicator.direction = Scrollbar.Direction.BottomToTop;
        indicator.handleRect = thumb.rectTransform;
        descriptionScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        descriptionScroll.verticalScrollbar = indicator;
    }

    private void InitializeIcon()
    {
        _iconView = ItemIconUtils.Create(transform);
        _iconView.rectTransform.anchorMin = Vector2.right;
        _iconView.rectTransform.anchorMax = Vector2.right;
        _iconView.rectTransform.pivot = Vector2.right;
        _iconView.rectTransform.anchoredPosition = new Vector2(-4f, 4f);
        _iconView.rectTransform.sizeDelta = new Vector2(32f, 32f);

    }

    // hasMoreLines = 간략 보기에서 숨긴 줄이 있다(상세 보기 버튼을 보인다)
    public void UpdateUI(string description, string preview, bool hasMoreLines, bool isDetailShown,
        Sprite icon = null, int rotation = 0)
    {
        if (_iconView == null)
        {
            InitializeIcon();
            if (LabProfile.Active != LabMode.Main)
            {
                CaravanUi.Panel(GetComponent<Image>(), CaravanUi.Slate);
                CaravanUi.Action(detailButton, CaravanUi.Tile, CaravanUi.Cream);
                descriptionText.color = CaravanUi.Cream;
                previewText.color = CaravanUi.Mint;
                _prepPreview = previewText.GetComponentInParent<ScrollRect>(true).GetComponent<Image>();
                CaravanUi.Panel(_prepPreview, CaravanUi.Ink);
                var tray = _prepPreview.rectTransform;
                tray.anchorMin = Vector2.zero;
                tray.anchorMax = Vector2.right;
                tray.offsetMin = new Vector2(49, 6);
                tray.offsetMax = new Vector2(-5, 65);
                var window = descriptionScroll.viewport;
                window.anchorMin = Vector2.zero;
                window.anchorMax = Vector2.one;
                window.offsetMin = window.offsetMax = Vector2.zero;
            }
        }

        if (_prepPreview != null)
        {
            bool empty = string.IsNullOrEmpty(description);
            bool comparing = !string.IsNullOrEmpty(preview);
            _prepPreview.gameObject.SetActive(comparing);
            var area = (RectTransform)descriptionScroll.transform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(10, comparing ? 68 : 10);
            area.offsetMax = new Vector2(-10, empty ? -45 : -9);
            descriptionText.alignment = empty ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
            descriptionText.fontSize = empty ? 13 : 12;
            descriptionText.supportRichText = true;
            if (empty)
                description = "<b><color=#79F5DA>장비 확인</color></b>\n\n배낭에서 장비를 눌러 효과를 확인하세요.\n장비를 끌어 위치를 바꿀 수 있어요.";
        }
        if (descriptionText.text != description)
        {
            descriptionText.text = description;
            descriptionScroll.verticalNormalizedPosition = 1;
        }
        previewText.text = preview;
        detailButton.gameObject.SetActive(hasMoreLines || isDetailShown);
        detailButtonText.text = isDetailShown ? "간략 보기" : "상세 보기";
        _iconView.UpdateUI(icon, rotation, new Rect(0f, 0f, 1f, 1f), Color.white);
    }
}
