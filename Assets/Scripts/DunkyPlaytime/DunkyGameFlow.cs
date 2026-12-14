using System.Collections.Generic;
using UnityEngine;

// Bolum akisi: butun bulmacalar bu scriptin uzerinden ilerler.
// Sahne kökünde tek bir ornek bulunur; her bulmaca kendi scripti bu ornegi uyarir.
public class DunkyGameFlow : MonoBehaviour
{
    public static DunkyGameFlow Instance;

    [Tooltip("Bolum basinda kilitli olan kapilar. Acilmasi gereken kapilar bu listeye girer.")]
    public List<Door> lockedDoors = new List<Door>();

    [Tooltip("Elektrik acildiginda yanacak isiklar (pasif baslarlar).")]
    public List<Light> powerLights = new List<Light>();

    [Tooltip("Asama kapilari. Akis asamasi unlockAtStage degerine ulasinca acilir.")]
    public List<DunkyStageGate> gates = new List<DunkyStageGate>();

    [Tooltip("Hedef yazisini gosteren HUD (bulunmazsa otomatik aranir).")]
    public DunkyObjectiveHUD hud;

    // 0: GrabPack (arsada), 1: fabrikaya gir, 2: elektrik, 3: kutu/plaka,
    // 4: pil, 5: tunel, 6: kablo, 7: kacis
    static readonly string[] Objectives =
    {
        "Fabrikanin onunu gez, GrabPack'i bul ve al",
        "Fabrikaya gir",
        "Guc panosunu bul, iletken eli prize tut ve elektrigi ac",
        "Uretim hattindaki agir kutuyu basinca plakasina cek",
        "Depodaki pili bul ve yuvaya sok",
        "Bakim tunelindeki salincagi tutup-gec",
        "Kablo uclarini panoya bagla",
        "Asansore bin ve fabrikadan kac"
    };

    int stage;
    bool chapterComplete;

    public int Stage => stage;
    public bool ChapterComplete => chapterComplete;

    public string CurrentObjective
    {
        get { return stage < Objectives.Length ? Objectives[stage] : ""; }
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (hud == null) hud = FindFirstObjectByType<DunkyObjectiveHUD>(FindObjectsInactive.Include);

        // Butun kapilar kilitli baslar, elektrik isiklari kapali baslar
        foreach (Door door in lockedDoors)
        {
            if (door == null) continue;
            door.Locked = true;
            door.isOpen = false;
        }

        foreach (Light light in powerLights)
        {
            if (light == null) continue;
            light.enabled = false;
        }

        RefreshHud();
    }

    // Bulmaca cozuldu: hedefi ilerlet ve gerekiyorsa kapilari ac
    public void Advance()
    {
        if (stage < Objectives.Length - 1) stage++;

        foreach (DunkyStageGate gate in gates)
        {
            if (gate == null) continue;
            if (gate.unlockAtStage <= stage) gate.Open();
        }

        RefreshHud();
    }

    // Kapinin kilidini ac ve kapiyi ac
    public void OpenDoor(Door door)
    {
        if (door == null) return;

        door.Locked = false;
        door.ToggleDoor();
    }

    // Elektrik panosundan sonra fabrika isiklari yanar
    public void TurnPowerOn()
    {
        foreach (Light light in powerLights)
        {
            if (light == null) continue;
            light.enabled = true;
        }
    }

    public void CompleteChapter()
    {
        chapterComplete = true;
        RefreshHud();
    }

    void RefreshHud()
    {
        if (hud == null) hud = FindFirstObjectByType<DunkyObjectiveHUD>(FindObjectsInactive.Include);
        if (hud == null) return;

        hud.SetObjective(CurrentObjective, stage);
    }
}
