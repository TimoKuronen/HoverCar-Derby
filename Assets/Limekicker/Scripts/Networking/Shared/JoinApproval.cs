using System;
using System.Text;
using UnityEngine;

/// <summary>
/// Server-side rules for a join request: the payload must parse into a usable identity and
/// the auth id must not already belong to a connected player.
/// </summary>
public static class JoinApproval
{
    public const int MaxPayloadBytes = 1024;
    public const int MaxAuthIdLength = 64;
    public const int MaxNameBytes = 32;
    public const string FallbackName = "Player";

    public readonly struct Decision
    {
        public bool Approved { get; }
        public UserData User { get; }
        public string Reason { get; }

        private Decision(bool approved, UserData user, string reason)
        {
            Approved = approved;
            User = user;
            Reason = reason;
        }

        public static Decision Approve(UserData user) => new Decision(true, user, string.Empty);

        public static Decision Reject(string reason) => new Decision(false, null, reason);
    }

    /// <summary>
    /// Validates a client payload. The returned user carries a trimmed name that fits the replicated name field.
    /// </summary>
    public static Decision Evaluate(byte[] payload, Func<string, bool> isAuthIdInUse)
    {
        if (payload == null || payload.Length == 0)
            return Decision.Reject("Missing join data.");

        if (payload.Length > MaxPayloadBytes)
            return Decision.Reject("Join data too large.");

        UserData parsed;
        try
        {
            parsed = JsonUtility.FromJson<UserData>(Encoding.UTF8.GetString(payload));
        }
        catch (ArgumentException)
        {
            return Decision.Reject("Invalid join data.");
        }

        if (parsed == null)
            return Decision.Reject("Invalid join data.");

        string authId = parsed.userAuthId?.Trim();
        if (string.IsNullOrEmpty(authId) || authId.Length > MaxAuthIdLength)
            return Decision.Reject("Invalid player id.");

        if (isAuthIdInUse(authId))
            return Decision.Reject("Player already connected.");

        return Decision.Approve(new UserData
        {
            userName = CleanName(parsed.userName),
            userAuthId = authId
        });
    }

    private static string CleanName(string name)
    {
        string trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return FallbackName;

        while (trimmed.Length > 0 && Encoding.UTF8.GetByteCount(trimmed) > MaxNameBytes)
            trimmed = trimmed.Substring(0, trimmed.Length - 1);

        trimmed = trimmed.Trim();
        return trimmed.Length == 0 ? FallbackName : trimmed;
    }
}
