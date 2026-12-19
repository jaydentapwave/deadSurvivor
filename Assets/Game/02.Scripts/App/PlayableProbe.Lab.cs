#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;

public static partial class PlayableProbe
{
    public static void PressLabEntry() => Click(GameObject.Find("LabEntry").GetComponent<Button>());
    public static bool LabShows(string button) => GameObject.Find("LabScreen/" + button)?.GetComponent<Button>() != null;
    public static void PressLab(string button) => Click(GameObject.Find("LabScreen/" + button).GetComponent<Button>());
    public static string LabChoosing => Resolve<RunService>().ChoosingHero?.characterId;
}
#endif
