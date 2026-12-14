using UnityEngine;

[RequireComponent(typeof(PowerActivator))]
public class DetectGear : MonoBehaviour
{
    public GameObject gearToDetect;
    public GameObject gearVisual;

    private bool complete = false;
    private PowerActivator powerActivator;

    void Awake()
    {
        powerActivator = GetComponent<PowerActivator>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (complete)
            return;


        LaunchHand hand = other.GetComponent<LaunchHand>();
        if (hand != null)
        {
            GameObject held = hand.carriedObject != null ? hand.carriedObject : hand.battery;
            if (held != null && held.TryGetComponent<gear>(out _))
            {
                hand.DropBattery();

            }

        }

        if (other.gameObject == gearToDetect)
        {
            Destroy(gearToDetect);

            if (gearVisual != null)
                gearVisual.SetActive(true);

            complete = true;

            if (powerActivator != null)
                powerActivator.Activate();
        }
    }
}