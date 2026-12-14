using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Kacis: oyuncu asansor kabinine girince kabin yukselir ve bolum biter.
public class DunkyEscapeLift : MonoBehaviour
{
    public RigidboyPlayerController player;
    public DunkyGameFlow flow;

    public Transform liftPlatform;
    public float riseHeight = 5f;
    public float riseSeconds = 3.5f;

    public AudioSource audio;
    public AudioClip dingSfx;

    [Tooltip("Bitis ekranindaki dugmenin yukleyecegi sahne.")]
    public string menuSceneName = "Menu";

    bool riding;
    bool finished;

    void Start()
    {
        if (player == null) player = FindFirstObjectByType<RigidboyPlayerController>(FindObjectsInactive.Include);
    }

    void OnTriggerEnter(Collider other)
    {
        if (riding) return;
        if (other == null) return;
        if (!other.CompareTag("Player")) return;

        StartRide();
    }

    void StartRide()
    {
        riding = true;

        if (audio != null && dingSfx != null) audio.PlayOneShot(dingSfx, 1f);

        if (player != null && liftPlatform != null)
        {
            player.transform.SetParent(liftPlatform, true);
        }

        StartCoroutine(Rise());
    }

    IEnumerator Rise()
    {
        if (liftPlatform == null)
        {
            Finish();
            yield break;
        }

        Vector3 from = liftPlatform.position;
        Vector3 to = from + Vector3.up * riseHeight;

        float elapsed = 0f;

        while (elapsed < riseSeconds)
        {
            elapsed += Time.deltaTime;
            liftPlatform.position = Vector3.Lerp(from, to, Mathf.Clamp01(elapsed / riseSeconds));
            yield return null;
        }

        liftPlatform.position = to;

        Finish();
    }

    void Finish()
    {
        finished = true;

        if (flow != null) flow.CompleteChapter();
    }

    void OnGUI()
    {
        if (!finished) return;

        float width = 460f;
        float height = 150f;
        Rect rect = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUI.Box(rect, "");

        GUIStyle title = new GUIStyle(GUI.skin.label);
        title.fontSize = 22;
        title.fontStyle = FontStyle.Bold;
        title.alignment = TextAnchor.MiddleCenter;
        title.normal.textColor = new Color(1f, 0.85f, 0.25f);

        GUIStyle body = new GUIStyle(GUI.skin.label);
        body.fontSize = 13;
        body.alignment = TextAnchor.MiddleCenter;

        GUI.Label(new Rect(rect.x, rect.y + 18f, rect.width, 34f), "BOLUM TAMAMLANDI", title);
        GUI.Label(new Rect(rect.x, rect.y + 56f, rect.width, 24f), "Aşk Fabrikası'ndan kactin!", body);

        if (GUI.Button(new Rect(rect.x + 130f, rect.y + 92f, 200f, 38f), "Menuye don"))
        {
            if (!string.IsNullOrEmpty(menuSceneName)) SceneManager.LoadScene(menuSceneName);
        }
    }
}
