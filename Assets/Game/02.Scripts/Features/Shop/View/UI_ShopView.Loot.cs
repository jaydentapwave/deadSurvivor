using UnityEngine;
using UnityEngine.UI;

public sealed partial class UI_ShopView
{
    private const float LootLeft = .232f;
    private const float LootRight = 1f - LootLeft;
    private const float LootBottom = .022f;
    // 제목과 다음 버튼이 카드 선택 테두리나 드래그 시작 영역을 침범하지 않게 한다.
    private const float LootHeaderBottom = .244f;
    private const float LootCardsTop = LootHeaderBottom - .009f;
    private const float LootNextLeft = .66f;
    private const float LootTitleRight = LootNextLeft - .008f;
    private const float LootTop = .34f;

    // 배경이 겹치는 부분은 표면별로 투명도를 낮추고 아이콘과 글자는 선명하게 유지한다.
    private static readonly Color32 GlassBag = new(37, 42, 33, 219);
    private static readonly Color32 GlassSelected = new(58, 88, 53, 228);
    private static readonly Color32 GlassGrid = new(24, 24, 19, 125);
    private static readonly Color32 GlassTab = new(90, 65, 43, 228);
    private static readonly Color32 GlassActive = new(74, 111, 61, 248);
    private Text _lootEmpty;
    private LootMember[] _lootMembers;

    private float _hintUntil;

    // 적게 남아도 같은 크기로 중앙에 모으고, 다섯 개 이상이면 폭을 나눠 전부 보여 준다.
    private void LayoutLootCard(int index, int position, int count, ShopSlotDisplay offer)
    {
        float step = (LootRight - LootLeft - .016f) / Mathf.Max(4, count);
        float left = .5f + (position - count * .5f) * step + .004f;
        float right = left + step - .008f;
        const float bottom = LootBottom + .016f;
        Place((RectTransform)slots[index].transform, left, bottom, right, LootCardsTop);
        var frame = _offerTrim[index];
        frame.enabled = offer.Selected;
        Place(frame.rectTransform, left - .003f, bottom - .005f, right + .003f, LootCardsTop + .005f);
        slots[index].image.color = offer.Selected ? GlassActive : new Color32(82, 70, 50, 223);
    }

    private void SetLootHint(string message, Color color)
    {
        bool hasMessage = !string.IsNullOrEmpty(message);
        wallet.enabled = !hasMessage;
        _hint.enabled = hasMessage;
        _hint.text = message;
        _hint.color = color;
        _hintUntil = Time.unscaledTime + 2f;
    }

    internal void ShowLootMember(int index, SeolhwaMotionLibrary art, string primary, Sprite shadow, ForestMemberMotion forest = null)
    {
        _lootMembers ??= new LootMember[bags.Length];
        _lootMembers[index] ??= new LootMember(transform, index, shadow);
        _lootMembers[index].Show(art, primary, forest);
    }

    private void LateUpdate()
    {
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
        private readonly Image _body, _weapon, _hand;

        private MemberMotionSet.Clip _idle;
        private MemberMotionSet.Pose _pose;
        private Sprite _primary;
        private ForestMemberMotion _forest;

        internal LootMember(Transform parent, int index, Sprite shadow)
        {
            // 한 줄 대형의 바깥 대원은 약간 뒤로 물린다. 왼쪽부터 미라, 브루노, 레나, 볼트 순이다.
            bool left = index % 2 == 0;
            bool rear = index >= 2;
            float offset = rear ? .183f : .064f;
            float scale = rear ? .425f : .48f;
            var root = new GameObject("LootMember" + index, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.SetAsFirstSibling();
            root.anchorMin = root.anchorMax = new Vector2(.5f + (left ? -offset : offset), rear ? .536f : .472f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = Vector2.zero;
            root.localScale = new Vector3(left ? scale : -scale, scale, 1);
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
