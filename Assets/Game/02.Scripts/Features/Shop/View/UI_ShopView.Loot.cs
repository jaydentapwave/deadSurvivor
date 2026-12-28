using UnityEngine;
using UnityEngine.UI;

public sealed partial class UI_ShopView
{
    private const float LootLeft = .2465f, LootRight = 1f - LootLeft;
    private const float LootBottom = .04f, LootTop = .312f;
    private const float CardsLeft = .263f, CardsRight = .594f;
    private Text _lootEmpty;
    private LootMember[] _lootMembers;
    private Image _shade, _detailIcon;
    private Text _detailName, _detailGrade, _detailStats, _detailRole;
    private Button _more;
    private CanvasGroup _details;
    private float _hintUntil;
    private Vector2 _lootSize;
    private Image[][] _shapes;

    private void BuildLoot()
    {
        _shade = CaravanUi.Layer(transform, "Vignette", Color.white);
        ForestLootUi.Skin(_shade, "shade");
        var heading = CaravanUi.Layer(transform, "Leaves", Color.white);
        ForestLootUi.Skin(heading, "pc_heading");
        Place(heading.rectTransform, .32f, .858f, .68f, .998f);
        var title = Caption(transform, "LootTitle", "전리품 분배", CaravanUi.Cream, 16);
        title.font = UiTypography.Display;
        Place(title.rectTransform, .412f, .86f, .588f, .998f);
        _shapes = new Image[slots.Length][];
        Place(leave.image.rectTransform, .61f, .105f, .737f, .181f);
        ForestLootUi.Skin(leave.image, "finish");
        var next = leave.GetComponentInChildren<Text>(true);
        next.resizeTextMaxSize = next.fontSize = 10;
        next.color = CaravanUi.Ink;
        SizeGrids();
    }

    private void SizeGrids()
    {
        var size = ((RectTransform)transform).rect.size;
        if (size == _lootSize || size.y <= 0) return;
        _lootSize = size;
        // 4:3에서 패널 폭, 넓은 화면에서 높이를 기준으로 정사각형 칸을 유지한다.
        float side = Mathf.Min(size.x * .171f, size.y * .287f);
        foreach (var bag in bags)
        {
            var grid = (RectTransform)bag.transform;
            if (grid.rect.width > 0) grid.localScale = Vector3.one * (side / grid.rect.width);
        }
    }

    private void LayoutLootCard(int index, int position, int count, ShopSlotDisplay offer)
    {
        float step = (CardsRight - CardsLeft) / Mathf.Max(3, count);
        float left = (CardsLeft + CardsRight - count * step) * .5f + position * step + .004f;
        var card = slots[index].image;
        Place(card.rectTransform, left, .065f, left + step - .008f, .287f);
        ForestLootUi.Skin(card, offer.Selected ? "selected" : "drop");
        _offerTrim[index].enabled = false;
        if (offer.Icon == null) return;
        var size = ItemIconUtils.GetSize(offer.Icon, 0);
        var dots = _shapes[index] ??= new Image[16];
        for (int j = 0; j < dots.Length; j++)
        {
            if (j >= size.x * size.y)
            {
                if (dots[j] != null) dots[j].enabled = false;
                continue;
            }
            var dot = dots[j] ??= CaravanUi.Layer(card.transform, "Footprint", CaravanUi.Gold);
            dot.sprite = null;
            dot.enabled = true;
            var rect = dot.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = Vector2.one * 2.6f;
            rect.anchoredPosition = new Vector2(-3 - j % size.x * 3.2f, -4 - j / size.x * 3.2f);
        }
    }

