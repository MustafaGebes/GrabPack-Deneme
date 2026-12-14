using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// DunkyPlaytime - Bolum 1 "Asik Fabrikasi" harita ureticisi.
// Sahne elle degil, bu script ile kurulur; her calistirmada harita sifirdan
// uretilir (ayni girdi -> ayni harita).
public static class DunkyPlaytimeBuilder
{
    const string SourceScenePath = "Assets/Scenes/LevelEditor.unity";
    const string ScenePath = "Assets/Scenes/DunkyPlaytime.unity";
    const string MaterialFolder = "Assets/DunkyPlaytime/Materials";

    const string DoorsFbx = "Assets/Models/DoorsPack1.fbx";
    const string ElecFbx = "Assets/Models/ElecAssets.fbx";
    const string BatteryFbx = "Assets/Models/Battery Assets _ Poppy Playtime Chapter 3.fbx";
    const string GrabpackFbx = "Assets/Models/NewGrabpack.fbx";
    const string DoorController = "Assets/Animations/SM_Door_A_Red_mo.controller";

    const float WallHeight = 4f;
    const float WallThickness = 0.5f;

    static RigidboyPlayerController player;
    static DunkyGameFlow flow;
    static DunkyObjectiveHUD hud;

    static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();

    // Duvar acigi: 0=kuzey(-Z) 1=guney(+Z) 2=dogu(+X) 3=bati(-X)
    class Gap
    {
        public int side;
        public float center;
        public float width;

        public Gap(int side, float center, float width)
        {
            this.side = side;
            this.center = center;
            this.width = width;
        }
    }

    [MenuItem("Poppy Playtime/Dunky Playtime/Haritayi Olustur")]
    public static void BuildDunkyPlaytime()
    {
        BuildDunkyPlaytime(true);
    }

    [MenuItem("Poppy Playtime/Dunky Playtime/Haritayi Yeniden Uret")]
    public static void RebuildDunkyPlaytime()
    {
        BuildDunkyPlaytime(true);
    }

    // interactive=false: bridge uzerinden cagrilir, diyalog acmaz
    public static void BuildDunkyPlaytime(bool interactive)
    {
        // Play modundayken sahne acilamaz
        if (EditorApplication.isPlaying)
        {
            Report(interactive, "Play modunda harita kurulamaz. Once play modunu durdur.");
            return;
        }

        if (EditorSceneManager.GetActiveScene().path == ScenePath)
        {
            EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Single);
        }

