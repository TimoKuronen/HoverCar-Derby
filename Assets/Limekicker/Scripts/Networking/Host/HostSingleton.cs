using UnityEngine;

/// <summary>
/// Scene-independent access point to the host game manager, which the bootstrap container owns.
/// </summary>
public class HostSingleton : MonoBehaviour
{
    private static HostSingleton instance;

    public HostGameManager GameManager { get; private set; }

    public static HostSingleton Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<HostSingleton>();
                if (instance == null)
                {
                    Debug.LogError("HostSingleton instance not found in the scene.");
                }
            }
            return instance;
        }
    }
    void Start()
    {
        DontDestroyOnLoad(gameObject);
    }

    public void Initialize(HostGameManager gameManager)
    {
        GameManager = gameManager;
    }
}
