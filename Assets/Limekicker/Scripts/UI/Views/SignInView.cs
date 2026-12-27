using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Boot screen UI with the sign-in status and a retry control that shows only after a failure.
/// </summary>
public class SignInView : MonoBehaviour
{
    private const string ProgressMessage = "Signing in...";
    private const string FailureMessage = "Could not sign in. Check your internet connection and try again.";

    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Button retryButton;

    public event Action OnRetryClicked;

    private void Awake()
    {
        retryButton.onClick.AddListener(() => OnRetryClicked?.Invoke());
    }

    public void ShowProgress()
    {
        statusText.text = ProgressMessage;
        retryButton.gameObject.SetActive(false);
    }

    public void ShowFailure()
    {
        statusText.text = FailureMessage;
        retryButton.gameObject.SetActive(true);
    }

    private void OnDestroy()
    {
        retryButton.onClick.RemoveAllListeners();
    }
}
