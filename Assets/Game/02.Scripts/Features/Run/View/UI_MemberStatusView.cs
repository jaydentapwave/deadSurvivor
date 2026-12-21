using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 전투 하단 캐릭터별 칸(V2): 이름, HP 막대, 아이템 칸(4열 최대 16칸, F3 BattleItemListPresenter가 그린다).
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

    public void InitializeCaravan()
    {
        _card = CaravanUi.Layer(transform, "Card", CaravanUi.Slate);
        _rim = CaravanUi.Layer(portraitFrame.transform.parent, "PortraitRim", CaravanUi.Tile);
        var rim = _rim.rectTransform;
        var face = portraitFrame.rectTransform;
        rim.anchorMin = face.anchorMin;
        rim.anchorMax = face.anchorMax;
        rim.pivot = face.pivot;
        rim.offsetMin = face.offsetMin - Vector2.one;
        rim.offsetMax = face.offsetMax + Vector2.one;
        rim.SetSiblingIndex(face.GetSiblingIndex() - 1);
        aliveNameColor = CaravanUi.Cream;
        nameText.font = UiTypography.Strong;
        hpText.font = UiTypography.Strong;
        hpText.color = CaravanUi.Mint;
        hpFill.GetComponent<Image>().color = CaravanUi.Mint;
        foreach (var skill in skillButtonViews) skill.InitializeCaravan();
        if (LabProfile.Active == LabMode.Auto && skillButtonViews.Length > 0)
        {
            _card.rectTransform.offsetMax = new Vector2(0, 50);
            foreach (var row in new[] { nameText.rectTransform, hpText.rectTransform, (RectTransform)hpFill.parent })
                row.offsetMax = new Vector2(-7, row.offsetMax.y);
        }
    }

    public void UpdateUI(string characterName, float hp, float maxHp, bool isAlive, Sprite portraitSprite, bool isSelected = false, bool fullPortrait = false)
    {
        DisplayedPortrait = portraitSprite;
        CardButton.interactable = isAlive;
        if (_card != null)
        {
            _card.color = !isAlive ? CaravanUi.Ink : isSelected ? CaravanUi.Teal : CaravanUi.Slate;
            _rim.color = isSelected ? CaravanUi.Mint : CaravanUi.Tile;
        }
        portraitFrame.color = isSelected ? new Color32(255, 211, 105, 255) : Color.white;
        // H1 초상화에는 테두리가 이미 들어 있다. 기존 마름모 마스크와 겹치지 않게 한다.
        portraitFrame.sprite = fullPortrait ? portraitSprite : isAlive ? alivePortraitFrame : downedPortraitFrame;
        if (fullPortrait)
        {
            portraitFrame.color = isAlive ? Color.white : Color.gray;
            portraitFrame.rectTransform.localScale = Vector3.one * (isSelected ? 1.15f : 1);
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

        nameText.text = characterName;
        nameText.color = !isAlive ? downedNameColor : fullPortrait && isSelected ? CaravanUi.Mint : aliveNameColor;
        hpText.text = $"{Mathf.CeilToInt(hp)}/{Mathf.CeilToInt(maxHp)}";
        hpFill.anchorMax = new Vector2(Mathf.Clamp01(hp / maxHp), 1f);
    }

    public void ShowPassiveStatus(string shield, string activeSkill)
    {
        if (activeSkill != null) nameText.text = activeSkill;
        if (shield != null) hpText.text += " " + shield;
    }

    public void SetVisible(bool isVisible) => gameObject.SetActive(isVisible);
}
