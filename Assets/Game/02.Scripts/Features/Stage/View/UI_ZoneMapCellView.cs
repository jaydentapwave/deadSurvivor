using UnityEngine;
using UnityEngine.UI;

public sealed class UI_ZoneMapCellView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Text label;
    [SerializeField] private Image lockIcon;
    [SerializeField] private Sprite selectedArt;
    public Button Button => button;
    public string ZoneId { get; private set; }
    public bool Checked { get; private set; }
    public void UpdateUI(ZoneData zone, ZoneState state, bool here, bool selected)
    {
        ZoneId = zone.id;
        Checked = state == ZoneState.Cleared;
        var kind = zone.kind == "boss" ? "보스" : zone.kind == "deadend" ? "막다른 길" : "본길";
        var status = Checked ? "✓" : state == ZoneState.Locked ? "잠김" : "열림";
        lockIcon.gameObject.SetActive(state == ZoneState.Locked);
        label.text = $"{kind} {zone.order}\n{status}" + (here ? " · 지금" : "");
        button.image.overrideSprite = selected ? selectedArt : null;
        button.image.color = selected ? new Color(1f, .89f, .55f) :
            state == ZoneState.Locked ? new Color(.49f, .49f, .49f) : Color.white;
    }
}
