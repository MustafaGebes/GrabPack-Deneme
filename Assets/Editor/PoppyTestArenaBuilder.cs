using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PoppyTestArenaBuilder
{
    const string SourceScenePath = "Assets/Scenes/LevelEditor.unity";
    const string ArenaScenePath = "Assets/Scenes/TestArena.unity";
    const string MaterialFolder = "Assets/TestArena/Materials";

    static RigidboyPlayerController player;
    static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();

    [MenuItem("Poppy Playtime/Test Alanı/Test Arena Oluştur")]
    public static void BuildTestArena()
    {
        BuildTestArena(true);
    }

    // interactive=false: bridge üzerinden çağrılır, diyalog açmaz, kaydedilmemiş sahneyi ezmez
    public static void BuildTestArena(bool interactive)
    {
        // Yarım kalmış arena sahnesi açıksa önce kaynak sahneye dön (açık sahne silinemez)
        if (EditorSceneManager.GetActiveScene().path == ArenaScenePath)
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
                Debug.LogError("[TestArena] Acik sahne kaydedilmemis. Once kaydedilsin.");
                return;
            }
        }

        if (!File.Exists(SourceScenePath))
        {
            Report(interactive, "Kaynak sahne bulunamadi:\n" + SourceScenePath);
            return;
        }

        EnsureFolders();

        if (File.Exists(ArenaScenePath)) AssetDatabase.DeleteAsset(ArenaScenePath);
        if (!AssetDatabase.CopyAsset(SourceScenePath, ArenaScenePath))
        {
            Report(interactive, "Sahne kopyalanamadi.");
            return;
        }
        AssetDatabase.SaveAssets();

        Scene scene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);

        CleanUp();

        BuildArena();

        // Yesil el, cekme gucu ve firlatma tablyasi ayarlari
        TestArenaHands.ApplyAll();

        // Materyal renkleri değişmiş olabilir, diskte güncel olsun
        AssetDatabase.SaveAssets();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        AddSceneToBuildSettings();

        // Yeni arena kurulunca Scene view kamerasi eski yerinde kalir, arenayi gormez
        EditorApplication.delayCall += PoppyTestArenaView.FocusArena;

        Debug.Log("[TestArena] Test alanı hazır: " + ArenaScenePath);
    }

    static void Report(bool interactive, string message)
    {
        if (interactive) EditorUtility.DisplayDialog("Test Arena", message, "Tamam");
        else Debug.LogError("[TestArena] " + message);
    }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/TestArena")) AssetDatabase.CreateFolder("Assets", "TestArena");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/TestArena", "Materials");
    }

    // ---------------------------------------------------------------- cleanup

    static void CleanUp()
    {
        player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null)
        {
            Debug.LogError("[TestArena] Oyuncu bulunamadı!");
            return;
        }

        // Oyuncu rig'i bu sahnede pasif duruyor (editör modu) -> etkinleştir
        player.gameObject.SetActive(true);

        GameObject grabPack = GameObject.Find("GrabPackManager");

        // BetterHandSwitch animasyonundaki PlaySound/StopSounds olayları alıcısız kalıyordu.
        // Animator GrabPackManager üzerinde olduğu için alıcı da aynı nesne üzerine eklenmeli.
        if (grabPack != null)
        {
            TestArenaAnimationSoundSink sink = grabPack.GetComponent<TestArenaAnimationSoundSink>();
            if (sink == null) sink = grabPack.AddComponent<TestArenaAnimationSoundSink>();

            AudioSource sinkSource = sink.audiosource;
            if (sinkSource == null)
            {
                sinkSource = grabPack.AddComponent<AudioSource>();
                sinkSource.playOnAwake = false;
                sinkSource.spatialBlend = 0f;
                sink.audiosource = sinkSource;
            }

            sink.switchClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/HandSwitchSFX.mp3");
        }

        // Arena sahnesi sadece oyuncu rigi + arayüz + kamera + ışık içermeli.
        // Seviye editörü artıkları (dev zemin, ayarlar yöneticisi, demo yükleyiciler) oyunu bozuyor.
        HashSet<Transform> keep = new HashSet<Transform>();

        foreach (Transform t in player.GetComponentsInChildren<Transform>(true)) keep.Add(t);

        if (grabPack != null)
        {
            foreach (Transform t in grabPack.GetComponentsInChildren<Transform>(true)) keep.Add(t);
        }

        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true)) keep.Add(t);
        }

        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (Transform t in cam.GetComponentsInChildren<Transform>(true)) keep.Add(t);

            // Sahnede birden fazla MainCamera olursa el hedefleme bozulur
            if (cam.GetComponentInParent<RigidboyPlayerController>() == null)
            {
                cam.enabled = false;
                if (cam.CompareTag("MainCamera")) cam.tag = "Untagged";
            }
        }

        // Seviye editörü kamerası: yerleştirici ve serbest kamera scriptleriyle oyunu bozuyor
        GameObject editorCam = FindGameObject("EditorCam");
        if (editorCam != null)
        {
            Object.DestroyImmediate(editorCam);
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
                // Silinmiş objeler Unity'de null görünür, IsChildOf çağırmak patlar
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

        // Arayüzdeki editör/demo parçaları kapatılıyor (imleç ve el göstergeleri kalsın)
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (PrefabCatalogUI catalog in canvas.GetComponents<PrefabCatalogUI>())
            {
                catalog.enabled = false;
                if (catalog.panel != null) catalog.panel.SetActive(false);
            }

            foreach (MobileIcons icons in canvas.GetComponents<MobileIcons>()) icons.enabled = false;

            // Silme sırasında enumerator bozulmasın diye önce listeye kopyalanıyor
            List<Transform> canvasChildren = new List<Transform>();
            foreach (Transform child in canvas.transform) canvasChildren.Add(child);

            foreach (Transform child in canvasChildren)
            {
                if (child == null) continue;
                if (child.name == "Settings") Object.DestroyImmediate(child.gameObject);
            }
        }

        // Eller Camera.main ile ışın atıyor -> oyuncu kamerası MainCamera olmalı
        Camera playerCam = player.GetComponentInChildren<Camera>(true);
        if (playerCam != null)
        {
            playerCam.enabled = true;
            playerCam.tag = "MainCamera";
        }

        // Sahnede iki dinleyici varsa Unity uyarı veriyor -> oyuncu dışındakileri kapat
        AudioListener playerListener = player.GetComponentInChildren<AudioListener>(true);
        foreach (AudioListener listener in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (listener == null) continue;
            if (playerListener != null && listener != playerListener) listener.enabled = false;
        }

        // Eski sahnede bu referans kayıtlı değil, elle bağlanmalı (yoksa her karede NullReference)
        if (player.grabPackManager == null && grabPack != null)
        {
            player.grabPackManager = grabPack.transform;
        }

        List<LaunchHand> hands = new List<LaunchHand>(player.GetComponentsInChildren<LaunchHand>(true));
        player.allLaunchHands = hands;

        LaunchHand fallback = hands.Count > 0 ? hands[0] : null;

        // Manyetik / ateş / yeşil el bu projede yok; alanları boş bırakılırsa el değiştirme NRE veriyor
        if (player.magnetlaunch == null) player.magnetlaunch = fallback;
        if (player.greenlaunch == null) player.greenlaunch = fallback;
        if (player.MagnetHand == null) player.MagnetHand = CreateEmptyHand("Bos_El_Manyetik");
        if (player.FireHand == null) player.FireHand = CreateEmptyHand("Bos_El_Ates");
        if (player.GreenHand == null) player.GreenHand = CreateEmptyHand("Bos_El_Yesil");

        if (player.magnetcable == null && player.redcable != null) player.magnetcable = player.redcable;
        if (player.greencable == null && player.redcable != null) player.greencable = player.redcable;

        if (player.handmanager != null)
        {
            if (player.handmanager.grabpack == null && grabPack != null)
            {
                player.handmanager.grabpack = grabPack;
            }

            player.handmanager.hasMagnetHand = false;
            player.handmanager.hasFireHand = false;

            // İletken el ve yeşil el test alanında kullanılacak
            player.handmanager.hasConductiveHand = true;
        }

        // Crosshair referansı boş olan eller için canvas'taki imleci ata
        GameObject crosshair = FindCrosshair();
        if (crosshair != null)
        {
            foreach (LaunchHand hand in hands)
            {
                if (hand != null && hand.Crosshair == null) hand.Crosshair = crosshair;
            }
        }

        player.transform.position = new Vector3(0f, 1.7f, -19f);
        player.transform.rotation = Quaternion.identity;
        player.CanMove = true;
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

    static GameObject CreateEmptyHand(string name)
    {
        GameObject go = new GameObject(name);
        go.SetActive(false);
        return go;
    }

    static GameObject FindCrosshair()
    {
        foreach (Image image in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (image != null && image.gameObject.name == "Crosshair") return image.gameObject;
        }
        return null;
    }

    static void DestroyComponent<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        if (component != null) Object.DestroyImmediate(component);
    }

    // ---------------------------------------------------------------- build

    // Poppy test alani referansi:
    // Pil gibi esyalar ele alinir, basilikce tutulunca birakilir.
    // Kutu gibi bloklar cekilir ama birakildiginda yerde kalir.
    static void BuildCarryStation(Transform stations, Transform lights)
    {
        Transform s8 = NewStation(stations, "8_Elde_Tut_Birak", new Vector3(7f, 0f, 14f));
        CreateMarker(s8, new Vector3(7f, 0.01f, 14f), new Vector3(8f, 0.02f, 8f), new Color(0.5f, 0.3f, 0.05f));

        // Elle tutulan esya: pil (sol)
        // Tezgahlari birbirinden uzak tutulur; aradaki bosluk kutunun
        // cekilerek oyuncuya gelmesi icin acik kalmali.
        CreatePedestal(s8, "Pil_Tezgah", new Vector3(4.2f, 0.85f, 12.2f), new Vector3(1.9f, 1.7f, 1.9f));
        CreateCarryBattery(s8, "Pil_Elde", new Vector3(4.2f, 2.6f, 12.2f));

        // Elle tutulan baska esya: limon (sag)
        CreatePedestal(s8, "Limon_Tezgah", new Vector3(9.8f, 0.85f, 12.2f), new Vector3(1.9f, 1.7f, 1.9f));
        CreateCarryLimon(s8, "Limon_Elde", new Vector3(9.8f, 2.45f, 12.2f));

        // Cekilen ama birakildiginda yerde kalan blok (tam onde)
        CreatePedestal(s8, "Kutu_Tezgah", new Vector3(7f, 0.55f, 9.5f), new Vector3(1.9f, 1.1f, 1.9f));
        CreateCrate(s8, "Kutu_Cekilir", new Vector3(7f, 2f, 9.5f), 1.8f, 10f, new Color(1f, 0.55f, 0.1f));

        // Birakma alani: elle tutulan esya buraya birakiliyor
        CreateBox("Birak_Alani", s8, new Vector3(7f, 0.03f, 16f), new Vector3(6f, 0.04f, 4f), "Concrete", 2,
            GetMaterial("TestArena_Birak_Alani", new Color(0.95f, 0.7f, 0.2f)), true);
        CreateLabel(s8, "8  ELDE TUT / BIRAK    -    KUTU CEKILIR, YERDE KALIR", new Vector3(7f, 4.2f, 11f), new Color(1f, 0.6f, 0.15f));
        AddStationLight(lights, "Isik_8", new Vector3(7f, 5.5f, 14f), new Color(1f, 0.6f, 0.2f));
    }

    // Mevcut sahnedeki istasyonun yerlesimini gunceller (kutu cekilirsinin yolu acilsin)
    [MenuItem("Poppy Playtime/Test Alanı/Elde Tut-Birak Yerleşimini Düzelt")]
    public static void FixCarryStationLayout()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ArenaScenePath)
        {
            Debug.LogError("[TestArena] Once " + ArenaScenePath + " sahnesi acilmali.");
            return;
        }

        GameObject arena = GameObject.Find("TEST_ARENA");
        if (arena == null)
        {
            Debug.LogError("[TestArena] TEST_ARENA bulunamadi.");
            return;
        }

        Transform station = arena.transform.Find("10_Istasyonlar/8_Elde_Tut_Birak");
        if (station == null)
        {
            Debug.LogError("[TestArena] 8_Elde_Tut_Birak istasyonu bulunamadi.");
            return;
        }

        MoveChild(station, "Pil_Tezgah", new Vector3(4.2f, 0.85f, 12.2f));
        MoveChild(station, "Pil_Elde", new Vector3(4.2f, 2.6f, 12.2f));
        MoveChild(station, "Limon_Tezgah", new Vector3(9.8f, 0.85f, 12.2f));
        MoveChild(station, "Limon_Elde", new Vector3(9.8f, 2.45f, 12.2f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[TestArena] 8_Elde_Tut_Birak yerlesimi duzeltildi.");
    }

    static void MoveChild(Transform parent, string name, Vector3 worldPosition)
    {
        Transform child = parent.Find(name);
        if (child == null)
        {
            Debug.LogWarning("[TestArena] " + name + " bulunamadi.");
            return;
        }

        child.position = worldPosition;
    }

    // Mevcut sahneye istasyonu ekler, sahneyi yeniden kurmaz
    [MenuItem("Poppy Playtime/Test Alanı/Elde Tut-Birak İstasyonu Ekle")]
    public static void AddCarryStationToCurrentScene()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ArenaScenePath)
        {
            Debug.LogError("[TestArena] Once " + ArenaScenePath + " sahnesi acilmali.");
            return;
        }

        GameObject arena = GameObject.Find("TEST_ARENA");
        if (arena == null)
        {
            Debug.LogError("[TestArena] TEST_ARENA bulunamadi.");
            return;
        }

        Transform stations = arena.transform.Find("10_Istasyonlar");
        Transform lights = arena.transform.Find("20_Isiklar");
        if (stations == null || lights == null)
        {
            Debug.LogError("[TestArena] Istasyonlar/Isiklar klasorleri bulunamadi.");
            return;
        }

        foreach (Transform child in stations)
        {
            if (child.name == "8_Elde_Tut_Birak")
            {
                Debug.Log("[TestArena] 8_Elde_Tut_Birak zaten var.");
                return;
            }
        }

        player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);

        BuildCarryStation(stations, lights);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[TestArena] 8_Elde_Tut_Birak istasyonu eklendi.");
    }

    static void BuildArena()
    {
        GameObject arena = new GameObject("TEST_ARENA");
        arena.transform.position = Vector3.zero;

        Transform floorRoot = new GameObject("00_Zemin").transform;
        floorRoot.SetParent(arena.transform, false);

        Transform stations = new GameObject("10_Istasyonlar").transform;
        stations.SetParent(arena.transform, false);

        Transform lights = new GameObject("20_Isiklar").transform;
        lights.SetParent(arena.transform, false);

        Material floorMat = LoadMaterial("Assets/MATS/Cement.mat") ?? GetMaterial("TestArena_Zemin", new Color(0.32f, 0.33f, 0.36f));
        Material wallMat = LoadMaterial("Assets/MATS/Cement 3.mat") ?? GetMaterial("TestArena_Duvar", new Color(0.26f, 0.27f, 0.30f));
        Material platformMat = LoadMaterial("Assets/MATS/FactoryTiles.mat") ?? GetMaterial("TestArena_Platform", new Color(0.4f, 0.42f, 0.45f));

        // ---- zemin
        GameObject floor = CreateBox("Zemin", floorRoot, new Vector3(0f, -0.5f, 0f), new Vector3(46f, 1f, 46f),
            "Concrete", 0, floorMat, false, 0f);
        floor.isStatic = true;

        // ---- dış duvarlar
        CreateBox("Duvar_Kuzey", floorRoot, new Vector3(0f, 3f, -23f), new Vector3(46f, 6f, 1f), "Concrete", 6, wallMat, true);
        CreateBox("Duvar_Guney", floorRoot, new Vector3(0f, 3f, 23f), new Vector3(46f, 6f, 1f), "Concrete", 6, wallMat, true);
        CreateBox("Duvar_Bati", floorRoot, new Vector3(-23f, 3f, 0f), new Vector3(1f, 6f, 46f), "Concrete", 6, wallMat, true);
        CreateBox("Duvar_Dogu", floorRoot, new Vector3(23f, 3f, 0f), new Vector3(1f, 6f, 46f), "Concrete", 6, wallMat, true);

        // ---- ışık
        Light center = new GameObject("Isik_Merkez").AddComponent<Light>();
        center.transform.SetParent(lights, false);
        center.transform.position = new Vector3(0f, 11f, -2f);
        center.type = LightType.Point;
        center.intensity = 6f;
        center.range = 45f;
        center.color = new Color(1f, 0.96f, 0.9f);

        // ============================================================ 1) ÇEKME
        // Oyuncunun gözü yaklaşık 2.75 m yükseklikte -> kutuların ortası göz hizasına gelmeli
        Transform s1 = NewStation(stations, "1_Cekme", new Vector3(-15f, 0f, -11f));
        CreateMarker(s1, new Vector3(-15f, 0.01f, -11f), new Vector3(8f, 0.02f, 8f), new Color(0.55f, 0.12f, 0.12f));
        CreatePedestal(s1, "Tezgah_Hafif", new Vector3(-16f, 0.55f, -12.5f), new Vector3(1.9f, 1.1f, 1.9f));
        CreateCrate(s1, "Kutu_Hafif", new Vector3(-16f, 2f, -12.5f), 1.8f, 5f, new Color(0.9f, 0.25f, 0.2f));
        CreatePedestal(s1, "Tezgah_Orta", new Vector3(-13.6f, 0.55f, -12.5f), new Vector3(1.9f, 1.1f, 1.9f));
        CreateCrate(s1, "Kutu_Orta", new Vector3(-13.6f, 2f, -12.5f), 1.8f, 15f, new Color(0.95f, 0.6f, 0.15f));
        CreatePedestal(s1, "Tezgah_Agir", new Vector3(-16f, 0.55f, -9.5f), new Vector3(1.9f, 1.1f, 1.9f));
        CreateCrate(s1, "Kutu_Agir", new Vector3(-16f, 2f, -9.5f), 1.8f, 30f, new Color(0.25f, 0.45f, 0.95f));
        CreateBarrel(s1, "Varil_CokAgir", new Vector3(-13.4f, 1.5f, -9.5f), 45f, new Color(0.25f, 0.8f, 0.35f), 1.5f);
        CreateLabel(s1, "1  CEKME / SURUKLE", new Vector3(-15f, 4.2f, -11.5f), new Color(0.95f, 0.35f, 0.3f));
        AddStationLight(lights, "Isik_1", new Vector3(-15f, 5.5f, -11f), new Color(1f, 0.5f, 0.45f));

        // ============================================================ 2) TIRMANMA
        Transform s2 = NewStation(stations, "2_Tirmanma", new Vector3(-5f, 0f, -11f));
        CreateMarker(s2, new Vector3(-5f, 0.01f, -11f), new Vector3(8f, 0.02f, 8f), new Color(0.25f, 0.12f, 0.5f));
        // Kutular merdiven gibi arka arkaya dizilir: alttaki çekilip tırmanılır, üsttekiler onun üstünden yakalanır
        CreateCrate(s2, "Kutu_Basamak_1", new Vector3(-5f, 1.5f, -13.5f), 3f, 12f, new Color(0.5f, 0.3f, 0.85f));
        CreateCrate(s2, "Kutu_Basamak_2", new Vector3(-5f, 4.5f, -11f), 3f, 12f, new Color(0.55f, 0.35f, 0.9f));
        CreateCrate(s2, "Kutu_Basamak_3", new Vector3(-5f, 7.5f, -8.5f), 3f, 12f, new Color(0.62f, 0.4f, 0.95f));
        CreateBox("Platform_Yuksek", s2, new Vector3(-5f, 7.7f, -3.5f), new Vector3(8f, 0.6f, 6f), "Concrete", 0, platformMat, true);
        CreateLabel(s2, "2  TIRMANMA (KUTUYU CEK)", new Vector3(-5f, 4.6f, -12.5f), new Color(0.65f, 0.45f, 1f));
        AddStationLight(lights, "Isik_2", new Vector3(-5f, 7f, -11f), new Color(0.65f, 0.45f, 1f));

        // ============================================================ 3) FIRLATMA
        Transform s3 = NewStation(stations, "3_Firlatma", new Vector3(6f, 0f, -11f));
        CreateMarker(s3, new Vector3(6f, 0.01f, -11f), new Vector3(8f, 0.02f, 8f), new Color(0.5f, 0.38f, 0.06f));
        // El ışını göz hizasında (2.75 m) yatay gittiği için tabla kaideye yükseltilir
        CreatePedestal(s3, "Pad_Tezgah", new Vector3(6f, 1.325f, -11f), new Vector3(3.6f, 2.65f, 3.6f));
        CreateLaunchPad(s3, new Vector3(6f, 2.75f, -11f));
        CreateBox("Platform_Firlatma", s3, new Vector3(6f, 4.2f, -4f), new Vector3(8f, 0.6f, 8f), "Concrete", 0, platformMat, true);
        CreateLabel(s3, "3  FIRLATMA (MOR EL - 2 TUŞU)", new Vector3(6f, 4.2f, -9.5f), new Color(1f, 0.8f, 0.25f));
        AddStationLight(lights, "Isik_3", new Vector3(6f, 5.5f, -11f), new Color(1f, 0.8f, 0.35f));

        // ============================================================ 4) SALINCAK
        Transform s4 = NewStation(stations, "4_Salinmak", new Vector3(-12f, 0f, 5f));
        CreateMarker(s4, new Vector3(-12f, 0.01f, 5f), new Vector3(9f, 0.02f, 9f), new Color(0.08f, 0.35f, 0.45f));
        CreateSwingPole(s4, new Vector3(-12f, 0f, 2.5f), 3.4f, 2.75f);
        CreateSwingBeam(s4, new Vector3(-12f, 2.75f, 7f), 9f);
        CreateBox("Platform_Salinmak", s4, new Vector3(-12f, 3f, 12f), new Vector3(8f, 0.6f, 6f), "Concrete", 0, platformMat, true);
        CreateLabel(s4, "4  SALINCAK (DIREGI TUT)", new Vector3(-12f, 4.2f, 4f), new Color(0.4f, 0.85f, 0.95f));
        AddStationLight(lights, "Isik_4", new Vector3(-12f, 6f, 6f), new Color(0.4f, 0.85f, 1f));

        // ============================================================ 5) GÜÇ KAPISI
        Transform s5 = NewStation(stations, "5_Guc_Kapisi", new Vector3(1f, 0f, 5f));
        CreateMarker(s5, new Vector3(1f, 0.01f, 5f), new Vector3(8f, 0.02f, 8f), new Color(0.08f, 0.4f, 0.18f));
        // Kapı boşluğunu çevreleyen duvar
        CreateBox("Kapi_Sol_Dikme", s5, new Vector3(-1.75f, 2.3f, 9.3f), new Vector3(2.2f, 4.6f, 0.3f), "Concrete", 6, wallMat, true);
        CreateBox("Kapi_Sag_Dikme", s5, new Vector3(3.75f, 2.3f, 9.3f), new Vector3(2.2f, 4.6f, 0.3f), "Concrete", 6, wallMat, true);
        CreateBox("Kapi_Esik", s5, new Vector3(1f, 3.75f, 9.3f), new Vector3(5.7f, 1.7f, 0.3f), "Concrete", 6, wallMat, true);
        GameObject door = CreateRealDoor(s5, "Kapi_Guc", new Vector3(1f, 0f, 9.3f), 0f);
        CreatePedestal(s5, "Priz_Tezgah", new Vector3(1f, 1f, 2.5f), new Vector3(1.3f, 2f, 1.3f));
        GameObject socket = CreatePowerSocket(s5, new Vector3(1f, 2.55f, 2.5f), 0f);
        Light socketLight = AddStationLight(lights, "Isik_5", new Vector3(1f, 3.4f, 2.5f), new Color(0.3f, 1f, 0.45f));
        socketLight.enabled = false;
        TestArenaPowerSocket power = socket.AddComponent<TestArenaPowerSocket>();
        power.player = player;
        power.doorComponent = door != null ? door.GetComponent<Door>() : null;
        power.indicator = socketLight;
        CreatePedestal(s5, "Odul_Tezgah", new Vector3(1f, 0.85f, 11.5f), new Vector3(1.9f, 1.7f, 1.9f));
        CreateCrate(s5, "Odul_Kutusu", new Vector3(1f, 2.6f, 11.5f), 1.8f, 8f, new Color(0.2f, 0.9f, 0.4f));
        CreateLabel(s5, "5  GUC KAPISI (ILETKEN ELI AL, PRIZI TUT)", new Vector3(1f, 4.2f, 4f), new Color(0.4f, 0.95f, 0.5f));

        // ============================================================ 6) BATARYA
        Transform s6 = NewStation(stations, "6_Batarya", new Vector3(13f, 0f, 5f));
        CreateMarker(s6, new Vector3(13f, 0.01f, 5f), new Vector3(8f, 0.02f, 8f), new Color(0.45f, 0.12f, 0.35f));
        CreatePedestal(s6, "Batarya_Tezgah", new Vector3(13f, 1.275f, 2f), new Vector3(0.9f, 2.55f, 0.9f));
        GameObject battery = CreateRealBattery(s6, new Vector3(13f, 2.93f, 2f));
        CreatePedestal(s6, "Yuva_Tezgah", new Vector3(13f, 0.95f, 6.5f), new Vector3(1.5f, 1.9f, 1.5f));
        GameObject batteryFrame = CreateRealBatteryFrame(s6, new Vector3(13f, 2.53f, 6.5f));
        CreateBox("Kapi_Sol_Dikme", s6, new Vector3(11.25f, 1.75f, 9.5f), new Vector3(1.5f, 3.5f, 0.3f), "Concrete", 6, GetMaterial("TestArena_Kapi", new Color(0.32f, 0.34f, 0.38f)), true);
        CreateBox("Kapi_Sag_Dikme", s6, new Vector3(14.75f, 1.75f, 9.5f), new Vector3(1.5f, 3.5f, 0.3f), "Concrete", 6, GetMaterial("TestArena_Kapi", new Color(0.32f, 0.34f, 0.38f)), true);
        GameObject batteryDoor = CreateRealDoor(s6, "Kapi_Batarya", new Vector3(13f, 0f, 9.5f), 0f);
        CreateCrate(s6, "Odul_Kutusu", new Vector3(13f, 0.9f, 11.5f), 1.8f, 8f, new Color(1f, 0.45f, 0.85f));
        GameObject snap = new GameObject("SnapPoint");
        snap.transform.SetParent(batteryFrame.transform, false);
        // Yuva yüzeyi bataryanın oturacağı yerde
        Bounds frameBounds = GetWorldBounds(batteryFrame);
        snap.transform.position = new Vector3(frameBounds.center.x, frameBounds.center.y, frameBounds.center.z - 0.35f);
        Light batteryLight = AddStationLight(lights, "Isik_6", new Vector3(13f, 4.2f, 6.5f), new Color(1f, 0.45f, 0.85f));
        batteryLight.intensity = 1.2f;
        batteryLight.range = 8f;
        batteryLight.enabled = false;
        TestArenaBatterySocket batteryScript = batteryFrame.AddComponent<TestArenaBatterySocket>();
        batteryScript.player = player;
        batteryScript.snapPoint = snap.transform;
        batteryScript.indicator = batteryLight;
        batteryScript.batteryTarget = battery;
        batteryScript.doorComponent = batteryDoor != null ? batteryDoor.GetComponent<Door>() : null;
        CreateLabel(s6, "6  BATARYA (ELE TASI, YUVAYA SOK)", new Vector3(13f, 4.2f, 4f), new Color(1f, 0.55f, 0.85f));

        // ============================================================ 7) EL GALERİSİ
        Transform s7 = NewStation(stations, "7_El_Galeri", new Vector3(-9f, 0f, 16f));
        CreateMarker(s7, new Vector3(-9f, 0.01f, 16f), new Vector3(8f, 0.02f, 8f), new Color(0.16f, 0.42f, 0.85f));
        CreatePedestal(s7, "El_Tezgah", new Vector3(-10f, 0.85f, 16f), new Vector3(1.9f, 1.7f, 1.9f));
        CreateHandPickup(s7, "El_Iletken", "SK_ConductiveHand", new Vector3(-10f, 2.75f, 16f), 0f, HandPickUp.HandType.Conductive);
        CreatePedestal(s7, "Pack_Tezgah", new Vector3(-7.6f, 0.85f, 16f), new Vector3(1.9f, 1.7f, 1.9f));
        CreateGrabPackProp(s7, "GrabPack", new Vector3(-7.6f, 2.15f, 16f), 0f);
        CreateLabel(s7, "7  ELE GALERISI (E ILE ILETKEN ELI AL)", new Vector3(-9f, 4.2f, 14.5f), new Color(0.5f, 0.75f, 1f));
        AddStationLight(lights, "Isik_7", new Vector3(-9f, 5.5f, 16f), new Color(0.45f, 0.7f, 1f));

        // ============================================================ 8) ELDE TUT / BIRAK
        BuildCarryStation(stations, lights);

        // ============================================================ HUD
        GameObject hud = new GameObject("TestArenaHUD");
        TestArenaPropReset resetter = hud.AddComponent<TestArenaPropReset>();
        TestArenaHUD hudScript = hud.AddComponent<TestArenaHUD>();
        hudScript.player = player;
        hudScript.resetter = resetter;

        // ============================================================ ortam
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.45f, 0.5f);
        RenderSettings.ambientEquatorColor = new Color(0.3f, 0.32f, 0.36f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.17f, 0.2f);
    }

    // ---------------------------------------------------------------- helpers

    static Transform NewStation(Transform parent, string name, Vector3 position)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        return go.transform;
    }

    static GameObject CreateBox(string name, Transform parent, Vector3 center, Vector3 size, string tag, int layer, Material mat, bool staticObj, float mass = 0f)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = size;
        go.tag = tag;
        go.layer = layer;

        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;

        if (mass > 0f)
        {
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        if (staticObj) go.isStatic = true;

        return go;
    }

    static void CreateCrate(Transform parent, string name, Vector3 position, float size, float mass, Color color)
    {
        GameObject go = CreateBox(name, parent, position, new Vector3(size, size, size), "Grab-able", 0, GetMaterial("TestArena_" + name, color), false, mass);
        go.GetComponent<Rigidbody>().angularDamping = 0.6f;
    }

    static void CreateBarrel(Transform parent, string name, Vector3 position, float mass, Color color, float scale = 1f)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(scale, scale, scale);
        go.tag = "Grab-able";
        go.layer = 0;
        go.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial("TestArena_" + name, color);

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.angularDamping = 0.6f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }

    // Sabit kaide: nesneleri göz hizasına kaldırır, yakalanabilir değildir
    static void CreatePedestal(Transform parent, string name, Vector3 center, Vector3 size)
    {
        CreateBox(name, parent, center, size, "Concrete", 0, GetMaterial("TestArena_Tezgah", new Color(0.38f, 0.4f, 0.44f)), true);
    }

    static void CreateMarker(Transform parent, Vector3 position, Vector3 size, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Alan_Isareti";
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = size;
        go.layer = 2; // Ignore Raycast
        // Renk istasyona özel, bu yüzden materyal adı da istasyona özel olmalı
        go.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial("TestArena_Marker_" + parent.name, color);
        DestroyComponent<Collider>(go);
    }

    static void CreateSwingPole(Transform parent, Vector3 position, float height, float barHeight)
    {
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Direk";
        pole.transform.SetParent(parent, false);
        pole.transform.position = position + new Vector3(0f, height * 0.5f, 0f);
        pole.transform.localScale = new Vector3(0.4f, height * 0.5f, 0.4f);
        pole.tag = "Grab-able";
        pole.layer = 0;
        pole.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial("TestArena_Direk", new Color(0.35f, 0.55f, 0.75f));
        DestroyComponent<Rigidbody>(pole);

        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = "Tutunacak";
        bar.transform.SetParent(pole.transform, false);
        bar.transform.localPosition = new Vector3(0f, barHeight - (position.y + height * 0.5f), 0f);
        bar.transform.localScale = new Vector3(3f, 0.22f, 0.22f);
        bar.tag = "Grab-able";
        bar.layer = 0;
        bar.GetComponent<MeshRenderer>().sharedMaterial = pole.GetComponent<MeshRenderer>().sharedMaterial;
        DestroyComponent<Rigidbody>(bar);

        TestArenaSwingPole swing = pole.AddComponent<TestArenaSwingPole>();
        swing.player = player;
        swing.pullForce = 70f;
        swing.maxRange = 16f;
    }

    static void CreateSwingBeam(Transform parent, Vector3 position, float length)
    {
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        beam.name = "Zip_Kiris";
        beam.transform.SetParent(parent, false);
        beam.transform.position = position;
        beam.transform.localScale = new Vector3(length, 0.25f, 0.25f);
        beam.tag = "Grab-able";
        beam.layer = 0;
        beam.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial("TestArena_Kiris", new Color(0.3f, 0.65f, 0.8f));
        DestroyComponent<Rigidbody>(beam);

        TestArenaSwingPole swing = beam.AddComponent<TestArenaSwingPole>();
        swing.player = player;
        swing.pullForce = 85f;
        swing.verticalScale = 0.12f;
        swing.maxRange = 18f;
    }

    static void CreateLaunchPad(Transform parent, Vector3 position)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LevelEditor/Powerables/JumpPadV1.prefab");
        GameObject pad = null;

        if (prefab != null)
        {
            pad = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            pad.transform.SetParent(parent, true);
            pad.transform.position = position;
            pad.transform.rotation = Quaternion.identity;
        }
        else
        {
            pad = CreateBox("Firlatma_Tablasi", parent, position, new Vector3(3f, 0.3f, 3f), "Grab-able", 0, GetMaterial("TestArena_Pad", new Color(0.9f, 0.7f, 0.2f)), true);
        }

        foreach (JumpPad nativePad in pad.GetComponentsInChildren<JumpPad>(true))
        {
            Object.DestroyImmediate(nativePad);
        }

        // El ışını bu tablayı yakalayabilmeli: etiket + katman + çarpışıcı şart
        pad.tag = "Grab-able";
        foreach (Transform child in pad.GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.layer = 0;

            // Prefabın çocuk parçalarının kendi çarpışıcıları var, ışın onlara değerse
            // etiket "Grab-able" olmadığı için el tablayı yakalayamıyor
            if (child.GetComponent<Collider>() != null) child.gameObject.tag = "Grab-able";
        }

        // El ışını yatay ve göz hizasında (2.75 m) olduğu için tutunma hacmi yukarı doğru uzatılır
        BoxCollider box = pad.GetComponent<BoxCollider>();
        if (box == null) box = pad.AddComponent<BoxCollider>();
        box.size = new Vector3(2.85f, 1.4f, 2.74f);
        box.center = new Vector3(0f, 0.6f, 0f);

        Light indicator = AddStationLight(pad.transform, "Isik_Pad", pad.transform.position + new Vector3(0f, 0.9f, 0f), new Color(1f, 0.8f, 0.2f));
        indicator.intensity = 1.5f;

        TestArenaLaunchPad launch = pad.AddComponent<TestArenaLaunchPad>();
        launch.player = player;
        launch.launchForce = TestArenaHands.LaunchForce;
        launch.indicator = indicator;
    }

    static Light AddStationLight(Transform parent, string name, Vector3 position, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.intensity = 2.2f;
        light.range = 14f;
        light.color = color;
        light.shadows = LightShadows.None;

        return light;
    }

    static void CreateLabel(Transform parent, string text, Vector3 worldPosition, Color color)
    {
        // TMP metni RectTransform'i sıfırlayabildiği için konumu tutan ayrı bir boş obje kullanılıyor
        GameObject holder = new GameObject("Yazi");
        holder.transform.SetParent(parent, false);
        holder.transform.position = worldPosition;
        holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        holder.transform.localScale = Vector3.one * 0.014f;

        GameObject go = new GameObject("Yazi_Metin", typeof(RectTransform));
        go.transform.SetParent(holder.transform, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(700f, 110f);
        // Metin düzlemi kameraya ters baktigi icin harfleri yatayda cevir
        rect.localScale = new Vector3(-1f, 1f, 1f);

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 36f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = color;

        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    const string BatteryFbx = "Assets/Models/Battery Assets _ Poppy Playtime Chapter 3.fbx";
    const string DoorsFbx = "Assets/Models/DoorsPack1.fbx";
    const string ElecFbx = "Assets/Models/ElecAssets.fbx";
    const string HandsFbx = "Assets/Models/Grabpack Hands.fbx";
    const string GrabpackFbx = "Assets/Models/NewGrabpack.fbx";
    const string LimonFbx = "Assets/Models/Limon.fbx";
    const string DoorController = "Assets/Animations/SM_Door_A_Red_mo.controller";

    // ---------------------------------------------------------------- gerçek model eşyaları

    // FBX'teki tek bir parçayı (mesh veya skinned mesh) ölçeğini bozmadan alır.
    // Kemik hiyerarşisi skinned mesh için sağlam kalmalı, bu yüzden parça bütün
    // alt ağacıyla birlikte taşınır.
    static GameObject InstantiateModelPart(string assetPath, string partName, Transform parent, string goName, out Vector3 worldScale)
    {
        worldScale = Vector3.one;

        GameObject fbxRoot = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (fbxRoot == null)
        {
            Debug.LogError("[TestArena] Model bulunamadi: " + assetPath);
            return null;
        }

        GameObject instance = (GameObject)Object.Instantiate(fbxRoot);
        if (instance == null) return null;

        Transform src = instance.transform.Find(partName);
        if (src == null)
        {
            Object.DestroyImmediate(instance);
            Debug.LogError("[TestArena] Model parcasi bulunamadi: " + partName + " (" + assetPath + ")");
            return null;
        }

        // İstenmeyen parçaları kapat, sonra kökü atınca hepsi temizlenir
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

    // FBX tek parça içeriyorsa (alt obje yoksa) kök nesne doğrudan kullanılır
    static GameObject InstantiateModelRoot(string assetPath, string goName, Transform parent, out Vector3 worldScale)
    {
        worldScale = Vector3.one;

        GameObject fbxRoot = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (fbxRoot == null)
        {
            Debug.LogError("[TestArena] Model bulunamadi: " + assetPath);
            return null;
        }

        GameObject instance = (GameObject)Object.Instantiate(fbxRoot);
        if (instance == null) return null;

        worldScale = instance.transform.lossyScale;

        instance.transform.SetParent(parent, true);
        instance.name = goName;

        return instance;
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

    // Nesneyi görselinin merkezini hedefe oturtacak şekilde yerleştirir
    static void PlaceByBounds(GameObject go, Vector3 targetCenter, float yaw)
    {
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Bounds bounds = GetWorldBounds(go);
        go.transform.position += targetCenter - bounds.center;
    }

    // Mesh ile birebir oturan kutu collider (yerel birimlerde)
    static BoxCollider AddFittedBoxCollider(GameObject go)
    {
        Bounds local = GetLocalBounds(go);

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.center = local.center;
        box.size = local.size;

        return box;
    }

    // ---------------------------------------------------------------- kapı

    // Oyunun kendi kapısı: SM_Door_A_Red + gerçek animator klibi.
    // Klip pivotun yerel Z eksenine göre döndürüyor, dünya dikeyli olsun diye
    // eksen grubu X ekseninde -90 derece eğiliyor.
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

        // Yaprak menteşenin köşesinde dursun, dikey kalsın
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

        // Kapının alt kenarı zemine otursun
        float hingeHeight = -GetWorldBounds(leaf).min.y;
        axis.transform.position = new Vector3(hingePosition.x, hingeHeight, hingePosition.z);

        Animator animator = pivot.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DoorController);
        animator.applyRootMotion = false;

        AudioSource audio = pivot.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.maxDistance = 35f;

        // Collider pivotun yerel uzayında: yerel Z dikey eksen
        Bounds leafBounds = GetLocalBounds(leaf);
        Vector3 doorSize = leafBounds.size * leafScale.y;
        Vector3 doorCenter = new Vector3(
            leafBounds.center.x * leafScale.x,
            -leafBounds.center.z * leafScale.z,
            leafBounds.center.y * leafScale.y);

        BoxCollider box = pivot.AddComponent<BoxCollider>();
        box.center = doorCenter;
        box.size = new Vector3(doorSize.x, doorSize.z, doorSize.y);

        // Kapı elle açılmasın, sadece priz/batarya mekanizması açsın
        pivot.tag = "Concrete";
        pivot.layer = 6;

        Door door = pivot.AddComponent<Door>();
        door.animator = animator;
        door.openSFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/SFX door open three.mp3");
        door.closeSFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/SFX door close one.mp3");
        door.lockedSFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/SFX door lock four.mp3");

        return pivot;
    }

    // ---------------------------------------------------------------- batarya

    // El yakaladıktan SONRA childCount kontrolü yapılıyor: el bataryanın çocuğu
    // olunca sayaç 1 olmalı. Bu yüzden gövde kökün kendisi, çocuğu yok.
    static GameObject CreateRealBattery(Transform parent, Vector3 center)
    {
        Vector3 scale;
        GameObject batteryGo = InstantiateModelPart(BatteryFbx, "SM_Battery.mo", parent, "Batarya", out scale);
        if (batteryGo == null) return null;

        PlaceByBounds(batteryGo, center, 0f);

        batteryGo.tag = "Grab-able";
        batteryGo.layer = LayerMask.NameToLayer("Battery");

        AddFittedBoxCollider(batteryGo);

        Rigidbody rb = batteryGo.AddComponent<Rigidbody>();
        rb.mass = 4f;
        rb.angularDamping = 0.6f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        batteryGo.AddComponent<battery>();

        return batteryGo;
    }

    static GameObject CreateRealBatteryFrame(Transform parent, Vector3 center)
    {
        Vector3 scale;
        GameObject frame = InstantiateModelPart(BatteryFbx, "SM_BatteryFrame.mo", parent, "Batarya_Yuvasi", out scale);
        if (frame == null) return null;

        PlaceByBounds(frame, center, 0f);

        frame.tag = "Concrete";
        frame.layer = 0;

        AddFittedBoxCollider(frame);

        return frame;
    }

    // ---------------------------------------------------------------- elle tutulan eşyalar

    // Pil: yakalaninca ele alinir, basilikce tutulunca birakilir
    static GameObject CreateCarryBattery(Transform parent, string name, Vector3 center)
    {
        Vector3 scale;
        GameObject go = InstantiateModelPart(BatteryFbx, "SM_Battery.mo", parent, name, out scale);
        if (go == null) return null;

        PlaceByBounds(go, center, 0f);

        go.tag = "Grab-able";
        go.layer = LayerMask.NameToLayer("Battery");

        AddFittedBoxCollider(go);

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 4f;
        rb.angularDamping = 0.6f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        go.AddComponent<battery>();
        go.AddComponent<CarryItem>();

        return go;
    }

    // Limon: pil olmayan ama elle tutulan esya (CarryItem isareti sayesinde)
    static GameObject CreateCarryLimon(Transform parent, string name, Vector3 center)
    {
        Vector3 scale;
        GameObject go = InstantiateModelRoot(LimonFbx, name, parent, out scale);
        if (go == null) return null;

        // Elde tutulacak kadar kucult
        go.transform.localScale = go.transform.localScale * 0.22f;

        PlaceByBounds(go, center, 0f);

        go.tag = "Grab-able";
        go.layer = LayerMask.NameToLayer("Battery");

        AddFittedBoxCollider(go);

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 1.2f;
        rb.angularDamping = 0.6f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        go.AddComponent<CarryItem>();

        return go;
    }

    // ---------------------------------------------------------------- priz

    static GameObject CreatePowerSocket(Transform parent, Vector3 center, float yaw)
    {
        Vector3 scale;
        GameObject socket = InstantiateModelPart(ElecFbx, "PowerReceiver", parent, "Priz", out scale);
        if (socket == null) return null;

        PlaceByBounds(socket, center, yaw);

        // İletken el bu nesneyi yakalayıp gücü verir
        socket.tag = "Grab-able";
        socket.layer = 0;

        AddFittedBoxCollider(socket);

        return socket;
    }

    // ---------------------------------------------------------------- el ve grab pack

    static GameObject CreateHandPickup(Transform parent, string name, string partName, Vector3 center, float yaw, HandPickUp.HandType type)
    {
        Vector3 scale;
        GameObject go = InstantiateModelPart(HandsFbx, partName, parent, name, out scale);
        if (go == null) return null;

        PlaceByBounds(go, center, yaw);

        go.layer = LayerMask.NameToLayer("HandPickup");
        go.tag = "Untagged";

        AddFittedBoxCollider(go);

        HandPickUp pickup = go.AddComponent<HandPickUp>();
        pickup.handmanager = player.handmanager;
        pickup.player = player;
        pickup.handToGive = type;
        pickup.globalaudio = FindPlayerAudio();
        pickup.pickupsx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/SFX item grab v3.mp3");

        return go;
    }

    static GameObject CreateGrabPackProp(Transform parent, string name, Vector3 center, float yaw)
    {
        Vector3 scale;
        GameObject go = InstantiateModelPart(GrabpackFbx, "MainMesh", parent, name, out scale);
        if (go == null) return null;

        PlaceByBounds(go, center, yaw);

        go.tag = "Concrete";
        go.layer = 16;

        AddFittedBoxCollider(go);

        return go;
    }

    static AudioSource FindPlayerAudio()
    {
        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand != null && hand.globalAudio != null) return hand.globalAudio;
        }

        return player.GetComponentInChildren<AudioSource>();
    }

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

        // Renk her çağrıda yeniden uygulanmalı, yoksa eski asset rengi kalıyor
        cached.color = color;
        if (cached.HasProperty("_BaseColor")) cached.SetColor("_BaseColor", color);
        if (cached.HasProperty("_Metallic")) cached.SetFloat("_Metallic", 0.1f);
        if (cached.HasProperty("_Smoothness")) cached.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(cached);

        return cached;
    }

    static void AddSceneToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

        foreach (EditorBuildSettingsScene scene in scenes)
        {
            if (scene.path == ArenaScenePath) return;
        }

        scenes.Add(new EditorBuildSettingsScene(ArenaScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
