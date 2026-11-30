using UnityEngine;

public static class StageSelection
{
    public static string StageId { get; private set; }
    public static bool ShouldDepartOnLoad { get; private set; }

    public static string ResolveStageId(string defaultId) => string.IsNullOrEmpty(StageId) ? defaultId : StageId;

    public static (string id, bool depart) Request(string id, bool departOnLoad)
    {
        var previous = (StageId, ShouldDepartOnLoad);
        StageId = id;
        ShouldDepartOnLoad = departOnLoad;
        return previous;
    }

    public static void Restore((string id, bool depart) previous) =>
        (StageId, ShouldDepartOnLoad) = previous;

    public static bool ConsumeDepartOnLoad()
    {
        bool depart = ShouldDepartOnLoad;
        ShouldDepartOnLoad = false;
        return depart;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Clear() => Restore(default);
}
