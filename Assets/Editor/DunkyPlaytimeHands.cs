using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// DunkyPlaytime bolumunun el ayarlari.
// Oyuncu bolumun basinda elleri kapali baslar; GrabPack alininca acilir.
public static class DunkyPlaytimeHands
{
    // Orijinal oyunda 0.45 idi; bu projede yercekimi -40 oldugu icin
    // kutular oyuncuya gelmiyordu. 1.2 -> 2.4 m/sn.
    public const float PullSpeed = 1.2f;

    // Orijinal JumpPad prefabindaki jumpForce degeri
    public const float LaunchForce = 30f;

    public static void ApplyAll()
    {
        RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null)
        {
            Debug.LogError("[Dunky] Oyuncu bulunamadi, el ayarlari uygulanamadi.");
            return;
        }

        HandManager manager = player.handmanager;
        if (manager != null)
        {
            // Oyuncu GrabPack'i bulmali: eller kapali baslar
            manager.hasGrabPack = false;
            manager.hasRedHand = false;
            manager.hasBlueHand = false;
            manager.hasPurpleHand = false;
            manager.hasPressureHand = false;
            manager.hasConductiveHand = false;
            manager.hasMagnetHand = false;
            manager.hasFireHand = false;
            manager.hasGreenHand = false;
            manager.grabpackversion = "none";

            if (manager.grabpack == null)
            {
                GameObject pack = GameObject.Find("GrabPackManager");
                if (pack != null) manager.grabpack = pack;
            }
        }

        List<LaunchHand> hands = new List<LaunchHand>(player.GetComponentsInChildren<LaunchHand>(true));
        player.allLaunchHands = hands;

        LaunchHand fallback = hands.Count > 0 ? hands[0] : null;

        // Yoksa bos el yer tutucusu olusturulur; oyuncu Start()'i NRE verir
        if (player.MagnetHand == null) player.MagnetHand = CreateEmptyHand("Bos_El_Manyetik");
        if (player.FireHand == null) player.FireHand = CreateEmptyHand("Bos_El_Ates");
        if (player.GreenHand == null) player.GreenHand = CreateEmptyHand("Bos_El_Yesil");
        if (player.FlareHand == null) player.FlareHand = CreateEmptyHand("Bos_El_Basinc");
        if (player.BlueHand == null) player.BlueHand = CreateEmptyHand("Bos_El_Mavi");

        if (player.magnetlaunch == null) player.magnetlaunch = fallback;
        if (player.greenlaunch == null) player.greenlaunch = fallback;

        if (player.magnetcable == null && player.redcable != null) player.magnetcable = player.redcable;
        if (player.greencable == null && player.redcable != null) player.greencable = player.redcable;

        foreach (LaunchHand hand in hands)
        {
            if (hand == null) continue;

            // Birakma itkisi sifir: esyalar oyuncunun onune duser
            hand.dropImpulse = 0f;

            if (hand.isPressureHand) continue;
            if (hand.isMagnetHand) continue;

            hand.pullSpeed = PullSpeed;
        }
    }

    static GameObject CreateEmptyHand(string name)
    {
        GameObject go = new GameObject(name);
        go.SetActive(false);
        return go;
    }
}