    private void BuildLootDetail()
    {
        ForestLootUi.Skin(_tooltip, "inspect");
        _detailIcon = CaravanUi.Layer(_tooltip.transform, "Item", Color.white);
        _detailIcon.type = Image.Type.Simple;
        _detailIcon.preserveAspect = true;
        Place(_detailIcon.rectTransform, .14f, .57f, .34f, .91f);
        _detailName = Caption(_tooltip.transform, "Name", "", CaravanUi.Cream, 14);
        _detailGrade = Caption(_tooltip.transform, "Grade", "", CaravanUi.Gold, 9);
        _detailStats = Caption(_tooltip.transform, "Stats", "", new Color32(160, 244, 212, 255), 10);
        _detailRole = Caption(_tooltip.transform, "Role", "", CaravanUi.Cream, 9);
        Place(_detailName.rectTransform, .33f, .73f, .77f, .94f);
        Place(_detailGrade.rectTransform, .33f, .57f, .77f, .73f);
        Place(_detailStats.rectTransform, .045f, .404f, .955f, .565f);
        Place(_detailRole.rectTransform, .05f, .25f, .95f, .405f);
        var face = CaravanUi.Layer(_tooltip.transform, "More", CaravanUi.Tile);
        ForestLootUi.Skin(face, "back");
        face.raycastTarget = true;
        _more = face.gameObject.AddComponent<Button>();
        _more.targetGraphic = face;
        Place(face.rectTransform, .775f, .595f, .946f, .752f);
        Place(Caption(face.transform, "Toggle", "상세", CaravanUi.Gold, 9).rectTransform, 0, 0, 1, 1);
        _details = info.gameObject.AddComponent<CanvasGroup>();
        _more.onClick.AddListener(() => ToggleDetail(!_details.interactable));
    }

    internal void LootSummary(Sprite icon, string title, string grade, string stats, string role)
    {
        _detailIcon.sprite = icon;
        _detailName.text = title;
        _detailGrade.text = grade;
        _detailStats.text = stats;
        _detailRole.text = role;
    }

    private void ToggleDetail(bool expanded)
    {
        // 접힌 상태에서도 비교표의 스크롤 범위와 텍스트 배치를 미리 계산한다.
        info.gameObject.SetActive(true);
        _details.alpha = expanded ? 1 : 0;
        _details.interactable = _details.blocksRaycasts = expanded;
        _detailIcon.enabled = !expanded && _detailIcon.sprite != null;
        _detailName.enabled = _detailGrade.enabled = _detailStats.enabled = _detailRole.enabled = !expanded;
        _more.GetComponentInChildren<Text>().text = expanded ? "요약" : "상세";
        Place(_more.image.rectTransform, expanded ? .06f : .775f, expanded ? .835f : .595f,
            expanded ? .23f : .946f, expanded ? .969f : .752f);
        Place(_tooltip.rectTransform, expanded ? .27f : .32f, .375f, expanded ? .73f : .68f, .852f);
        Place((RectTransform)info.transform, .283f, buy.interactable ? .493f : .402f, .717f, .766f);
        info.GetComponent<Image>().color = new Color32(15, 14, 22, 195);
        info.transform.SetAsLastSibling();
        if (!buy.interactable) return;
        buy.gameObject.SetActive(true);
        ForestLootUi.Skin(buy.image, "equip");
        var label = buy.GetComponentInChildren<Text>(true);
        label.color = CaravanUi.Cream;
        label.resizeTextMaxSize = 11;
        buy.transform.SetAsLastSibling();
        Place(buy.image.rectTransform, .344f, .407f, .656f, .488f);
    }

    private void SetPartyVisible(bool visible)
    {
        if (_lootMembers == null) return;
        foreach (var member in _lootMembers) member?.SetVisible(visible);
    }

    private void SetLootHint(string message, Color color)
    {
        bool hasMessage = !string.IsNullOrEmpty(message);
        wallet.enabled = true;
        _hint.enabled = hasMessage;
        _hint.text = message;
        _hint.color = color;
        _hintUntil = Time.unscaledTime + 2f;
    }

    internal void ShowLootMember(int index, SeolhwaMotionLibrary art, string primary, Sprite shadow, ForestMemberMotion forest = null)
    {
        _lootMembers ??= new LootMember[bags.Length];
        _lootMembers[index] ??= new LootMember(transform, index, shadow, tabs[index]);
        _shade.transform.SetAsFirstSibling();
        _lootMembers[index].Show(art, primary, forest);
    }

    private void LateUpdate()
    {
        if (_shade != null) SizeGrids();
        if (LabProfile.Free && _hint != null && _hint.enabled && Time.unscaledTime >= _hintUntil)
        {
            SetLootHint("", CaravanUi.Muted);
        }
        if (_lootMembers == null)
        {
            return;
        }
        for (int i = 0; i < _lootMembers.Length; i++)
        {
            _lootMembers[i]?.Animate(Time.unscaledTime + i * .37f);
        }
    }

