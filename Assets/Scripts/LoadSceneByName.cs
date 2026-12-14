using UnityEngine;
using UnityEngine.SceneManagement;

// Sahne adina gore yukleme. Mevcut LoadScene scripti indeks bazlidir ve
// build sirasindaki indeks kaymasiyla kirilir; bu yeni buton onun yerine kullanilir.
public class LoadSceneByName : MonoBehaviour
{
    public string sceneName = "DunkyPlaytime";

    public void Load()
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        SceneManager.LoadScene(sceneName);
    }
}
