using UnityEngine;

public class TestArenaPowerSocket : MonoBehaviour
{
    public RigidboyPlayerController player;
    public Door doorComponent;
    public Light indicator;

    bool open;

    void Update()
    {
        if (player == null) return;

        LaunchHand hand = player.conductivelaunch;

        if (hand != null && hand.hitOBJ == gameObject && !open)
        {
            open = true;
            if (indicator != null) indicator.enabled = true;
            if (doorComponent != null) doorComponent.ToggleDoor();
        }
    }
}
