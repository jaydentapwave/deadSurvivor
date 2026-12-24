using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class UI_ShopView : MonoBehaviour
{
    [SerializeField]
    private Text wallet;
    [SerializeField]
    private Button[] slots;
    [SerializeField]
    private Image[] icons;
    [SerializeField]
    private Text[] slotLabels;
    [SerializeField]
    private Button[] tabs;
    [SerializeField] private UI_BagView[] bags;
    public IReadOnlyList<UI_BagView> Bags => bags;
    [SerializeField]
    private UI_ItemInfoView info;
    [SerializeField]
    private Button buy, sell, leave;
    public IReadOnlyList<Button> Slots => slots;
    public IReadOnlyList<Button> Tabs => tabs;
    public Button Buy => buy;
    public Button Sell => sell;
    public Button Leave => leave;
    public UI_BagView Bag => bags[_member];
    private int _member;
    public string WalletText => wallet.text;
    public IEnumerable<RectTransform> VisibleElements => slots.Concat(tabs).Concat(new[] { buy, sell, leave }).Where(b => b.gameObject.activeSelf).Select(b => (RectTransform)b.transform).Concat(new[] { wallet.rectTransform, (RectTransform)info.transform }).Concat(bags.Where(b => b.gameObject.activeSelf).Select(b => (RectTransform)b.transform));

    private Image[] _owners;
    private Image[] _tabTrim;
    private Image[] _offerTrim;

    public void SetCaravan(Sprite backdrop)
    {
        var background = GetComponent<Image>();
        background.sprite = backdrop;
        background.type = Image.Type.Simple;
        background.color = new Color32(148, 158, 185, 255);
        if (_owners != null) return;
        _owners = new Image[tabs.Length];
        _tabTrim = new Image[tabs.Length];
        _offerTrim = new Image[slots.Length];

        for (int i = 0; i < tabs.Length; i++)
        {
            var tab = tabs[i];
            var image = tab.image;
            CaravanUi.Panel(image, CaravanUi.Tile);
            var label = tab.GetComponentInChildren<Text>(true);
            label.color = CaravanUi.Cream;
            label.font = UiTypography.Strong;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 8;
            label.resizeTextMaxSize = 12;
            Place(label.rectTransform, .27f, .05f, .98f, .95f);
            var portrait = CaravanUi.Layer(tab.transform, "Owner", Color.white);
            _owners[i] = portrait;
            portrait.preserveAspect = true;
            Place(portrait.rectTransform, .025f, .065f, .26f, .935f);
            float centre = i % 2 == 0 ? .635f : .867f;
            float bottom = i < 2 ? .88f : .478f;
            Place(image.rectTransform, centre - .096f, bottom, centre + .096f, bottom + .09f);
            var frame = CaravanUi.Layer(transform, "BagFrame", CaravanUi.Slate);
            Place(frame.rectTransform, centre - .102f, bottom - .274f, centre + .102f, bottom + .1f);
            CaravanUi.Layer(frame.transform, "BagBody", CaravanUi.Slate, 2.5f);
            _tabTrim[i] = frame;
            CaravanUi.Layer(bags[i].transform, "Grid", CaravanUi.Ink, -2);
        }

        for (int i = 0; i < slots.Length; i++)
        {
            CaravanUi.Panel(slots[i].GetComponent<Image>(), CaravanUi.Tile);
            var tile = CaravanUi.Layer(slots[i].transform, "IconTile", CaravanUi.Ink);
            Place(tile.rectTransform, .018f, .08f, .235f, .92f);
            _offerTrim[i] = CaravanUi.Layer(transform, "Selection", CaravanUi.Mint);
        }
        CaravanUi.Action(buy, CaravanUi.Gold, CaravanUi.Ink);
        CaravanUi.Action(sell, CaravanUi.Gold, CaravanUi.Ink);
        CaravanUi.Action(leave, CaravanUi.Tile, CaravanUi.Cream);
        Place((RectTransform)leave.transform, .826f, .022f, .969f, .166f);
        wallet.color = CaravanUi.Gold;
        wallet.alignment = TextAnchor.MiddleCenter;
        wallet.font = UiTypography.Display;
        wallet.fontSize = 17;
    }

    public void ShowOwner(int member, Sprite portrait)
    {
        var image = _owners[member];
        image.sprite = portrait;
        image.enabled = portrait != null;
    }

    public UI_BagView Waiting { get; private set; }
    private Text _waitingLabel;

    public void CreateWaiting()
    {
        if (Waiting != null) return;
        var board = CaravanUi.Layer(transform, "WaitingWeapons", CaravanUi.Slate);
        Place(board.rectTransform, .534f, .022f, .817f, .188f);
        _waitingLabel = Instantiate(wallet, board.transform, false);
        _waitingLabel.font = UiTypography.Strong;
        _waitingLabel.fontSize = 10;
        _waitingLabel.alignment = TextAnchor.MiddleCenter;
        _waitingLabel.color = CaravanUi.Gold;
        _waitingLabel.raycastTarget = false;
        Place(_waitingLabel.rectTransform, .01f, .64f, .99f, 1f);
        var row = CaravanUi.Layer(board.transform, "WaitingRow", CaravanUi.Ink);
        Place(row.rectTransform, .015f, .07f, .985f, .64f);
        Waiting = bags[0].CreateWaitingRow(row.rectTransform);
        board.transform.SetAsLastSibling();
    }

    public void ShowWaiting(IReadOnlyList<BagCellDisplay> cells, int count)
    {
        _waitingLabel.text = $"대기 무기  {count}/{cells.Count}   ·   배낭으로 드래그";
        Waiting.UpdateUI(cells, false, true);
    }

    private Text _inspectionHelp;
    private Text[] _priceLabels;

    private void LayoutInspection(IReadOnlyList<ShopSlotDisplay> offers, string purchase, bool canBuy, string sale, bool canSell)
    {
        if (_inspectionHelp == null)
        {
            _inspectionHelp = Instantiate(wallet, transform, false);
            _inspectionHelp.name = "InspectionHelp";
            _inspectionHelp.text = "같은 무기 · 같은 등급\n겹쳐 놓으면 합성";
            _inspectionHelp.fontSize = 11;
            _inspectionHelp.resizeTextForBestFit = false;
            _inspectionHelp.color = CaravanUi.Muted;
            _inspectionHelp.font = UiTypography.Body;
            _inspectionHelp.raycastTarget = false;
            Place(_inspectionHelp.rectTransform, .042f, .022f, .25f, .145f);
            var board = CaravanUi.Layer(transform, "StockBoard", CaravanUi.Slate);
            Place(board.rectTransform, .034f, .022f, .248f, .948f);

            _priceLabels = new Text[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                var label = slotLabels[i];
                var price = Instantiate(label, slots[i].transform, false);
                _priceLabels[i] = price;
                price.name = "Price";
                price.raycastTarget = false;
                price.alignment = TextAnchor.MiddleRight;
                price.color = CaravanUi.Gold;
                price.font = UiTypography.Strong;
                label.alignment = TextAnchor.MiddleLeft;
                foreach (var part in new[] { label, price })
                {
                    part.resizeTextForBestFit = true;
                    part.resizeTextMinSize = 8;
                    part.resizeTextMaxSize = 12;
                    part.horizontalOverflow = HorizontalWrapMode.Wrap;
                }
                Place(icons[i].rectTransform, .034f, .14f, .221f, .86f);
                Place(label.rectTransform, .247f, .06f, .717f, .94f);
                Place(price.rectTransform, .73f, .06f, .97f, .94f);
            }
        }
        float row = Mathf.Min(.11f, .695f / Mathf.Max(1, offers.Count));
        for (int i = 0; i < offers.Count; i++)
        {
            var offer = offers[i];
            _priceLabels[i].text = offer.PriceLabel;
            slotLabels[i].color = Color.Lerp(offer.Color, Color.white, .65f);
            slots[i].image.color = offer.Selected ? CaravanUi.Teal : CaravanUi.Tile;
            slotLabels[i].font = offer.Selected ? UiTypography.Strong : UiTypography.Body;
            float top = .851f - i * row;
            Place((RectTransform)slots[i].transform, .042f, top - row + .015f, .24f, top);
            var frame = _offerTrim[i];
            frame.enabled = offer.Selected;
            Place(frame.rectTransform, .039f, top - row + .009f, .243f, top + .006f);
        }
        for (int i = offers.Count; i < _offerTrim.Length; i++) _offerTrim[i].enabled = false;
        Place(wallet.rectTransform, .038f, .855f, .244f, .946f);
        Place((RectTransform)info.transform, .258f, .17f, .525f, .948f);
        Place((RectTransform)buy.transform, .258f, .022f, .525f, .15f);
        Place((RectTransform)sell.transform, .258f, .022f, .525f, .15f);
        buy.gameObject.SetActive(sale == null);
        sell.gameObject.SetActive(sale != null);
        buy.interactable = canBuy;
        sell.interactable = canSell;
        var buyLabel = buy.GetComponentInChildren<Text>(true);
        buyLabel.text = purchase ?? "상품을 선택하세요";
        buyLabel.resizeTextForBestFit = true;
        buyLabel.resizeTextMinSize = 9;
        buyLabel.resizeTextMaxSize = 14;
        buyLabel.color = canBuy ? CaravanUi.Ink : CaravanUi.Muted;
        buy.image.color = canBuy ? CaravanUi.Gold : CaravanUi.Slate;
        leave.image.color = purchase == null && sale == null ? CaravanUi.Gold : CaravanUi.Tile;
        leave.GetComponentInChildren<Text>(true).color = purchase == null && sale == null ? CaravanUi.Ink : CaravanUi.Cream;
        if (sale != null)
        {
            sell.GetComponentInChildren<Text>(true).text = sale;
        }
    }

    private static void Place(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public void UpdateUI(int stones, IReadOnlyList<ShopSlotDisplay> offers, string[] heroes, int member, string description, string message, bool buying, bool selling, LabCatalog lab = null, string purchase = null, string sale = null, bool last = false, string stats = null)
    {
        wallet.text = $"영혼석 {stones}";
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].gameObject.SetActive(i < offers.Count);
            if (i >= offers.Count)
            {
                continue;
            }

            var offer = offers[i];
            slotLabels[i].text = offer.Label;
            slotLabels[i].color = offer.Color;
            icons[i].sprite = offer.Icon;
            icons[i].enabled = offer.Icon != null;
            slots[i].interactable = !offer.Sold;
        }

        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].gameObject.SetActive(i < heroes.Length);
            if (i >= heroes.Length)
            {
                continue;
            }

            tabs[i].GetComponentInChildren<Text>().text = i == member ? "✓ " + heroes[i] : heroes[i];
            tabs[i].image.color = i == member ? new Color(1f, .86f, .60f) : Color.white;
        }

        _member = member;
        if (lab != null)
        {
            if (_owners != null)
            {
                for (int i = 0; i < tabs.Length; i++)
                {
                    tabs[i].image.color = i == member ? CaravanUi.Teal : CaravanUi.Tile;
                    _tabTrim[i].color = i == member ? CaravanUi.Mint : CaravanUi.Ink;
                    _tabTrim[i].enabled = i < heroes.Length;
                }
            }
            wallet.text = lab.Text("stones", stones);
            leave.GetComponentInChildren<Text>(true).text = last ? lab.Text("lab") : "다음 구역";
            LayoutInspection(offers, purchase, buying, sale, selling);
            info.UpdateLabShopInfo(description, message, stats);
            return;
        }

        info.UpdateUI(description, message, false, false);
        buy.gameObject.SetActive(buying);
        sell.gameObject.SetActive(selling);
    }
}

public struct ShopSlotDisplay
{
    public string Label;
    public string PriceLabel;
    public bool Selected;
    public Sprite Icon;
    public Color Color;
    public bool Sold;
}
