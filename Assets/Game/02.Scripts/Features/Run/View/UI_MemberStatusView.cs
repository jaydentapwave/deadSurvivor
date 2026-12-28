using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 시험판은 같은 카드를 쓴다. 명령 전투에서는 얼굴·체력 영역과 스킬 입력을 나눈다.
public class UI_MemberStatusView : MonoBehaviour
{
    [SerializeField] private Image portraitFrame;
    [SerializeField] private Sprite alivePortraitFrame;
    [SerializeField] private Sprite downedPortraitFrame;
    [SerializeField] private RectTransform portraitWindow;
    [SerializeField] private Image portraitImage;
    [SerializeField] private RectInt portraitArea = new(14, 16, 36, 36);
    [SerializeField] private Text nameText;
    [SerializeField] private Text hpText;
    [SerializeField] private RectTransform hpFill;
    // HP 막대 안 채움 뒤의 빨간 구간(F6)
    [SerializeField] private UI_HpLossView hpLossView;
    [SerializeField] private UI_BattleItemView[] battleItemViews;
    [SerializeField] private Color aliveNameColor = Color.white;
    [SerializeField] private Color downedNameColor = new(0.5f, 0.5f, 0.5f, 1f);

    [SerializeField] private UI_SkillButtonView[] skillButtonViews;
    public IReadOnlyList<UI_SkillButtonView> SkillButtonViews => skillButtonViews;
    public Sprite DisplayedPortrait { get; private set; }
    public Button CardButton => GetComponent<Button>();
    public IReadOnlyList<UI_BattleItemView> BattleItemViews => battleItemViews;
    public UI_HpLossView HpLossView => hpLossView;

    private Image _card;
    private Image _rim;
    private Image _healGain;
    private Image _selectionFrame;
    private bool _compact;
    private readonly List<Image> _weaponIcons = new();
    private readonly List<Image> _weaponFrames = new();

    public static float CardHeight(int faceSize) => faceSize + 20 + UI_SkillButtonView.ActionHeight;

    public void InitializeCaravan(bool compact, bool selectByCard = false, int faceSize = 40)
    {
        _card = CaravanUi.Layer(transform, "Card", CaravanUi.Slate);
        aliveNameColor = CaravanUi.Cream;
        nameText.font = UiTypography.Strong;
        hpText.font = UiTypography.Strong;
        hpText.color = CaravanUi.Mint;
        hpFill.GetComponent<Image>().color = CaravanUi.Mint;
        _compact = compact;
        if (_compact)
        {
            InitializePortraitCard(selectByCard, faceSize);
            return;
        }
        foreach (var skill in skillButtonViews) skill.InitializeCaravan();
        _rim = CaravanUi.Layer(portraitFrame.transform.parent, "PortraitRim", CaravanUi.Tile);
        var rim = _rim.rectTransform;
        var face = portraitFrame.rectTransform;
        rim.anchorMin = face.anchorMin;
        rim.anchorMax = face.anchorMax;
        rim.pivot = face.pivot;
        rim.offsetMin = face.offsetMin - Vector2.one;
        rim.offsetMax = face.offsetMax + Vector2.one;
        rim.SetSiblingIndex(face.GetSiblingIndex() - 1);
    }

