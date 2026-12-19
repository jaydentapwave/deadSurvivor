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

    public void UpdateLabShopInfo(string description, string message)
    {
        if (descriptionText.transform.parent != transform)
        {
            descriptionText.transform.SetParent(transform, false);
            descriptionScroll.gameObject.SetActive(false);
            previewText.transform.parent.gameObject.SetActive(false);
            detailButton.gameObject.SetActive(false);
            var rect = descriptionText.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8f, 4f);
            rect.offsetMax = new Vector2(-8f, -4f);
        }
        descriptionText.text = string.IsNullOrEmpty(description) ? message :
            string.IsNullOrEmpty(message) ? description : description + "\n" + message;
        gameObject.SetActive(!string.IsNullOrEmpty(descriptionText.text));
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
