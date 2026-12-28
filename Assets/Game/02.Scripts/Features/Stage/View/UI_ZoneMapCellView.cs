using UnityEngine;
using UnityEngine.UI;

public sealed class UI_ZoneMapCellView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Text label;
    [SerializeField] private Outline frame;
    public Button Button => button;
    public string ZoneId { get; private set; }
    public bool Checked { get; private set; }
    internal static string Landmark(string id) => id switch
    {
        "z1" => "숲길",
        "z2" => "개울 돌다리",
        "z3" => "고목 성소",
        "z4" => "단풍 야영지",
        "d1" => "폐광 입구",
        _ => "구역"
    };

    public void UpdateUI(ZoneData zone, ZoneState state, bool here, bool selected)
    {
        ZoneId = zone.id;
        Checked = state == ZoneState.Cleared;
        bool boss = zone.kind == "boss";
        bool open = state == ZoneState.Open;
        var kind = boss ? "☠ 보스" : zone.kind == "deadend" ? "막다른 구역\n정예 + 보물" : "구역";
        var status = Checked ? "✓ 클리어" : open ? "열림" : "잠김";
        label.text = $"{kind}\n{status}" + (here ? " · 지금" : "");
        if (LabProfile.Free)
        {
            string stateText = here ? "현재 위치" : Checked ? "완료" : open ? "이동 가능" : "잠김";
            string prefix = boss ? "보스 · " : zone.kind == "deadend" ? "정예 · " : "";
            label.text = $"{Landmark(zone.id)}\n<size=9>{prefix}{stateText}</size>";
            label.font = UiTypography.Strong;
            label.supportRichText = true;
            label.color = selected ? ForestWindow.Jade : here ? ForestWindow.Sand : open ? CaravanUi.Cream : CaravanUi.Muted;
            ForestLootUi.Skin(button.image, selected ? "active" : boss ? "danger" : here ? "bag" : "back");
            frame.enabled = false;
            return;
        }
        if (LabProfile.Active != LabMode.Main)
        {
            CaravanUi.Panel(button.image, selected ? CaravanUi.Teal : Checked ? CaravanUi.Slate :
                boss ? new Color32(111, 49, 66, 255) : open ? CaravanUi.Tile : CaravanUi.Ink);
            label.color = open || selected ? CaravanUi.Cream : CaravanUi.Muted;
            frame.effectColor = selected ? CaravanUi.Gold : open ? CaravanUi.Brass : CaravanUi.Ink;
            CaravanUi.Trim(button.transform);
            frame.effectDistance = selected ? new Vector2(2, -2) : new Vector2(1, -1);
            return;
        }
        button.image.color = boss ? new Color32(111, 39, 47, 255) :
            Checked ? new Color32(40, 83, 58, 255) :
            open ? new Color32(250, 239, 207, 255) : new Color32(205, 209, 204, 255);
        label.color = boss || Checked ? Color.white : new Color32(52, 45, 38, 255);
        frame.effectColor = selected ? new Color32(255, 201, 83, 255) :
            open ? new Color32(177, 132, 55, 255) : new Color32(83, 82, 72, 255);
        frame.effectDistance = selected ? new Vector2(3, -3) : new Vector2(1, -1);
    }
}
