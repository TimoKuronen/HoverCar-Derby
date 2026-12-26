using UnityEngine;

/// <summary>
/// Scene-independent access point to the client game manager, which the bootstrap container owns.
/// </summary>
public class ClientSingleton : MonoBehaviour
{
    private static ClientSingleton instance;

    public ClientGameManager GameManager { get; private set; }

    public static ClientSingleton Instance
    {
        get
        {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<ClientSingleton>();
                }
            return instance;
        }
    }
    void Start()
    {
        DontDestroyOnLoad(gameObject);
    }

    public void Initialize(ClientGameManager gameManager)
    {
        GameManager = gameManager;
    }
}