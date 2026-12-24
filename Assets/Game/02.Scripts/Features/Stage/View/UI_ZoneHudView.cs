using UnityEngine;
using UnityEngine.UI;

public sealed class UI_ZoneHudView : MonoBehaviour
{
    [SerializeField] private Text zoneLabel;
    public string Label => zoneLabel.text;

    public void InitializeH1()
    {
        zoneLabel.rectTransform.anchoredPosition = new Vector2(0, -15);
        zoneLabel.color = CaravanUi.Muted;
        zoneLabel.font = UiTypography.Strong;
    }

    public void UpdateUI(string label)
    {
        zoneLabel.text = label;
    }
}
