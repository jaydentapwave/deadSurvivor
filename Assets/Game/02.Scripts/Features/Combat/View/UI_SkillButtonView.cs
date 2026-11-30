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

    public void UpdateUI(Sprite sprite, string skillName, bool queued, bool alive, float remaining, float fill, bool visible)
    {
        gameObject.SetActive(visible);
        if (!visible) return;
        button.interactable = alive;
        button.targetGraphic.color = queued ? new Color32(255, 211, 105, 255) : alive ? Color.white : Color.gray;
        icon.enabled = sprite != null;
        icon.sprite = sprite;
        cooldown.fillAmount = Mathf.Clamp01(fill);
        label.text = remaining > 0 ? Mathf.CeilToInt(remaining).ToString() : sprite == null ? skillName : "";
    }
}
