using UnityEngine;

// Bolum ilerleme tetikleyicisi (orn. bakim tunelini gecince).
public class DunkyStageTrigger : MonoBehaviour
{
    public DunkyGameFlow flow;

    bool fired;

    void OnTriggerEnter(Collider other)
    {
        if (fired) return;
        if (other == null) return;
        if (!other.CompareTag("Player")) return;

        fired = true;

        if (flow != null) flow.Advance();
    }
}
