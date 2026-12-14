using UnityEngine;

// P2: agir kutu bu plakaya cekilince kirilir ve sonraki odanin kapisi acilir.
// Plaka sadece belirli agirligin uzerindeki nesneleri kabul eder.
public class DunkyWeightPlate : MonoBehaviour
{
    public DunkyGameFlow flow;

    public float requiredMass = 8f;
    public Transform snapPoint;

    public Renderer indicator;
    public Material activeMaterial;

    public AudioSource audio;
    public AudioClip pressSfx;

    bool activated;

    void OnTriggerEnter(Collider other)
    {
        Check(other);
    }

    void OnTriggerStay(Collider other)
    {
        if (!activated) Check(other);
    }

    void Check(Collider other)
    {
        if (activated) return;
        if (other == null) return;

        Rigidbody rb = other.GetComponent<Rigidbody>();
        if (rb == null) return;
        if (rb.mass < requiredMass) return;

        Activate(rb);
    }

    void Activate(Rigidbody rb)
    {
        activated = true;

        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        if (snapPoint != null)
        {
            rb.transform.position = snapPoint.position;
            rb.transform.rotation = snapPoint.rotation;
        }

        Collider col = rb.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (indicator != null && activeMaterial != null)
        {
            indicator.sharedMaterial = activeMaterial;
        }

        if (audio != null && pressSfx != null) audio.PlayOneShot(pressSfx, 1f);

        if (flow != null) flow.Advance();
    }
}
