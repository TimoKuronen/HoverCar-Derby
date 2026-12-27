using Unity.Services.Authentication;
using UnityEngine;

/// <summary>
/// The local player's stored name and the identity sent to a host.
/// </summary>
public class LocalPlayerProfile
{
    private const string PlayerNameKey = "PlayerName";
    private const string DefaultName = "Player";

    public string Name
    {
        get
        {
            string storedName = PlayerPrefs.GetString(PlayerNameKey, string.Empty);
            return string.IsNullOrEmpty(storedName) ? DefaultName : storedName;
        }
    }

    /// <summary>Requires a signed-in player, since the auth id comes from the authentication service.</summary>
    public UserData CreateUserData()
    {
        return new UserData
        {
            userName = Name,
            userAuthId = AuthenticationService.Instance.PlayerId
        };
    }
}
