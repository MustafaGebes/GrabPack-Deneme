using UnityEngine;

// P0: Oyuncu GrabPack'i bulur ve E tusu ile alir.
// Alininca eller acilir (kirmizi, mor, iletken) ve akis ilerler.
public class DunkyGrabPackPickup : MonoBehaviour
{
    public RigidboyPlayerController player;
    public HandManager handmanager;
    public DunkyGameFlow flow;

    public AudioSource audio;
    public AudioClip pickupSfx;

    public Light glow;
    public float interactRange = 3.2f;

    bool taken;

    void Update()
    {
        if (taken) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (!Physics.Raycast(ray, out RaycastHit hit, interactRange)) return;
        if (hit.transform != transform && !hit.transform.IsChildOf(transform)) return;

        Take();
    }

    void Take()
    {
        taken = true;

        if (audio != null && pickupSfx != null) audio.PlayOneShot(pickupSfx, 1f);
        if (glow != null) glow.enabled = false;

        gameObject.SetActive(false);

        if (handmanager != null)
        {
            handmanager.hasGrabPack = true;
            handmanager.hasRedHand = true;
            handmanager.hasPurpleHand = true;
            handmanager.hasConductiveHand = true;
        }

        if (player != null)
        {
            player.UpdateHandButtons();
            player.redhand();
        }

        if (flow != null) flow.Advance();
    }
}
