using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WebMenuController : MonoBehaviour
{
    void Start()
    {
        Button testButton = GameObject.Find("TestButton") != null
            ? GameObject.Find("TestButton").GetComponent<Button>()
            : null;
        if (testButton != null)
            testButton.onClick.AddListener(LoadTestScene);

        Button huggyButton = GameObject.Find("HuggyButton") != null
            ? GameObject.Find("HuggyButton").GetComponent<Button>()
            : null;
        if (huggyButton != null)
            huggyButton.onClick.AddListener(LoadAIDemo);
    }

    public void LoadTestScene()
    {
        SceneManager.LoadScene("TestScene");
    }

    public void LoadAIDemo()
    {
        SceneManager.LoadScene("AIDemo");
    }
}