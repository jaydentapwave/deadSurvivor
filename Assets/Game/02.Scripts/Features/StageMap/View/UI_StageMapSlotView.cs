using UnityEngine;
using UnityEngine.UI;

public sealed class UI_StageMapSlotView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Text label, checkMark, readyLabel, bossLabel;
    [SerializeField] private Image lockIcon;
    [SerializeField] private Sprite selectedArt;

    public string StageId { get; private set; }
    public Button Button => button;
    public bool LockVisible => lockIcon.isActiveAndEnabled;
    public bool ReadyLabelVisible => readyLabel.isActiveAndEnabled;
    public bool Checked => checkMark.isActiveAndEnabled;

    public void UpdateUI(StageMapSlot slot, bool selected)
    {
        StageId = slot?.Id;
        gameObject.SetActive(slot != null);
        if (slot == null)
        {
            return;
        }
        var rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(rect.anchorMin.x, slot.IsBoss ? .02f : .07f);
        rect.anchorMax = new Vector2(rect.anchorMax.x, slot.IsBoss ? .71f : .66f);
        label.text = slot.Label;
        lockIcon.enabled = slot.State == StageMapSlotState.Locked;
        checkMark.enabled = slot.State == StageMapSlotState.Cleared;
        readyLabel.enabled = !slot.IsReady;
        bossLabel.enabled = slot.IsBoss;
        button.image.overrideSprite = selected ? selectedArt : null;
        button.image.color = selected ? new Color(1f, .89f, .55f) :
            lockIcon.enabled ? new Color(.55f, .55f, .59f) : Color.white;
    }
}
