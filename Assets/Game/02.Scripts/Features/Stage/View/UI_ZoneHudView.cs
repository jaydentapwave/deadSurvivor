using UnityEngine;
using UnityEngine.UI;

public sealed class UI_ZoneHudView : MonoBehaviour
{
    [SerializeField] private Text zoneLabel;
    [SerializeField] private Button nextButton;
    public Button NextButton => nextButton;
    public string Label => zoneLabel.text;

    public void UpdateUI(string label, bool canTravel)
    {
        zoneLabel.text = label;
        nextButton.interactable = canTravel;
    }
}
