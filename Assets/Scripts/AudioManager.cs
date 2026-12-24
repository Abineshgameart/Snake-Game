using UnityEngine;

namespace SnakeGame
{
    /// <summary>
    /// Centralized sound effect playback and looping background music. Uses one UI source, one subtle
    /// movement source, a small fixed pool of pooled SFX sources and a dedicated music source so events
    /// never allocate new AudioSources. Missing clips or sources are ignored safely.
    /// Sound, music and master volume preferences persist between sessions via PlayerPrefs.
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

        [SerializeField, Tooltip("Looping AudioSource used for the background music.")]
        private AudioSource musicSource;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip foodCollectClip;
        [SerializeField] private AudioClip moveClip;
        [SerializeField] private AudioClip wallCollisionClip;
        [SerializeField] private AudioClip selfCollisionClip;
        [SerializeField] private AudioClip gameOverClip;

        [SerializeField, Tooltip("Optional looping background music clip.")]
        private AudioClip musicClip;

        [Header("Volumes")]
        [SerializeField, Range(0f, 1f)] private float buttonClickVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float foodCollectVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float moveVolume = 0.12f;
        [SerializeField, Range(0f, 1f)] private float wallCollisionVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] private float selfCollisionVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] private float gameOverVolume = 0.85f;
        [SerializeField, Range(0f, 1f), Tooltip("Music level before the master volume is applied.")]
        private float musicVolume = 0.34f;

        [Header("Overlap Protection")]
        [SerializeField, Tooltip("Minimum real-time seconds between movement tick sounds.")]
        [Min(0f)] private float moveSoundInterval = 0.09f;

        [SerializeField, Tooltip("Minimum real-time seconds between food collect sounds.")]
        [Min(0f)] private float foodSoundCooldown = 0.05f;

        [SerializeField, Tooltip("Minimum real-time seconds between collision impact sounds.")]
        [Min(0f)] private float collisionSoundCooldown = 0.1f;

        [Header("Persistent Player Settings")]
        [SerializeField, Tooltip("PlayerPrefs key for the sound effects toggle (1 = on, 0 = off).")]
        private string soundEnabledKey = "Snake.SoundEnabled";

        [SerializeField, Tooltip("PlayerPrefs key for the music toggle (1 = on, 0 = off).")]
        private string musicEnabledKey = "Snake.MusicEnabled";

        [SerializeField, Tooltip("PlayerPrefs key for the master volume (0..1).")]
        private string masterVolumeKey = "Snake.MasterVolume";

        [SerializeField, Range(0f, 1f), Tooltip("Master volume used the first time the game runs.")]
        private float defaultMasterVolume = 0.8f;

        private bool soundEnabled = true;
        private bool musicEnabled = true;
        private float masterVolume = 0.8f;

        private int nextSfxIndex;
        private float lastMoveTime = -10f;
        private float lastFoodTime = -10f;
        private float lastCollisionTime = -10f;

        /// <summary>True when sound effects (UI, movement, pickups, collisions) are audible.</summary>
        public bool SoundEnabled
        {
            get { return soundEnabled; }
        }

        /// <summary>True when the looping background music is enabled.</summary>
        public bool MusicEnabled
        {
            get { return musicEnabled; }
        }

        /// <summary>Master volume in the 0..1 range, applied to every sound through AudioListener.volume.</summary>
        public float MasterVolume
        {
            get { return masterVolume; }
        }

        private void Awake()
        {
            LoadSettings();
            ApplyMasterVolume();
            ApplyMusicState();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveSettings();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                SaveSettings();
            }
        }

        private void OnApplicationQuit()
        {
            SaveSettings();
        }

        private void OnDestroy()
        {
            // Do not leak a reduced master volume into another scene or the next editor play session.
            AudioListener.volume = 1f;
        }

        /// <summary>Loads saved sound/music/volume preferences from PlayerPrefs, falling back to defaults.</summary>
        public void LoadSettings()
        {
            soundEnabled = PlayerPrefs.GetInt(soundEnabledKey, 1) != 0;
            musicEnabled = PlayerPrefs.GetInt(musicEnabledKey, 1) != 0;
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(masterVolumeKey, defaultMasterVolume));
        }

        /// <summary>Writes the current audio preferences to disk.</summary>
        public void SaveSettings()
        {
            PlayerPrefs.SetInt(soundEnabledKey, soundEnabled ? 1 : 0);
            PlayerPrefs.SetInt(musicEnabledKey, musicEnabled ? 1 : 0);
            PlayerPrefs.SetFloat(masterVolumeKey, masterVolume);
            PlayerPrefs.Save();
        }

        public void SetSoundEnabled(bool enabled)
        {
            soundEnabled = enabled;
            SaveSettings();
        }

        public void SetMusicEnabled(bool enabled)
        {
            musicEnabled = enabled;
            ApplyMusicState();
            SaveSettings();
        }

        /// <summary>Sets the master volume. Pass <paramref name="saveNow"/> as false while dragging a slider.</summary>
        public void SetMasterVolume(float volume, bool saveNow)
        {
            masterVolume = Mathf.Clamp01(volume);
            ApplyMasterVolume();
            PlayerPrefs.SetFloat(masterVolumeKey, masterVolume);
            if (saveNow)
            {
                PlayerPrefs.Save();
            }
        }

        private void ApplyMasterVolume()
        {
            AudioListener.volume = Mathf.Clamp01(masterVolume);
        }

        private void ApplyMusicState()
        {
            if (musicSource == null)
            {
                return;
            }

            if (musicClip != null && musicSource.clip != musicClip)
            {
                musicSource.clip = musicClip;
            }

            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.volume = Mathf.Clamp01(musicVolume);

            if (!musicEnabled || musicSource.clip == null)
            {
                if (musicSource.isPlaying)
                {
                    musicSource.Stop();
                }

                return;
            }

            if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }

        public void PlayButtonClick()
        {
            if (!soundEnabled || buttonClickClip == null || uiSource == null)
            {
                return;
            }

            // Restart the short click instead of layering rapid UI clicks on top of each other.
            uiSource.Stop();
            uiSource.PlayOneShot(buttonClickClip, Mathf.Clamp01(buttonClickVolume));
        }

        public void PlayMove()
        {
            if (!soundEnabled || moveClip == null || movementSource == null)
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
            if (!soundEnabled || foodCollectClip == null || Time.unscaledTime - lastFoodTime < foodSoundCooldown)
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
            if (!soundEnabled)
            {
                return;
            }

            PlayOnPool(gameOverClip, gameOverVolume);
        }

        private void PlayCollision(AudioClip clip, float volume)
        {
            if (!soundEnabled || clip == null || Time.unscaledTime - lastCollisionTime < collisionSoundCooldown)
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
