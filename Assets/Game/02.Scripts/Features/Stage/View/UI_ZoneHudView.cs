using UnityEngine;
using UnityEngine.UI;

public sealed class UI_ZoneHudView : MonoBehaviour
{
    [SerializeField] private Text zoneLabel;
    public string Label => zoneLabel.text;

    public void InitializeH1(bool forest = false)
    {
        zoneLabel.rectTransform.anchoredPosition = new Vector2(0, -15);
        zoneLabel.color = CaravanUi.Muted;
        zoneLabel.font = UiTypography.Strong;
        if (forest)
        {
            zoneLabel.rectTransform.anchoredPosition = new Vector2(0, -21);
            zoneLabel.rectTransform.sizeDelta = new Vector2(118, 21);
            zoneLabel.fontSize = 14;
            zoneLabel.color = CaravanUi.Cream;
        }
    }

    public void UpdateUI(string label)
    {
        zoneLabel.text = label;
    }
}
