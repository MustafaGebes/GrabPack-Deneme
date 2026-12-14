using System.Reflection;
using UnityEngine;

public class TestArenaHUD : MonoBehaviour
{
    public RigidboyPlayerController player;
    public TestArenaPropReset resetter;

    static readonly string[] StationNames = { "BAŞLANGIÇ", "1 ÇEKME", "2 TIRMANMA", "3 FIRLATMA", "4 SALINCAK", "5 GÜÇ KAPISI", "5b PRİZ", "6 BATARYA", "6b YUVA", "7 EL GALERİSİ", "8 ELDE TUT" };

    // Her nokta, hedef nesnenin tam +Z hizasında duracak şekilde seçildi
    static readonly Vector3[] StationPoints =
    {
        new Vector3(0f, 1.7f, -19f),
        new Vector3(-15.2f, 1.7f, -14.2f),
        new Vector3(-5f, 1.7f, -15.2f),
        new Vector3(6f, 1.7f, -12.6f),
        new Vector3(-12f, 1.7f, 0.7f),
        new Vector3(1f, 1.7f, 7.8f),
        new Vector3(1f, 1.7f, 0.3f),
        new Vector3(13f, 1.7f, 0.4f),
        new Vector3(13f, 1.7f, 4.8f),
        new Vector3(-9.7f, 1.7f, 14.3f),
        new Vector3(7f, 1.7f, 14f)
    };

    // Sıfır dışındaki değerler: bakışın yöneleceği nokta (elle hedeflemek için)
    static readonly Vector3[] StationTargets =
    {
        Vector3.zero,
        new Vector3(-16f, 2f, -12.5f),
        new Vector3(-5f, 1.5f, -13.5f),
        new Vector3(6f, 2.8f, -10.9f),
        new Vector3(-12f, 1.7f, 2.5f),
        new Vector3(1f, 1.6f, 9.3f),
        new Vector3(1f, 2.55f, 2.5f),
        new Vector3(13f, 2.72f, 2f),
        new Vector3(13f, 2.53f, 6.5f),
        new Vector3(-10f, 2.75f, 16f),
        new Vector3(7f, 2f, 9.5f)
    };

    bool panelPinned;
    float panelVisibleUntil = 6f;
    int stationIndex;

