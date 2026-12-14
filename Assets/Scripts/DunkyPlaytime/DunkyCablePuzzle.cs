using UnityEngine;

// P5: Kablo uclari panodaki yuvalara baglanir. Her uclu oyuncu eliyle
// (kirmizi el) tutup panoya kadar surukleyip birakabilir.
public class DunkyCablePuzzle : MonoBehaviour
{
    public DunkyGameFlow flow;

    [Tooltip("Panodaki yuvalar (her biri kablo ucunun oturacagi nokta).")]
    public Transform[] sockets;

    [Tooltip("Suruklenebilir kablo uclari.")]
    public GameObject[] cableEnds;

    [Tooltip("Her yuva icin gosterge (panel parcasinin renderer'i).")]
    public Renderer[] indicators;

    public Material connectedMaterial;

    public AudioSource audio;
    public AudioClip connectSfx;

    public float snapDistance = 1.5f;

    bool[] socketFilled;
    bool[] endConnected;

    int connected;

    void Start()
    {
        socketFilled = new bool[sockets != null ? sockets.Length : 0];
        endConnected = new bool[cableEnds != null ? cableEnds.Length : 0];
    }

    void Update()
    {
        if (sockets == null || cableEnds == null) return;
        if (connected >= sockets.Length) return;

        for (int i = 0; i < cableEnds.Length; i++)
        {
            if (cableEnds[i] == null) continue;
            if (endConnected[i]) continue;

            // Elde tutuluyorsa birakilmadi demektir
            if (IsHeldByHand(cableEnds[i])) continue;

            for (int s = 0; s < sockets.Length; s++)
            {
                if (socketFilled[s]) continue;
                if (sockets[s] == null) continue;

                if (Vector3.Distance(cableEnds[i].transform.position, sockets[s].position) <= snapDistance)
                {
                    Connect(i, s);
                    break;
                }
            }
        }
    }

    bool IsHeldByHand(GameObject target)
    {
        if (player == null) return false;

        foreach (LaunchHand hand in player.allLaunchHands)
        {
            if (hand == null) continue;
            if (hand.hitOBJ == null) continue;

            if (hand.hitOBJ == target || hand.hitOBJ.transform.IsChildOf(target.transform))
            {
                return true;
            }
        }

        return false;
    }

    RigidboyPlayerController player;

    void Awake()
    {
        player = FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
    }

    void Connect(int endIndex, int socketIndex)
    {
        GameObject end = cableEnds[endIndex];
        Transform socket = sockets[socketIndex];

        Rigidbody rb = end.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        Collider col = end.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        end.transform.SetParent(socket, true);
        end.transform.position = socket.position;
        end.transform.rotation = socket.rotation;

        socketFilled[socketIndex] = true;
        endConnected[endIndex] = true;
        connected++;

        if (indicators != null && socketIndex < indicators.Length && indicators[socketIndex] != null && connectedMaterial != null)
        {
            indicators[socketIndex].sharedMaterial = connectedMaterial;
        }

        if (audio != null && connectSfx != null) audio.PlayOneShot(connectSfx, 1f);

        if (connected >= sockets.Length && flow != null)
        {
            flow.Advance();
        }
    }
}
