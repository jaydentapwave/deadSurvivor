using System;
using System.IO;
using UnityEditor;

internal static class PlayTestSaveDirectory
{
    private const string Key = "Playable.SaveDir";
    public static void Begin()
    {
        string path = Path.Combine(Path.GetTempPath(), "deadsurvivor-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        SessionState.SetString(Key, path);
    }

    public static void End()
    {
        string path = SessionState.GetString(Key, "");
        SessionState.EraseString(Key);
        if (Path.GetDirectoryName(path) == Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar) && Path.GetFileName(path).StartsWith("deadsurvivor-test-", StringComparison.Ordinal) && Directory.Exists(path))
        {
            Directory.Delete(path, true);
        }
    }
}
