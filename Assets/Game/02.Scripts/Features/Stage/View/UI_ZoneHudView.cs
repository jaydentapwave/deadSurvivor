using UnityEngine;
using UnityEngine.UI;

public sealed class UI_ZoneHudView : MonoBehaviour
{
    [SerializeField] private Text zoneLabel;
    public string Label => zoneLabel.text;

    public void UpdateUI(string label)
    {
        zoneLabel.text = label;
    }
}
