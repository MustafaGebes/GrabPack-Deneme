using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Acik Unity editorune disaridan komut gondermek icin kullanilir.
// Komut dosyasi: <proje>/Temp/QoderBridge/cmd.txt  (ilk satir: id, ikinci satir: komut, sonraki satirlar: arguman)
// Sonuc dosyasi: <proje>/Temp/QoderBridge/result-<id>.txt
[InitializeOnLoad]
public static class QoderBridge
{
    const string CommandFolder = "Temp/QoderBridge";
    const string CommandFile = "cmd.txt";
    const double PollInterval = 0.35;

    static double lastPoll;

    static QoderBridge()
    {
        EditorApplication.update += Poll;
    }

    static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

    static string CommandPath => Path.Combine(ProjectRoot, CommandFolder, CommandFile);

    static string ResultFolder => Path.Combine(ProjectRoot, CommandFolder);

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup - lastPoll < PollInterval) return;
        lastPoll = EditorApplication.timeSinceStartup;

        string path = CommandPath;
        if (!File.Exists(path)) return;

        string content;
        try
        {
            content = File.ReadAllText(path);
            File.Delete(path);
        }
        catch
        {
            return;
        }

        string[] lines = content.Split('\n');
        string id = lines.Length > 0 ? lines[0].Trim() : "0";
        string command = lines.Length > 1 ? lines[1].Trim() : "";
        string payload = lines.Length > 2 ? string.Join("\n", lines, 2, lines.Length - 2).Trim() : "";

        string result = Run(command, payload);

        try
        {
            Directory.CreateDirectory(ResultFolder);
            File.WriteAllText(Path.Combine(ResultFolder, "result-" + id + ".txt"), result);
            File.WriteAllText(Path.Combine(ResultFolder, "last.txt"), result);
        }
        catch
        {
            // sonuc yazilamazsa sorun degil
        }

        Debug.Log("[QoderBridge] " + command + " -> " + result);
    }

    static string Run(string command, string payload)
    {
        try
        {
            switch (command)
            {
                case "status": return Status();
                case "probe": return Probe(payload);
                case "build_arena": return BuildArena();
                case "open_arena": return OpenArena();
                case "play": return SetPlay(true);
                case "stop": return SetPlay(false);
                case "focus": return Focus();
                case "console": return ConsoleTail(payload);
                case "hierarchy": return Hierarchy();
                case "runtime": return RuntimeDump();
                case "scene_inspect": return SceneInspect();
                case "view_align": return ViewAlign(payload);
                case "view_frame": return ViewFrame(payload);
                case "render_info": return RenderInfo();
                case "renderers": return Renderers();
                case "sim": return Sim(payload);
                case "restore": return RestoreFromSaved();
                case "place_puzzle": return PlacePuzzle(payload);
                case "pc_mode": return PcMode();
                case "drop_impulse": return DropImpulse(payload);
                case "carry_station": return CarryStation();
                case "fix_layout": return FixLayout();
                case "tune_pull": return TunePull();
                case "fix_arena": return FixArena();
                case "refresh": return RefreshAssets();
                case "build_dunky": return BuildDunky();
                case "menu_dunky": return MenuDunky();
                default: return "BILINMEYEN KOMUT: " + command;
            }
        }
        catch (System.Exception e)
        {
            return "HATA: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace;
        }
    }

    // ---------------------------------------------------------------- komutlar

    // Yeni yazilan scriptleri derletir (import + compile).
    // Update icinde dogrudan Refresh cagrilirsa Unity uyarisi verir,
    // bu yuzden delayCall ile bir sonraki donguye birakilir.
    static string RefreshAssets()
    {
        EditorApplication.delayCall += () =>
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Debug.Log("[QoderBridge] asset yenilendi");
        };

        return "refresh kuyruga alindi";
    }

    // DunkyPlaytime bolum 1 haritasini uretir
    static string BuildDunky()
    {
        DunkyPlaytimeBuilder.BuildDunkyPlaytime(false);
        return "build_dunky bitti";
    }

    // Ana menuye DunkyPlaytime butonu ekler
    static string MenuDunky()
    {
        DunkyPlaytimeMenuBuilder.AddMenuButton(false);
        return "menu_dunky bitti";
    }

    // Proje PC icin: mobil ekran butonlarini kapat, sahneyi kirli birak
    static string PcMode()
    {
        StringBuilder sb = new StringBuilder();

        foreach (MobileIcons mi in Object.FindObjectsByType<MobileIcons>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            mi.isMobile = false;

            if (mi.MobileControls != null) mi.MobileControls.SetActive(false);

            sb.AppendLine("isMobile=false " + mi.name);
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        sb.AppendLine("sahne kaydedildi");
        return sb.ToString();
    }

    // Pili birakinca uygulanan itkiyi ayarla (arena icin nazik birakma)
    static string DropImpulse(string payload)
    {
        StringBuilder sb = new StringBuilder();

        float value;
        if (!float.TryParse(payload.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return "sayi gerekli";

        foreach (LaunchHand hand in FindAllHands())
        {
            hand.dropImpulse = value;
            sb.AppendLine("dropImpulse " + hand.Hand + "=" + value);
        }

        if (!EditorApplication.isPlaying)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            sb.AppendLine("sahne kirli");
        }

        return sb.ToString();
    }

    static string CarryStation()
    {
        if (EditorApplication.isPlaying) return "play modundayken eklenemez";

        PoppyTestArenaBuilder.AddCarryStationToCurrentScene();
        return "8_Elde_Tut_Birak istasyonu eklendi";
    }

    static string FixLayout()
    {
        if (EditorApplication.isPlaying) return "play modundayken duzeltilemez";

        PoppyTestArenaBuilder.FixCarryStationLayout();
        return "8_Elde_Tut_Birak yerlesimi duzeltildi";
    }

    // Test arenasinda cekme gucu: yercekimi -40 oldugu icin kutulari
    // cekebilmek icin kirmizi elin cekme gucu orijinal oyundaki gibi 9 olmali,
    // mavi el de hafif nesneleri cekebilmeli.
    static string TunePull()
    {
        StringBuilder sb = new StringBuilder();

        if (EditorApplication.isPlaying) return "play modundayken uygulanamaz";

        RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null) return "oyuncu yok";

        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand == null) continue;

            string name = hand.gameObject.name;
            float value = hand.pullSpeed;

            if (name == "Hand_Red") value = 9f;
            else if (name == "Hand_Blue") value = 1.2f;

            hand.pullSpeed = value;
            sb.AppendLine(name + " pullSpeed=" + value);
        }

        Scene scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        sb.AppendLine("kaydedildi=" + scene.path);
        return sb.ToString();
    }

    // Eller: yesil el olusturulur, cekme gucu duzenlenir, elektrik ve yesil el acilir,
    // firlatma tablasinin ziplama kuvveti artirilir.
    static string FixArena()
    {
        StringBuilder sb = new StringBuilder();

        if (EditorApplication.isPlaying) return "play modundayken uygulanamaz";

        TestArenaHands.ApplyAll();

        RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null) return "oyuncu yok";

        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand == null) continue;
            sb.AppendLine("el " + hand.gameObject.name + " pullSpeed=" + hand.pullSpeed + " dropImpulse=" + hand.dropImpulse);
        }

        sb.AppendLine("yesil el=" + (player.GreenHand != null ? player.GreenHand.name : "-"));
        sb.AppendLine("greenlaunch=" + (player.greenlaunch != null ? player.greenlaunch.gameObject.name : "-"));

        if (player.handmanager != null)
        {
            sb.AppendLine("iletken el=" + player.handmanager.hasConductiveHand + " yesil el=" + player.handmanager.hasGreenHand);
        }

        foreach (TestArenaLaunchPad pad in Object.FindObjectsByType<TestArenaLaunchPad>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (pad == null) continue;
            sb.AppendLine("tabla " + pad.name + " launchForce=" + pad.launchForce);
        }

        Scene scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        sb.AppendLine("kaydedildi=" + scene.path);
        return sb.ToString();
    }

    static string Hierarchy()
    {
        StringBuilder sb = new StringBuilder();
        Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

        sb.AppendLine("scene=" + scene.path);

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Describe(root, "  ", sb);
        }

        return sb.ToString();
    }

    // Oyun anindaki oyuncu/eller/nesne durumunu yazar (test icin)
    static string RuntimeDump()
    {
        StringBuilder sb = new StringBuilder();

        RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null) return "oyuncu yok";

        sb.AppendLine("isPlaying=" + EditorApplication.isPlaying);
        sb.AppendLine("playerPos=" + FmtInv(player.transform.position));
        sb.AppendLine("playerRot=" + FmtInv(player.transform.eulerAngles));
        sb.AppendLine("handtoSwitch=" + (string.IsNullOrEmpty(player.handtoSwitch) ? "(bos)" : player.handtoSwitch));
        sb.AppendLine("canSwitch=" + player.canSwitch);

        LaunchHand conductive = player.conductivelaunch;
        if (conductive != null)
        {
            sb.AppendLine("conductivelaunch hand=" + conductive.Hand +
                " returned=" + conductive.returned +
                " hit=" + (conductive.hitOBJ != null ? conductive.hitOBJ.name : "-"));
        }

        foreach (Door door in Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            sb.AppendLine("kapi " + door.name + " isOpen=" + door.isOpen +
                " pos=" + FmtInv(door.transform.position));
        }

        Camera cam = Camera.main;
        if (cam != null)
        {
            sb.AppendLine("camPos=" + FmtInv(cam.transform.position));
            sb.AppendLine("camRot=" + FmtInv(cam.transform.eulerAngles));
        }

        sb.AppendLine("hands red=" + player.RedHand.activeSelf +
            " purple=" + player.PurpleHand.activeSelf +
            " flare=" + player.FlareHand.activeSelf +
            " conductive=" + player.conductiveHand.activeSelf +
            " blue=" + player.BlueHand.activeSelf);

        HandManager hm = player.handmanager;
        if (hm != null)
        {
            sb.AppendLine("hm red=" + hm.hasRedHand + " purple=" + hm.hasPurpleHand +
                " flare=" + hm.hasPressureHand + " conductive=" + hm.hasConductiveHand +
                " blue=" + hm.hasBlueHand + " magnet=" + hm.hasMagnetHand);
        }

        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand == null) continue;
            sb.AppendLine("launch " + hand.gameObject.name + " hand=" + hand.Hand +
                " aktif=" + hand.gameObject.activeInHierarchy +
                " returned=" + hand.returned +
                " hit=" + (hand.hitOBJ != null ? hand.hitOBJ.name : "-"));
        }

        Interact interact = player.GetComponent<Interact>();
        if (interact == null) interact = player.GetComponentInChildren<Interact>(true);

        if (interact != null && cam != null)
        {
            int mask = interact.buttonLayer | interact.CodeCheckerLayer | interact.grabpackinteractable |
                       interact.handpickups | interact.EMUPickup | interact.keycard | interact.glowbyPickup;

            sb.AppendLine("interactRange=" + interact.interactionRange + " mask=" + mask);

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, interact.interactionRange, mask))
            {
                sb.AppendLine("interactHit=" + hit.collider.name + " layer=" + hit.collider.gameObject.layer +
                    " dist=" + hit.distance.ToString("0.00", CultureInfo.InvariantCulture));
            }
            else
            {
                sb.AppendLine("interactHit=YOK");
            }

            RaycastHit anyHit;
            if (Physics.Raycast(ray, out anyHit, 10f))
            {
                sb.AppendLine("anyHit=" + anyHit.collider.name + " layer=" + anyHit.collider.gameObject.layer +
                    " dist=" + anyHit.distance.ToString("0.00", CultureInfo.InvariantCulture));
            }
            else
            {
                sb.AppendLine("anyHit=YOK");
            }
        }
        else
        {
            sb.AppendLine("interact=bulunamadi");
        }

        string[] names = { "El_Iletken", "GrabPack", "Priz", "Batarya", "Batarya_Yuvasi" };
        foreach (string n in names)
        {
            GameObject go = GameObject.Find(n);
            if (go == null)
            {
                sb.AppendLine("nesne " + n + " = YOK");
                continue;
            }

            sb.AppendLine("nesne " + n + " pos=" + FmtInv(go.transform.position) +
                " layer=" + go.layer + "(" + LayerMask.LayerToName(go.layer) + ")" +
                " tag=" + go.tag +
                " col=" + (go.GetComponent<Collider>() != null) +
                " handpickup=" + (go.GetComponent<HandPickUp>() != null));
        }

        return sb.ToString();
    }

    // Sahnedeki isik/materyal durumunu yazar (renk sorunu icin)
    static string SceneInspect()
    {
        StringBuilder sb = new StringBuilder();

        sb.AppendLine("ambientMode=" + RenderSettings.ambientMode +
            " intensity=" + RenderSettings.ambientIntensity +
            " ambLight=" + RenderSettings.ambientLight +
            " skybox=" + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "-") +
            " reflIntensity=" + RenderSettings.reflectionIntensity);

        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            sb.AppendLine("light " + l.name + " type=" + l.type + " on=" + l.enabled +
                " int=" + l.intensity.ToString("0.00", CultureInfo.InvariantCulture) +
                " col=" + l.color + " range=" + l.range.ToString("0.0", CultureInfo.InvariantCulture) +
                " mask=" + l.cullingMask);
        }

        Dictionary<string, string> mats = new Dictionary<string, string>();
        int rendererCount = 0;

        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            rendererCount++;

            foreach (Material m in r.sharedMaterials)
            {
                if (m == null) continue;

                if (mats.ContainsKey(m.name)) continue;

                Color c;
                if (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
                else if (m.HasProperty("_Color")) c = m.GetColor("_Color");
                else c = Color.white;

                mats[m.name] = c.ToString();
            }
        }

        sb.AppendLine("rendererSayisi=" + rendererCount + " materyalSayisi=" + mats.Count);

        int i = 0;
        foreach (KeyValuePair<string, string> kv in mats)
        {
            if (i++ > 60) { sb.AppendLine("..."); break; }
            sb.AppendLine("mat " + kv.Key + " = " + kv.Value);
        }

        SceneView sv = SceneView.lastActiveSceneView;
        if (sv != null)
        {
            sb.AppendLine("sceneView pivot=" + sv.pivot + " size=" + sv.size + " ortho=" + sv.orthographic);
            sb.AppendLine("sceneView lighting=" + DescribeSceneLighting(sv));
        }

        return sb.ToString();
    }

    // Scene view'in aydinlatma ayarlarini (reflection/reflection probe gibi) isimleriyle listeler
    static string DescribeSceneLighting(SceneView sv)
    {
        System.Reflection.FieldInfo[] fields = typeof(SceneView).GetFields(
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

        List<string> found = new List<string>();

        foreach (System.Reflection.FieldInfo f in fields)
        {
            string n = f.Name.ToLowerInvariant();
            if (!n.Contains("light") && !n.Contains("ambien") && !n.Contains("skybox") && !n.Contains("shadow") && !n.Contains("env")) continue;

            try
            {
                object v = f.GetValue(sv);
                found.Add(f.Name + "=" + (v == null ? "null" : v.ToString()));
            }
            catch
            {
                found.Add(f.Name + "=<?>");
            }
        }

        return string.Join(", ", found);
    }

    // Scene view kamerasini oyun kamerasiyla ayni noktaya bakar
    static string ViewAlign(string payload)
    {
        SceneView sv = SceneView.lastActiveSceneView;
        if (sv == null) return "scene view yok";

        Camera cam = Camera.main;
        if (cam == null) return "kamera yok";

        float dist = 5f;
        if (!float.TryParse(payload.Trim(), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out dist) || dist <= 0f) dist = 5f;

        sv.pivot = cam.transform.position + cam.transform.forward * dist;
        sv.rotation = cam.transform.rotation;
        sv.size = dist;
        sv.Repaint();

        return "pivot=" + sv.pivot + " rot=" + sv.rotation + " size=" + sv.size +
            " camPos=" + FmtInv(cam.transform.position);
    }

    // Isimli nesneyi scene viewda kadraja alir
    static string ViewFrame(string payload)
    {
        string name = payload.Trim();
        if (name.Length == 0) return "isim yok";

        GameObject go = GameObject.Find(name);
        if (go == null) return "nesne yok: " + name;

        Selection.activeGameObject = go;

        SceneView sv = SceneView.lastActiveSceneView;
        if (sv == null) return "scene view yok";

        sv.FrameSelected();
        sv.Repaint();

        return "framed " + name + " pos=" + FmtInv(go.transform.position) +
            " pivot=" + sv.pivot + " size=" + sv.size;
    }

    // Render pipeline / kamera / post-process ayarlarini yazar
    static string RenderInfo()
    {
        StringBuilder sb = new StringBuilder();

        object rp = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
        object qp = QualitySettings.renderPipeline;

        sb.AppendLine("defaultRP=" + (rp == null ? "BUILTIN" : rp.GetType().Name));
        sb.AppendLine("qualityRP=" + (qp == null ? "BUILTIN" : qp.GetType().Name));

        DumpProps(sb, rp, "rp");

        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            sb.AppendLine("camera " + cam.name + " hdr=" + cam.allowHDR +
                " far=" + cam.farClipPlane + " pos=" + FmtInv(cam.transform.position));
        }

        foreach (UnityEngine.Rendering.Volume volume in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            sb.AppendLine("volume " + volume.name + " enabled=" + volume.enabled + " weight=" + volume.weight +
                " priority=" + volume.priority + " shared=" + (volume.sharedProfile != null ? volume.sharedProfile.name : "-"));

            if (volume.sharedProfile == null) continue;

            foreach (UnityEngine.Rendering.VolumeComponent comp in volume.sharedProfile.components)
            {
                sb.AppendLine("  comp " + comp.GetType().Name + " active=" + comp.active);

                System.Reflection.PropertyInfo[] props = comp.GetType().GetProperties();
                foreach (System.Reflection.PropertyInfo p in props)
                {
                    if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;

                    string n = p.Name.ToLowerInvariant();
                    if (!n.Contains("tonemap") && !n.Contains("exposure") && !n.Contains("contrast") &&
                        !n.Contains("saturation") && !n.Contains("filter") && !n.Contains("post")) continue;

                    try { sb.AppendLine("    " + p.Name + "=" + p.GetValue(comp)); }
                    catch { }
                }
            }
        }

        return sb.ToString();
    }

    static void DumpProps(StringBuilder sb, object target, string prefix)
    {
        if (target == null) return;

        System.Reflection.PropertyInfo[] props = target.GetType().GetProperties();
        foreach (System.Reflection.PropertyInfo p in props)
        {
            if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;

            string n = p.Name.ToLowerInvariant();
            if (!n.Contains("light") && !n.Contains("shadow") && !n.Contains("tone") &&
                !n.Contains("exposure") && !n.Contains("post") && !n.Contains("ambient") &&
                !n.Contains("hdr") && !n.Contains("msaa") && !n.Contains("render")) continue;

            try { sb.AppendLine(prefix + " " + p.Name + "=" + p.GetValue(target)); }
            catch { }
        }
    }

    // Elle girdi taklidi: mobile 1 / down Left / up Left / goto 7 / state
    static string Sim(string payload)
    {
        StringBuilder sb = new StringBuilder();

        string[] parts = payload.Trim().Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        string cmd = parts.Length > 0 ? parts[0].ToLowerInvariant() : "";
        string arg = parts.Length > 1 ? parts[1] : "";
        string argRest = parts.Length > 1 ? string.Join(" ", parts, 1, parts.Length - 1) : "";

        if (cmd == "mobile")
        {
            bool on = arg == "1" || arg.ToLowerInvariant() == "on";

            foreach (MobileIcons mi in Object.FindObjectsByType<MobileIcons>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                mi.isMobile = on;
                if (mi.MobileControls != null) mi.MobileControls.SetActive(on);
            }

            sb.AppendLine("mobile=" + on);
            return sb.ToString();
        }

        if (cmd == "down" || cmd == "up")
        {
            LaunchHand hand = FindHand(arg);
            if (hand == null) return "el yok: " + arg;

            if (cmd == "down") hand.UIButtonDown();
            else hand.UIButtonUp();

            sb.AppendLine("el " + hand.Hand + " " + cmd + " ok");
            return sb.ToString();
        }

        if (cmd == "prop")
        {
            // prop <ad> x,y,z  -> nesneyi istedigimiz yere tasi
            string[] pp = argRest.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (pp.Length < 2) return "ad ve x,y,z gerekli";

            string propName = pp[0];
            string[] nums2 = pp[1].Split(',');
            if (nums2.Length < 3) return "x,y,z gerekli";

            float[] pv = new float[3];
            for (int i = 0; i < 3; i++)
            {
                if (!float.TryParse(nums2[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out pv[i])) return "sayi gerekli";
            }

            GameObject target = null;
            foreach (GameObject go in GameObject.FindGameObjectsWithTag("Grab-able"))
            {
                if (go != null && go.name == propName) { target = go; break; }
            }

            if (target == null) return "nesne yok: " + propName;

            Vector3 tp = new Vector3(pv[0], pv[1], pv[2]);
            Rigidbody trb = target.GetComponent<Rigidbody>();
            if (trb != null)
            {
                trb.position = tp;
                trb.linearVelocity = Vector3.zero;
                trb.angularVelocity = Vector3.zero;
                trb.WakeUp();
            }
            else
            {
                target.transform.position = tp;
            }

            sb.AppendLine("nesne tasindi " + propName + " -> " + FmtInv(tp));
            return sb.ToString();
        }

        if (cmd == "contacts")
        {
            GameObject target = null;
            foreach (GameObject go in GameObject.FindGameObjectsWithTag("Grab-able"))
            {
                if (go != null && go.name == arg) { target = go; break; }
            }

            if (target == null) return "nesne yok: " + arg;

            sb.AppendLine("zaman=" + Time.time + " timeScale=" + Time.timeScale +
                " fixedDt=" + Time.fixedDeltaTime);

            Renderer rend = target.GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                Bounds b = rend.bounds;
                sb.AppendLine("bounds center=" + FmtInv(b.center) + " size=" + FmtInv(b.size));

                Collider[] hits = Physics.OverlapBox(b.center, b.extents * 0.95f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                foreach (Collider c in hits)
                {
                    if (c.transform.IsChildOf(target.transform)) continue;
                    sb.AppendLine("temas: " + c.name + " (tag=" + c.gameObject.tag + ", layer=" + LayerMask.LayerToName(c.gameObject.layer) + ")");
                }
            }

            Rigidbody rb2 = target.GetComponent<Rigidbody>();
            if (rb2 != null)
            {
                sb.AppendLine("rb pos=" + FmtInv(rb2.position) + " hiz=" + FmtInv(rb2.linearVelocity) +
                    " kurek=" + FmtInv(rb2.angularVelocity) + " uyku=" + rb2.IsSleeping() +
                    " kutle=" + rb2.mass + " drag=" + rb2.linearDamping + " kisit=" + rb2.constraints +
                    " kine=" + rb2.isKinematic + " yuk=" + rb2.useGravity +
                    " collider=" + (target.GetComponent<Collider>() != null ? target.GetComponent<Collider>().bounds.ToString() : "-"));

                foreach (Collider c in target.GetComponentsInChildren<Collider>())
                {
                    sb.AppendLine("  collider " + c.name + " tip=" + c.GetType().Name +
                        " bounds=" + FmtInv(c.bounds.center) + " size=" + FmtInv(c.bounds.size) +
                        " aktif=" + c.enabled);
                }
            }

            foreach (LaunchHand h in FindAllHands())
            {
                if (h.handTransform.parent != target.transform) continue;
                sb.AppendLine("el " + h.Hand + " elYerel=" + FmtInv(h.handTransform.localPosition) +
                    " elDunya=" + FmtInv(h.handTransform.position) +
                    " elRb=" + (h.handTransform.GetComponent<Rigidbody>() != null ? "var" : "yok") +
                    " babaRb=" + (h.handTransform.parent.GetComponent<Rigidbody>() != null ? "var" : "yok") +
                    " elAktif=" + h.handTransform.gameObject.activeInHierarchy);
            }

            return sb.ToString();
        }

        if (cmd == "pull")
        {
            float value;
            if (!float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return "sayi gerekli";

            foreach (LaunchHand hand in FindAllHands())
            {
                if (hand.isMagnetHand) continue;
                hand.pullSpeed = value;
            }

            sb.AppendLine("pullSpeed=" + value);
            return sb.ToString();
        }

        if (cmd == "diag")
        {
            GameObject target = null;
            foreach (GameObject go in GameObject.FindGameObjectsWithTag("Grab-able"))
            {
                if (go != null && go.name == arg) { target = go; break; }
            }

            if (target == null) return "nesne yok: " + arg;

            sb.AppendLine("nesne=" + target.name + " goId=" + target.GetEntityId() +
                " trId=" + target.transform.GetEntityId());

            Rigidbody rb = target.GetComponent<Rigidbody>();
            if (rb == null) return "rigidbody yok";

            sb.AppendLine("rbId=" + rb.GetEntityId() + " rbGoId=" + rb.gameObject.GetEntityId() +
                " sameGo=" + (rb.gameObject == target));

            sb.AppendLine("rb pos=" + FmtInv(rb.position) + " trPos=" + FmtInv(rb.transform.position) +
                " rot=" + FmtInv(rb.rotation.eulerAngles) + " trRot=" + FmtInv(rb.transform.rotation.eulerAngles));

            sb.AppendLine("fizik sim=" + Physics.simulationMode + " autoSync=" + Physics.autoSyncTransforms +
                " gravity=" + FmtInv(Physics.gravity) + " timeScale=" + Time.timeScale +
                " fixedDt=" + Time.fixedDeltaTime + " maxDt=" + Time.maximumDeltaTime +
                " solver=" + Physics.defaultSolverIterations);

            sb.AppendLine("rb kine=" + rb.isKinematic + " uyku=" + rb.IsSleeping() +
                " detCol=" + rb.detectCollisions + " kutle=" + rb.mass +
                " maxHiz=" + rb.maxLinearVelocity + " atalet=" + FmtInv(rb.inertiaTensor) +
                " com=" + FmtInv(rb.worldCenterOfMass) + " kisit=" + rb.constraints +
                " yer=" + rb.useGravity + " drag=" + rb.linearDamping +
                " hiz=" + FmtInv(rb.linearVelocity) + " kurek=" + FmtInv(rb.angularVelocity));

            sb.AppendLine("cocuklar:");
            foreach (Transform child in target.transform)
            {
                sb.AppendLine("  " + child.name + " trId=" + child.GetEntityId() +
                    " yerel=" + FmtInv(child.localPosition) + " dunya=" + FmtInv(child.position));
            }

            foreach (LaunchHand h in FindAllHands())
            {
                if (h.handTransform.parent != target.transform) continue;

                System.Reflection.FieldInfo fi = typeof(LaunchHand).GetField("currentDraggedRB",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

                Rigidbody dragged = fi != null ? fi.GetValue(h) as Rigidbody : null;

                sb.AppendLine("el " + h.Hand + " elTrId=" + h.handTransform.GetEntityId() +
                    " draggedRbId=" + (dragged != null ? dragged.GetEntityId().ToString() : "-") +
                    " sameRb=" + (dragged == rb) +
                    " elYerel=" + FmtInv(h.handTransform.localPosition) +
                    " elDunya=" + FmtInv(h.handTransform.position) +
                    " elYerelRot=" + FmtInv(h.handTransform.localEulerAngles));
            }

            return sb.ToString();
        }

        if (cmd == "kick")
        {
            GameObject target = null;
            foreach (GameObject go in GameObject.FindGameObjectsWithTag("Grab-able"))
            {
                if (go != null && go.name == arg) { target = go; break; }
            }

            if (target == null) return "nesne yok: " + arg;

            Rigidbody rb = target.GetComponent<Rigidbody>();
            if (rb == null) return "rigidbody yok";

            rb.AddForce(new Vector3(0f, 0f, 200f), ForceMode.Impulse);
            sb.AppendLine("itki verildi pos=" + FmtInv(rb.position) + " hiz=" + FmtInv(rb.linearVelocity));
            return sb.ToString();
        }

        if (cmd == "release")
        {
            foreach (LaunchHand h in FindAllHands())
            {
                if (h.handTransform.parent == null) continue;

                Transform par = h.handTransform.parent;
                h.handTransform.SetParent(null, true);
                sb.AppendLine("el " + h.Hand + " " + par.name + " ayrildi");
            }

            return sb.ToString();
        }

        if (cmd == "pulltest")
        {
            LaunchHand hand = FindHand(arg);
            if (hand == null) return "el yok: " + arg;

            GameObject grabbed = hand.handTransform.parent != null ? hand.handTransform.parent.gameObject : null;
            sb.AppendLine("el=" + hand.Hand +
                " maxRange=" + hand.maxRange +
                " tutulan=" + (grabbed != null ? grabbed.name : "-") +
                " origin=" + (hand.handOrigin != null ? FmtInv(hand.handOrigin.position) : "-") +
                " canDrag=" + hand.canDrag +
                " CanReturn=" + hand.CanReturn +
                " applyDrag=" + Priv(hand, "applyDragForce") +
                " mi=" + (hand.mobileIcons != null ? hand.mobileIcons.isMobile.ToString() : "null") +
                " miAd=" + (hand.mobileIcons != null ? hand.mobileIcons.name : "-"));

            Rigidbody rb = grabbed != null ? grabbed.GetComponent<Rigidbody>() : null;
            if (rb == null)
            {
                sb.AppendLine("rigidbody yok");
                return sb.ToString();
            }

            Vector3 dir = (hand.handOrigin.position - rb.position).normalized;
            rb.AddForce(dir * 300f, ForceMode.Impulse);
            sb.AppendLine("kuvvet uygulandi yon=" + FmtInv(dir) +
                " pos=" + FmtInv(rb.position) +
                " hiz=" + FmtInv(rb.linearVelocity));
            return sb.ToString();
        }

        if (cmd == "holdtime")
        {
            float value;
            if (!float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return "sayi gerekli";

            foreach (LaunchHand hand in FindAllHands())
            {
                System.Reflection.FieldInfo fi = typeof(LaunchHand).GetField("batteryDropHoldTime",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

                if (fi != null) fi.SetValue(hand, value);
            }

            sb.AppendLine("batteryDropHoldTime=" + value);
            return sb.ToString();
        }

        if (cmd == "reset")
        {
            TestArenaPropReset resetter = Object.FindFirstObjectByType<TestArenaPropReset>(FindObjectsInactive.Include);
            if (resetter == null) return "resetter yok";

            resetter.ResetProps();
            sb.AppendLine("props sifirlandi");
            return sb.ToString();
        }

        if (cmd == "place" || cmd == "aim")
        {
            RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
            if (player == null) return "oyuncu yok";

            string[] nums = arg.Split(',');
            if (nums.Length < 3) return "x,y,z gerekli";

            float[] v = new float[3];
            for (int i = 0; i < 3; i++)
            {
                if (!float.TryParse(nums[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v[i])) return "sayi gerekli";
            }

            Vector3 target = new Vector3(v[0], v[1], v[2]);

            if (cmd == "place")
            {
                player.transform.position = target;

                Rigidbody body = player.GetComponent<Rigidbody>();
                if (body != null)
                {
                    body.position = target;
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
            }
            else
            {
                Camera camObj = Camera.main;
                Vector3 eye = camObj != null ? camObj.transform.position : player.transform.position;

                Vector3 flat = target - eye;
                flat.y = 0f;

                float yaw = flat.sqrMagnitude > 0.0001f ? Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg : 0f;
                Vector3 dir = (target - eye).normalized;
                float pitch = Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;

                SetPlayerAngles(player, yaw, -pitch);
            }

            sb.AppendLine("player=" + FmtInv(player.transform.position));
            return sb.ToString();
        }

        if (cmd == "goto")
        {
            TestArenaHUD hud = Object.FindFirstObjectByType<TestArenaHUD>(FindObjectsInactive.Include);
            if (hud == null) return "hud yok";

            System.Reflection.MethodInfo m = typeof(TestArenaHUD).GetMethod("TeleportToStation",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            if (m == null) return "TeleportToStation bulunamadi";

            int index;
            if (!int.TryParse(arg, NumberStyles.Integer, CultureInfo.InvariantCulture, out index)) index = 0;

            m.Invoke(hud, new object[] { index });

            RigidboyPlayerController player = hud.player;
            sb.AppendLine("istasyon=" + index + " oyuncu=" +
                (player != null ? FmtInv(player.transform.position) : "-"));
            return sb.ToString();
        }

        if (cmd == "grabcheck")
        {
            // Her Grab-able nesneye kamera merkezinden isik atilir; ilk temas eden
            // sey yazilir. Boylece elin kavrayamadigi (oneunde baska bir collider
            // olan) nesneler gorulur.
            Camera camObj = Camera.main;
            if (camObj == null) return "kamera yok";

            LayerMask mask = ~0;
            foreach (LaunchHand h in FindAllHands())
            {
                if (h != null) { mask = h.raycastLayers; break; }
            }

            sb.AppendLine("el maskesi=" + mask.value + " kamera=" + FmtInv(camObj.transform.position));

            foreach (GameObject go in GameObject.FindGameObjectsWithTag("Grab-able"))
            {
                if (go == null) continue;

                Collider col = go.GetComponent<Collider>();
                if (col == null) col = go.GetComponentInChildren<Collider>();
                if (col == null) continue;

                Vector3 from = camObj.transform.position;
                Vector3 to = col.bounds.center;
                Vector3 dir = to - from;
                float dist = dir.magnitude;

                RaycastHit hitInfo;
                string first = "yok";
                bool self = false;

                if (dist > 0.01f && Physics.Raycast(from, dir / dist, out hitInfo, dist, mask))
                {
                    first = hitInfo.collider.name + "(tag=" + hitInfo.collider.gameObject.tag +
                        ",layer=" + LayerMask.LayerToName(hitInfo.collider.gameObject.layer) + ")";
                    self = hitInfo.collider.gameObject == go || hitInfo.collider.transform.IsChildOf(go.transform);
                }

                sb.AppendLine("  " + go.name + " tag=" + go.tag +
                    " katman=" + LayerMask.LayerToName(go.layer) +
                    " collider=" + col.name + "(tag=" + col.gameObject.tag + ")" +
                    " ilk=" + first + " kendisi=" + (self ? "evet" : "HAYIR"));
            }

            return sb.ToString();
        }

        if (cmd == "hands")
        {
            foreach (LaunchHand h in FindAllHands())
            {
                if (h == null) continue;

                sb.AppendLine("el " + h.gameObject.name +
                    " Hand=" + h.Hand +
                    " aktif=" + h.gameObject.activeInHierarchy +
                    " basinc=" + h.isPressureHand +
                    " roket=" + h.isRocketHand +
                    " manyetik=" + h.isMagnetHand +
                    " etiket=" + h.GrabableLayer +
                    " maske=" + h.raycastLayers.value +
                    " maxRange=" + h.maxRange +
                    " hiz=" + h.speed +
                    " cek=" + h.pullSpeed +
                    " itki=" + h.dropImpulse +
                    " elTr=" + (h.handTransform != null ? FmtInv(h.handTransform.position) : "-") +
                    " origin=" + (h.handOrigin != null ? FmtInv(h.handOrigin.position) : "-") +
                    " anim=" + (h.playeranimations != null ? "var" : "YOK") +
                    " grabbing=" + (h.handgrabbing != null ? "var" : "YOK") +
                    " kablo=" + (h.cableManager != null ? "var" : "YOK") +
                    " aim=" + (h.aimOverride != null ? "var" : "YOK") +
                    " mobil=" + (h.mobileIcons != null ? "var" : "YOK") +
                    " pilYuva=" + (h.batterypos != null ? "var" : "YOK"));
            }

            return sb.ToString();
        }

        sb.AppendLine("state:");

        MobileIcons miIcon = Object.FindFirstObjectByType<MobileIcons>(FindObjectsInactive.Include);
        RigidboyPlayerController pc = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);

        sb.AppendLine("  isMobile=" + (miIcon != null ? miIcon.isMobile.ToString() : "-") +
            " canSwitch=" + (pc != null ? pc.canSwitch.ToString() : "-") +
            " player=" + (pc != null ? FmtInv(pc.transform.position) : "-"));

        Camera cam = Camera.main;
        if (cam != null)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit cHit;
            string aimHit = "yok";
            if (Physics.Raycast(ray, out cHit, 50f))
            {
                aimHit = cHit.collider.name + "(tag=" + cHit.collider.gameObject.tag +
                    ",layer=" + LayerMask.LayerToName(cHit.collider.gameObject.layer) + ")";
            }

            sb.AppendLine("  cam=" + FmtInv(cam.transform.position) + " ileri=" + FmtInv(cam.transform.forward) + " hedeften=" + aimHit);
        }

        foreach (LaunchHand hand in FindAllHands())
        {
            sb.AppendLine("  el " + hand.Hand + " returned=" + hand.returned +
                " canDrag=" + hand.canDrag + " CanReturn=" + hand.CanReturn +
                " hit=" + (hand.hitOBJ != null ? hand.hitOBJ.name : "-") +
                " holdingbattery=" + hand.holdingbattery +
                " tasinan=" + (hand.carriedObject != null ? hand.carriedObject.name : "-") +
                " elParent=" + (hand.handTransform.parent != null ? hand.handTransform.parent.name : "-") +
                " isReturning=" + Priv(hand, "isReturning") +
                " applyDrag=" + Priv(hand, "applyDragForce") +
                " dragRB=" + DragTarget(hand) +
                " pull=" + hand.pullSpeed +
                " cek=" + PullInfo(hand) +
                " basinc=" + hand.isPressureHand +
                " active=" + hand.gameObject.activeInHierarchy +
                " enabled=" + hand.enabled +
                " pos=" + FmtInv(hand.handTransform.position));
        }

        foreach (battery bat in Object.FindObjectsByType<battery>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Rigidbody rb = bat.GetComponent<Rigidbody>();
            Collider col = bat.GetComponent<Collider>();

            sb.AppendLine("  pil " + bat.name +
                " pos=" + FmtInv(bat.transform.position) +
                " parent=" + (bat.transform.parent != null ? bat.transform.parent.name : "-") +
                " kinematic=" + (rb != null ? rb.isKinematic.ToString() : "-") +
                " collider=" + (col != null ? col.enabled.ToString() : "-"));
        }

        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Grab-able"))
        {
            if (go == null) continue;
            if (go.GetComponent<Rigidbody>() == null) continue;

            Transform parent = go.transform.parent;
            bool inHand = parent != null && parent.GetComponent<LaunchHand>() != null;

            Rigidbody prb = go.GetComponent<Rigidbody>();

            sb.AppendLine("  nesne " + go.name +
                " pos=" + FmtInv(go.transform.position) +
                " parent=" + (parent != null ? parent.name : "-") +
                " elde=" + (inHand ? "evet" : "hayir") +
                (prb != null ?
                    " kine=" + prb.isKinematic +
                    " uyku=" + prb.IsSleeping() +
                    " yercekimi=" + prb.useGravity +
                    " kisit=" + prb.constraints +
                    " kutle=" + prb.mass +
                    " hiz=" + FmtInv(prb.linearVelocity) : ""));
        }

        return sb.ToString();
    }

    static void SetPlayerAngles(RigidboyPlayerController player, float yaw, float pitch)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        System.Type type = typeof(RigidboyPlayerController);

        System.Reflection.FieldInfo targetY = type.GetField("targetY", flags);
        System.Reflection.FieldInfo targetX = type.GetField("targetX", flags);
        System.Reflection.FieldInfo currentY = type.GetField("currentY", flags);
        System.Reflection.FieldInfo rotationX = type.GetField("rotationX", flags);

        if (targetY != null) targetY.SetValue(player, yaw);
        if (targetX != null) targetX.SetValue(player, pitch);
        if (currentY != null) currentY.SetValue(player, yaw);
        if (rotationX != null) rotationX.SetValue(player, pitch);
    }

    static string DragTarget(LaunchHand hand)
    {
        System.Reflection.FieldInfo fi = typeof(LaunchHand).GetField("currentDraggedRB",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        if (fi == null) return "?";

        Rigidbody rb = fi.GetValue(hand) as Rigidbody;
        return rb != null ? rb.name : "-";
    }

    static string PullInfo(LaunchHand hand)
    {
        if (hand.handOrigin == null) return "origin=-";

        System.Reflection.FieldInfo fi = typeof(LaunchHand).GetField("currentDraggedRB",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        if (fi == null) return "origin=" + FmtInv(hand.handOrigin.position) + " hedef=?";

        Rigidbody rb = fi.GetValue(hand) as Rigidbody;
        if (rb == null) return "origin=" + FmtInv(hand.handOrigin.position) + " hedef=-";

        Vector3 direction = hand.handOrigin.position - rb.position;
        float distance = direction.magnitude;
        Vector3 force = direction.normalized * (hand.pullSpeed * 600f) - rb.linearVelocity * 8f;

        return "origin=" + FmtInv(hand.handOrigin.position) +
            " hedef=" + rb.name +
            " mesafe=" + distance.ToString("0.00", CultureInfo.InvariantCulture) +
            " kuvvet=" + force.magnitude.ToString("0", CultureInfo.InvariantCulture) +
            " yon=" + FmtInv(direction.normalized);
    }

    static string Priv(object target, string field)
    {
        System.Reflection.FieldInfo fi = target.GetType().GetField(field,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

        if (fi == null) return "?";

        object v = fi.GetValue(target);
        return v != null ? v.ToString() : "null";
    }

    static List<LaunchHand> FindAllHands()
    {
        List<LaunchHand> list = new List<LaunchHand>();

        RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null) return list;

        foreach (LaunchHand h in player.allLaunchHands)
        {
            if (h != null) list.Add(h);
        }

        return list;
    }

    static LaunchHand FindHand(string which)
    {
        // Once nesne adi (Hand_Red gibi), sonra "Right"/"Left"
        foreach (LaunchHand h in FindAllHands())
        {
            if (h.gameObject.name.Equals(which, System.StringComparison.OrdinalIgnoreCase)) return h;
        }

        foreach (LaunchHand h in FindAllHands())
        {
            if (h.gameObject.activeInHierarchy &&
                h.Hand.Equals(which, System.StringComparison.OrdinalIgnoreCase)) return h;
        }

        foreach (LaunchHand h in FindAllHands())
        {
            if (h.Hand.Equals(which, System.StringComparison.OrdinalIgnoreCase)) return h;
        }

        return null;
    }

    static string Status()
    {
        StringBuilder sb = new StringBuilder();
        Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

        sb.AppendLine("scene=" + scene.path);
        sb.AppendLine("sceneName=" + scene.name);
        sb.AppendLine("isDirty=" + scene.isDirty);
        sb.AppendLine("isPlaying=" + EditorApplication.isPlaying);
        sb.AppendLine("isCompiling=" + EditorApplication.isCompiling);
        sb.AppendLine("objects=" + scene.rootCount);

        GameObject player = GameObject.Find("SK_FirstPersonPlayer_Grabpack2");
        if (player == null)
        {
            foreach (GameObject go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (go.GetComponentInChildren<RigidboyPlayerController>(true) != null)
                {
                    player = go;
                    break;
                }
            }
        }

        sb.AppendLine("playerRoot=" + (player != null ? player.name : "-"));
        return sb.ToString();
    }

    static string Probe(string payload)
    {
        StringBuilder sb = new StringBuilder();

        string[] models =
        {
            "Assets/Models/Battery Assets _ Poppy Playtime Chapter 3.fbx",
            "Assets/Models/Grabpack Hands.fbx",
            "Assets/Models/NewGrabpack.fbx",
            "Assets/Models/Grabpack3.fbx",
            "Assets/Models/DoorsPack1.fbx",
            "Assets/Models/DoorsK1.fbx",
            "Assets/Models/ElecAssets.fbx"
        };

        string[] filters = payload.Length > 0 ? payload.Split(',') : new string[0];

        List<string> paths = new List<string>();

        foreach (string f in filters)
        {
            string t = f.Trim();
            if (t.Length == 0) continue;

            // Dogrudan asset yolu verilmisse onu prober
            if (t.Contains("/") || t.Contains("\\"))
            {
                paths.Add(t.Replace('\\', '/'));
                continue;
            }

            foreach (string path in models)
            {
                if (path.ToLowerInvariant().Contains(t.ToLowerInvariant()))
                {
                    paths.Add(path);
                    break;
                }
            }
        }

        if (paths.Count == 0 && filters.Length == 0) paths.AddRange(models);

        foreach (string path in paths)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            sb.AppendLine("=== " + path);

            if (asset == null)
            {
                sb.AppendLine("  YUKLENEMEDI");
                continue;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            Describe(instance, "  ", sb);
            Object.DestroyImmediate(instance);
        }

        // Sahnedeki oyuncu rig'i hakkinda bilgi
        sb.AppendLine("=== RIG");
        RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null)
        {
            sb.AppendLine("  oyuncu yok");
            return sb.ToString();
        }

        sb.AppendLine("  player=" + player.name);
        sb.AppendLine("  RedHand=" + Name(player.RedHand));
        sb.AppendLine("  PurpleHand=" + Name(player.PurpleHand));
        sb.AppendLine("  FlareHand=" + Name(player.FlareHand));
        sb.AppendLine("  conductiveHand=" + Name(player.conductiveHand));
        sb.AppendLine("  BlueHand=" + Name(player.BlueHand));
        sb.AppendLine("  GreenHand=" + Name(player.GreenHand));
        sb.AppendLine("  conductivelaunch=" + Name(player.conductivelaunch));
        sb.AppendLine("  handmanager=" + (player.handmanager != null ? player.handmanager.name : "-"));

        if (player.handmanager != null)
        {
            HandManager hm = player.handmanager;
            sb.AppendLine("  hm.hasGrabPack=" + hm.hasGrabPack);
            sb.AppendLine("  hm.hasRedHand=" + hm.hasRedHand);
            sb.AppendLine("  hm.hasPurpleHand=" + hm.hasPurpleHand);
            sb.AppendLine("  hm.hasPressureHand=" + hm.hasPressureHand);
            sb.AppendLine("  hm.hasConductiveHand=" + hm.hasConductiveHand);
            sb.AppendLine("  hm.hasBlueHand=" + hm.hasBlueHand);
        }

        // Rig icindeki gercek el meshleri
        sb.AppendLine("=== RIG EL MESHLERI");
        foreach (SkinnedMeshRenderer smr in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            sb.AppendLine("  skinned: " + smr.gameObject.name + " mesh=" + (smr.sharedMesh != null ? smr.sharedMesh.name : "-"));
        }

        foreach (MeshFilter mf in player.GetComponentsInChildren<MeshFilter>(true))
        {
            sb.AppendLine("  mesh: " + mf.gameObject.name + " mesh=" + (mf.sharedMesh != null ? mf.sharedMesh.name : "-"));
        }

        return sb.ToString();
    }

    static string Name(Object o)
    {
        return o != null ? o.name : "-";
    }

    static void Describe(GameObject go, string indent, StringBuilder sb)
    {
        if (go == null) return;

        MeshFilter mf = go.GetComponent<MeshFilter>();
        SkinnedMeshRenderer smr = go.GetComponent<SkinnedMeshRenderer>();
        MeshRenderer mr = go.GetComponent<MeshRenderer>();

        string bounds = "";
        if (mr != null && mr.enabled)
        {
            Bounds b = mr.bounds;
            bounds = " size=" + Fmt(b.size) + " c=" + Fmt(b.center);
        }
        else if (smr != null && smr.enabled)
        {
            Bounds b = smr.bounds;
            bounds = " size=" + Fmt(b.size) + " c=" + Fmt(b.center);
        }

        sb.AppendLine(indent + go.name + " layer=" + go.layer + " tag=" + go.tag +
            " mesh=" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-") +
            " skinned=" + (smr != null && smr.sharedMesh != null ? smr.sharedMesh.name : "-") +
            " lp=" + Fmt(go.transform.localPosition) +
            " ls=" + Fmt(go.transform.localScale) +
            " mat=" + MatInfo(mr != null ? (Renderer)mr : smr) +
            (mr != null || smr != null ? bounds : ""));

        foreach (Transform child in go.transform)
        {
            Describe(child.gameObject, indent + "  ", sb);
        }
    }

    static string MatInfo(Renderer r)
    {
        if (r == null) return "-";

        Material m = r.sharedMaterial;
        if (m == null) return "NULL";

        Color c;
        if (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
        else if (m.HasProperty("_Color")) c = m.GetColor("_Color");
        else c = Color.white;

        return m.name + "[" + c.r.ToString("0.00") + "," + c.g.ToString("0.00") + "," + c.b.ToString("0.00") + "]" +
            " shader=" + (m.shader != null ? m.shader.name : "-");
    }

    // Materyalsiz veya TestArena materyali kullanan rendererlari listeler
    static string Renderers()
    {
        StringBuilder sb = new StringBuilder();

        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Material m = r.sharedMaterial;

            if (m == null)
            {
                sb.AppendLine("NULLMAT " + r.name + " (" + r.GetType().Name + ") pos=" + FmtInv(r.transform.position));
                continue;
            }

            if (m.name.StartsWith("TestArena"))
            {
                sb.AppendLine("TA " + r.name + " -> " + MatInfo(r) + " pos=" + FmtInv(r.transform.position));
            }
        }

        return sb.ToString();
    }

    static string Fmt(Vector3 v)
    {
        return "(" + v.x.ToString("0.###") + "," + v.y.ToString("0.###") + "," + v.z.ToString("0.###") + ")";
    }

    static string BuildArena()
    {
        PoppyTestArenaBuilder.BuildTestArena(false);
        return "arena kuruldu";
    }

    static string OpenArena()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/TestArena.unity", OpenSceneMode.Single);
        EditorApplication.delayCall += PoppyTestArenaView.FocusArena;
        return "acildi";
    }

    static string SetPlay(bool play)
    {
        if (play)
        {
            if (!EditorApplication.isPlaying) EditorApplication.EnterPlaymode();
        }
        else
        {
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        }
        return play ? "play girildi" : "play durduruldu";
    }

    static string Focus()
    {
        PoppyTestArenaView.FocusArena();
        return "kamera odaklandi";
    }

    // ---------------------------------------------------------------- kayma onarimi

    // Acik sahnedeki nesneler kaza ile world space'de kaydirilmis olabilir.
    // Diskteki kayitli sahne referans alinir; sadece ayni kayma payini tasilan
    // nesneler duzeltilir, kullanici tarafindan yapilan diger degisiklikler korunur.
    static string RestoreFromSaved()
    {
        StringBuilder sb = new StringBuilder();

        Scene active = SceneManager.GetActiveScene();
        sb.AppendLine("aktifSahne=" + active.path);

        if (string.IsNullOrEmpty(active.path) || !File.Exists(active.path))
        {
            sb.AppendLine("HATA: aktif sahne kaydedilmemis, referans alinamaz.");
            return sb.ToString();
        }

        string tempPath = "Assets/Scenes/__QoderRef_" + Path.GetFileNameWithoutExtension(active.path) + ".unity";
        if (AssetDatabase.CopyAsset(active.path, tempPath) == false)
        {
            sb.AppendLine("HATA: referans kopyalanamadi.");
            return sb.ToString();
        }

        Scene reference = default(Scene);
        int matched = 0;
        int moved = 0;

        try
        {
            reference = EditorSceneManager.OpenScene(tempPath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(active);

            List<Transform[]> pairs = new List<Transform[]>();
            foreach (GameObject refRoot in reference.GetRootGameObjects())
            {
                GameObject actRoot = FindRootByName(active, refRoot.name);
                if (actRoot == null) continue;
                MatchPairs(refRoot.transform, actRoot.transform, pairs);
            }

            matched = pairs.Count;

            // Kayma payini kaba kovalarla (0.5 m) bul: buyuk ofsetlerde float
            // yuvarlama farklari ayni kayanin farkli kovalara dustugunu yapar.
            Dictionary<string, List<Vector3>> buckets = new Dictionary<string, List<Vector3>>();

            foreach (Transform[] pair in pairs)
            {
                Vector3 delta = pair[1].position - pair[0].position;
                if (delta.sqrMagnitude < 0.0025f) continue;

                string key = BucketKey(delta);
                if (!buckets.ContainsKey(key)) buckets[key] = new List<Vector3>();
                buckets[key].Add(delta);
            }

            string bestKey = null;
            int bestCount = 0;
            foreach (KeyValuePair<string, List<Vector3>> entry in buckets)
            {
                if (entry.Value.Count > bestCount) { bestCount = entry.Value.Count; bestKey = entry.Key; }
            }

            if (bestKey == null || bestCount < 3)
            {
                sb.AppendLine("kayma bulunamadi (eslesen=" + matched + ")");
                return sb.ToString();
            }

            Vector3 offset = Vector3.zero;
            foreach (Vector3 d in buckets[bestKey]) offset += d;
            offset /= buckets[bestKey].Count;

            sb.AppendLine("kayma=" + FmtInv(offset) + " adet=" + bestCount);

            foreach (Transform[] pair in pairs)
            {
                Vector3 delta = pair[1].position - pair[0].position;
                if ((delta - offset).magnitude > 1f) continue;

                pair[1].position = pair[0].position;
                moved++;
            }

            sb.AppendLine("eslesen=" + matched + " duzeltilen=" + moved);

            // Geriye kalan farklar kullaniciya ait kasitli degisiklikler
            List<string> remaining = new List<string>();
            int remainingCount = 0;
            foreach (Transform[] pair in pairs)
            {
                Vector3 delta = pair[1].position - pair[0].position;
                if (delta.sqrMagnitude < 0.0025f) continue;
                remainingCount++;
                if (remaining.Count < 25) remaining.Add(pair[1].name + " " + FmtInv(delta));
            }
            sb.AppendLine("kalan=" + remainingCount);
            foreach (string line in remaining) sb.AppendLine("  " + line);

            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveScene(active);
            sb.AppendLine("kaydedildi=" + active.path);
        }
        finally
        {
            if (reference.IsValid()) EditorSceneManager.CloseScene(reference, true);
            AssetDatabase.DeleteAsset(tempPath);
            AssetDatabase.Refresh();
        }

        return sb.ToString();
    }

    static GameObject FindRootByName(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go != null && go.name == name) return go;
        }
        return null;
    }

    static Transform FindChildByName(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
        }
        return null;
    }

    static void MatchPairs(Transform reference, Transform active, List<Transform[]> pairs)
    {
        pairs.Add(new[] { reference, active });

        int count = Mathf.Min(reference.childCount, active.childCount);
        for (int i = 0; i < count; i++)
        {
            Transform refChild = reference.GetChild(i);
            Transform actChild = active.GetChild(i);

            if (refChild.name != actChild.name)
            {
                actChild = FindChildByName(active, refChild.name);
                if (actChild == null) continue;
            }

            MatchPairs(refChild, actChild, pairs);
        }
    }

    static string BucketKey(Vector3 delta)
    {
        const float step = 0.5f;
        int x = Mathf.RoundToInt(delta.x / step);
        int y = Mathf.RoundToInt(delta.y / step);
        int z = Mathf.RoundToInt(delta.z / step);
        return x + "/" + y + "/" + z;
    }

    static string FmtInv(Vector3 v)
    {
        return "(" + v.x.ToString("0.00", CultureInfo.InvariantCulture) + ", " +
               v.y.ToString("0.00", CultureInfo.InvariantCulture) + ", " +
               v.z.ToString("0.00", CultureInfo.InvariantCulture) + ")";
    }

    static string PlacePuzzle(string payload)
    {
        StringBuilder sb = new StringBuilder();

        string[] parts = payload.Split(new[] { ' ', '\t', '\n', ',' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3)
        {
            sb.AppendLine("HATA: konum verilmedi (x y z)");
            return sb.ToString();
        }

        float x, y, z;
        if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
            !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
            !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
        {
            sb.AppendLine("HATA: sayi cozulemedi: " + payload);
            return sb.ToString();
        }

        Scene active = SceneManager.GetActiveScene();
        GameObject puzzle = null;

        foreach (GameObject go in active.GetRootGameObjects())
        {
            if (go != null && go.name.StartsWith("BoostPadPuzzle")) { puzzle = go; break; }
        }

        if (puzzle == null)
        {
            string prefabPath = "Assets/Prefabs/LevelEditor/Puzzles/BoostPadPuzzle02.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                sb.AppendLine("HATA: prefab bulunamadi: " + prefabPath);
                return sb.ToString();
            }

            puzzle = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (puzzle == null)
            {
                sb.AppendLine("HATA: prefab klonlanamadi");
                return sb.ToString();
            }
            sb.AppendLine("puzzle olusturuldu");
        }

        puzzle.transform.position = new Vector3(x, y, z);
        EditorSceneManager.MarkSceneDirty(active);
        EditorSceneManager.SaveScene(active);

        sb.AppendLine("puzzle=" + puzzle.name + " konum=" + FmtInv(puzzle.transform.position));
        return sb.ToString();
    }

    static string ConsoleTail(string payload)
    {
        int lines = 60;
        int.TryParse(payload, out lines);
        if (lines <= 0) lines = 60;

        string logPath = Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
            "Unity", "Editor", "Editor.log");

        if (!File.Exists(logPath)) return "editor.log bulunamadi: " + logPath;

        // Unity log dosyayi kilitli tutuyor, paylasimli acmak gerekiyor
        string[] all;
        using (FileStream stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (StreamReader reader = new StreamReader(stream))
        {
            all = reader.ReadToEnd().Split('\n');
        }

        int start = Mathf.Max(0, all.Length - lines);

        StringBuilder sb = new StringBuilder();
        for (int i = start; i < all.Length; i++) sb.AppendLine(all[i]);
        return sb.ToString();
    }
}
