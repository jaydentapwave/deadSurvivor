using UnityEngine;
using UnityEngine.UI;

public sealed class UI_SkillButtonView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [SerializeField] private Image cooldown;
    [SerializeField] private Text label;
    public Button Button => button;
    public float Fill => cooldown.fillAmount;

    private bool _caravan;

    public void InitializeCaravan()
    {
        _caravan = true;
        CaravanUi.Panel(button.image, CaravanUi.Teal);
        if (LabProfile.Active != LabMode.Auto) return;
        label.font = UiTypography.Display;
        cooldown.rectTransform.anchorMin = cooldown.rectTransform.anchorMax = new Vector2(0, .5f);
        cooldown.rectTransform.anchoredPosition = new Vector2(20, 0);
        cooldown.rectTransform.sizeDelta = new Vector2(30, 30);
        label.color = CaravanUi.Cream;
        label.resizeTextMaxSize = 16;
        var badge = CaravanUi.Layer(transform, "WeaponTile", CaravanUi.Ink).rectTransform;
        badge.anchorMin = badge.anchorMax = new Vector2(0, .5f);
        badge.sizeDelta = new Vector2(34, 34);
        badge.anchoredPosition = new Vector2(20, 0);
    }

    public void UseAutoLayout()
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(.025f, 1);
        rect.anchorMax = new Vector2(.975f, 1);
        rect.pivot = new Vector2(.5f, 0);
        rect.anchoredPosition = new Vector2(0, 3);
        rect.sizeDelta = new Vector2(0, 44);
        rect.localScale = Vector3.one;
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0, .5f);
        icon.rectTransform.anchoredPosition = new Vector2(20, 0);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(38, 1);
        label.rectTransform.offsetMax = new Vector2(-3, -1);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 10;
        label.resizeTextMaxSize = 16;
    }

    public void UpdateUI(Sprite sprite, string skillName, bool queued, bool alive, float remaining, float fill, bool visible)
    {
        gameObject.SetActive(visible);
        if (!visible) return;
        button.interactable = alive;
        if (_caravan)
        {
            button.targetGraphic.color = !alive ? CaravanUi.Ink : queued ? CaravanUi.Gold :
                remaining > 0 ? CaravanUi.Tile : CaravanUi.Teal;
            label.color = queued ? CaravanUi.Ink : CaravanUi.Cream;
        }
        else
        {
            button.targetGraphic.color = queued ? new Color32(255, 211, 105, 255) : alive ? Color.white : Color.gray;
        }
        icon.enabled = sprite != null;
        icon.sprite = sprite;
        cooldown.fillAmount = Mathf.Clamp01(fill);
        if (LabProfile.Active == LabMode.Auto)
            label.text = remaining > 0 ? skillName + "\n" + Mathf.CeilToInt(remaining) : skillName;
        else label.text = remaining > 0 ? Mathf.CeilToInt(remaining).ToString() : sprite == null ? skillName : "";
    }
}
