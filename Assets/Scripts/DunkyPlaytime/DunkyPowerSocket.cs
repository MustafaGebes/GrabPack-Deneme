using UnityEngine;

// P1: Iletken el prizin uzerine takili tutulunca elektrik gelir.
// Fabrika isiklari yanar ve sonraki odanin kapisi acilir.
public class DunkyPowerSocket : MonoBehaviour
{
    public RigidboyPlayerController player;
    public DunkyGameFlow flow;

    public Renderer indicator;
    public Material poweredMaterial;

    public AudioSource audio;
    public AudioClip powerSfx;

    bool powered;

    void Update()
    {
        if (powered) return;
        if (player == null) return;

        LaunchHand hand = player.conductivelaunch;
        if (hand == null) return;
        if (hand.hitOBJ == null) return;

        if (hand.hitOBJ == gameObject || hand.hitOBJ.transform.IsChildOf(transform))
        {
            Power();
        }
    }

    void Power()
    {
        powered = true;

        if (audio != null && powerSfx != null) audio.PlayOneShot(powerSfx, 1f);

        if (indicator != null && poweredMaterial != null)
        {
            indicator.sharedMaterial = poweredMaterial;
        }

        if (flow != null)
        {
            flow.TurnPowerOn();
            flow.Advance();
        }
    }
}
