using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

/// <summary>
/// Unity Services anonymous sign-in with retry and per-virtual-player profile isolation.
/// </summary>
public static class AuthenticatorHandler
{
    public static AuthenticatorState AuthenticatorState { get; private set; } = AuthenticatorState.NotAuthenticated;

    /// <summary>Performs anonymous authentication with Unity Services. Retries up to maxTries times.</summary>
    public static async Task<AuthenticatorState> DoAuthentication(int maxTries = 2)
    {
        if (AuthenticatorState == AuthenticatorState.Authenticated)
        {
            return AuthenticatorState;
        }

        if (AuthenticatorState == AuthenticatorState.Authenticating)
        {
            Debug.Log("Already authenticating, waiting for result...");
            await Authenticating();
            return AuthenticatorState;
        }

        AuthenticatorState = AuthenticatorState.Authenticating;

        ApplyVirtualPlayerProfileIfNeeded();

        await SignInAnonymouslyAsync(maxTries);

        return AuthenticatorState;
    }

    /// <summary>
    /// Multiplayer Play Mode virtual players share the main editor's Company/Product identity and with it
    /// Unity Authentication's cached anonymous session; a per-player profile gives each its own identity.
    /// </summary>
    private static void ApplyVirtualPlayerProfileIfNeeded()
    {
        if (!DevPlayerIdentity.IsVirtualPlayer)
        {
            return;
        }

        try
        {
            AuthenticationService.Instance.SwitchProfile(DevPlayerIdentity.GetAuthProfileName());
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[AuthenticatorHandler] Failed to switch virtual player auth profile: {e.Message}");
        }
    }

    /// <summary>Waits for ongoing authentication to complete.</summary>
    private static async Task<AuthenticatorState> Authenticating()
    {
        while (AuthenticatorState == AuthenticatorState.Authenticating || AuthenticatorState == AuthenticatorState.NotAuthenticated)
        {
            await Task.Delay(200);
        }

        return AuthenticatorState;
    }

    /// <summary>Attempts anonymous sign-in with retry logic.</summary>
    private static async Task SignInAnonymouslyAsync(int maxTries)
    {
        SignInRetry.Outcome outcome = await SignInRetry.RunAsync(
            TrySignInAsync, ClassifyFailure, () => Task.Delay(1000), maxTries);

        AuthenticatorState = outcome switch
        {
            SignInRetry.Outcome.SignedIn => AuthenticatorState.Authenticated,
            SignInRetry.Outcome.TimedOut => AuthenticatorState.Timeout,
            _ => AuthenticatorState.Error
        };

        if (AuthenticatorState != AuthenticatorState.Authenticated)
            Debug.LogError($"Sign-in failed: {AuthenticatorState}.");
    }

    private static async Task<bool> TrySignInAsync()
    {
        await AuthenticationService.Instance.SignInAnonymouslyAsync();

        return AuthenticationService.Instance.IsSignedIn && AuthenticationService.Instance.IsAuthorized;
    }

    private static SignInRetry.Failure ClassifyFailure(Exception exception)
    {
        Debug.LogWarning($"[AuthenticatorHandler] Sign-in attempt failed: {exception.Message}");

        // AuthenticationException derives from RequestFailedException, so it is matched first.
        return exception switch
        {
            AuthenticationException => SignInRetry.Failure.Rejected,
            RequestFailedException { ErrorCode: CommonErrorCodes.Timeout } => SignInRetry.Failure.TimedOut,
            RequestFailedException => SignInRetry.Failure.Transient,
            _ => SignInRetry.Failure.Rejected
        };
    }
}

/// <summary>
/// Unity Authentication sign-in progress and outcome.
/// </summary>
public enum AuthenticatorState
{
    NotAuthenticated,
    Authenticating,
    Authenticated,
    Error,
    Timeout
}