    private void InitializePortraitCard(bool selectByCard, int faceSize)
    {
        ((RectTransform)transform).sizeDelta = new Vector2(56, CardHeight(faceSize));
        _card.color = CaravanUi.Ink;
        CaravanUi.Trim(_card.transform);
        CaravanUi.Layer(transform, "IdleRim", CaravanUi.Ink, -1f);
        if (battleItemViews.Length > 0) battleItemViews[0].transform.parent.gameObject.SetActive(false);
        var face = portraitFrame.rectTransform;
        face.anchorMin = face.anchorMax = face.pivot = new Vector2(.5f, 1);
        face.anchoredPosition = new Vector2(0, -2);
        face.sizeDelta = Vector2.one * faceSize;
        portraitFrame.preserveAspect = true;
        if (selectByCard)
        {
            _selectionFrame = CaravanUi.Layer(face.parent, "SelectedPortrait", CaravanUi.Mint);
            _selectionFrame.sprite = null;
            _selectionFrame.type = Image.Type.Simple;
            var selection = _selectionFrame.rectTransform;
            selection.anchorMin = face.anchorMin;
            selection.anchorMax = face.anchorMax;
            selection.pivot = face.pivot;
            selection.anchoredPosition = face.anchoredPosition + Vector2.up;
            selection.sizeDelta = face.sizeDelta + new Vector2(3f, 2f);
            AddSelectionChevron(selection, -1);
            AddSelectionChevron(selection, 1);
            selection.SetSiblingIndex(face.GetSiblingIndex() - 1);
            _selectionFrame.enabled = false;
            _selectionFrame.gameObject.SetActive(false);
        }

        PlaceRow(hpText.rectTransform, 5 + UI_SkillButtonView.ActionHeight, 12);
        hpText.alignment = TextAnchor.MiddleCenter;
        hpText.color = CaravanUi.Cream;
        hpText.resizeTextForBestFit = true;
        hpText.resizeTextMinSize = 6;
        hpText.resizeTextMaxSize = hpText.fontSize = 9;
        PlaceRow((RectTransform)hpFill.parent, 3 + UI_SkillButtonView.ActionHeight, 3);
        _healGain = CaravanUi.Layer(hpFill.parent, "HealGain", Color.white);
        _healGain.sprite = null;
        _healGain.transform.SetAsLastSibling();
        _healGain.enabled = false;

        // 이름 자리는 패시브가 발동한 동안만 카드 위에 표시한다.
        PlaceRow(nameText.rectTransform, ((RectTransform)transform).sizeDelta.y + 1, 13);
        nameText.alignment = TextAnchor.MiddleCenter;
        nameText.enabled = false;
        nameText.gameObject.AddComponent<Outline>().effectDistance = new Vector2(.6f, -.6f);
        foreach (var skill in skillButtonViews)
        {
            skill.gameObject.SetActive(false);
        }
    }

    public void ShowAutoWeapons(IReadOnlyList<BattleItemSlot> weapons, SpriteAtlasService atlas, bool alive)
    {
        int count = weapons?.Count ?? 0;
        while (_weaponIcons.Count < count)
        {
            var frame = CaravanUi.Layer(transform, "WeaponFrame", CaravanUi.Tile);
            frame.rectTransform.SetAsLastSibling();
            frame.raycastTarget = false;
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = frame.rectTransform.pivot = new Vector2(.5f, 0);
            var icon = CaravanUi.Layer(frame.transform, "WeaponIcon", Color.white, .6f);
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            _weaponFrames.Add(frame);
            _weaponIcons.Add(icon);
        }
        float width = Mathf.Min(17f, 54f / Mathf.Max(count, 1));
        for (int i = 0; i < _weaponFrames.Count; i++)
        {
            var frame = _weaponFrames[i];
            frame.gameObject.SetActive(i < count);
            if (i >= count)
            {
                continue;
            }
            var weapon = weapons[i];
            bool fired = alive && weapon.FiredSeconds > 0f;
            frame.rectTransform.anchoredPosition = new Vector2((i - (count - 1) * .5f) * width, 2);
            frame.rectTransform.sizeDelta = new Vector2(width - 1, 16);
            frame.color = fired ? CaravanUi.Gold : CaravanUi.Tile;
            var icon = _weaponIcons[i];
            icon.sprite = atlas.Get(weapon.Item.Icon);
            icon.color = fired ? Color.white : alive ? new Color(.83f, .86f, .9f) : Color.gray;
            icon.rectTransform.localScale = Vector3.one * (fired ? 1.12f : 1f);
        }
    }

    private static void AddSelectionChevron(RectTransform parent, int side)
    {
        for (int half = -1; half <= 1; half += 2)
        {
            var stroke = CaravanUi.Layer(parent, "SelectionChevron", CaravanUi.Mint);
            stroke.sprite = null;
            stroke.type = Image.Type.Simple;
            var rect = stroke.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = new Vector2(side * 23.5f, half * 1.8f);
            rect.sizeDelta = new Vector2(6f, 2.1f);
            rect.localRotation = Quaternion.Euler(0, 0, side * half * 42f);
        }
    }

