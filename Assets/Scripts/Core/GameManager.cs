using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Level Data")]
    public LevelConfig levelConfig;

    void Awake()
    {
        // Singleton so any script can access GameManager.Instance.levelConfig
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }
}
