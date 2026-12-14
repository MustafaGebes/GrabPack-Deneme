using UnityEngine;

// Bolum kapisi: akis bu asamaya geldiginde kilidi acilir ve kapi acilir.
public class DunkyStageGate : MonoBehaviour
{
    public Door door;

    [Tooltip("Bu asamaya gelince kapi acilir (1 = ilk bulmaca sonrasi).")]
    public int unlockAtStage = 1;

    bool opened;

    void Awake()
    {
        if (door != null) door.Locked = true;
    }

    public void Open()
    {
        if (opened) return;
        opened = true;

        if (door == null) return;

        door.Locked = false;
        door.ToggleDoor();
    }

    // Oyuncu E tusuyle kapiyi kapatirsa bolum kilitlenmesin: kapi tekrar acilir
    void Update()
    {
        if (!opened) return;
        if (door == null) return;
        if (door.isOpen) return;

        door.ToggleDoor();
    }
}
