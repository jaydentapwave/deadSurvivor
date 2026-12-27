using System.IO;
using UnityEngine;

public enum LabMode { Main, Command }

public static class LabProfile
{
    public static LabMode Active { get; private set; }
    public static bool Free => Active == LabMode.Command;
    private static LabRules _freeRules;
    internal static LabRules FreeRules => _freeRules ??= new ResourceService().LoadJson<LabRules>("Data/Lab/classless_rules");
    private static string _previousStage;

    // 기존 원정 기록을 그대로 이어 쓴다. 별도 캠페인 저장은 건드리지 않는다.
    public static string Directory(string root, LabMode mode) =>
        mode == LabMode.Command ? Path.Combine(root, "lab-free-command") : root;

    public static bool Switch(LabMode next, string stage, ISceneReloader reloader)
    {
        var previous = Active;
        var previousStage = _previousStage;
        if (previous == LabMode.Main) _previousStage = StageSelection.StageId;
        var selection = StageSelection.Request(next == LabMode.Main ? _previousStage : stage, next != LabMode.Main);
        Active = next;
        if (reloader.TryReloadActiveScene()) return true;
        StageSelection.Restore(selection);
        Active = previous;
        _previousStage = previousStage;
        return false;
    }

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    private static void RegisterPlayModeCleanup()
    {
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnPlayModeChanged(UnityEditor.PlayModeStateChange state)
    {
        if (state != UnityEditor.PlayModeStateChange.EnteredEditMode) return;
        if (Active != LabMode.Main) StageSelection.Clear();
        Clear();
    }
#endif

#if UNITY_EDITOR
    internal static bool StartInOutGame { get; set; }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void OnPlayStarted()
    {
        Clear();
#if UNITY_EDITOR
        // 판정용 임시 저장으로 Main을 직접 여는 기존 경로는 야영지부터 시작한다.
        StartInOutGame = UnityEditor.SessionState.GetString("Playable.SaveDir", "").Length == 0;
#endif
    }

    private static void Clear()
    {
        Active = LabMode.Main;
        _previousStage = null;
    }
}
