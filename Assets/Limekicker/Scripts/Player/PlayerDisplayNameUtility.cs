using Unity.Collections;

/// <summary>
/// Player display names, with a join-order name for players who have not chosen one.
/// </summary>
public static class PlayerDisplayNameUtility
{
    public static FixedString32Bytes BuildDisplayName(string userName, int joinOrderOneBased)
    {
        return ShouldUseJoinOrderName(userName)
            ? new FixedString32Bytes($"Player {joinOrderOneBased}")
            : new FixedString32Bytes(userName);
    }

    private static bool ShouldUseJoinOrderName(string userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
            return true;

        return userName == "Player"
            || userName == "!!Missing Name!!"
            || userName == "Unknown"
            || userName == "Server";
    }
}
