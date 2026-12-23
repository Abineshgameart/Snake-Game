using UnityEngine;

namespace SnakeGame
{
    /// <summary>
    /// Centralized sound effect playback. Uses one UI source, one subtle movement source and a
    /// small fixed pool of pooled SFX sources so events never allocate new AudioSources.
    /// Missing clips or sources are ignored safely.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField, Tooltip("Dedicated AudioSource for UI button clicks.")]
        private AudioSource uiSource;

        [SerializeField, Tooltip("Dedicated AudioSource for the subtle movement tick.")]
        private AudioSource movementSource;

        [SerializeField, Tooltip("Pool of AudioSources used for food, collision and game-over sounds.")]
        private AudioSource[] sfxSources;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip foodCollectClip;
        [SerializeField] private AudioClip moveClip;
        [SerializeField] private AudioClip wallCollisionClip;
        [SerializeField] private AudioClip selfCollisionClip;
        [SerializeField] private AudioClip gameOverClip;

        [Header("Volumes")]
        [SerializeField, Range(0f, 1f)] private float buttonClickVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float foodCollectVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float moveVolume = 0.12f;
        [SerializeField, Range(0f, 1f)] private float wallCollisionVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] private float selfCollisionVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] private float gameOverVolume = 0.85f;

        [Header("Overlap Protection")]
        [SerializeField, Tooltip("Minimum real-time seconds between movement tick sounds.")]
        [Min(0f)] private float moveSoundInterval = 0.09f;

        [SerializeField, Tooltip("Minimum real-time seconds between food collect sounds.")]
        [Min(0f)] private float foodSoundCooldown = 0.05f;

        [SerializeField, Tooltip("Minimum real-time seconds between collision impact sounds.")]
        [Min(0f)] private float collisionSoundCooldown = 0.1f;

        private int nextSfxIndex;
        private float lastMoveTime = -10f;
        private float lastFoodTime = -10f;
        private float lastCollisionTime = -10f;

        public void PlayButtonClick()
        {
            if (buttonClickClip == null || uiSource == null)
            {
                return;
            }

            // Restart the short click instead of layering rapid UI clicks on top of each other.
            uiSource.Stop();
            uiSource.PlayOneShot(buttonClickClip, Mathf.Clamp01(buttonClickVolume));
        }

        public void PlayMove()
        {
            if (moveClip == null || movementSource == null)
            {
                return;
            }

            if (movementSource.isPlaying || Time.unscaledTime - lastMoveTime < moveSoundInterval)
            {
                return;
            }

            lastMoveTime = Time.unscaledTime;
            movementSource.PlayOneShot(moveClip, Mathf.Clamp01(moveVolume));
        }

        public void PlayFoodCollected()
        {
            if (foodCollectClip == null || Time.unscaledTime - lastFoodTime < foodSoundCooldown)
            {
                return;
            }

            lastFoodTime = Time.unscaledTime;
            PlayOnPool(foodCollectClip, foodCollectVolume);
        }

        public void PlayWallCollision()
        {
            PlayCollision(wallCollisionClip, wallCollisionVolume);
        }

        public void PlaySelfCollision()
        {
            PlayCollision(selfCollisionClip, selfCollisionVolume);
        }

        public void PlayGameOver()
        {
            PlayOnPool(gameOverClip, gameOverVolume);
        }

        private void PlayCollision(AudioClip clip, float volume)
        {
            if (clip == null || Time.unscaledTime - lastCollisionTime < collisionSoundCooldown)
            {
                return;
            }

            lastCollisionTime = Time.unscaledTime;
            PlayOnPool(clip, volume);
        }

        private void PlayOnPool(AudioClip clip, float volume)
        {
            if (clip == null)
            {
                return;
            }

            AudioSource source = GetPooledSource();
            if (source == null)
            {
                return;
            }

            source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private AudioSource GetPooledSource()
        {
            if (sfxSources == null || sfxSources.Length == 0)
            {
                return null;
            }

            for (int i = 0; i < sfxSources.Length; i++)
            {
                int index = (nextSfxIndex + i) % sfxSources.Length;
                AudioSource candidate = sfxSources[index];
                if (candidate != null && !candidate.isPlaying)
                {
                    nextSfxIndex = (index + 1) % sfxSources.Length;
                    return candidate;
                }
            }

            // Every pooled source is busy: reuse the oldest slot so overlap stays bounded.
            AudioSource fallback = sfxSources[nextSfxIndex % sfxSources.Length];
            nextSfxIndex = (nextSfxIndex + 1) % sfxSources.Length;
            if (fallback != null)
            {
                fallback.Stop();
            }

            return fallback;
        }
    }
}
