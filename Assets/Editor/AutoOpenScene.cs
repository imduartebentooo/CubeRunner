#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Conveniência: ao abrir o projeto pela primeira vez, abre logo a cena CubeRunner
/// (em vez de ficares com uma cena vazia). Só atua se a cena atual estiver vazia.
/// </summary>
[InitializeOnLoad]
public static class AutoOpenScene
{
    const string ScenePath = "Assets/Scenes/CubeRunner.unity";
    const string SessionKey = "CubeRunner_SceneOpened";

    static AutoOpenScene()
    {
        EditorApplication.delayCall += OpenOnce;
    }

    static void OpenOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SessionState.GetBool(SessionKey, false)) return;
        SessionState.SetBool(SessionKey, true);

        Scene ativa = SceneManager.GetActiveScene();
        bool vazia = string.IsNullOrEmpty(ativa.path) && !ativa.isDirty && ativa.rootCount <= 2;
        if (vazia && System.IO.File.Exists(ScenePath))
            EditorSceneManager.OpenScene(ScenePath);
    }
}
#endif
