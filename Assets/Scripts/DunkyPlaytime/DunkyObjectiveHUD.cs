using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Bolum HUD'u. TestArena HUD'undan bagimsizdir; IMGUI ile cizilir
// (UI prefab kurmaya gerek kalmaz).
public class DunkyObjectiveHUD : MonoBehaviour
{
    public DunkyGameFlow flow;

    public KeyCode resetKey = KeyCode.R;
    public KeyCode helpKey = KeyCode.H;
    public KeyCode restartKey = KeyCode.T;

    string objective = "";
    int stage;

    bool helpVisible;
    GUIStyle titleStyle;
    GUIStyle bodyStyle;
    GUIStyle hintStyle;
    GUIStyle panelStyle;

    class PropState
    {
        public Transform target;
        public Vector3 position;
        public Quaternion rotation;
    }

    readonly List<PropState> props = new List<PropState>();

    void Start()
    {
        if (flow == null) flow = FindFirstObjectByType<DunkyGameFlow>(FindObjectsInactive.Include);
        CaptureProps();
    }

    public void SetObjective(string text, int stageIndex)
    {
        objective = text;
        stage = stageIndex;
    }

    void Update()
    {
        if (Input.GetKeyDown(helpKey)) helpVisible = !helpVisible;

        if (Input.GetKeyDown(resetKey)) ResetProps();

        if (Input.GetKeyDown(restartKey)) RestartScene();
    }

    void OnGUI()
    {
        EnsureStyles();

        // Hedef paneli (sag ust)
        GUILayout.BeginArea(new Rect(Screen.width - 430f, 10f, 420f, 70f), panelStyle);
        GUILayout.Label("HEDEF " + (stage + 1) + "/8", titleStyle);
        GUILayout.Label(objective, bodyStyle);
        GUILayout.EndArea();

        if (helpVisible)
        {
            GUILayout.BeginArea(new Rect(10f, 10f, 430f, 330f), panelStyle);
            GUILayout.Label("DUNKY PLAYTIME - BOLUM 1", titleStyle);
            GUILayout.Label("WASD hareket   Shift kos   Space zipla", bodyStyle);
            GUILayout.Label("Sol tus sol el   Sag tus sag el", bodyStyle);
            GUILayout.Label("1 kirmizi el   2 mor el   4 iletken el", bodyStyle);
            GUILayout.Label("Tekerlek ile el degistir", bodyStyle);
            GUILayout.Label("E nesne al / tusa bas", bodyStyle);
            GUILayout.Label("R nesneleri sifirla   H panel   T bolumu yeniden baslat", bodyStyle);
            GUILayout.EndArea();
        }
        else
        {
            GUI.Label(new Rect(10f, Screen.height - 24f, 260f, 20f), "H yardim paneli", hintStyle);
        }
    }

    void EnsureStyles()
    {
        if (GUI.skin == null) return;

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 14;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = new Color(1f, 0.85f, 0.25f);
        }

        if (bodyStyle == null)
        {
            bodyStyle = new GUIStyle(GUI.skin.label);
            bodyStyle.fontSize = 12;
            bodyStyle.normal.textColor = Color.white;
            bodyStyle.wordWrap = true;
        }

        if (hintStyle == null)
        {
            hintStyle = new GUIStyle(GUI.skin.label);
            hintStyle.fontSize = 10;
            hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
        }

        if (panelStyle == null)
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.55f));
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;

            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = texture;
        }
    }

    // ------------------------------------------------------------- nesne sifirlama

    void CaptureProps()
    {
        props.Clear();

        GameObject[] tagged = GameObject.FindGameObjectsWithTag("Grab-able");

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
        if (props.Count == 0) CaptureProps();

        foreach (PropState state in props)
        {
            if (state.target == null) continue;

            // Elde tutulan nesneyi elden birak
            foreach (LaunchHand hand in Object.FindObjectsByType<LaunchHand>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (hand == null) continue;
                if (hand.handTransform != state.target.parent) continue;

                state.target.SetParent(null, true);
                hand.carriedObject = null;
                hand.battery = null;
                hand.holdingbattery = false;
                break;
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

    void RestartScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