    // 전투 개체를 움직이지 않고 동일한 몸·무기·손 그림을 전리품 위에 배치한다.
    private sealed class LootMember
    {
        private readonly Image _body, _weapon, _hand, _marker;
        private readonly RectTransform _root;

        internal void SetVisible(bool visible) => _root.gameObject.SetActive(visible);
        internal void Select(bool selected) => _marker.enabled = selected;

        private MemberMotionSet.Clip _idle;
        private MemberMotionSet.Pose _pose;
        private Sprite _primary;
        private ForestMemberMotion _forest;

        internal LootMember(Transform parent, int index, Sprite shadow, Button tab)
        {
            // 한 줄 대형의 바깥 대원은 약간 뒤로 물린다. 왼쪽부터 미라, 브루노, 레나, 볼트 순이다.
            bool left = index % 2 == 0;
            bool rear = index >= 2;
            float offset = rear ? .188f : .071f;
            float scale = rear ? .49f : .62f;
            var root = _root = new GameObject("LootMember" + index, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.SetAsFirstSibling();
            root.anchorMin = root.anchorMax = new Vector2(.5f + (left ? -offset : offset), rear ? .543f : .445f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = Vector2.zero;
            root.localScale = new Vector3(left ? scale : -scale, scale, 1);
            var hit = Layer(root, "Select");
            hit.sprite = null;
            hit.color = Color.clear;
            hit.raycastTarget = true;
            hit.rectTransform.sizeDelta = new Vector2(120, 146);
            hit.rectTransform.anchoredPosition = new Vector2(0, 70);
            hit.gameObject.AddComponent<Button>().onClick.AddListener(tab.onClick.Invoke);
            _marker = Layer(root, "Selected");
            _marker.sprite = null;
            _marker.color = CaravanUi.Gold;
            _marker.rectTransform.sizeDelta = Vector2.one * 12;
            _marker.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            _marker.rectTransform.anchoredPosition = new Vector2(0, 163);
            _hand = Layer(root, "Hand");
            _weapon = Layer(root, "Weapon");
            _body = Layer(root, "Body");
            var floor = Layer(root, "Shadow");
            floor.sprite = shadow;
            floor.rectTransform.sizeDelta = new Vector2(131, 31);
            floor.color = new Color(0, 0, 0, .58f);
        }

        private static Image Layer(Transform root, string name)
        {
            var layer = CaravanUi.Layer(root, name, Color.white);
            layer.type = Image.Type.Simple;
            layer.rectTransform.anchorMin = layer.rectTransform.anchorMax = Vector2.one * .5f;
            return layer;
        }

        private static void SetSprite(Image layer, Sprite sprite)
        {
            layer.enabled = sprite != null;
            layer.sprite = sprite;
            if (sprite == null)
            {
                return;
            }
            var rect = layer.rectTransform;
            rect.sizeDelta = sprite.rect.size;
            rect.pivot = sprite.pivot / sprite.rect.size;
            rect.anchoredPosition = Vector2.zero;
        }

        internal void Show(SeolhwaMotionLibrary art, string primary, ForestMemberMotion forest)
        {
            _forest = forest;
            _primary = art.Weapon(primary);
            if (_forest != null)
            {
                _body.rectTransform.localScale = Vector3.one * 2;
                SetSprite(_hand, null);
                SetSprite(_weapon, _primary);
                _weapon.rectTransform.anchoredPosition = new Vector2(32, 43);
                _weapon.rectTransform.localRotation = Quaternion.Euler(0, 0, -20);
                _weapon.transform.SetAsLastSibling();
                return;
            }
            _idle = art.Motions(primary).Idle;
            _pose = null;
        }

        internal void Animate(float seconds)
        {
            if (_forest != null)
            {
                var sprite = _forest[_forest.IdleFrame(seconds)];
                if (_body.sprite != sprite)
                {
                    SetSprite(_body, sprite);
                }
                return;
            }
            var pose = _idle.Loop(seconds);
            if (_pose == pose)
            {
                return;
            }
            _pose = pose;
            var weapon = pose.HideWeapon ? null : _primary;
            SetSprite(_body, pose.Body);
            SetSprite(_weapon, weapon);
            SetSprite(_hand, weapon != null ? pose.Foreground : null);
            _weapon.rectTransform.anchoredPosition = pose.GripPixels;
            _weapon.rectTransform.localRotation = Quaternion.Euler(0, 0, pose.Angle);
        }
    }
}
