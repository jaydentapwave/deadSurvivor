using System;
using UnityEngine.SceneManagement;

public sealed class SceneReloader : ISceneReloader
{
    public const string MainPath = "Assets/Game/01.Scene/Main.unity";
    public const string OutGamePath = "Assets/Game/01.Scene/OutGame.unity";
    public static readonly SceneReloader ToMain = new(MainPath);
    public static readonly SceneReloader ToOutGame = new(OutGamePath);

    private readonly string _destination;

    public SceneReloader() { }
    private SceneReloader(string path) => _destination = path;

    public bool IsInBuild => SceneUtility.GetBuildIndexByScenePath(_destination) >= 0;

    public bool TryReloadActiveScene()
    {
        var active = SceneManager.GetActiveScene();
        string path = _destination ?? active.path;
        try
        {
#if UNITY_EDITOR
            if (_destination == null)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path,
                    new LoadSceneParameters(LoadSceneMode.Single));
                return true;
            }
#endif
            int index = _destination == null ? active.buildIndex : SceneUtility.GetBuildIndexByScenePath(path);
            if (index < 0)
            {
                throw new InvalidOperationException("빌드 목록에 장면이 없습니다");
            }
            SceneManager.LoadScene(index, LoadSceneMode.Single);
            return true;
        }
        catch (Exception error)
        {
            GameLogger.LogError($"[SceneReloader] {path}: {error.Message}");
            return false;
        }
    }
}
