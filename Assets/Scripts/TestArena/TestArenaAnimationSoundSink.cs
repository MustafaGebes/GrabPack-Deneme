using UnityEngine;

// BetterHandSwitch animasyonunun PlaySound/StopSounds olaylarının alıcısı.
// Orijinal projede playRandomSounds bileşeni bu sahneye hiç bağlanmadığı için
// el değiştirirken konsola hata düşüyordu.
public class TestArenaAnimationSoundSink : MonoBehaviour
{
    public AudioClip switchClip;
    public AudioSource audiosource;

    void Awake()
    {
        if (audiosource == null) audiosource = gameObject.AddComponent<AudioSource>();
        audiosource.playOnAwake = false;
        audiosource.spatialBlend = 0f;
    }

    public void PlaySound()
    {
        if (switchClip != null && audiosource != null) audiosource.PlayOneShot(switchClip);
    }

    public void StopSounds()
    {
        if (audiosource != null) audiosource.Stop();
    }
}
