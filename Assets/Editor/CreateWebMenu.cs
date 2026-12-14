using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public static class CreateWebMenu
{
    [MenuItem("GrabPack/Create Web Menu")]
    public static void Create()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Controller
        var controllerGO = new GameObject("WebMenuController");
        controllerGO.AddComponent<WebMenuController>();

        // Canvas
        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        // Event system
        var eventSystemGO = new GameObject("EventSystem");
        eventSystemGO.AddComponent<EventSystem>();
        eventSystemGO.AddComponent<StandaloneInputModule>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        CreateButton(canvasGO, "TestButton", "Test Haritası", new Vector2(0f, 60f), font);
        CreateButton(canvasGO, "HuggyButton", "Huggy Map", new Vector2(0f, -60f), font);

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/WebMenu.unity");

        // Put WebMenu first in build settings
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == "Assets/Scenes/WebMenu.unity");
        scenes.Insert(0, new EditorBuildSettingsScene("Assets/Scenes/WebMenu.unity", true));
        EditorBuildSettings.scenes = scenes.ToArray();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CreateWebMenu] WebMenu scene created and added first.");
    }

    static void CreateButton(GameObject canvas, string name, string label, Vector2 position, Font font)
    {
        var buttonGO = new GameObject(name);
        buttonGO.transform.SetParent(canvas.transform, false);

        var rect = buttonGO.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(300f, 70f);
        rect.anchoredPosition = position;

        var image = buttonGO.AddComponent<Image>();
        image.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);

        buttonGO.AddComponent<Button>();

        var textGO = new GameObject("Text");
        textGO.transform.SetParent(buttonGO.transform, false);

        var textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var text = textGO.AddComponent<Text>();
        text.text = label;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.fontSize = 24;
        if (font != null)
            text.font = font;
    }
}