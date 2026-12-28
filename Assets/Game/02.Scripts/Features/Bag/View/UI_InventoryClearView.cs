using System;
using UnityEngine;
using UnityEngine.UI;

// 상점과 정비에서 같은 확인창을 쓴다. 창은 인벤토리 바깥의 배낭과 상점 버튼까지 가린다.
internal sealed class UI_InventoryClearView
{
    private readonly Button _open;
    private readonly Transform _root;
    private GameObject _overlay;
    private Text _title, _message;
    private Button _accept, _cancel;
    private Func<bool> _confirm;
    private Image[] _lootIcons;

    public UI_InventoryClearView(RectTransform grid, Action<UI_InventoryClearView> request)
    {
        var panel = grid.parent;
        _root = panel.parent;
        var title = panel.GetComponentInChildren<Text>(true);
        var top = grid.anchorMax.y;
        Place(title.rectTransform, .018f, top, .706f, .995f);
        title.resizeTextForBestFit = true;
        title.resizeTextMinSize = 8;
        title.resizeTextMaxSize = title.fontSize;
        _open = ActionButton(panel, "ClearInventory", "비우기", CaravanUi.Tile, CaravanUi.Coral);
        Place((RectTransform)_open.transform, .716f, top + .008f, .978f, .987f);
        _open.onClick.AddListener(() => request(this));
    }

    internal UI_InventoryClearView(Transform root) { _root = root; }

    public void SetAvailable(bool available) => _open.interactable = available;

    public void Ask(int count, Func<bool> confirm, bool loot = false, Sprite[] icons = null)
    {
        if (_overlay == null) BuildDialog(loot);
        _confirm = confirm;
        _title.text = "공용 인벤토리를 비울까요?";
        _message.text = $"보관 중인 아이템 {count}개가 모두 삭제됩니다.\n장착한 장비는 유지됩니다.\n영혼석은 환불되지 않으며 되돌릴 수 없습니다.";
        if (loot)
        {
            _title.text = $"전리품 {count}개를 두고 갈까요?";
            _message.text = "이미 장착한 장비는 유지됩니다.";
            for (int i = 0; i < _lootIcons.Length; i++)
            {
                var icon = _lootIcons[i];
                icon.enabled = icons != null && i < icons.Length;
                if (!icon.enabled) continue;
                icon.sprite = icons[i];
                float center = .5f + .143f * (i - (icons.Length - 1) * .5f);
                Place(icon.rectTransform, center - .058f, .477f, center + .058f, .693f);
            }
            _accept.GetComponentInChildren<Text>().text = $"{count}개 포기";
        }
        _accept.gameObject.SetActive(true);
        _cancel.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = _accept };
        _cancel.GetComponentInChildren<Text>().text = loot ? "돌아가기" : "취소";
        _overlay.transform.SetAsLastSibling();
        _overlay.SetActive(true);
        _cancel.Select();
    }

    public void Close()
    {
        _confirm = null;
        if (_overlay != null) _overlay.SetActive(false);
    }

    private void Accept()
    {
        if (_confirm == null) return;
        var confirm = _confirm;
        _confirm = null;
        if (confirm())
        {
            Close();
            return;
        }
        _title.text = "저장하지 못했습니다";
        _message.text = "보관 상태와 저장 가능 여부를 확인한 뒤\n다시 시도해 주세요.";
        _accept.gameObject.SetActive(false);
        _cancel.navigation = new Navigation { mode = Navigation.Mode.None };
        _cancel.GetComponentInChildren<Text>().text = "닫기";
        _cancel.Select();
    }

    private void BuildDialog(bool loot)
    {
        var shade = CaravanUi.Layer(_root, "ClearInventoryDialog", new Color(.02f,.035f,.08f,.8f));
        shade.sprite = null;
        shade.raycastTarget = true;
        _overlay = shade.gameObject;
        var card = CaravanUi.Layer(shade.transform, "Card", CaravanUi.Slate);
        Place(card.rectTransform, .225f, .19f, .775f, .81f);
        if (!loot) CaravanUi.Trim(card.transform, true);
        _title = Label(card.transform, "", CaravanUi.Cream, 18);
        Place(_title.rectTransform, .03f, .732f, .97f, .98f);
        _message = Label(card.transform, "", CaravanUi.Muted, 13);
        Place(_message.rectTransform, .03f, .315f, .97f, .728f);
        _cancel = ActionButton(card.transform, "CancelClear", "취소", CaravanUi.Tile, CaravanUi.Cream);
        _accept = ActionButton(card.transform, "ConfirmClear", "모두 삭제", CaravanUi.Coral, CaravanUi.Ink);
        Place((RectTransform)_cancel.transform, .054f, .065f, .483f, .279f);
        Place((RectTransform)_accept.transform, .517f, .065f, .946f, .279f);
        if (loot)
        {
            Place(card.rectTransform, .306f, .277f, .694f, .723f);
            ForestLootUi.Skin(card, "dialog");
            ForestLootUi.Skin(_cancel.image, "back");
            ForestLootUi.Skin(_accept.image, "danger");
            _accept.GetComponentInChildren<Text>().color = CaravanUi.Cream;
            _title.resizeTextMaxSize = 13;
            _message.resizeTextMaxSize = 10;
            Place(_title.rectTransform, .05f, .71f, .95f, .939f);
            Place(_message.rectTransform, .04f, .293f, .96f, .469f);
            _lootIcons = new Image[6];
            for (int i = 0; i < _lootIcons.Length; i++)
            {
                var icon = _lootIcons[i] = CaravanUi.Layer(card.transform, "Unclaimed", Color.white);
                icon.type = Image.Type.Simple;
                icon.preserveAspect = true;
            }
        }
        _accept.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = _cancel };
        _cancel.onClick.AddListener(Close);
        _accept.onClick.AddListener(Accept);
    }

    private static Button ActionButton(Transform parent, string name, string caption, Color face, Color ink)
    {
        var image = CaravanUi.Layer(parent, name, face);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var text = Label(image.transform, caption, ink, 13);
        Place(text.rectTransform, .045f, .02f, .955f, .98f);
        return button;
    }

    private static Text Label(Transform parent, string content, Color color, int size)
    {
        var text = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = UiTypography.Strong;
        text.color = color;
        text.text = content;
        text.alignment = TextAnchor.MiddleCenter;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 8;
        text.resizeTextMaxSize = text.fontSize = size;
        text.raycastTarget = false;
        return text;
    }

    private static void Place(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
