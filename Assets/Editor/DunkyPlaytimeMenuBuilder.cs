using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ana menuye "DunkyPlaytime" bolum butonu ekler.
// Mevcut butonlara dokunmaz; bir butonu kopyalar ve LoadSceneByName ile baglar.
public static class DunkyPlaytimeMenuBuilder
{
    const string MenuScenePath = "Assets/Scenes/Menu.unity";
    const string ButtonName = "DunkyPlaytime_Buton";
    const string ButtonLabel = "DUNKY PLAYTIME";

    [MenuItem("Poppy Playtime/Dunky Playtime/Menu Butonu Ekle")]
    public static void AddMenuButton()
    {
        AddMenuButton(true);
    }

    public static void AddMenuButton(bool interactive)
    {
        if (!System.IO.File.Exists(MenuScenePath))
        {
            Report(interactive, "Menu sahnesi bulunamadi: " + MenuScenePath);
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);

        // Ayni isimli buton varsa tekrar ekleme
        GameObject existing = GameObject.Find(ButtonName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        GameObject source = FindSourceButton();
        if (source == null)
        {
            Report(interactive, "Kopyalanacak menu butonu bulunamadi.");
            return;
        }

        GameObject copy = Object.Instantiate(source.gameObject, source.transform.parent, false);
        copy.name = ButtonName;

        // Eski baglantilari temizle (kopya butonu eskisini tetiklemesin)
        Button button = copy.GetComponent<Button>();
        if (button != null) button.onClick = new Button.ButtonClickedEvent();

        LoadScene loadScene = copy.GetComponent<LoadScene>();
        if (loadScene != null) Object.DestroyImmediate(loadScene);

        LoadSceneByName byName = copy.GetComponent<LoadSceneByName>();
        if (byName == null) byName = copy.AddComponent<LoadSceneByName>();
        byName.sceneName = "DunkyPlaytime";

        if (button != null)
        {
            button.onClick.AddListener(() => byName.Load());
        }

        // Butonu asagi kaydir (duzen degistirilmez)
        RectTransform rect = copy.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchoredPosition = rect.anchoredPosition + new Vector2(0f, -110f);
        }

        // Yazi
        TextMeshPro label = copy.GetComponentInChildren<TextMeshPro>(true);
        if (label != null) label.text = ButtonLabel;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[Dunky] Menu butonu eklendi: " + ButtonName + " ( kaynak: " + source.name + ")");
    }

    static GameObject FindSourceButton()
    {
        LoadScene[] loaders = Object.FindObjectsByType<LoadScene>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (LoadScene loader in loaders)
        {
            if (loader == null) continue;

            GameObject go = loader.gameObject;
            if (go == null) continue;
            if (go.name == ButtonName) continue;

            if (go.GetComponent<Button>() != null) return go;
        }

        return null;
    }

    static void Report(bool interactive, string message)
    {
        if (interactive) EditorUtility.DisplayDialog("Dunky Playtime", message, "Tamam");
        else Debug.LogError("[Dunky] " + message);
    }
}
