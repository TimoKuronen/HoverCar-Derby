using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// Plays collision and collectible sounds for the local player car.
/// </summary>
public class PlayerAudioPlayer : NetworkBehaviour
{
    [Header("Collision Audio Cues")]
    [SerializeField] private AudioCue lightCollisionCue;
    [SerializeField] private AudioCue mediumCollisionCue;
    [SerializeField] private AudioCue heavyCollisionCue;

    [Header("Collectible Audio Cues")]
    [SerializeField] private AudioCue collectibleCollectedCue;

    [Header("Collision Settings")]
    [SerializeField] private float minCollisionVelocity = 3f;
    [SerializeField] private float mediumCollisionThreshold = 8f;
    [SerializeField] private float heavyCollisionThreshold = 15f;
    [SerializeField] private float collisionCooldown = 0.2f;

    [Header("References")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private ServerPhysicsCollisionHandler collisionHandler;

    private IAudioService audioService;
    private EventBinding<CollectibleCollectedEvent> collectibleEventBinding;
    private float lastCollisionSoundTime;

    [Inject]
    public void Construct(IAudioService audioService)
    {
        this.audioService = audioService;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsLocalPlayer)
        {
            collectibleEventBinding = new EventBinding<CollectibleCollectedEvent>(OnCollectibleCollected);
            EventBus<CollectibleCollectedEvent>.Register(collectibleEventBinding);
            collisionHandler.OnContact += HandleContact;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (collectibleEventBinding != null)
        {
            EventBus<CollectibleCollectedEvent>.Unregister(collectibleEventBinding);
        }

        collisionHandler.OnContact -= HandleContact;

        base.OnNetworkDespawn();
    }

    private void HandleContact(Collision collision)
    {
        if (Time.time - lastCollisionSoundTime < collisionCooldown)
            return;

        float relativeVelocity = collision.relativeVelocity.magnitude;

        if (relativeVelocity < minCollisionVelocity)
            return;

        CollisionIntensity intensity = GetCollisionIntensity(relativeVelocity);
        PlayCollisionSound(intensity);
        
        lastCollisionSoundTime = Time.time;
    }

    private CollisionIntensity GetCollisionIntensity(float relativeVelocity)
    {
        if (relativeVelocity >= heavyCollisionThreshold)
            return CollisionIntensity.Heavy;
        
        if (relativeVelocity >= mediumCollisionThreshold)
            return CollisionIntensity.Medium;
        
        return CollisionIntensity.Light;
    }

    private void PlayCollisionSound(CollisionIntensity intensity)
    {
        AudioCue cueToPlay = GetCollisionCue(intensity);
        
        if (cueToPlay != null)
        {
            audioService.Play(cueToPlay, audioSource);
        }
    }

    private AudioCue GetCollisionCue(CollisionIntensity intensity)
    {
        return intensity switch
        {
            CollisionIntensity.Light => lightCollisionCue,
            CollisionIntensity.Medium => mediumCollisionCue,
            CollisionIntensity.Heavy => heavyCollisionCue,
            _ => null
        };
    }

    private void OnCollectibleCollected(CollectibleCollectedEvent collectibleEvent)
    {
        if (collectibleEvent.CollectorNetworkObjectId != NetworkObjectId)
            return;

        if (collectibleCollectedCue != null)
        {
            audioService.Play(collectibleCollectedCue, audioSource);
        }
    }
}

/// <summary>
/// Buckets collision impact strength for choosing collision sounds.
/// </summary>
public enum CollisionIntensity
{
    Light,
    Medium,
    Heavy
}