        if (EditorSceneManager.GetActiveScene().isDirty)
        {
            if (interactive)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            }
            else
            {
                Debug.LogError("[Dunky] Acik sahne kaydedilmemis. Once kaydedilsin.");
                return;
            }
        }

        if (!File.Exists(SourceScenePath))
        {
            Report(interactive, "Kaynak sahne bulunamadi:\n" + SourceScenePath);
            return;
        }

        EnsureFolders();

        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        if (!AssetDatabase.CopyAsset(SourceScenePath, ScenePath))
        {
            Report(interactive, "Sahne kopyalanamadi.");
            return;
        }

        AssetDatabase.SaveAssets();

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        CleanUp();

        BuildMap();

        DunkyPlaytimeHands.ApplyAll();

        AssetDatabase.SaveAssets();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        AddSceneToBuildSettings();

        Debug.Log("[Dunky] Bolum 1 haritasi hazir: " + ScenePath);
        Debug.Log("[Dunky] Isik sayisi: " + CountLights() + " (hedef <= 8)");
    }

    static void Report(bool interactive, string message)
    {
        if (interactive) EditorUtility.DisplayDialog("Dunky Playtime", message, "Tamam");
        else Debug.LogError("[Dunky] " + message);
    }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/DunkyPlaytime")) AssetDatabase.CreateFolder("Assets", "DunkyPlaytime");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/DunkyPlaytime", "Materials");
    }

    // ---------------------------------------------------------------- temizlik

    static void CleanUp()
    {
        player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null)
        {
            Debug.LogError("[Dunky] Oyuncu bulunamadi!");
            return;
        }

        player.gameObject.SetActive(true);

        GameObject grabPack = GameObject.Find("GrabPackManager");

        HashSet<Transform> keep = new HashSet<Transform>();

        foreach (Transform t in player.GetComponentsInChildren<Transform>(true)) keep.Add(t);
        if (grabPack != null) foreach (Transform t in grabPack.GetComponentsInChildren<Transform>(true)) keep.Add(t);

        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true)) keep.Add(t);
        }

        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (Transform t in cam.GetComponentsInChildren<Transform>(true)) keep.Add(t);

            if (cam.GetComponentInParent<RigidboyPlayerController>() == null)
            {
                cam.enabled = false;
                if (cam.CompareTag("MainCamera")) cam.tag = "Untagged";
            }
        }

        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional) continue;
            foreach (Transform t in light.GetComponentsInChildren<Transform>(true)) keep.Add(t);
        }

        List<GameObject> all = new List<GameObject>(Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        List<Transform> keptTransforms = new List<Transform>(keep);

        foreach (GameObject go in all)
        {
            if (go == null) continue;

            Transform t = go.transform;
            if (t == null) continue;
            if (keep.Contains(t)) continue;

            bool ancestorOfKept = false;
            foreach (Transform k in keptTransforms)
            {
                if (k == null) continue;
                if (k.IsChildOf(t))
                {
                    ancestorOfKept = true;
                    break;
                }
            }
            if (ancestorOfKept) continue;

            Object.DestroyImmediate(go);
        }

        // Arayuzdeki editor/demo parcalari kapatilir
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (PrefabCatalogUI catalog in canvas.GetComponents<PrefabCatalogUI>())
            {
                catalog.enabled = false;
                if (catalog.panel != null) catalog.panel.SetActive(false);
            }

            foreach (MobileIcons icons in canvas.GetComponents<MobileIcons>())
            {
                icons.isMobile = false;
                if (icons.MobileControls != null) icons.MobileControls.SetActive(false);
            }

            List<Transform> canvasChildren = new List<Transform>();
            foreach (Transform child in canvas.transform) canvasChildren.Add(child);

            foreach (Transform child in canvasChildren)
            {
                if (child == null) continue;
                if (child.name == "Settings") Object.DestroyImmediate(child.gameObject);
            }
        }

        // Editor kamera ve secim yardimcilari oyunu bozuyor
        GameObject editorCam = FindGameObject("EditorCam");
        if (editorCam != null) Object.DestroyImmediate(editorCam);

        foreach (GameModeSwitcher switcher in Object.FindObjectsByType<GameModeSwitcher>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            switcher.enabled = false;
        }

        foreach (FreeCameraController freeCam in Object.FindObjectsByType<FreeCameraController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            freeCam.enabled = false;
        }

        foreach (RuntimePrefabPlacer placer in Object.FindObjectsByType<RuntimePrefabPlacer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            placer.enabled = false;
        }

        foreach (SpawnPlacer placer in Object.FindObjectsByType<SpawnPlacer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            placer.enabled = false;
        }

        // Eller Camera.main ile isin atiyor -> oyuncu kamerasi MainCamera olmali
        Camera playerCam = player.GetComponentInChildren<Camera>(true);
        if (playerCam != null)
        {
            playerCam.enabled = true;
            playerCam.tag = "MainCamera";
        }

        AudioListener playerListener = player.GetComponentInChildren<AudioListener>(true);
        foreach (AudioListener listener in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (listener == null) continue;
            if (playerListener != null && listener != playerListener) listener.enabled = false;
        }

        if (player.grabPackManager == null && grabPack != null)
        {
            player.grabPackManager = grabPack.transform;
        }

        List<LaunchHand> hands = new List<LaunchHand>(player.GetComponentsInChildren<LaunchHand>(true));
        player.allLaunchHands = hands;

        GameObject crosshair = FindCrosshair();
        if (crosshair != null)
        {
            foreach (LaunchHand hand in hands)
            {
                if (hand != null && hand.Crosshair == null) hand.Crosshair = crosshair;
            }
        }

        // Interact katman maskeleri: eski kayitta keycard/glowby maskesi 0 kalmisti
        foreach (Interact interact in Object.FindObjectsByType<Interact>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (interact == null) continue;

            interact.buttonLayer |= LayerMask.GetMask("Button");
            interact.CodeCheckerLayer |= LayerMask.GetMask("CodeChecker");
            interact.grabpackinteractable |= LayerMask.GetMask("grabpackpickup");
            interact.handpickups |= LayerMask.GetMask("HandPickup");
            interact.EMUPickup |= LayerMask.GetMask("EMUpickup");
            interact.keycard |= LayerMask.GetMask("keycard");
            interact.glowbyPickup |= LayerMask.GetMask("GlowbyPickup");
        }

        // Ana yonlendirici isik yumusak golge kullanmasin (performans)
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional) continue;
            light.shadows = LightShadows.None;
            light.intensity = 0.35f;
        }
    }

    static GameObject FindGameObject(string name)
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go == null) continue;
            if (go.name == name) return go;
        }
        return null;
    }

    static GameObject FindCrosshair()
    {
        foreach (Image image in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (image != null && image.gameObject.name == "Crosshair") return image.gameObject;
        }
        return null;
    }

    // ---------------------------------------------------------------- harita

    static void BuildMap()
    {
        GameObject root = new GameObject("DUNKY_ASIK_FABRIKASI");
        root.transform.position = Vector3.zero;

        Transform floorRoot = new GameObject("00_Zemin").transform;
        floorRoot.SetParent(root.transform, false);

        Transform rooms = new GameObject("10_Odalar").transform;
        rooms.SetParent(root.transform, false);

        Transform props = new GameObject("30_Props").transform;
        props.SetParent(root.transform, false);

        Transform logic = new GameObject("40_Butunler").transform;
        logic.SetParent(root.transform, false);

        Transform decor = new GameObject("50_Dekorasyon").transform;
        decor.SetParent(root.transform, false);

        Transform lights = new GameObject("20_Isiklar").transform;
        lights.SetParent(root.transform, false);

        Material floorMat = LoadMaterial("Assets/MATS/Cement.mat") ?? GetMaterial("Dunky_Zemin", new Color(0.26f, 0.26f, 0.28f));
        Material wallMat = LoadMaterial("Assets/MATS/Cement 3.mat") ?? GetMaterial("Dunky_Duvar", new Color(0.22f, 0.21f, 0.23f));
        Material tileMat = LoadMaterial("Assets/MATS/FactoryTiles.mat") ?? GetMaterial("Dunky_Fayans", new Color(0.34f, 0.35f, 0.37f));

        // ---- akis ve HUD
        GameObject flowGo = new GameObject("DunkyGameFlow");
        flowGo.transform.SetParent(logic, false);
        flow = flowGo.AddComponent<DunkyGameFlow>();

        GameObject hudGo = new GameObject("DunkyObjectiveHUD");
        hudGo.transform.SetParent(logic, false);
        hud = hudGo.AddComponent<DunkyObjectiveHUD>();
        hud.flow = flow;
        flow.hud = hud;

        List<Light> powerLights = new List<Light>();
        List<Door> lockedDoors = new List<Door>();

        // ---- odalar (merkez x,z / boyut x,z)
        BuildRoom(rooms, floorRoot, "O1_Giris_Lobi", new Vector2(0f, 0f), new Vector2(14f, 14f),
            floorMat, wallMat, new List<Gap> { new Gap(0, 0f, 2f), new Gap(1, 0f, 2f) });

        BuildRoom(rooms, floorRoot, "O2_Guc_Panosu", new Vector2(0f, -22f), new Vector2(14f, 12f),
            floorMat, wallMat, new List<Gap> { new Gap(0, 0f, 3f), new Gap(2, -22f, 2f) });

        BuildRoom(rooms, floorRoot, "O3_Uretim_Hatti", new Vector2(20f, -22f), new Vector2(16f, 14f),
            floorMat, wallMat, new List<Gap> { new Gap(0, 20f, 2f), new Gap(3, -22f, 3f) });

        BuildRoom(rooms, floorRoot, "O4_Depo", new Vector2(20f, -46f), new Vector2(16f, 14f),
            floorMat, wallMat, new List<Gap> { new Gap(0, 20f, 3f), new Gap(1, 20f, 2f) });

        BuildRoom(rooms, floorRoot, "O5_Makine_Salonu", new Vector2(20f, -66f), new Vector2(20f, 16f),
            floorMat, wallMat, new List<Gap> { new Gap(0, 20f, 3f), new Gap(1, 20f, 2f) }, true);

        BuildRoom(rooms, floorRoot, "O6_Kacis", new Vector2(20f, -86f), new Vector2(12f, 12f),
            floorMat, wallMat, new List<Gap> { new Gap(0, 20f, 3f) });

        // ---- koridorlar
        BuildCorridor(rooms, floorRoot, "C1_Giris_Guc", new Vector2(0f, -7f), new Vector2(0f, -16f), 3f, floorMat, wallMat);
        BuildCorridor(rooms, floorRoot, "C2_Guc_Uretim", new Vector2(7f, -22f), new Vector2(12f, -22f), 3f, floorMat, wallMat);
        BuildCorridor(rooms, floorRoot, "C3_Uretim_Depo", new Vector2(20f, -29f), new Vector2(20f, -39f), 3f, floorMat, wallMat);
        BuildCorridor(rooms, floorRoot, "C4_Depo_Makine", new Vector2(20f, -53f), new Vector2(20f, -58f), 3f, floorMat, wallMat);
        BuildCorridor(rooms, floorRoot, "C5_Makine_Kacis", new Vector2(20f, -74f), new Vector2(20f, -80f), 3f, floorMat, wallMat);

        // ---- kapilar
        Door d0 = GetDoor(CreateRealDoor(rooms, "Kapi_Giris", new Vector3(0f, 0f, 7f), 0f));
        lockedDoors.Add(d0);
        AddGate(d0, 1);

        Door d1 = GetDoor(CreateRealDoor(rooms, "Kapi_O1_O2", new Vector3(0f, 0f, -7f), 0f));
        lockedDoors.Add(d1);
        AddGate(d1, 1);

        Door d2 = GetDoor(CreateRealDoor(rooms, "Kapi_O2_O3", new Vector3(7f, 0f, -22f), 90f));
        lockedDoors.Add(d2);
        AddGate(d2, 3);

        Door d3 = GetDoor(CreateRealDoor(rooms, "Kapi_O3_O4", new Vector3(20f, 0f, -29f), 0f));
        lockedDoors.Add(d3);
        AddGate(d3, 4);

        Door d4 = GetDoor(CreateRealDoor(rooms, "Kapi_O4_O5", new Vector3(20f, 0f, -53f), 0f));
        lockedDoors.Add(d4);
        AddGate(d4, 5);

        Door d5 = GetDoor(CreateRealDoor(rooms, "Kapi_O5_O6", new Vector3(20f, 0f, -74f), 0f));
        lockedDoors.Add(d5);
        AddGate(d5, 7);

        // ---- isiklar (oyuncu feneri + yonlendirici haric toplam <= 8)
        // Oda basina tek isik yerine komsu odalari birlikte aydinlatan isiklar kullanilir
        Light o1Light = AddRoomLight(lights, "Isik_O1_Arsa", new Vector3(0f, 4.5f, 9f), new Color(0.85f, 0.85f, 1f), 3f, 28f);
        Light o2Light = AddRoomLight(lights, "Isik_O2_O3", new Vector3(10f, 3.6f, -22f), new Color(1f, 0.85f, 0.6f), 3.4f, 26f);
        Light o4Light = AddRoomLight(lights, "Isik_O4_O5", new Vector3(20f, 3.6f, -52f), new Color(1f, 0.8f, 0.5f), 3.4f, 28f);
        Light o6Light = AddRoomLight(lights, "Isik_O6", new Vector3(20f, 3.4f, -86f), new Color(1f, 0.85f, 0.55f), 2.8f, 14f);

        powerLights.Add(o2Light);
        powerLights.Add(o4Light);
        powerLights.Add(o6Light);

        // ---- oda icerikleri
        BuildYard(props, decor, floorRoot);
        BuildO1(props, decor, rooms, logic, o1Light);
        BuildO2(props, decor, logic, o2Light);
        BuildO3(props, decor, logic);
        BuildO4(props, decor, logic);
        BuildO5(props, decor, logic);
        BuildO6(props, decor, logic);

        // ---- akis baglantilari
        flow.lockedDoors = lockedDoors;
        flow.powerLights = powerLights;

        // ---- oyuncu spawn (fabrikanin onu, yuz fabrikaya bakarak)
        player.gameObject.name = "Player";
        player.transform.position = new Vector3(0f, 1.7f, 21f);
        player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        SetPlayerLook(180f, 0f);
        player.CanMove = true;

        // Dunky yaratiginin modeli sonradan buraya atilacak
        GameObject dunkySpot = new GameObject("Dunky_Yaratigi_Yeri");
        dunkySpot.transform.SetParent(logic, false);
        dunkySpot.transform.position = new Vector3(20f, 0f, -70f);

        // ---- ortam
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.18f, 0.2f, 0.24f);
        RenderSettings.ambientEquatorColor = new Color(0.13f, 0.14f, 0.17f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.09f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.08f);
        RenderSettings.fogDensity = 0.022f;
    }

    // ---------------------------------------------------------------- odalar

    static void BuildRoom(Transform rooms, Transform floorRoot, string name, Vector2 center, Vector2 size,
        Material floorMat, Material wallMat, List<Gap> gaps, bool skipFloor = false)
    {
        Transform room = new GameObject(name).transform;
        room.SetParent(rooms, false);

        float x0 = center.x - size.x * 0.5f;
        float x1 = center.x + size.x * 0.5f;
        float z0 = center.y - size.y * 0.5f;
        float z1 = center.y + size.y * 0.5f;

        // O5 gibi oda tabanlari elle parcalara ayrilir
        if (!skipFloor)
        {
            CreateBox("Zemin", floorRoot, new Vector3(center.x, -0.5f, center.y), new Vector3(size.x, 1f, size.y),
                "Concrete", 0, floorMat, true);
        }

        CreateBox("Tavan", floorRoot, new Vector3(center.x, WallHeight + 0.25f, center.y), new Vector3(size.x, 0.5f, size.y),
            "Concrete", 0, wallMat, true);

        BuildWall(room, "Duvar_Kuzey", true, z0, x0, x1, GapsFor(gaps, 0), wallMat);
        BuildWall(room, "Duvar_Guney", true, z1, x0, x1, GapsFor(gaps, 1), wallMat);
        BuildWall(room, "Duvar_Bati", false, x0, z0, z1, GapsFor(gaps, 3), wallMat);
        BuildWall(room, "Duvar_Dogu", false, x1, z0, z1, GapsFor(gaps, 2), wallMat);
    }

    static List<Gap> GapsFor(List<Gap> gaps, int side)
    {
        List<Gap> result = new List<Gap>();
        foreach (Gap gap in gaps)
        {
            if (gap.side == side) result.Add(gap);
        }
        return result;
    }

    // Duvar, bosluklara gore parcalara ayrilir
    static void BuildWall(Transform parent, string name, bool alongX, float fixedCoord, float from, float to,
        List<Gap> gaps, Material mat, float height = 0f)
    {
        if (height <= 0f) height = WallHeight;

        List<Gap> sorted = new List<Gap>(gaps);
        sorted.Sort((a, b) => a.center.CompareTo(b.center));

        float cursor = from;
        int index = 0;

        foreach (Gap gap in sorted)
        {
            float g0 = gap.center - gap.width * 0.5f;
            float g1 = gap.center + gap.width * 0.5f;

            if (g0 > cursor)
            {
                CreateWallSegment(parent, name + "_" + index, alongX, fixedCoord, cursor, g0, mat, height);
                index++;
            }

            if (g1 > cursor) cursor = g1;
        }

        if (cursor < to)
        {
            CreateWallSegment(parent, name + "_" + index, alongX, fixedCoord, cursor, to, mat, height);
        }
    }

    static void CreateWallSegment(Transform parent, string name, bool alongX, float fixedCoord, float a, float b, Material mat, float height)
    {
        float length = b - a;
        if (length <= 0.05f) return;

        float mid = (a + b) * 0.5f;

        Vector3 center = alongX
            ? new Vector3(mid, height * 0.5f, fixedCoord)
            : new Vector3(fixedCoord, height * 0.5f, mid);

        Vector3 size = alongX
            ? new Vector3(length, height, WallThickness)
            : new Vector3(WallThickness, height, length);

        CreateBox(name, parent, center, size, "Concrete", 0, mat, true);
    }

    static void BuildCorridor(Transform rooms, Transform floorRoot, string name, Vector2 a, Vector2 b,
        float width, Material floorMat, Material wallMat)
    {
        Transform corridor = new GameObject(name).transform;
        corridor.SetParent(rooms, false);

        bool alongZ = Mathf.Abs(b.y - a.y) > Mathf.Abs(b.x - a.x);

        Vector3 center = alongZ
            ? new Vector3(a.x, 0f, (a.y + b.y) * 0.5f)
            : new Vector3((a.x + b.x) * 0.5f, 0f, a.y);

        float length = alongZ ? Mathf.Abs(b.y - a.y) : Mathf.Abs(b.x - a.x);

        Vector3 floorSize = alongZ
            ? new Vector3(width, 1f, length)
            : new Vector3(length, 1f, width);

        Vector3 ceilSize = floorSize;
        ceilSize.y = 0.5f;

        CreateBox("Zemin", floorRoot, center + new Vector3(0f, -0.5f, 0f), floorSize, "Concrete", 0, floorMat, true);
        CreateBox("Tavan", floorRoot, center + new Vector3(0f, WallHeight + 0.25f, 0f), ceilSize, "Concrete", 0, wallMat, true);

        float half = width * 0.5f + WallThickness * 0.5f;

        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 wallCenter = alongZ
                ? center + new Vector3(side * half, WallHeight * 0.5f, 0f)
                : center + new Vector3(0f, WallHeight * 0.5f, side * half);

            Vector3 wallSize = alongZ
                ? new Vector3(WallThickness, WallHeight, length)
                : new Vector3(length, WallHeight, WallThickness);

            CreateBox("Duvar_" + side, corridor, wallCenter, wallSize, "Concrete", 0, wallMat, true);
        }
    }

    // ---------------------------------------------------------------- O1 giris

    // ---------------------------------------------------------------- O0 dis mekan (fabrika onu)

    static void BuildYard(Transform props, Transform decor, Transform floorRoot)
    {
        Material ground = GetMaterial("Dunky_Asfalt", new Color(0.2f, 0.2f, 0.22f));
        Material fenceMat = GetMaterial("Dunky_Cit", new Color(0.3f, 0.32f, 0.34f));
        Material facadeMat = GetMaterial("Dunky_Fabrika_Cephesi", new Color(0.24f, 0.23f, 0.25f));

        // Arsa zemini (fabrikanin onu)
        CreateBox("Zemin_Arsa", floorRoot, new Vector3(0f, -0.5f, 16f), new Vector3(24f, 1f, 18f),
            "Concrete", 0, ground, true);

        // Fabrika cephesi (on yuz, 7 m yukseklik, kapinin hizasinda bosluk)
        BuildWall(decor, "Fabrika_Cephesi", true, 7.6f, -12f, 12f, new List<Gap> { new Gap(0, 0f, 2.4f) }, facadeMat, 7f);

        // Cevre citi
        BuildWall(decor, "Cit_Bati", false, -12f, 7.6f, 25f, new List<Gap>(), fenceMat, 2.2f);
        BuildWall(decor, "Cit_Dogu", false, 12f, 7.6f, 25f, new List<Gap>(), fenceMat, 2.2f);
        BuildWall(decor, "Cit_Arka", true, 25f, -12f, 12f, new List<Gap>(), fenceMat, 2.2f);

        // Fabrika tabelasi (cephenin uzerinde)
        CreateLabel(decor, "ASIK FABRIKASI", new Vector3(0f, 5.4f, 7.9f), new Color(1f, 0.72f, 0.15f), 0f);
        CreateLabel(decor, "DUNKY PLAYTIME - BOLUM 1", new Vector3(0f, 4.4f, 7.9f), new Color(0.45f, 0.75f, 1f), 0f);
        CreateLabel(decor, "GIRIS", new Vector3(3.4f, 2.9f, 7.9f), new Color(0.9f, 0.9f, 0.9f), 0f);

        // GrabPack kasasi (arsada, oyuncunun bulmasi gereken yer)
        CreateBox("GrabPack_Kasasi", decor, new Vector3(-7f, 0.6f, 15f), new Vector3(2.2f, 1.2f, 1.6f),
            "Concrete", 0, GetMaterial("Dunky_Kasa", new Color(0.42f, 0.3f, 0.18f)), true);

        CreateBox("GrabPack_Kasa_Iceride", decor, new Vector3(-7f, 1.18f, 15f), new Vector3(1.9f, 0.06f, 1.3f),
            "Concrete", 0, GetEmissiveMaterial("Dunky_GrabPack_Isik", new Color(0.35f, 0.6f, 1f), 2.4f), true);

        Vector3 scale;
        GameObject pack = InstantiateModelPart(GrabpackFbx, "MainMesh", props, "GrabPack", out scale);
        if (pack != null)
        {
            PlaceByBounds(pack, new Vector3(-7f, 1.55f, 15f), 12f);

            pack.layer = LayerMask.NameToLayer("grabpackpickup");
            pack.tag = "Untagged";

            AddFittedBoxCollider(pack);

            AudioSource audio = pack.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.maxDistance = 20f;

            DunkyGrabPackPickup pickup = pack.AddComponent<DunkyGrabPackPickup>();
            pickup.player = player;
            pickup.handmanager = player.handmanager;
            pickup.flow = flow;
            pickup.audio = audio;
            pickup.pickupSfx = LoadClip("Assets/sounds/SFX item grab v3.mp3");
            pickup.glow = null;
        }
        else
        {
            Debug.LogError("[Dunky] GrabPack modeli bulunamadi.");
        }

        // Arsa dekoru
        GameObject container = CreateBox("Konteyner", decor, new Vector3(8f, 1.3f, 12.5f), new Vector3(6f, 2.6f, 2.5f),
            "Concrete", 0, GetMaterial("Dunky_Konteyner", new Color(0.45f, 0.28f, 0.18f)), true);
        container.transform.rotation = Quaternion.Euler(0f, 8f, 0f);

        CreateCrate(decor, "Koli_1", new Vector3(4.5f, 0.9f, 18f), 1.8f, 8f, new Color(0.72f, 0.55f, 0.32f));
        CreateCrate(decor, "Koli_2", new Vector3(4.8f, 0.9f, 15.8f), 1.8f, 8f, new Color(0.68f, 0.5f, 0.3f));
        CreateCrate(decor, "Koli_3", new Vector3(-10f, 0.9f, 20f), 1.8f, 8f, new Color(0.7f, 0.52f, 0.3f));
        CreateBarrel(decor, "Varil_1", new Vector3(2.5f, 0.9f, 20.5f), 12f, new Color(0.45f, 0.35f, 0.15f));
        CreateBarrel(decor, "Varil_2", new Vector3(3.1f, 0.9f, 18.8f), 12f, new Color(0.4f, 0.32f, 0.14f));
        CreatePipe(decor, "Boru_1", new Vector3(-9f, 0.35f, 10f), 6f, 0.35f, new Color(0.3f, 0.32f, 0.34f), Vector3.right);

        // Otlar (ince kutular)
        for (int i = 0; i < 10; i++)
        {
            float x = -11f + (i * 2.3f);
            float z = 10f + ((i * 5.7f) % 13f);
            CreateBox("Ot_" + i, decor, new Vector3(x, 0.18f, z), new Vector3(0.5f, 0.36f, 0.5f),
                "Concrete", 0, GetMaterial("Dunky_Ot", new Color(0.2f, 0.26f, 0.14f)), true);
        }
    }

    // ---------------------------------------------------------------- O1 giris

    static void BuildO1(Transform props, Transform decor, Transform rooms, Transform logic, Light roomLight)
    {
        // Resepsiyon tezgahi
        CreateBox("Resepsiyon_Tezgahi", decor, new Vector3(-4.5f, 0.5f, 1.5f), new Vector3(3.5f, 1f, 1.4f),
            "Concrete", 0, GetMaterial("Dunky_Tezgah", new Color(0.35f, 0.26f, 0.18f)), true);

        // Giris tabelasi
        CreateLabel(decor, "FABRIKA GIRISI", new Vector3(0f, 3.2f, 6.5f), new Color(0.5f, 0.85f, 1f));

        // Dekor
        CreateCrate(decor, "Koli_1", new Vector3(5f, 0.9f, 4f), 1.8f, 8f, new Color(0.72f, 0.55f, 0.32f));
        CreateCrate(decor, "Koli_2", new Vector3(5.2f, 0.9f, 2f), 1.8f, 8f, new Color(0.68f, 0.5f, 0.3f));
        CreateBarrel(decor, "Varil_1", new Vector3(-5.5f, 0.9f, -4.5f), 12f, new Color(0.45f, 0.35f, 0.15f));
        CreatePipe(decor, "Boru_1", new Vector3(0f, 3.6f, 0f), 8f, 0.35f, new Color(0.3f, 0.32f, 0.34f), Vector3.right);
    }

    // ---------------------------------------------------------------- O2 guc panosu

    static void BuildO2(Transform props, Transform decor, Transform logic, Light roomLight)
    {
        // Pano
        CreateBox("Guc_Panosu", decor, new Vector3(0f, 1.5f, -27.6f), new Vector3(3.4f, 3f, 0.5f),
            "Concrete", 0, GetMaterial("Dunky_Pano", new Color(0.28f, 0.3f, 0.33f)), true);

        // Priz
        Vector3 scale;
        GameObject socket = InstantiateModelPart(ElecFbx, "PowerReceiver", props, "Priz", out scale);
        if (socket != null)
        {
            PlaceByBounds(socket, new Vector3(0f, 1.35f, -27.15f), 0f);

            socket.tag = "Grab-able";
            socket.layer = 0;

            AddFittedBoxCollider(socket);

            AudioSource audio = socket.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.maxDistance = 25f;

            GameObject indicator = CreateBox("Priz_Gosterge", decor, new Vector3(0f, 2.25f, -27.3f), new Vector3(1.1f, 0.16f, 0.1f),
                "Concrete", 0, GetEmissiveMaterial("Dunky_Gosterge_Kirmizi", new Color(0.9f, 0.15f, 0.1f), 2.2f), true);

            DunkyPowerSocket power = socket.AddComponent<DunkyPowerSocket>();
            power.player = player;
            power.flow = flow;
            power.indicator = indicator.GetComponent<Renderer>();
            power.poweredMaterial = GetEmissiveMaterial("Dunky_Gosterge_Yesil", new Color(0.2f, 1f, 0.35f), 2.5f);
            power.audio = audio;
            power.powerSfx = LoadClip("Assets/sounds/SFX door open three.mp3");
        }
        else
        {
            Debug.LogError("[Dunky] Priz modeli bulunamadi.");
        }

        // Dekor
        CreatePipe(decor, "Boru_2", new Vector3(0f, 3.5f, -24f), 9f, 0.3f, new Color(0.32f, 0.3f, 0.28f), Vector3.right);
        CreateCrate(decor, "Koli_3", new Vector3(-5f, 0.9f, -20f), 1.8f, 6f, new Color(0.66f, 0.5f, 0.3f));
        CreateLabel(decor, "GUC PANOSU", new Vector3(0f, 3.3f, -27.2f), new Color(0.5f, 0.85f, 1f));
    }

    // ---------------------------------------------------------------- O3 uretim hatti

    static void BuildO3(Transform props, Transform decor, Transform logic)
    {
        // Konveyor (dekor)
        GameObject conveyor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MATS/Conveyor.prefab");
        if (conveyor != null)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(conveyor);
            instance.name = "Konveyor";
            instance.transform.SetParent(decor, false);
            instance.transform.position = new Vector3(17f, 0f, -27.2f);
            instance.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        }

        // Agir kutu (cekilecek)
        GameObject crate = CreateCrate(props, "Agir_Kutu", new Vector3(26f, 1f, -26f), 1.8f, 30f, new Color(0.85f, 0.45f, 0.12f));
        crate.transform.rotation = Quaternion.Euler(0f, 18f, 0f);

        // Agirlik plakasi
        CreateBox("Agirlik_Plakasi", decor, new Vector3(24f, 0.05f, -19f), new Vector3(2.6f, 0.1f, 2.6f),
            "Concrete", 0, GetMaterial("Dunky_Metal_Plaka", new Color(0.38f, 0.4f, 0.42f)), true);

        GameObject plateTrigger = CreateBox("Agirlik_Plakasi_Alan", decor, new Vector3(24f, 0.75f, -19f), new Vector3(2.4f, 1.5f, 2.4f),
            "Concrete", 0, null, false);
        MakeTrigger(plateTrigger);

        GameObject plateIndicator = CreateBox("Plaka_Gosterge", decor, new Vector3(24f, 0.13f, -17.8f), new Vector3(1.6f, 0.08f, 0.12f),
            "Concrete", 0, GetEmissiveMaterial("Dunky_Gosterge_Kirmizi2", new Color(0.9f, 0.15f, 0.1f), 2f), true);

        Transform snap = new GameObject("Kutu_Oturma_Noktasi").transform;
        snap.SetParent(plateTrigger.transform, false);
        snap.position = new Vector3(24f, 0.95f, -19f);

        AudioSource plateAudio = logic.gameObject.AddComponent<AudioSource>();
        plateAudio.playOnAwake = false;
        plateAudio.spatialBlend = 1f;

        DunkyWeightPlate plate = plateTrigger.AddComponent<DunkyWeightPlate>();
        plate.flow = flow;
        plate.requiredMass = 8f;
        plate.snapPoint = snap;
        plate.indicator = plateIndicator.GetComponent<Renderer>();
        plate.activeMaterial = GetEmissiveMaterial("Dunky_Gosterge_Yesil2", new Color(0.2f, 1f, 0.35f), 2.5f);
        plate.audio = plateAudio;
        plate.pressSfx = LoadClip("Assets/sounds/SFX door open three.mp3");

        // Firlatma tablosu (mor el ile oyuncu firlatilir)
        GameObject padPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LevelEditor/Powerables/JumpPadV1.prefab");
        if (padPrefab != null)
        {
            GameObject pad = (GameObject)PrefabUtility.InstantiatePrefab(padPrefab);
            pad.name = "Firlatma_Tablasi";
            pad.transform.SetParent(props, true);
            pad.transform.position = new Vector3(17f, 0.35f, -18f);
            pad.transform.rotation = Quaternion.identity;

            pad.tag = "Grab-able";
            foreach (Transform child in pad.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = 0;
                if (child.GetComponent<Collider>() != null) child.gameObject.tag = "Grab-able";
            }

            BoxCollider box = pad.GetComponent<BoxCollider>();
            if (box == null) box = pad.AddComponent<BoxCollider>();
            box.size = new Vector3(2.85f, 1.4f, 2.74f);
            box.center = new Vector3(0f, 0.6f, 0f);

            foreach (JumpPad nativePad in pad.GetComponentsInChildren<JumpPad>(true))
            {
                Object.DestroyImmediate(nativePad);
            }

            TestArenaLaunchPad launch = pad.AddComponent<TestArenaLaunchPad>();
            launch.player = player;
            launch.launchForce = DunkyPlaytimeHands.LaunchForce;
            launch.indicator = null;
        }

        // Catwalk ve merdiven (platforma guvenli cikis)
        CreateBox("Catwalk", decor, new Vector3(20f, 3.2f, -27f), new Vector3(8f, 0.6f, 4f),
            "Concrete", 0, GetMaterial("Dunky_Fayans", new Color(0.34f, 0.35f, 0.37f)), true);

        CreateBox("Merdiven_1", decor, new Vector3(15f, 0.4f, -24.5f), new Vector3(2.4f, 0.8f, 1.5f), "Concrete", 0, null, true);
        CreateBox("Merdiven_2", decor, new Vector3(15f, 0.8f, -25.5f), new Vector3(2.4f, 1.6f, 1.5f), "Concrete", 0, null, true);
        CreateBox("Merdiven_3", decor, new Vector3(15f, 1.2f, -26.5f), new Vector3(2.4f, 2.4f, 1.5f), "Concrete", 0, null, true);

        // Dekor
        CreateBarrel(decor, "Varil_2", new Vector3(13f, 0.9f, -17f), 12f, new Color(0.45f, 0.35f, 0.15f));
        CreateCrate(decor, "Koli_4", new Vector3(13.5f, 0.9f, -19.5f), 1.8f, 6f, new Color(0.66f, 0.5f, 0.3f));
        CreateLabel(decor, "URETIM HATTI", new Vector3(20f, 3.6f, -28.5f), new Color(1f, 0.8f, 0.3f));
    }

    // ---------------------------------------------------------------- O4 depo

    static void BuildO4(Transform props, Transform decor, Transform logic)
    {
        // Raflar (dekor)
        GameObject shelfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MATS/metal_shelf_rack_mesh_02.prefab");
        if (shelfPrefab != null)
        {
            for (int i = 0; i < 3; i++)
            {
                GameObject shelf = (GameObject)PrefabUtility.InstantiatePrefab(shelfPrefab);
                shelf.name = "Raf_" + (i + 1);
                shelf.transform.SetParent(decor, false);
                shelf.transform.position = new Vector3(13.5f, 0f, -41f - i * 4f);
                shelf.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            }
        }

        // Pil
        Vector3 scale;
        GameObject batteryGo = InstantiateModelPart(BatteryFbx, "SM_Battery.mo", props, "Pil", out scale);
        if (batteryGo != null)
        {
            PlaceByBounds(batteryGo, new Vector3(25.5f, 0.55f, -42f), 0f);

            batteryGo.tag = "Grab-able";
            batteryGo.layer = LayerMask.NameToLayer("Battery");

            AddFittedBoxCollider(batteryGo);

            Rigidbody rb = batteryGo.AddComponent<Rigidbody>();
            rb.mass = 4f;
            rb.angularDamping = 0.6f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            batteryGo.AddComponent<battery>();
            batteryGo.AddComponent<CarryItem>();
        }
        else
        {
            Debug.LogError("[Dunky] Pil modeli bulunamadi.");
        }

        // Pil yuvasi
        GameObject frame = InstantiateModelPart(BatteryFbx, "SM_BatteryFrame.mo", props, "Batarya_Yuvasi", out scale);
        if (frame != null)
        {
            PlaceByBounds(frame, new Vector3(25.5f, 0.55f, -50f), 0f);

            frame.tag = "Concrete";
            frame.layer = 0;

            AddFittedBoxCollider(frame);

            Transform snap = new GameObject("Pil_Oturma_Noktasi").transform;
            snap.SetParent(frame.transform, false);
            snap.position = new Vector3(25.5f, 0.55f, -50f);

            GameObject indicator = CreateBox("Yuva_Gosterge", decor, new Vector3(25.5f, 1.7f, -50.4f), new Vector3(1f, 0.14f, 0.1f),
                "Concrete", 0, GetEmissiveMaterial("Dunky_Gosterge_Kirmizi3", new Color(0.9f, 0.15f, 0.1f), 2f), true);

            AudioSource audio = frame.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.maxDistance = 25f;

            DunkyBatterySocket socket = frame.AddComponent<DunkyBatterySocket>();
            socket.player = player;
            socket.flow = flow;
            socket.snapPoint = snap;
            socket.batteryTarget = batteryGo;
            socket.indicator = indicator.GetComponent<Renderer>();
            socket.activeMaterial = GetEmissiveMaterial("Dunky_Gosterge_Yesil3", new Color(0.2f, 1f, 0.35f), 2.5f);
            socket.audio = audio;
            socket.insertSfx = LoadClip("Assets/sounds/SFX item grab v3.mp3");
        }
        else
        {
            Debug.LogError("[Dunky] Pil yuvasi modeli bulunamadi.");
        }

        // Dekor
        CreateCrate(decor, "Koli_5", new Vector3(16f, 0.9f, -49f), 1.8f, 7f, new Color(0.7f, 0.55f, 0.32f));
        CreateCrate(decor, "Koli_6", new Vector3(16.3f, 0.9f, -46.8f), 1.8f, 7f, new Color(0.64f, 0.48f, 0.28f));
        CreateBarrel(decor, "Varil_3", new Vector3(14f, 0.9f, -44f), 12f, new Color(0.42f, 0.34f, 0.16f));
        CreateLabel(decor, "DEPO", new Vector3(20f, 3.6f, -52.5f), new Color(1f, 0.8f, 0.3f));
    }

    // ---------------------------------------------------------------- O5 makine salonu

    static void BuildO5(Transform props, Transform decor, Transform logic)
    {
        // Cukur: zemin iki parca, aralarinda 2.6 m bosluk
        CreateBox("Zemin_Giris", decor, new Vector3(20f, -0.5f, -61f), new Vector3(20f, 1f, 6f),
            "Concrete", 0, GetMaterial("Dunky_Zemin", new Color(0.26f, 0.26f, 0.28f)), true);
        CreateBox("Zemin_Arka", decor, new Vector3(20f, -0.5f, -70.4f), new Vector3(20f, 1f, 7.2f),
            "Concrete", 0, GetMaterial("Dunky_Zemin", new Color(0.26f, 0.26f, 0.28f)), true);
        CreateBox("Zemin_Cukur", decor, new Vector3(20f, -1.5f, -65.5f), new Vector3(20f, 1f, 2.6f),
            "Concrete", 0, GetMaterial("Dunky_Zemin", new Color(0.26f, 0.26f, 0.28f)), true);

        // Salincak diregi (cukurun karsi tarafinda, cekmek oyuncuyu ileri tasi)
        CreateSwingPole(props, "Salincak_Diregi", new Vector3(20f, 0f, -68.8f), 3.4f, 2.75f);
        CreateSwingBeam(props, "Salincak_Kiris", new Vector3(20f, 2.75f, -65.4f), 7f);

        // Gecis tetikleyicisi (bakim tuneli gecildi)
        GameObject crossTrigger = CreateBox("Tunel_Gecis_Alan", decor, new Vector3(20f, 1f, -67.2f), new Vector3(6f, 2f, 1.6f),
            "Concrete", 0, null, false);
        MakeTrigger(crossTrigger);

        DunkyStageTrigger stageTrigger = crossTrigger.AddComponent<DunkyStageTrigger>();
        stageTrigger.flow = flow;

        // Platform (pano zemini)
        CreateBox("Pano_Platformu", decor, new Vector3(20f, 2.4f, -71.5f), new Vector3(10f, 0.2f, 5f),
            "Concrete", 0, GetMaterial("Dunky_Fayans", new Color(0.34f, 0.35f, 0.37f)), true);

        CreateBox("Merdiven_4", decor, new Vector3(14f, 0.42f, -69.5f), new Vector3(2.2f, 0.85f, 1.5f), "Concrete", 0, null, true);
        CreateBox("Merdiven_5", decor, new Vector3(14f, 0.85f, -70.5f), new Vector3(2.2f, 1.7f, 1.5f), "Concrete", 0, null, true);

        // Pano ve yuvalar
        CreateBox("Elektrik_Panosu", decor, new Vector3(20f, 3.7f, -73.6f), new Vector3(5f, 2.4f, 0.4f),
            "Concrete", 0, GetMaterial("Dunky_Pano", new Color(0.28f, 0.3f, 0.33f)), true);

        Transform socketsRoot = new GameObject("Kablo_Yuvalari").transform;
        socketsRoot.SetParent(props, false);

        Transform[] sockets = new Transform[3];
        Renderer[] indicators = new Renderer[3];

        float[] socketX = { 18.4f, 20f, 21.6f };

        for (int i = 0; i < 3; i++)
        {
            Transform socket = new GameObject("Kablo_Yuvasi_" + (i + 1)).transform;
            socket.SetParent(socketsRoot, false);
            socket.position = new Vector3(socketX[i], 3.1f, -73.3f);
            sockets[i] = socket;

            GameObject socketVisual = CreateBox("Yuva_Gosterge_" + (i + 1), decor, new Vector3(socketX[i], 3.1f, -73.3f), new Vector3(0.5f, 0.5f, 0.2f),
                "Concrete", 0, GetEmissiveMaterial("Dunky_Yuva_Gosterge_" + i, new Color(0.9f, 0.15f, 0.1f), 1.8f), true);
            indicators[i] = socketVisual.GetComponent<Renderer>();
        }

        // Kablo uclari (suruklenebilir)
        GameObject[] cableEnds = new GameObject[3];
        Vector3[] cablePositions = { new Vector3(17f, 2.65f, -69.6f), new Vector3(23f, 2.65f, -69.6f), new Vector3(20f, 2.65f, -70.6f) };

        for (int i = 0; i < 3; i++)
        {
            GameObject cable = CreateBox("Kablo_Ucu_" + (i + 1), props, cablePositions[i], new Vector3(0.22f, 0.22f, 0.7f),
                "Grab-able", 0, GetMaterial("Dunky_Kablo", new Color(0.15f, 0.15f, 0.17f)), false, 2f);

            Collider col = cable.GetComponent<Collider>();
            if (col != null) col.enabled = true;

            cableEnds[i] = cable;
        }

        AudioSource audio = logic.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;

        DunkyCablePuzzle puzzle = logic.gameObject.AddComponent<DunkyCablePuzzle>();
        puzzle.flow = flow;
        puzzle.sockets = sockets;
        puzzle.cableEnds = cableEnds;
        puzzle.indicators = indicators;
        puzzle.connectedMaterial = GetEmissiveMaterial("Dunky_Yuva_Bagli", new Color(0.2f, 1f, 0.35f), 2.5f);
        puzzle.audio = audio;
        puzzle.connectSfx = LoadClip("Assets/sounds/SFX item grab v3.mp3");
        puzzle.snapDistance = 1.9f;

        // Dekor
        CreateBarrel(decor, "Varil_4", new Vector3(12.5f, 0.9f, -60f), 12f, new Color(0.42f, 0.34f, 0.16f));
        CreatePipe(decor, "Boru_3", new Vector3(20f, 3.6f, -70f), 12f, 0.32f, new Color(0.3f, 0.32f, 0.34f), Vector3.right);
        CreateLabel(decor, "BAKIM TUNELI", new Vector3(20f, 3.6f, -57.6f), new Color(1f, 0.8f, 0.3f));
    }

    // ---------------------------------------------------------------- O6 kacis

    static void BuildO6(Transform props, Transform decor, Transform logic)
    {
        // Asansor kabini (basit cerceve)
        CreateBox("Asansor_Sol", decor, new Vector3(17.6f, 1.7f, -86f), new Vector3(0.4f, 3.4f, 3.6f),
            "Concrete", 0, GetMaterial("Dunky_Metal", new Color(0.32f, 0.34f, 0.36f)), true);
        CreateBox("Asansor_Sag", decor, new Vector3(22.4f, 1.7f, -86f), new Vector3(0.4f, 3.4f, 3.6f),
            "Concrete", 0, GetMaterial("Dunky_Metal", new Color(0.32f, 0.34f, 0.36f)), true);
        CreateBox("Asansor_Tavan", decor, new Vector3(20f, 3.3f, -86f), new Vector3(5.2f, 0.4f, 3.6f),
            "Concrete", 0, GetMaterial("Dunky_Metal", new Color(0.32f, 0.34f, 0.36f)), true);

        // Platform (yukselir)
        GameObject platform = CreateBox("Asansor_Platformu", props, new Vector3(20f, 0.15f, -86f), new Vector3(3.6f, 0.3f, 3.6f),
            "Concrete", 0, GetMaterial("Dunky_Metal_Plaka", new Color(0.38f, 0.4f, 0.42f)), false);

        // Tetikleyici
        GameObject trigger = CreateBox("Asansor_Alan", decor, new Vector3(20f, 1.3f, -86f), new Vector3(3.2f, 2.4f, 3.2f),
            "Concrete", 0, null, false);
        MakeTrigger(trigger);

        AudioSource audio = logic.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;

        DunkyEscapeLift lift = trigger.AddComponent<DunkyEscapeLift>();
        lift.player = player;
        lift.flow = flow;
        lift.liftPlatform = platform.transform;
        lift.audio = audio;
        lift.dingSfx = LoadClip("Assets/Story_2/Area2/Sounds/ElevatorDing.wav");
        lift.menuSceneName = "Menu";

        CreateLabel(decor, "KACIS", new Vector3(20f, 3f, -84.2f), new Color(0.4f, 1f, 0.5f));
    }

    // ---------------------------------------------------------------- yardimcilar

    // Oyuncunun bakis yonunu ayarlar. Kontrolcunun yaw/pitch degerleri gizli alanlarda
    // tutulur; TestArena HUD'unun yaptigi gibi reflection ile yazilir.
    static void SetPlayerLook(float yaw, float pitch)
    {
        if (player == null) return;

        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

        System.Type type = typeof(RigidboyPlayerController);

        SetPrivateFloat(type, player, "targetY", yaw);
        SetPrivateFloat(type, player, "currentY", yaw);
        SetPrivateFloat(type, player, "targetX", pitch);
        SetPrivateFloat(type, player, "rotationX", pitch);
    }

    static void SetPrivateFloat(System.Type type, object instance, string fieldName, float value)
    {
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

        System.Reflection.FieldInfo field = type.GetField(fieldName, flags);
        if (field != null) field.SetValue(instance, value);
    }

    static void AddGate(Door door, int unlockAtStage)
    {
        if (door == null) return;

        DunkyStageGate gate = door.gameObject.AddComponent<DunkyStageGate>();
        gate.door = door;
        gate.unlockAtStage = unlockAtStage;

        // Kapilar akisa baglanir; akis asamasi gelince kapilar acilir
        if (flow != null && !flow.gates.Contains(gate)) flow.gates.Add(gate);
    }

    static Door GetDoor(GameObject go)
    {
        if (go == null) return null;
        return go.GetComponent<Door>();
    }

    static void MakeTrigger(GameObject go)
    {
        Collider col = go.GetComponent<Collider>();
        if (col == null) col = go.AddComponent<BoxCollider>();

        col.isTrigger = true;
    }

    static Light AddRoomLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.intensity = intensity;
        light.range = range;
        light.color = color;
        light.shadows = LightShadows.None;

        return light;
    }

    static GameObject CreateBox(string name, Transform parent, Vector3 center, Vector3 size, string tag, int layer,
        Material mat, bool staticObj, float mass = 0f)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = size;
        go.tag = tag;
        go.layer = layer;

        MeshCollider meshCollider = go.GetComponent<MeshCollider>();
        if (meshCollider != null) Object.DestroyImmediate(meshCollider);

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.size = Vector3.one;

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (mat != null) renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        if (mass > 0f)
        {
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.angularDamping = 0.6f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        if (staticObj) go.isStatic = true;

        return go;
    }

    static GameObject CreateCrate(Transform parent, string name, Vector3 position, float size, float mass, Color color)
    {
        GameObject go = CreateBox(name, parent, position, new Vector3(size, size, size), "Grab-able", 0,
            GetMaterial("Dunky_" + name, color), false, mass);

        go.GetComponent<Rigidbody>().angularDamping = 0.6f;

        return go;
    }

    static GameObject CreateBarrel(Transform parent, string name, Vector3 position, float mass, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
        go.tag = "Grab-able";
        go.layer = 0;

        MeshCollider meshCollider = go.GetComponent<MeshCollider>();
        if (meshCollider != null) Object.DestroyImmediate(meshCollider);

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = GetMaterial("Dunky_" + name, color);
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.angularDamping = 0.6f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        return go;
    }

    static GameObject CreatePipe(Transform parent, string name, Vector3 position, float length, float radius, Color color, Vector3 axis)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        if (Mathf.Abs(axis.x) > 0.5f) go.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        else go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        go.transform.localScale = new Vector3(radius, length * 0.5f, radius);
        go.tag = "Concrete";
        go.layer = 0;

        MeshCollider meshCollider = go.GetComponent<MeshCollider>();
        if (meshCollider != null) Object.DestroyImmediate(meshCollider);

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = GetMaterial("Dunky_" + name, color);
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        return go;
    }

    static void CreateSwingPole(Transform parent, string name, Vector3 position, float height, float barHeight)
    {
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = name;
        pole.transform.SetParent(parent, false);
        pole.transform.position = position + new Vector3(0f, height * 0.5f, 0f);
        pole.transform.localScale = new Vector3(0.4f, height * 0.5f, 0.4f);
        pole.tag = "Grab-able";
        pole.layer = 0;

        MeshCollider meshCollider = pole.GetComponent<MeshCollider>();
        if (meshCollider != null) Object.DestroyImmediate(meshCollider);

        MeshRenderer renderer = pole.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = GetMaterial("Dunky_Salincak", new Color(0.35f, 0.55f, 0.75f));
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = "Tutunacak";
        bar.transform.SetParent(pole.transform, false);
        bar.transform.localPosition = new Vector3(0f, barHeight - (position.y + height * 0.5f), 0f);
        bar.transform.localScale = new Vector3(3f, 0.22f, 0.22f);
        bar.tag = "Grab-able";
        bar.layer = 0;

        MeshCollider barCollider = bar.GetComponent<MeshCollider>();
        if (barCollider != null) Object.DestroyImmediate(barCollider);

        MeshRenderer barRenderer = bar.GetComponent<MeshRenderer>();
        barRenderer.sharedMaterial = renderer.sharedMaterial;
        barRenderer.shadowCastingMode = ShadowCastingMode.Off;

        TestArenaSwingPole swing = pole.AddComponent<TestArenaSwingPole>();
        swing.player = player;
        swing.pullForce = 70f;
        swing.maxRange = 16f;
    }

    static void CreateSwingBeam(Transform parent, string name, Vector3 position, float length)
    {
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        beam.name = name;
        beam.transform.SetParent(parent, false);
        beam.transform.position = position;
        beam.transform.localScale = new Vector3(length, 0.25f, 0.25f);
        beam.tag = "Grab-able";
        beam.layer = 0;

        MeshCollider meshCollider = beam.GetComponent<MeshCollider>();
        if (meshCollider != null) Object.DestroyImmediate(meshCollider);

        MeshRenderer renderer = beam.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = GetMaterial("Dunky_Salincak", new Color(0.3f, 0.65f, 0.8f));
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        TestArenaSwingPole swing = beam.AddComponent<TestArenaSwingPole>();
        swing.player = player;
        swing.pullForce = 85f;
        swing.verticalScale = 0.12f;
        swing.maxRange = 18f;
    }

    static void CreateLabel(Transform parent, string text, Vector3 worldPosition, Color color, float yaw = 180f)
    {
        GameObject holder = new GameObject("Yazi");
        holder.transform.SetParent(parent, false);
        holder.transform.position = worldPosition;
        holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        holder.transform.localScale = Vector3.one * 0.014f;

        GameObject go = new GameObject("Yazi_Metin", typeof(RectTransform));
        go.transform.SetParent(holder.transform, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(700f, 110f);
        rect.localScale = new Vector3(-1f, 1f, 1f);

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 36f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = color;

        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------------------------------------------------------------- model yardimcilari

    static GameObject InstantiateModelPart(string assetPath, string partName, Transform parent, string goName, out Vector3 worldScale)
    {
        worldScale = Vector3.one;

        GameObject fbxRoot = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (fbxRoot == null)
        {
            Debug.LogError("[Dunky] Model bulunamadi: " + assetPath);
            return null;
        }

        GameObject instance = (GameObject)Object.Instantiate(fbxRoot);
        if (instance == null) return null;

        Transform src = instance.transform.Find(partName);
        if (src == null)
        {
            Object.DestroyImmediate(instance);
            Debug.LogError("[Dunky] Model parcasi bulunamadi: " + partName + " (" + assetPath + ")");
            return null;
        }

        foreach (Transform child in instance.transform)
        {
            if (child != src) child.gameObject.SetActive(false);
        }

        worldScale = src.lossyScale;

        Vector3 parentScale = parent.lossyScale;
        src.SetParent(parent, false);
        src.name = goName;
        src.localScale = new Vector3(
            parentScale.x != 0f ? worldScale.x / parentScale.x : worldScale.x,
            parentScale.y != 0f ? worldScale.y / parentScale.y : worldScale.y,
            parentScale.z != 0f ? worldScale.z / parentScale.z : worldScale.z);

        Object.DestroyImmediate(instance);

        return src.gameObject;
    }

    static Bounds GetLocalBounds(GameObject go)
    {
        MeshFilter filter = go.GetComponent<MeshFilter>();
        if (filter != null && filter.sharedMesh != null) return filter.sharedMesh.bounds;

        SkinnedMeshRenderer skinned = go.GetComponent<SkinnedMeshRenderer>();
        if (skinned != null) return skinned.localBounds;

        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null) return renderer.localBounds;

        return new Bounds();
    }

    static Bounds GetWorldBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

        return bounds;
    }

    static void PlaceByBounds(GameObject go, Vector3 targetCenter, float yaw)
    {
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Bounds bounds = GetWorldBounds(go);
        go.transform.position += targetCenter - bounds.center;
    }

    static void AddFittedBoxCollider(GameObject go)
    {
        Bounds local = GetLocalBounds(go);

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.center = local.center;
        box.size = local.size;
    }

    static GameObject CreateRealDoor(Transform parent, string name, Vector3 hingePosition, float yaw)
    {
        GameObject axis = new GameObject(name + "_Eksen");
        axis.transform.SetParent(parent, false);
        axis.transform.rotation = Quaternion.Euler(-90f, yaw, 0f);
        axis.transform.position = new Vector3(hingePosition.x, 0f, hingePosition.z);

        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(axis.transform, false);
        pivot.transform.localPosition = Vector3.zero;
        pivot.transform.localRotation = Quaternion.identity;

        Vector3 leafScale;
        GameObject leaf = InstantiateModelPart(DoorsFbx, "SM_Door_A_Red.mo", pivot.transform, name + "_Kapi", out leafScale);
        if (leaf == null) return null;

        leaf.transform.localPosition = Vector3.zero;
        leaf.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        leaf.transform.localScale = leafScale;

        Vector3 frameScale;
        GameObject frame = InstantiateModelPart(DoorsFbx, "SM_Frame_Metal_ARed.mo", axis.transform, name + "_Cerceve", out frameScale);
        if (frame != null)
        {
            frame.transform.localPosition = Vector3.zero;
            frame.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            frame.transform.localScale = frameScale;
        }

        float hingeHeight = -GetWorldBounds(leaf).min.y;
        axis.transform.position = new Vector3(hingePosition.x, hingeHeight, hingePosition.z);

        Animator animator = pivot.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DoorController);
        animator.applyRootMotion = false;

        AudioSource audio = pivot.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.maxDistance = 35f;

        Bounds leafBounds = GetLocalBounds(leaf);
        Vector3 doorSize = leafBounds.size * leafScale.y;
        Vector3 doorCenter = new Vector3(
            leafBounds.center.x * leafScale.x,
            -leafBounds.center.z * leafScale.z,
            leafBounds.center.y * leafScale.y);

        BoxCollider box = pivot.AddComponent<BoxCollider>();
        box.center = doorCenter;
        box.size = new Vector3(doorSize.x, doorSize.z, doorSize.y);

        // Kapi elle acilmaz, sadece akis acar
        pivot.tag = "Concrete";
        pivot.layer = 6;

        Door door = pivot.AddComponent<Door>();
        door.animator = animator;
        door.openSFX = LoadClip("Assets/sounds/SFX door open three.mp3");
        door.closeSFX = LoadClip("Assets/sounds/SFX door close one.mp3");
        door.lockedSFX = LoadClip("Assets/sounds/SFX door lock four.mp3");

        return pivot;
    }

    // ---------------------------------------------------------------- materyaller

    static Material LoadMaterial(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static Material GetMaterial(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";

        if (!materialCache.TryGetValue(name, out Material cached))
        {
            cached = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (cached == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");

                cached = new Material(shader);
                cached.name = name;
                AssetDatabase.CreateAsset(cached, path);
            }

            materialCache[name] = cached;
        }

        cached.color = color;
        if (cached.HasProperty("_BaseColor")) cached.SetColor("_BaseColor", color);
        if (cached.HasProperty("_Metallic")) cached.SetFloat("_Metallic", 0.1f);
        if (cached.HasProperty("_Smoothness")) cached.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(cached);

        return cached;
    }

    static Material GetEmissiveMaterial(string name, Color color, float intensity)
    {
        Material mat = GetMaterial(name, color);

        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * intensity);

        EditorUtility.SetDirty(mat);

        return mat;
    }

    static AudioClip LoadClip(string path)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning("[Dunky] Ses bulunamadi: " + path);
        return clip;
    }

    static int CountLights()
    {
        int count = 0;
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (light == null) continue;
            count++;
        }
        return count;
    }

    static void AddSceneToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

        foreach (EditorBuildSettingsScene scene in scenes)
        {
            if (scene.path == ScenePath) return;
        }

        // Mevcut sira korunur, yeni sahne en sona eklenir
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
