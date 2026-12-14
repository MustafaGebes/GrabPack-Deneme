using UnityEngine;

public class TestArenaLaunchPad : MonoBehaviour
{
    public RigidboyPlayerController player;
    public float launchForce = 30f;
    public float cooldown = 1.5f;
    public Light indicator;

    float nextLaunchTime;

    void Update()
    {
        if (player == null) return;

        LaunchHand hand = FindRocketHand();
        if (hand == null) return;

        if (!IsPad(hand.hitOBJ)) return;
        if (Time.time < nextLaunchTime) return;

        nextLaunchTime = Time.time + cooldown;

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            rb.AddForce(Vector3.up * launchForce, ForceMode.Impulse);
        }

        if (indicator != null)
        {
            indicator.enabled = true;
            indicator.intensity = 8f;
        }

        hand.return1();
    }

    bool IsPad(GameObject hit)
    {
        if (hit == null) return false;
        return hit == gameObject || hit.transform.IsChildOf(transform);
    }

    void LateUpdate()
    {
        if (indicator != null && indicator.intensity > 0.5f)
            indicator.intensity = Mathf.MoveTowards(indicator.intensity, 0f, Time.deltaTime * 4f);
    }

    LaunchHand FindRocketHand()
    {
        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand != null && hand.isRocketHand) return hand;
        }

        if (player.purplelauncher != null) return player.purplelauncher;

        return null;
    }
}
