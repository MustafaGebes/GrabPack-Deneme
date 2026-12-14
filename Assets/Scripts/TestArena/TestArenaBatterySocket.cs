using UnityEngine;

public class TestArenaBatterySocket : MonoBehaviour
{
    public RigidboyPlayerController player;
    public Transform snapPoint;
    public Light indicator;
    public GameObject batteryTarget;
    public Door doorComponent;

    const float SnapRange = 3f;
    const float PlayerRange = 3.8f;

    bool inserted;

    void Update()
    {
        if (batteryTarget == null) return;

        Vector3 socketPosition = snapPoint != null ? snapPoint.position : transform.position;
        Vector3 batteryPosition = batteryTarget.transform.position;

        if (inserted)
        {
            // R ile sıfırlanırsa batarya yuvadan çıkar, tekrar takılabilir
            if (Vector3.Distance(batteryPosition, socketPosition) > 1.5f)
            {
                inserted = false;
                if (indicator != null) indicator.enabled = false;
                RestoreBattery();
            }
            return;
        }

        bool carried = IsCarried();

        if (Vector3.Distance(batteryPosition, socketPosition) <= SnapRange)
        {
            Insert();
            return;
        }

        // Oyunda yuvaya eliyle gelip bataryayı bırakma vardır
        if (carried && player != null && Vector3.Distance(player.transform.position, socketPosition) <= PlayerRange)
        {
            Insert();
            return;
        }

        if (!carried) RestoreBattery();
    }

    bool IsCarried()
    {
        if (player == null) return false;

        Transform parent = batteryTarget.transform.parent;
        if (parent == null) return false;

        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand != null && hand.handTransform == parent) return true;
        }

        return false;
    }

    void RestoreBattery()
    {
        Collider col = batteryTarget.GetComponent<Collider>();
        if (col != null && !col.enabled) col.enabled = true;

        Rigidbody rb = batteryTarget.GetComponent<Rigidbody>();
        if (rb != null && rb.isKinematic) rb.isKinematic = false;
    }

    void Insert()
    {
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

        Vector3 worldScale = batteryTarget.transform.lossyScale;

        Rigidbody rb = batteryTarget.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = true;
        }

        Collider col = batteryTarget.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (snapPoint != null)
        {
            batteryTarget.transform.SetParent(snapPoint, false);
            batteryTarget.transform.localPosition = Vector3.zero;
            batteryTarget.transform.localRotation = Quaternion.identity;

            Vector3 parentScale = snapPoint.lossyScale;
            batteryTarget.transform.localScale = new Vector3(
                worldScale.x / parentScale.x,
                worldScale.y / parentScale.y,
                worldScale.z / parentScale.z);
        }

        inserted = true;

        if (indicator != null) indicator.enabled = true;
        if (doorComponent != null) doorComponent.ToggleDoor();
    }
}