    private static void PlaceRow(RectTransform row, float y, float height)
    {
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(.5f, 0);
        row.anchoredPosition = new Vector2(0, y);
        row.sizeDelta = new Vector2(46, height);
    }

    public void UpdateUI(string characterName, float hp, float maxHp, bool isAlive, Sprite portraitSprite, bool isSelected = false, bool fullPortrait = false,
        float healFrom = 0, float healTo = 0, float healAlpha = 0)
    {
        DisplayedPortrait = portraitSprite;
        if (_compact)
        {
            isSelected = isAlive && isSelected && _selectionFrame != null;
            if (_selectionFrame != null)
            {
                _selectionFrame.enabled = isSelected;
                _selectionFrame.gameObject.SetActive(isSelected);
                _card.color = isSelected ? CaravanUi.Teal : CaravanUi.Ink;
            }
        }
        if (_rim != null)
        {
            _card.color = !isAlive ? CaravanUi.Ink : isSelected ? CaravanUi.Teal : CaravanUi.Slate;
            _rim.color = isSelected ? CaravanUi.Mint : CaravanUi.Tile;
        }
        portraitFrame.color = isSelected ? new Color32(255, 211, 105, 255) : Color.white;
        // H1 초상화에는 테두리가 이미 들어 있다. 기존 마름모 마스크와 겹치지 않게 한다.
        portraitFrame.sprite = fullPortrait ? portraitSprite : isAlive ? alivePortraitFrame : downedPortraitFrame;
        if (fullPortrait)
        {
            portraitFrame.color = !isAlive ? Color.gray : Color.white;
            portraitFrame.rectTransform.localScale = Vector3.one * (isSelected && !_compact ? 1.15f : 1);
        }
        var hasPortrait = !fullPortrait && portraitSprite != null;
        portraitWindow.gameObject.SetActive(hasPortrait);
        if (hasPortrait)
        {
            // 로비와 같은 36×36 창. 하단은 고정 1배로 판넬 크기에 따른 확대·축소 없이 표시한다.
            var scale = UiDotScale.CanvasPerTexel(1f, GetComponentInParent<Canvas>().scaleFactor);
            portraitWindow.sizeDelta = (Vector2)portraitArea.size * scale;
            var spriteSize = portraitSprite.rect.size;
            var areaCenter = new Vector2(portraitArea.x + portraitArea.width * 0.5f,
                spriteSize.y - (portraitArea.y + portraitArea.height * 0.5f));
            portraitImage.sprite = portraitSprite;
            portraitImage.preserveAspect = true;
            portraitImage.rectTransform.sizeDelta = spriteSize * scale;
            portraitImage.rectTransform.anchoredPosition = (spriteSize * 0.5f - areaCenter) * scale;
        }

        if (!_compact) nameText.text = characterName;
        nameText.color = !isAlive ? downedNameColor : fullPortrait && isSelected ? CaravanUi.Mint : aliveNameColor;
        hpText.text = $"{Mathf.CeilToInt(hp)}/{Mathf.CeilToInt(maxHp)}";
        float ratio = Mathf.Clamp01(hp / maxHp);
        hpFill.anchorMax = new Vector2(ratio, 1f);
        if (_healGain != null)
        {
            float end = Mathf.Min(healTo, ratio);
            _healGain.enabled = healAlpha > 0 && end > healFrom;
            if (_healGain.enabled)
            {
                _healGain.rectTransform.anchorMin = new Vector2(healFrom, 0f);
                _healGain.rectTransform.anchorMax = new Vector2(end, 1f);
                _healGain.color = new Color(.94f, 1f, .98f, healAlpha);
            }
        }
    }

    public void ShowPassiveStatus(string shield, string activeSkill)
    {
        if (_compact)
        {
            nameText.enabled = !string.IsNullOrEmpty(activeSkill);
            if (nameText.enabled)
            {
                nameText.rectTransform.anchoredPosition = new Vector2(0, ((RectTransform)transform).sizeDelta.y + 1);
            }
        }
        if (activeSkill != null) nameText.text = activeSkill;
        if (shield != null) hpText.text += " " + shield;
    }

    public void SetVisible(bool isVisible) => gameObject.SetActive(isVisible);
}
