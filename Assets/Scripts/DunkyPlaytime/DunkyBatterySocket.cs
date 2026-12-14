using UnityEngine;

// P3: Pil yuvaya sokulunca elektrikli kapi acilir.
// Oyuncu pili elle tasir (Battery katmani + CarryItem) ve yuvanin onune birakir.
public class DunkyBatterySocket : MonoBehaviour
{
    public RigidboyPlayerController player;
    public DunkyGameFlow flow;

    public Transform snapPoint;
    public GameObject batteryTarget;

    public Renderer indicator;
    public Material activeMaterial;

    public AudioSource audio;
    public AudioClip insertSfx;

    const float SnapRange = 2.6f;
    const float PlayerRange = 3.4f;

    bool inserted;

    void Update()
    {
        if (inserted) return;
        if (batteryTarget == null) return;

        Vector3 socketPosition = snapPoint != null ? snapPoint.position : transform.position;
        Vector3 batteryPosition = batteryTarget.transform.position;

        // Elle tasinirken yuvaya sokulmus sayilir
        bool carried = IsCarried();

        if (Vector3.Distance(batteryPosition, socketPosition) <= SnapRange)
        {
            if (carried || Vector3.Distance(batteryPosition, socketPosition) <= 1.2f)
            {
                Insert();
                return;
            }
        }

        if (carried && player != null && Vector3.Distance(player.transform.position, socketPosition) <= PlayerRange)
        {
            Insert();
        }
    }

    bool IsCarried()
    {
        if (player == null) return false;

        Transform parent = batteryTarget.transform.parent;
        if (parent == null) return false;

        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand == null) continue;
            if (hand.handTransform == parent) return true;
        }

        return false;
    }

    void Insert()
    {
        inserted = true;

        // Elden al
        if (player != null)
        {
            foreach (LaunchHand hand in player.allLaunchHands)
            {
                if (hand == null) continue;

                if (hand.battery == batteryTarget || hand.handTransform == batteryTarget.transform.parent)
                {
                    hand.battery = null;
                    if (hand.carriedObject == batteryTarget) hand.carriedObject = null;
                    hand.holdingbattery = false;
                    hand.return1();
                }
            }
        }

        Rigidbody rb = batteryTarget.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        Collider col = batteryTarget.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (snapPoint != null)
        {
            batteryTarget.transform.position = snapPoint.position;
            batteryTarget.transform.rotation = snapPoint.rotation;
        }

        if (indicator != null && activeMaterial != null)
        {
            indicator.sharedMaterial = activeMaterial;
        }

        if (audio != null && insertSfx != null) audio.PlayOneShot(insertSfx, 1f);

        if (flow != null) flow.Advance();
    }
}
