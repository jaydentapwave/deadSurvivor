public enum StageDepartMode { InScene, Reload }

public static class StageDepartPlanner
{
    public static StageDepartMode Decide(string selectedId, string loadedMapStageId) =>
        selectedId == loadedMapStageId ? StageDepartMode.InScene : StageDepartMode.Reload;
}
