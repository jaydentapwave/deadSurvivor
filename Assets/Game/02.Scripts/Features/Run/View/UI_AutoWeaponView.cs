using UnityEngine;
using UnityEngine.UI;

// 한 대원이 같은 무기를 여럿 들어도 각 장비 칸의 쿨타임과 발동 이름을 따로 표시한다.
internal sealed class UI_AutoWeaponView
{
    private static Sprite _rimSprite;
    private readonly Image _frame;
    private readonly Image _icon;
    private readonly Image _rim;
    private readonly CanvasGroup _notice;
    private readonly Text _label;
    private BattleItemSlot _slot;
    private int _seenHits;
    private float _releaseAt = float.NegativeInfinity;

    public bool ShowingNotice => _notice.gameObject.activeSelf;

    public UI_AutoWeaponView(RectTransform card)
    {
        _frame = CaravanUi.Layer(card, "WeaponFrame", CaravanUi.Tile);
        var rect = _frame.rectTransform;
        rect.SetAsLastSibling();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
        _icon = CaravanUi.Layer(rect, "WeaponIcon", Color.white, .6f);
        _icon.type = Image.Type.Simple;
        _icon.preserveAspect = true;
        _rim = CaravanUi.Layer(rect, "SkillCooldown", CaravanUi.Gold);
        _rim.transform.SetAsLastSibling();
        _rim.sprite = RimSprite();
        _rim.type = Image.Type.Filled;
        _rim.fillMethod = Image.FillMethod.Radial360;
        _rim.fillOrigin = (int)Image.Origin360.Top;
        _rim.fillClockwise = true;

        var notice = CaravanUi.Layer(card, "WeaponSkillNotice", CaravanUi.Ink).rectTransform;
        notice.SetAsLastSibling();
        notice.anchorMin = notice.anchorMax = new Vector2(.5f, 1);
        notice.pivot = new Vector2(.5f, 0);
        notice.sizeDelta = new Vector2(54, 13);
        _notice = notice.gameObject.AddComponent<CanvasGroup>();
        _notice.blocksRaycasts = false;
        _label = ExpeditionUi.Label(notice, "", .04f, 0, .96f, 1);
        _label.font = UiTypography.Strong;
        _label.fontSize = _label.resizeTextMaxSize = 8;
        _label.resizeTextMinSize = 5;
        _label.horizontalOverflow = HorizontalWrapMode.Wrap;
        _label.color = CaravanUi.Gold;
        notice.gameObject.SetActive(false);
    }

    public void UpdateUI(BattleItemSlot slot, MemberCombatState state, SpriteAtlasService atlas, bool alive,
        float x, float width, float battleSeconds, int noticeRow)
    {
        _frame.gameObject.SetActive(slot != null);
        if (slot != null)
        {
            _frame.rectTransform.anchoredPosition = new Vector2(x, 2);
            _frame.rectTransform.sizeDelta = new Vector2(width - 1, 16);
            _icon.sprite = atlas.Get(slot.Item.Icon);
            _icon.color = alive ? new Color(.83f, .86f, .9f) : Color.gray;
        }

        bool active = alive && slot?.Item.Skill != null;
        _rim.enabled = active;
        if (!active || _slot != slot)
        {
            _slot = slot;
            _seenHits = slot?.SkillHitCount ?? 0;
            _releaseAt = float.NegativeInfinity;
            _notice.gameObject.SetActive(false);
        }
        if (!active)
        {
            return;
        }

        // 시전 준비 중에는 이미 쿨이 예약되어 있다. 실제 발동 전까지 완충을 유지한다.
        float period = slot.Item.Skill.Cooldown / (1 + slot.Stats.Haste);
        float progress = period > 0 ? 1 - slot.SkillCooldown / period : 1;
        foreach (var action in state.PendingActionList)
        {
            if (action.Slot == slot)
            {
                progress = 1;
                break;
            }
        }
        _rim.fillAmount = progress;
        if (slot.SkillHitCount > _seenHits)
        {
            _releaseAt = battleSeconds;
            _label.text = slot.Item.Skill.Name;
        }
        _seenHits = slot.SkillHitCount;
        float elapsed = battleSeconds - _releaseAt;
        _notice.gameObject.SetActive(elapsed >= 0 && elapsed < 1.2f);
        if (ShowingNotice)
        {
            ((RectTransform)_notice.transform).anchoredPosition =
                new Vector2(0, 2 + 15 * noticeRow + 3 * Mathf.SmoothStep(0, 1, elapsed / 1.2f));
            _notice.alpha = 1 - Mathf.InverseLerp(.86f, 1.2f, elapsed);
        }
    }

    // 16칸짜리 팔각 받침을 따라 한 칸 굵기로 그린다. 모든 무기가 한 장을 공유한다.
    private static Sprite RimSprite()
    {
        if (_rimSprite != null)
        {
            return _rimSprite;
        }
        const int size = 48;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "WeaponSkillRim", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Min(x, size - 1 - x);
                int dy = Mathf.Min(y, size - 1 - y);
                if (dx + dy >= 12 && (Mathf.Min(dx, dy) < 3 || dx + dy < 16))
                {
                    pixels[y * size + x] = Color.white;
                }
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        _rimSprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 300, 0, SpriteMeshType.FullRect);
        return _rimSprite;
    }
}
