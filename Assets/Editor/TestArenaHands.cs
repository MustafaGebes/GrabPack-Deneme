using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Test arenasindaki el ayarlari:
//  - cekme gucu tum ellerde ayni (Poppy tarfi yavas ve surekli cekme)
//  - yesil el arenada yoktu, kirmizi elin rig'inden uretiliyor
//  - firlatma tablasinin ziplama kuvveti
public static class TestArenaHands
{
    // Orijinal oyunda 0.45, ama bu projede yercekimi -40 ve kutunun surtunmesi
    // 0.45 ile yenilemiyordu. 1.2 -> 2.4 m/sn, kutular oyuncuya geliyor.
    public const float PullSpeed = 1.2f;

    // Orijinal oyundaki yesil elin materyali
    const string GreenMaterialPath = "Assets/Materials/CustomMaterials/T_HandOriginalScrewed_Green_BC 3.mat";

    // Orijinal JumpPad prefabindaki jumpForce degeri
    public const float LaunchForce = 30f;

    public static void ApplyAll()
    {
        CreateGreenHand();
        SetPullSpeed();
        EnableHands();
        SetLaunchForce();
        SetDropImpulse();
    }

    // Birakma itkisi sifir: pil gibi esyalar birakilinca oyuncunun onune duser.
    public static void SetDropImpulse()
    {
        RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null) return;

        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand == null) continue;
            hand.dropImpulse = 0f;
        }
    }

    // Yesil el: kirmizi elin rig'i kopyalanir, materyal yesile cevrilir.
    // Kopyalanan ic referanslar (el, kablo, batarya yuvasi) Unity tarafindan
    // yeni kopyaya yonlendirilir; dis referanslar (oyuncu, ses, animasyon) ayni kalir.
    public static void CreateGreenHand()
    {
        RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null) return;

        Transform green = FindChild(player.transform, "Hand_Green");

        if (green == null)
        {
            Transform source = FindChild(player.transform, "Hand_Red");
            if (source == null) return;

            GameObject copy = Object.Instantiate(source.gameObject, source.parent);
            copy.name = "Hand_Green";
            copy.tag = "Player";
            copy.transform.localPosition = source.localPosition;
            copy.transform.localRotation = source.localRotation;
            copy.transform.localScale = source.localScale;

            Material greenMaterial = AssetDatabase.LoadAssetAtPath<Material>(GreenMaterialPath);
            if (greenMaterial != null)
            {
                foreach (SkinnedMeshRenderer smr in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.sharedMaterial = greenMaterial;
                }
            }

            green = copy.transform;
        }

        GameObject greenGo = green.gameObject;
        LaunchHand greenLaunch = greenGo.GetComponent<LaunchHand>();
        if (greenLaunch == null) return;

        greenGo.SetActive(false);

        player.GreenHand = greenGo;
        player.greenlaunch = greenLaunch;

        if (player.allLaunchHands == null) player.allLaunchHands = new List<LaunchHand>();
        if (!player.allLaunchHands.Contains(greenLaunch)) player.allLaunchHands.Add(greenLaunch);

        CableManager manager = null;
        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand != null && hand.cableManager != null)
            {
                manager = hand.cableManager;
                break;
            }
        }

        CablePhysics cable = greenGo.GetComponentInChildren<CablePhysics>(true);
        if (manager != null && cable != null && !manager.cables.Contains(cable))
        {
            manager.cables.Add(cable);
        }
    }

    // Baski ve manyetik el kendi mekanigini kullaniyor, onlarin cekme gucu degismez.
    public static void SetPullSpeed()
    {
        RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null) return;

        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand == null) continue;
            if (hand.isPressureHand) continue;
            if (hand.isMagnetHand) continue;

            hand.pullSpeed = PullSpeed;
        }
    }

    // Test alaninda elektrik (iletken) ve yesil el de kullanilabilir.
    public static void EnableHands()
    {
        RigidboyPlayerController player = Object.FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
        if (player == null || player.handmanager == null) return;

        player.handmanager.hasConductiveHand = true;
        player.handmanager.hasGreenHand = true;
    }

    public static void SetLaunchForce()
    {
        foreach (TestArenaLaunchPad pad in Object.FindObjectsByType<TestArenaLaunchPad>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (pad == null) continue;
            pad.launchForce = LaunchForce;
        }
    }

    static Transform FindChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child == null) continue;
            if (child.name == name) return child;

            Transform found = FindChild(child, name);
            if (found != null) return found;
        }

        return null;
    }
}
