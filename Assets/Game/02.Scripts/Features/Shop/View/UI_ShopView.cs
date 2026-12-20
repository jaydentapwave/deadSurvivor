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

    public void SetLabLabels(LabCatalog lab, int stones, bool last)
    {
        var background = GetComponent<Image>();
        background.sprite = null;
        background.color = new Color(.08f, .12f, .13f, 1f);
        wallet.text = lab.Text("stones", stones);
        buy.GetComponentInChildren<Text>(true).text = lab.Text("buy");
        sell.GetComponentInChildren<Text>(true).text = lab.Text("sell");
        leave.GetComponentInChildren<Text>(true).text = lab.Text(last ? "lab" : "map");
    }

    public void UpdateUI(int stones, IReadOnlyList<ShopSlotDisplay> offers, string[] heroes, int member, string description, string message, bool buying, bool selling)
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
        if (LabProfile.Active == LabMode.Main)
            info.UpdateUI(description, message, false, false);
        else
            info.UpdateLabShopInfo(description, message);
        buy.gameObject.SetActive(buying);
        sell.gameObject.SetActive(selling);
    }
}

public struct ShopSlotDisplay
{
    public string Label;
    public Sprite Icon;
    public Color Color;
    public bool Sold;
}
