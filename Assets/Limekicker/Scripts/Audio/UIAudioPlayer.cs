using UnityEngine;
using VContainer;

/// <summary>
/// Plays countdown and go sounds when the match countdown changes.
/// </summary>
public class UIAudioPlayer : MonoBehaviour
{
    [Header("Countdown Audio Cues")]
    [SerializeField] private AudioCue countdownCue;
    [SerializeField] private AudioCue countdownGoCue;

    [Header("Audio Source")]
    [SerializeField] private AudioSource audioSource;

    private IAudioService audioService;
    private MatchTimer matchTimer;

    [Inject]
    public void Construct(IAudioService audioService, IGameManager gameManager)
    {
        this.audioService = audioService;
        matchTimer = gameManager.MatchTimer;
    }

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
    }

    private void Start()
    {
        matchTimer.CountdownChanged += OnCountdownChanged;
    }

    private void OnDestroy()
    {
        if (matchTimer != null)
            matchTimer.CountdownChanged -= OnCountdownChanged;
    }

    private void OnCountdownChanged(int countdownNumber)
    {
        // Only play audio for valid countdown values (0-3)
        if (countdownNumber < 0 || countdownNumber > 3)
            return;

        AudioCue cueToPlay = GetAudioCueForCountdown(countdownNumber);
        
        if (cueToPlay != null && audioSource != null && audioService != null)
        {
            audioService.Play(cueToPlay, audioSource);
        }
    }

    private AudioCue GetAudioCueForCountdown(int countdownNumber)
    {
        return countdownNumber == 0 ? countdownGoCue : countdownCue;
    }
}
