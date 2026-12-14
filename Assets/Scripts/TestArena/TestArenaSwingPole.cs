using UnityEngine;

public class TestArenaSwingPole : MonoBehaviour
{
    public RigidboyPlayerController player;
    public float pullForce = 55f;
    public float verticalScale = 0.3f;
    public float maxRange = 14f;

    void Update()
    {
        if (player == null) return;

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb == null) return;

        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand == null) continue;
            if (!hand.IsHeld()) continue;
            if (!IsHitBy(hand)) continue;

            Vector3 dir = transform.position - rb.position;
            if (dir.magnitude > maxRange) continue;

            dir.y *= verticalScale;
            rb.AddForce(dir.normalized * pullForce, ForceMode.Force);
        }
    }

    bool IsHitBy(LaunchHand hand)
    {
        if (hand.hitOBJ == null) return false;
        if (hand.hitOBJ == gameObject) return true;
        return hand.hitOBJ.transform.IsChildOf(transform);
    }
}
