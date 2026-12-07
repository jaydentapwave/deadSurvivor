using System;
using UnityEngine.SceneManagement;

public sealed class SceneReloader : ISceneReloader
{
    public bool TryReloadActiveScene()
    {
        var scene = SceneManager.GetActiveScene();
        try
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            if (scene.buildIndex < 0)
                throw new InvalidOperationException("빌드 목록에 장면이 없습니다");
            SceneManager.LoadScene(scene.buildIndex);
#endif
            return true;
        }
        catch (Exception error)
        {
            GameLogger.LogError($"[SceneReloader] {scene.path}: {error.Message}");
            return false;
        }
    }
}
