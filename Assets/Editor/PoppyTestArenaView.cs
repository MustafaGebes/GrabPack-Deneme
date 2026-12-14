using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TestArena sahnesi acildiginda Scene view kamerasi arenanin uzerine bakmiyor ve
// kullanici duvara yakin/beyaz zemine bakip "renk yok" saniyor. Kamera otomatik kurulur.
[InitializeOnLoad]
public static class PoppyTestArenaView
{
    const string ArenaScenePath = "Assets/Scenes/TestArena.unity";

    static bool initialFocusDone;

    static PoppyTestArenaView()
    {
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.delayCall += FocusOnFirstLoad;
    }

    static void OnSceneOpened(UnityEngine.SceneManagement.Scene scene, OpenSceneMode mode)
    {
        if (scene.path != ArenaScenePath) return;
        EditorApplication.delayCall += FocusArena;
    }

    // Editor acilirken arena zaten acikse bir kez odaklan, sonra kameraya dokunma
    static void FocusOnFirstLoad()
    {
        if (initialFocusDone) return;
        initialFocusDone = true;

        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ArenaScenePath) return;
        FocusArena();
    }

    public static void FocusArena()
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null) return;

        GameObject arena = GameObject.Find("TEST_ARENA");
        if (arena == null) return;

        view.rotation = Quaternion.Euler(34f, 35f, 0f);
        view.pivot = new Vector3(0f, 1f, 0f);
        view.size = 26f;
        view.orthographic = false;
        view.Repaint();
    }
}
