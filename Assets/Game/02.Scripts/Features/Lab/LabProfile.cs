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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void OnPlayStarted()
    {
        Clear();
#if UNITY_EDITOR
        // 사람이 에디터에서 Play를 누르면 시험판 화면부터 연다. 판정 경로와 Play 테스트는 야영지에서 시작한다.
        if (UnityEditor.SessionState.GetString("Playable.SaveDir", "").Length == 0)
        {
            Returning = LabMode.Auto;
            ReturningRules = LabRuleSet.Free;
        }
#endif
    }

    private static void Clear()
    {
        Rules = ReturningRules = LabRuleSet.Legacy;
        Active = Returning = LabMode.Main;
        _previousStage = null;
    }
}
