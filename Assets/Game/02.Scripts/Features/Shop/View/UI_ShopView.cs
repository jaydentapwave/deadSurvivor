using System.Collections;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class UI_ShopView : MonoBehaviour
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
    public IEnumerable<RectTransform> VisibleElements
    {
        get
        {
            bool coversStock = _tooltip != null && _tooltip.gameObject.activeSelf && _inventory != null && _inventory.gameObject.activeSelf;
            if (!coversStock)
            {
                yield return wallet.rectTransform;
                foreach (var slot in slots)
                    if (slot.gameObject.activeSelf) yield return (RectTransform)slot.transform;
            }
            if (_reroll != null)
            {
                yield return (RectTransform)_reroll.transform;
            }
            foreach (var tab in tabs)
                if (tab.gameObject.activeSelf) yield return (RectTransform)tab.transform;
            foreach (var bag in bags)
                if (bag.gameObject.activeSelf) yield return (RectTransform)bag.transform;
            if (_inventory != null && _inventory.gameObject.activeSelf) yield return _inventory.rectTransform;
            if (_tooltip != null && _tooltip.gameObject.activeSelf) yield return _tooltip.rectTransform;
            else if (info.gameObject.activeSelf) yield return (RectTransform)info.transform;
            if (buy.gameObject.activeSelf && _tooltip == null) yield return (RectTransform)buy.transform;
            if (sell.gameObject.activeSelf && _tooltip == null) yield return (RectTransform)sell.transform;
            yield return (RectTransform)leave.transform;
        }
    }

    private Image[] _owners;
    private Image[] _tabTrim;
    private Image[] _offerTrim;

    public void SetCaravan(Sprite backdrop)
    {
        var background = GetComponent<Image>();
        background.sprite = backdrop;
        background.type = Image.Type.Simple;
        background.color = LabProfile.Free ? new Color32(20, 25, 19, 60) : new Color32(148, 158, 185, 255);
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
            float centre = i % 2 == 0 ? .655f : .877f;
            if (LabProfile.Free)
            {
                centre = i % 2 == 0 ? .12725f : .87275f;
                var ring = CaravanUi.Layer(tab.transform, "Medallion", Color.white);
                ForestLootUi.Skin(ring, "pc_portrait");
                ring.preserveAspect = true;
                Place(ring.rectTransform, .01f, .063f, .25f, .937f);
                Place(portrait.rectTransform, .052f, .19f, .208f, .81f);
                label.supportRichText = true;
                label.resizeTextMinSize = 7;
                label.resizeTextMaxSize = 10;
                Place(label.rectTransform, .267f, .025f, .984f, .975f);
            }
            var grid = (RectTransform)bags[i].transform;
            if (LabProfile.Free && grid.TryGetComponent<Image>(out var basePanel))
            {
                basePanel.enabled = false;
            }
            float bottom = i < 2 ? .88f : .478f;
            if (LabProfile.Free)
            {
                bottom = i < 2 ? .799f : .354f;
            }
            grid.anchorMin = grid.anchorMax = new Vector2(centre, bottom - .01f);
            grid.anchoredPosition = Vector2.zero;
            Place(image.rectTransform, centre - .096f, bottom, centre + .096f, bottom + .09f);
            var frame = CaravanUi.Layer(transform, "BagFrame", CaravanUi.Slate);
            _tabTrim[i] = frame;
            if (LabProfile.Free)
            {
                Place(frame.rectTransform, centre - .10275f, bottom - .313f, centre + .10275f, bottom + .105f);
            }
            else
            {
                Place(frame.rectTransform, centre - .102f, bottom - .274f, centre + .102f, bottom + .1f);
                CaravanUi.Layer(frame.transform, "BagBody", CaravanUi.Slate, 2.5f);
                CaravanUi.Layer(bags[i].transform, "Grid", CaravanUi.Ink, -2);
            }
        }

        for (int i = 0; i < slots.Length; i++)
        {
            CaravanUi.Panel(slots[i].GetComponent<Image>(), CaravanUi.Tile);
            if (!LabProfile.Free)
            {
                var tile = CaravanUi.Layer(slots[i].transform, "IconTile", CaravanUi.Ink);
                Place(tile.rectTransform, .018f, .08f, .235f, .92f);
            }
            _offerTrim[i] = CaravanUi.Layer(transform, "Selection", CaravanUi.Mint);
        }
        CaravanUi.Action(buy, LabProfile.Free ? CaravanUi.Teal : CaravanUi.Gold, CaravanUi.Ink);
        CaravanUi.Action(sell, CaravanUi.Gold, CaravanUi.Ink);
        CaravanUi.Action(leave, CaravanUi.Tile, CaravanUi.Cream);
        if (LabProfile.Free)
        {
            BuildLoot();
        }
        else
        {
            Place((RectTransform)leave.transform, .801f, .025f, .978f, .17f);
        }
        wallet.color = CaravanUi.Gold;
        wallet.alignment = TextAnchor.MiddleCenter;
        wallet.font = UiTypography.Display;
        wallet.fontSize = 17;
    }

    public void ShowOwner(int member, Sprite portrait)
    {
        var image = _owners[member];
        image.type = Image.Type.Simple;
        image.sprite = portrait;
        image.enabled = portrait != null;
    }

    public UI_BagView Waiting { get; private set; }
    private Text _waitingLabel, _hint, _newBadge;
    private Image _inventory, _tooltip, _flight, _ghost;
    private Button _close;
    private int _offerPointer;
    private Coroutine _delivery;
    public event System.Action Dismiss;
    public event System.Action<int, BagTarget?> OfferDragged, OfferDropped;

    private Text Caption(Transform parent, string name, string content, Color color, int size)
    {
        var label = Instantiate(wallet, parent, false);
        label.name = name;
        label.text = content;
        label.font = UiTypography.Strong;
        label.fontSize = size;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 8;
        label.resizeTextMaxSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    public void InitializeInspection()
    {
        if (_tooltip != null)
        {
            return;
        }
        if (!LabProfile.Free)
        {
            _inventory = CaravanUi.Layer(transform, "SharedInventory", CaravanUi.Slate);
            Place(_inventory.rectTransform, .304f, .202f, .537f, .98f);
            _waitingLabel = Caption(_inventory.transform, "Title", "", CaravanUi.Gold, 13);
            Place(_waitingLabel.rectTransform, .025f, .884f, .975f, .99f);
            var row = CaravanUi.Layer(_inventory.transform, "InventoryGrid", CaravanUi.Ink);
            Place(row.rectTransform, .065f, .026f, .935f, .88f);
            Waiting = bags[0].CreateInventory(row.rectTransform, 2);
            _inventory.transform.SetAsLastSibling();
        }
        if (LabProfile.Free)
        {
            _hint = Caption(transform, "LootHint", "", CaravanUi.Cream, 12);
            _hint.enabled = false;
            Place(_hint.rectTransform, LootLeft, .314f, LootRight, .373f);
        }
        else
        {
            var footer = CaravanUi.Layer(transform, "ShopFeedback", CaravanUi.Ink);
            Place(footer.rectTransform, .304f, .025f, .788f, .17f);
            _hint = Caption(footer.transform, "Message", "", CaravanUi.Cream, 12);
            Place(_hint.rectTransform, .025f, .06f, .975f, .94f);
        }
        _tooltip = CaravanUi.Layer(transform, "ItemTooltip", CaravanUi.Gold);
        _tooltip.raycastTarget = true;
        if (LabProfile.Free) BuildLootDetail();
        else CaravanUi.Layer(_tooltip.transform, "Body", CaravanUi.Slate, 1.5f);
        _close = CaravanUi.Layer(_tooltip.transform, "Close", CaravanUi.Ink).gameObject.AddComponent<Button>();
        _close.targetGraphic = _close.GetComponent<Image>();
        _close.targetGraphic.raycastTarget = true;
        _close.transform.SetAsLastSibling();
        if (LabProfile.Free) _close.image.color = Color.clear;
        Place((RectTransform)_close.transform, .81f, .889f, .98f, .988f);
        Place(Caption(_close.transform, "Label", "×", CaravanUi.Cream, 19).rectTransform, 0, 0, 1, 1);
        _close.onClick.AddListener(() => Dismiss?.Invoke());
        if (!LabProfile.Free) Place(Caption(_tooltip.transform, "Heading", "아이템 정보", CaravanUi.Gold, 13).rectTransform, .04f, .895f, .78f, .99f);
        var clear = gameObject.AddComponent<EventTrigger>();
        Listen(clear, EventTriggerType.PointerClick, pointer =>
        {
            // 셀에서 올라온 클릭은 선택·드롭 결과를 지우지 않는다.
            if (pointer.pointerPressRaycast.gameObject == gameObject &&
                pointer.pointerCurrentRaycast.gameObject == gameObject) Dismiss?.Invoke();
        });
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            var events = slots[i].gameObject.AddComponent<EventTrigger>();
            Listen(events, EventTriggerType.BeginDrag, pointer =>
            {
                pointer.eligibleForClick = false;
                if (_ghost != null || !slots[index].interactable) return;
                _offerPointer = pointer.pointerId;
                HideTooltip();
                _ghost = MovingIcon(index, "DragIcon");
                _ghost.rectTransform.position = icons[index].transform.position;
            });
            Listen(events, EventTriggerType.Drag, pointer =>
            {
                if (_ghost == null || pointer.pointerId != _offerPointer) return;
                RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)transform, pointer.position,
                    pointer.pressEventCamera, out var point);
                _ghost.transform.position = point;
                OfferDragged?.Invoke(index, BagPointerUtils.FindTarget(pointer, Vector2Int.zero));
            });
            Listen(events, EventTriggerType.EndDrag, pointer =>
            {
                if (_ghost == null || pointer.pointerId != _offerPointer) return;
                Destroy(_ghost.gameObject);
                _ghost = null;
                OfferDropped?.Invoke(index, BagPointerUtils.FindTarget(pointer, Vector2Int.zero));
            });
        }
    }

    private static void Listen(EventTrigger events, EventTriggerType type, System.Action<PointerEventData> callback)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => callback((PointerEventData)data));
        events.triggers.Add(entry);
    }

    private Image MovingIcon(int index, string name)
    {
        var image = Instantiate(icons[index], transform, false);
        image.name = name;
        image.raycastTarget = false;
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.one * .5f;
        image.rectTransform.sizeDelta = new Vector2(54, 42);
        image.transform.SetAsLastSibling();
        return image;
    }

    public void ShowWaiting(IReadOnlyList<BagCellDisplay> cells, int count)
    {
        _waitingLabel.text = $"공용 인벤토리  {count}/{cells.Count}";
        Waiting.UpdateUI(cells, false, true);
    }

    public void ClearArrival()
    {
        if (_delivery != null) StopCoroutine(_delivery);
        _delivery = null;
        if (_flight != null) Destroy(_flight.gameObject);
        if (_newBadge != null) _newBadge.gameObject.SetActive(false);
    }

    public void Deliver(int index, int cell, bool dragged)
    {
        ClearArrival();
        var end = Waiting.GetCellGraphic(cell).rectTransform;
        if (dragged) MarkArrival(end);
        else _delivery = StartCoroutine(Fly(index, end));
    }

    private IEnumerator Fly(int index, RectTransform end)
    {
        _flight = MovingIcon(index, "PurchaseFlight");
        var start = icons[index].transform.position;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .38f)
        {
            _flight.transform.position = Vector3.Lerp(start, end.position, t) +
                transform.up * (4 * t * (1 - t) * 34 * transform.lossyScale.y);
            _flight.transform.localScale = Vector3.one * (1f + .2f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        Destroy(_flight.gameObject);
        _flight = null;
        MarkArrival(end);
        _delivery = null;
    }

    private void MarkArrival(RectTransform end)
    {
        if (_newBadge == null) _newBadge = Caption(end, "Arrival", "NEW", CaravanUi.Gold, 9);
        _newBadge.transform.SetParent(end.parent, false);
        _newBadge.transform.SetAsLastSibling();
        _newBadge.gameObject.SetActive(true);
        Place(_newBadge.rectTransform, .45f, .65f, 1f, 1f);
    }

    private void OnApplicationFocus(bool focused) { if (!focused) CancelOfferDrag(); }
    private void OnRectTransformDimensionsChange() => CancelOfferDrag();
    private void CancelOfferDrag()
    {
        if (_ghost == null) return;
        Destroy(_ghost.gameObject);
        _ghost = null;
        OfferDropped?.Invoke(-1, null);
    }
    private void OnDisable()
    {
        ClearArrival();
        if (_ghost != null) Destroy(_ghost.gameObject);
        _ghost = null;
    }

    public void HideTooltip()
    {
        if (_tooltip == null) return;
        _tooltip.gameObject.SetActive(false);
        SetPartyVisible(true);
        if (LabProfile.Free) Place(_hint.rectTransform, LootLeft, .314f, LootRight, .373f);
        info.gameObject.SetActive(false);
        buy.gameObject.SetActive(false);
        sell.gameObject.SetActive(false);
        _inventory?.gameObject.SetActive(true);
    }

    public void ShowHint(string content, Color color)
    {
        if (LabProfile.Free)
        {
            SetLootHint(content, color);
            return;
        }
        _hint.text = content;
        _hint.color = color;
    }

    public void ShowTooltip(bool visible, bool fromInventory, string message)
    {
        HideTooltip();
        if (!LabProfile.Free && string.IsNullOrEmpty(message))
            ShowHint("배낭에 끌거나 눌러서 장착\n같은 등급의 같은 무기를 겹치면 합성", CaravanUi.Muted);
        else
            ShowHint(message, CaravanUi.Gold);
        if (!visible) return;
        float left = fromInventory ? .018f : .296f;
        float right = fromInventory ? .293f : .545f;
        if (LabProfile.Free)
        {
            SetPartyVisible(false);
            _tooltip.gameObject.SetActive(true);
            _tooltip.transform.SetAsLastSibling();
            ToggleDetail(false);
            return;
        }
        _inventory?.gameObject.SetActive(fromInventory);
        _tooltip.gameObject.SetActive(true);
        _tooltip.transform.SetAsLastSibling();
        Place(_tooltip.rectTransform, left, .194f, right, .987f);
        info.gameObject.SetActive(true);
        info.transform.SetAsLastSibling();
        Place((RectTransform)info.transform, left + .007f, .327f, right - .007f, .895f);
        var action = _saleMode ? sell : buy;
        action.gameObject.SetActive(true);
        action.transform.SetAsLastSibling();
        Place((RectTransform)action.transform, left + .01f, .212f,
            right - .01f, .32f);
    }

    private bool _saleMode;
    private Button _reroll;
    public event System.Action RerollClicked;

    private void CreateRerollButton(bool lab)
    {
        var face = CaravanUi.Layer(transform, "ShopReroll", CaravanUi.Teal);
        face.raycastTarget = true;
        _reroll = face.gameObject.AddComponent<Button>();
        _reroll.targetGraphic = face;
        var label = Caption(face.transform, "Label", "새로고침   무료", CaravanUi.Mint, 13);
        Place(label.rectTransform, .025f, .02f, .975f, .98f);
        if (lab)
        {
            Place(face.rectTransform, .026f, .034f, .282f, .12f);
        }
        else
        {
            Place(wallet.rectTransform, .026f, .845f, .275f, .976f);
            Place(face.rectTransform, .282f, .855f, .519f, .965f);
        }
        _reroll.onClick.AddListener(() =>
        {
            if (_ghost == null)
            {
                RerollClicked?.Invoke();
            }
        });
    }

    private Text[] _priceLabels;

    private void LayoutInspection(IReadOnlyList<ShopSlotDisplay> offers, string purchase, bool canBuy, string sale, bool canSell)
    {
        if (_priceLabels == null)
        {
            var board = CaravanUi.Layer(transform, "StockBoard", CaravanUi.Slate);
            if (LabProfile.Free)
            {
                ForestLootUi.Skin(board, "tray");
                Place(board.rectTransform, LootLeft, LootBottom, LootRight, LootTop);
                _lootEmpty = Caption(board.transform, "Distributed", "전리품을 모두 받았습니다", CaravanUi.Mint, 13);
                Place(_lootEmpty.rectTransform, .03f, .17f, .685f, .83f);
            }
            else
            {
                Place(board.rectTransform, .018f, .022f, .29f, .98f);
            }

            _priceLabels = new Text[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                var label = slotLabels[i];
                if (LabProfile.Free)
                {
                    icons[i].preserveAspect = true;
                    Place(icons[i].rectTransform, .13f, .365f, .87f, .915f);
                    label.alignment = TextAnchor.MiddleCenter;
                    label.font = UiTypography.Strong;
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 6;
                    label.resizeTextMaxSize = 9;
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    label.raycastTarget = false;
                    Place(label.rectTransform, .025f, .021f, .975f, .26f);
                    continue;
                }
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
                label.supportRichText = true;
                Place(label.rectTransform, .246f, .02f, .806f, .98f);
                Place(price.rectTransform, .795f, .06f, .98f, .94f);
            }
        }
        float row = .735f / Mathf.Max(1, offers.Count);
        int remaining = offers.Count(o => !o.Sold);
        wallet.text = LabProfile.Free ? $"남은 장비 {remaining}" : $"전리품 분배 · {remaining}개";
        int position = 0;
        for (int i = 0; i < offers.Count; i++)
        {
            var offer = offers[i];
            if (LabProfile.Free)
            {
                if (offer.Sold) _offerTrim[i].enabled = false;
                else
                {
                    slotLabels[i].color = CaravanUi.Cream;
                    LayoutLootCard(i, position++, remaining, offer);
                }
                continue;
            }
            _priceLabels[i].text = offer.Sold ? "완료" : offer.PriceLabel;
            slotLabels[i].text = $"{offer.Label}\n<size=9><color=#BDD0E3>{offer.Role}</color></size>";
            slotLabels[i].color = Color.Lerp(offer.Color, Color.white, .65f);
            slots[i].image.color = offer.Selected ? CaravanUi.Teal : CaravanUi.Tile;
            slotLabels[i].font = offer.Selected ? UiTypography.Strong : UiTypography.Body;
            float top = .858f - i * row;
            Place((RectTransform)slots[i].transform, .026f, top - row + .011f, .282f, top);
            var frame = _offerTrim[i];
            frame.enabled = offer.Selected;
            Place(frame.rectTransform, .023f, top - row + .006f, .285f, top + .005f);
        }
        for (int i = offers.Count; i < _offerTrim.Length; i++) _offerTrim[i].enabled = false;
        if (LabProfile.Free)
        {
            _lootEmpty.gameObject.SetActive(remaining == 0);
            wallet.alignment = TextAnchor.MiddleCenter;
            wallet.resizeTextMinSize = 7;
            wallet.resizeTextMaxSize = 10;
            Place(wallet.rectTransform, .605f, .19f, .74f, .259f);
            _shade.transform.SetAsFirstSibling();
        }
        else
        {
            Place(wallet.rectTransform, .023f, .862f, .285f, .978f);
        }
        _saleMode = sale != null;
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
        if (!LabProfile.Free)
        {
            leave.image.color = purchase == null && sale == null ? CaravanUi.Gold : CaravanUi.Tile;
            leave.GetComponentInChildren<Text>(true).color = purchase == null && sale == null ? CaravanUi.Ink : CaravanUi.Cream;
        }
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
        if (_reroll == null && !LabProfile.Free)
        {
            CreateRerollButton(lab != null);
        }
        wallet.text = $"영혼석 {stones}";
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].gameObject.SetActive(i < offers.Count && (!LabProfile.Free || !offers[i].Sold));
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

            tabs[i].GetComponentInChildren<Text>().text = lab == null && i == member ? "✓ " + heroes[i] : heroes[i];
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
                    if (LabProfile.Free)
                    {
                        tabs[i].image.color = Color.clear;
                        tabs[i].GetComponentInChildren<Text>(true).color = i == member ? new Color32(160, 244, 212, 255) : CaravanUi.Cream;
                        ForestLootUi.Skin(_tabTrim[i], i == member ? "active" : "bag");
                        _lootMembers?[i]?.Select(i == member);
                    }
                    _tabTrim[i].enabled = i < heroes.Length;
                }
            }

            wallet.resizeTextForBestFit = true;
            wallet.resizeTextMinSize = 10;
            wallet.resizeTextMaxSize = 17;
            leave.GetComponentInChildren<Text>(true).text = LabProfile.Free && offers.Any(o => !o.Sold) ? "분배 완료" :
                last ? "결과 보기" : LabProfile.Free ? "다음" : "분배 마치기";
            LayoutInspection(offers, purchase, buying, sale, selling);
            info.UpdateLabShopInfo(description, "", stats);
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
    public string Role;
    public bool Selected;
    public Sprite Icon;
    public Color Color;
    public bool Sold;
}
