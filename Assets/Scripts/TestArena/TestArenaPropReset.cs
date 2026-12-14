using System.Collections.Generic;
using UnityEngine;

public class TestArenaPropReset : MonoBehaviour
{
    public string propTag = "Grab-able";

    class PropState
    {
        public Transform target;
        public Vector3 position;
        public Quaternion rotation;
    }

    List<PropState> props = new List<PropState>();

    void Start()
    {
        Capture();
    }

    void Capture()
    {
        props.Clear();

        GameObject[] tagged = GameObject.FindGameObjectsWithTag(propTag);

        foreach (GameObject go in tagged)
        {
            if (go == null) continue;
            if (go.GetComponent<Rigidbody>() == null) continue;
            if (go.transform.IsChildOf(transform)) continue;

            props.Add(new PropState
            {
                target = go.transform,
                position = go.transform.position,
                rotation = go.transform.rotation
            });
        }
    }

    public void ResetProps()
    {
        if (props.Count == 0) Capture();

        foreach (PropState state in props)
        {
            if (state.target == null) continue;

            // Elde tutulan nesne elden birakilir
            foreach (LaunchHand hand in Object.FindObjectsByType<LaunchHand>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (hand != null && hand.handTransform == state.target.parent)
                {
                    state.target.SetParent(null, true);
                    hand.carriedObject = null;
                    hand.battery = null;
                    hand.holdingbattery = false;
                    break;
                }
            }

            Rigidbody rb = state.target.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            state.target.SetPositionAndRotation(state.position, state.rotation);

            if (rb != null)
            {
                rb.isKinematic = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }
}
