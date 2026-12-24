using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 맵에서 연 정비 화면의 대원별 HP·배낭과 복귀 버튼.
public class UI_PrepView : MonoBehaviour
{
    [SerializeField] private RectTransform[] memberHpFills;
    [SerializeField] private Text titleText;
    [SerializeField] private Text[] memberTexts;
    [SerializeField] [UnityEngine.Serialization.FormerlySerializedAs("nextWaveButton")] private Button backToMapButton;
    // 가방·설명과 선택 취소(BagPresenter가 그린다)
    [SerializeField] private UI_BagView[] bagViews;
    [SerializeField] private UI_ItemInfoView itemInfoView;
    [SerializeField] private Button cancelButton;

    private Vector2 _layoutSize;
    private RectTransform[] _bagPanels;

    public Button BackToMapButton => backToMapButton;
    // 대원 자리 순서
    public IReadOnlyList<UI_BagView> BagViews => bagViews;
    public UI_ItemInfoView ItemInfoView => itemInfoView;
    public Button CancelButton => cancelButton;

    public UI_BagView CreateSharedInventory()
    {
        var panel = CaravanUi.Layer(transform, "SharedInventory", CaravanUi.Slate);
        panel.transform.SetAsLastSibling();
        var title = Instantiate(titleText, panel.transform, false);
        title.text = "공용 인벤토리";
        title.color = CaravanUi.Gold;
        title.font = UiTypography.Strong;
        title.fontSize = 12;
        title.alignment = TextAnchor.MiddleCenter;
        title.raycastTarget = false;
        Layout(panel.rectTransform, .025f, .572f, .49f, .872f);
        Layout(title.rectTransform, 0, .74f, 1, .99f);
        var grid = CaravanUi.Layer(panel.transform, "Grid", CaravanUi.Ink);
        Layout(grid.rectTransform, .018f, .04f, .982f, .74f);
        Layout((RectTransform)itemInfoView.transform, .025f, .224f, .49f, .55f);
        return bagViews[0].CreateInventory(grid.rectTransform, 5);
    }

    private static void Layout(RectTransform rect, float x, float y, float right, float top)
    {
        rect.anchorMin = new Vector2(x, y);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void LateUpdate()
    {
        UpdateButtonLabel(cancelButton);
        var size = ((RectTransform)transform).rect.size;
        if (size == _layoutSize)
        {
            return;
        }
        _layoutSize = size;
        for (int i = 0; i < memberTexts.Length; i++)
        {
            float x = .635f + i % 2 * .232f;
            float y = size.y * (.17f + i / 2 * .41f);
            if (_bagPanels != null)
            {
                y += 6;
                PlaceAtTop(_bagPanels[i], x, y - 16);
            }
            PlaceAtTop((RectTransform)bagViews[i].transform, x, y + 23);
            PlaceAtTop(memberTexts[i].rectTransform, x, y);
            PlaceAtTop((RectTransform)memberHpFills[i].parent, x, y + 17);
        }
    }

    private static void PlaceAtTop(RectTransform rect, float x, float distance)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(x, 1);
        rect.anchoredPosition = new Vector2(0, -distance);
    }

    private static void UpdateButtonLabel(Button button)
    {
        button.GetComponentInChildren<Text>(true).color = button.IsInteractable()
            ? new Color(236f / 255, 236f / 255, 236f / 255)
            : new Color(168f / 255, 172f / 255, 175f / 255);
    }

    public void UpdateUI(IReadOnlyList<string> memberLineList, IReadOnlyList<float> memberHpRatioList)
    {
        titleText.text = "정비";
        if (_bagPanels == null && LabProfile.Active != LabMode.Main)
        {
            _bagPanels = new RectTransform[bagViews.Length];
            _layoutSize = Vector2.zero;
            var box = titleText.transform.parent;
            box.Find("Backdrop").gameObject.SetActive(false);
            box.GetComponent<Image>().color = Color.clear;
            for (int i = 0; i < bagViews.Length; i++)
            {
                var body = CaravanUi.Layer(box, "BagBody", CaravanUi.Slate).rectTransform;
                _bagPanels[i] = body;
                body.pivot = new Vector2(.5f, 1);
                body.sizeDelta = new Vector2(108, 131);
            }
            CaravanUi.Action(backToMapButton, CaravanUi.Gold, CaravanUi.Ink);
            CaravanUi.Action(cancelButton, CaravanUi.Tile, CaravanUi.Cream);
            titleText.color = CaravanUi.Gold;
            titleText.rectTransform.anchoredPosition = new Vector2(0, -24);
            titleText.font = UiTypography.Display;
            titleText.fontSize = 17;
            foreach (var fill in memberHpFills) fill.GetComponent<Image>().color = CaravanUi.Mint;
        }
        for (var i = 0; i < memberTexts.Length; i++)
        {
            var hasMember = i < memberLineList.Count;
            memberTexts[i].gameObject.SetActive(hasMember);
            memberHpFills[i].parent.gameObject.SetActive(hasMember);
            if (hasMember)
            {
                memberTexts[i].text = memberLineList[i];
                memberHpFills[i].anchorMax = new Vector2(Mathf.Clamp01(memberHpRatioList[i]), 1);
            }
        }
    }
}