    GUIStyle titleStyle;
    GUIStyle bodyStyle;
    GUIStyle stationStyle;
    GUIStyle panelStyle;
    GUIStyle hintStyle;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            if (resetter != null) resetter.ResetProps();
        }

        if (Input.GetKeyDown(KeyCode.H))
        {
            panelPinned = !panelPinned;
            panelVisibleUntil = 0f;
        }

        if (Input.GetKeyDown(KeyCode.T))
        {
            stationIndex = (stationIndex + 1) % StationPoints.Length;
            TeleportToStation(stationIndex);
            ShowPanelTemporarily();
        }

        if (Input.GetKeyDown(KeyCode.Y))
        {
            stationIndex = (stationIndex - 1 + StationPoints.Length) % StationPoints.Length;
            TeleportToStation(stationIndex);
            ShowPanelTemporarily();
        }
    }

    void ShowPanelTemporarily()
    {
        if (panelPinned) return;
        panelVisibleUntil = Time.time + 3.5f;
    }

    void TeleportToStation(int index)
    {
        if (player == null) return;

        Vector3 target = StationPoints[index];

        player.transform.position = target;

        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.position = target;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        if (index < StationTargets.Length && StationTargets[index] != Vector3.zero)
        {
            AimAt(StationTargets[index]);
        }
        else
        {
            ResetViewAngle();
        }
    }

    // Bakış açısı her karede fare girdisinden yeniden hesaplanıyor.
    // İstasyona ışın tam +Z yönünde gittiği için açı sıfırlanmalı.
    void ResetViewAngle()
    {
        SetViewAngles(0f, 0f);
    }

    // Bakışı verilen noktaya çevirir: gövde yaw + kamera pitch
    void AimAt(Vector3 lookAt)
    {
        Camera cam = Camera.main;
        Vector3 eye = cam != null ? cam.transform.position : player.transform.position;

        Vector3 flat = lookAt - eye;
        flat.y = 0f;
        if (flat.sqrMagnitude < 0.0001f) return;

        float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;

        Vector3 direction = lookAt - eye;
        float pitch = Mathf.Asin(Mathf.Clamp(direction.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;

        SetViewAngles(yaw, -pitch);
    }

    void SetViewAngles(float yaw, float pitch)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        System.Type type = typeof(RigidboyPlayerController);

        FieldInfo targetY = type.GetField("targetY", flags);
        FieldInfo targetX = type.GetField("targetX", flags);
        FieldInfo currentY = type.GetField("currentY", flags);
        FieldInfo rotationX = type.GetField("rotationX", flags);

        if (targetY != null) targetY.SetValue(player, yaw);
        if (targetX != null) targetX.SetValue(player, pitch);
        if (currentY != null) currentY.SetValue(player, yaw);
        if (rotationX != null) rotationX.SetValue(player, pitch);
    }

    void OnGUI()
    {
        EnsureStyles();

        if (!panelPinned && Time.time > panelVisibleUntil)
        {
            GUI.Label(new Rect(10f, Screen.height - 24f, 240f, 20f), "H: yardım paneli", hintStyle);
            return;
        }

        GUILayout.BeginArea(new Rect(10f, 8f, 430f, 388f), panelStyle);

        GUILayout.Label("GRAB PACK TEST ALANI", titleStyle);

        GUILayout.Label("WASD hareket  Shift koş  Space zıpla", bodyStyle);
        GUILayout.Label("Sol tık sol el   Sağ tık sağ el", bodyStyle);
        GUILayout.Label("1 kırmızı  2 mor  3 basınç  4 iletken  7 yeşil", bodyStyle);
        GUILayout.Label("Tekerlek el değiştir  R sıfırla  H panel", bodyStyle);
        GUILayout.Label("T sonraki istasyon  Y önceki istasyon", bodyStyle);
        GUILayout.Label("E nesne al (elektrik eli, el galerisi)", bodyStyle);
        GUILayout.Label("Eldeki nesneyi bırak: basılı tut", bodyStyle);
        GUILayout.Label("Kutu: basılı tut = çekilir, bırakılınca yerde kalır", bodyStyle);

        GUILayout.Label("AKTİF EL: " + ActiveHandName() + "   İSTASYON: " + StationNames[stationIndex], bodyStyle);

        GUILayout.Label("1 ÇEKME kırmızı kutular (-16,-12)", stationStyle);
        GUILayout.Label("2 TIRMANMA mor basamak (-5,-13)", stationStyle);
        GUILayout.Label("3 FIRLATMA tabla (6,-11) mor el", stationStyle);
        GUILayout.Label("4 SALINCAK direk (-12,2)", stationStyle);
        GUILayout.Label("5 GÜÇ KAPISI kapı (1,9)  priz (1,2)", stationStyle);
        GUILayout.Label("6 BATARYA batarya (13,2)", stationStyle);
        GUILayout.Label("6b YUVA yuva (13,6)", stationStyle);
        GUILayout.Label("7 EL GALERİSİ el (-10,16)  pack (-7,16)", stationStyle);
        GUILayout.Label("8 ELDE TUT pil (4,12) limon (10,12) kutu (7,9)", stationStyle);

        GUILayout.EndArea();
    }

    string ActiveHandName()
    {
        if (player == null) return "-";

        switch (player.handtoSwitch)
        {
            case "red": return "KIRMIZI EL";
            case "purple": return "MOR EL (fırlatma)";
            case "flare": return "BASINÇ ELİ";
            case "conductive": return "İLETKEN EL";
            case "magnet": return "MANYETİK EL";
            case "fire": return "ATEŞ ELİ";
            case "green": return "YEŞİL EL";
        }

        return "-";
    }

    void EnsureStyles()
    {
        if (GUI.skin == null) return;

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 15;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
        }

        if (bodyStyle == null)
        {
            bodyStyle = new GUIStyle(GUI.skin.label);
            bodyStyle.fontSize = 11;
            bodyStyle.normal.textColor = Color.white;
        }

        if (stationStyle == null)
        {
            stationStyle = new GUIStyle(GUI.skin.label);
            stationStyle.fontSize = 11;
            stationStyle.fontStyle = FontStyle.Bold;
            stationStyle.normal.textColor = new Color(0.4f, 0.85f, 1f);
        }

        if (panelStyle == null)
        {
            Texture2D panelTexture = new Texture2D(1, 1);
            panelTexture.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.55f));
            panelTexture.Apply();
            panelTexture.hideFlags = HideFlags.HideAndDontSave;

            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = panelTexture;
        }

        if (hintStyle == null)
        {
            hintStyle = new GUIStyle(GUI.skin.label);
            hintStyle.fontSize = 10;
            hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
        }
    }
}
