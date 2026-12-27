using System.IO;
using UnityEngine;

public enum LabMode { Main, Command, Auto }

public enum LabRuleSet { Legacy, Free }

public static class LabProfile
{
    public static LabMode Active { get; private set; }
    public static LabMode Returning { get; set; }
    public static LabRuleSet Rules { get; private set; }
    public static LabRuleSet ReturningRules { get; private set; }
    public static bool Free => Active != LabMode.Main && Rules == LabRuleSet.Free;
    private static LabRules _freeRules;
    internal static LabRules FreeRules => _freeRules ??= new ResourceService().LoadJson<LabRules>("Data/Lab/classless_rules");
    private static string _previousStage;

    public static string Directory(string root, LabMode mode, LabRuleSet rules = LabRuleSet.Legacy) => mode switch
    {
        LabMode.Command => Path.Combine(root, rules == LabRuleSet.Free ? "lab-free-command" : "lab-command"),
        LabMode.Auto => Path.Combine(root, rules == LabRuleSet.Free ? "lab-free-auto" : "lab-auto"),
        _ => root
    };

    public static bool OpenFromCamp(ISceneReloader destination)
    {
        if (!destination.TryReloadActiveScene())
        {
            return false;
        }
        Returning = LabMode.Command;
        ReturningRules = LabRuleSet.Legacy;
        return true;
    }

    public static bool Switch(LabMode next, string stage, ISceneReloader reloader, LabRuleSet rules = LabRuleSet.Legacy)
    {
        var previous = Active;
        var previousRules = Rules;
        var previousReturnRules = ReturningRules;
        ReturningRules = next == LabMode.Main ? Rules : LabRuleSet.Legacy;
        Rules = next == LabMode.Main ? LabRuleSet.Legacy : rules;
        var previousReturn = Returning;
        var previousStage = _previousStage;
        if (previous == LabMode.Main) _previousStage = StageSelection.StageId;
        Returning = next == LabMode.Main ? previous : LabMode.Main;
        var selection = StageSelection.Request(next == LabMode.Main ? _previousStage : stage, next != LabMode.Main);
        Active = next;
        if (reloader.TryReloadActiveScene()) return true;
        StageSelection.Restore(selection);
        Rules = previousRules;
        ReturningRules = previousReturnRules;
        Active = previous;
        Returning = previousReturn;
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
        if (Active != LabMode.Main || Returning != LabMode.Main) StageSelection.Clear();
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
        Rules = ReturningRules = LabRuleSet.Legacy;
        Active = Returning = LabMode.Main;
        _previousStage = null;
    }
}
