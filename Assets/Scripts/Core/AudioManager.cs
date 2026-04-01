using UnityEngine;
using System.Collections.Generic;
using ArrowEscape.Data;

namespace ArrowEscape.Core
{
    /// <summary>
    /// Manages all audio: SFX with pooling, BGM with adaptive volume,
    /// pitch variation, and mute toggles.
    /// 
    /// SETUP: Attach to GameManager or standalone persistent object.
    /// Create audio clips and assign via AudioClipEntry list in Inspector.
    /// Audio files go in Resources/Audio/ folder.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSourcePrefab;

        [Header("Music Tracks")]
        [SerializeField] private AudioClip[] musicTracks;
        [SerializeField] private int currentTrackIndex;

        [Header("SFX Clips")]
        [SerializeField] private List<AudioClipEntry> sfxClips = new List<AudioClipEntry>();

        [Header("Settings")]
        [SerializeField] private float masterVolume = 1f;
        [SerializeField] private float musicVolume  = 0.7f;
        [SerializeField] private float sfxVolume    = 1f;
        [SerializeField] private bool soundEnabled  = true;
        [SerializeField] private bool musicEnabled  = true;

        // ── SFX Pool ──
        private List<AudioSource> sfxPool = new List<AudioSource>();
        private const int SFX_POOL_SIZE = 8;

        // ── Clip Dictionary ──
        private Dictionary<string, AudioClip> clipDict = new Dictionary<string, AudioClip>();

        // ── Music State ──
        private float targetMusicVolume;
        private float musicFadeSpeed = 2f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializePool();
            BuildClipDictionary();
        }

        private void Start()
        {
            // Load settings
            var settings = GameManager.Instance?.PlayerData?.settings;
            if (settings != null)
            {
                soundEnabled = settings.soundEnabled;
                musicEnabled = settings.musicEnabled;
                sfxVolume = settings.soundVolume;
                musicVolume = settings.musicVolume;
            }

            if (musicEnabled && musicTracks != null && musicTracks.Length > 0)
            {
                PlayMusic(0);
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  INITIALIZATION
        // ═══════════════════════════════════════════════════════════

        private void InitializePool()
        {
            // Create music source if not assigned
            if (musicSource == null)
            {
                GameObject musicGO = new GameObject("MusicSource");
                musicGO.transform.SetParent(transform);
                musicSource = musicGO.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }

            // Create SFX pool
            for (int i = 0; i < SFX_POOL_SIZE; i++)
            {
                GameObject sfxGO = new GameObject($"SFX_{i}");
                sfxGO.transform.SetParent(transform);
                AudioSource source = sfxGO.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                sfxPool.Add(source);
            }
        }

        private void BuildClipDictionary()
        {
            clipDict.Clear();
            foreach (var entry in sfxClips)
            {
                if (entry.clip != null && !string.IsNullOrEmpty(entry.name))
                {
                    clipDict[entry.name] = entry.clip;
                }
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  SFX
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Play a sound effect by name.
        /// </summary>
        public void PlaySFX(string clipName)
        {
            if (!soundEnabled) return;

            if (!clipDict.TryGetValue(clipName, out AudioClip clip))
            {
                // Try loading from Resources
                clip = Resources.Load<AudioClip>($"Audio/SFX/{clipName}");
                if (clip != null)
                    clipDict[clipName] = clip;
                else
                {
                    Debug.LogWarning($"[AudioManager] SFX not found: {clipName}");
                    return;
                }
            }

            AudioSource source = GetAvailableSFXSource();
            if (source != null)
            {
                source.clip = clip;
                source.volume = sfxVolume * masterVolume;
                source.pitch = 1f + Random.Range(-Constants.PitchVariation, Constants.PitchVariation);
                source.Play();
            }
        }

        /// <summary>
        /// Play SFX with a specific pitch.
        /// </summary>
        public void PlaySFX(string clipName, float pitch)
        {
            if (!soundEnabled) return;

            if (!clipDict.TryGetValue(clipName, out AudioClip clip)) return;

            AudioSource source = GetAvailableSFXSource();
            if (source != null)
            {
                source.clip = clip;
                source.volume = sfxVolume * masterVolume;
                source.pitch = pitch;
                source.Play();
            }
        }

        /// <summary>
        /// Play star earning sound (C, E, or G note based on star count).
        /// </summary>
        public void PlayStarSound(int starNumber)
        {
            float pitch = starNumber switch
            {
                1 => 1.0f,      // C
                2 => 1.26f,     // E (major third above C)
                3 => 1.5f,      // G (perfect fifth above C)
                _ => 1.0f
            };
            PlaySFX("star_earn", pitch);
        }

        private AudioSource GetAvailableSFXSource()
        {
            foreach (var source in sfxPool)
            {
                if (!source.isPlaying)
                    return source;
            }
            // All busy, steal the oldest
            return sfxPool[0];
        }

        // ═══════════════════════════════════════════════════════════
        //  MUSIC
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Play a music track by index.
        /// </summary>
        public void PlayMusic(int trackIndex)
        {
            if (!musicEnabled || musicTracks == null || musicTracks.Length == 0) return;

            trackIndex = trackIndex % musicTracks.Length;
            currentTrackIndex = trackIndex;

            musicSource.clip = musicTracks[trackIndex];
            musicSource.volume = musicVolume * masterVolume;
            musicSource.loop = true;
            musicSource.Play();

            targetMusicVolume = musicVolume;
        }

        /// <summary>
        /// Play the next track in sequence.
        /// </summary>
        public void PlayNextTrack()
        {
            PlayMusic((currentTrackIndex + 1) % (musicTracks?.Length ?? 1));
        }

        /// <summary>
        /// Set the adaptive music intensity (0-1).
        /// Smoothly fades to the target volume.
        /// </summary>
        public void SetMusicIntensity(float intensity)
        {
            targetMusicVolume = intensity * masterVolume;
        }

        /// <summary>
        /// Stop music with fade out.
        /// </summary>
        public void StopMusic()
        {
            targetMusicVolume = 0f;
        }

        // ═══════════════════════════════════════════════════════════
        //  TOGGLES
        // ═══════════════════════════════════════════════════════════

        public void SetSoundEnabled(bool enabled)
        {
            soundEnabled = enabled;
        }

        public void SetMusicEnabled(bool enabled)
        {
            musicEnabled = enabled;
            if (!enabled)
            {
                musicSource.Stop();
            }
            else if (musicTracks != null && musicTracks.Length > 0)
            {
                PlayMusic(currentTrackIndex);
            }
        }

        public void SetSFXVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
        }

        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            targetMusicVolume = musicVolume * masterVolume;
        }

        // ═══════════════════════════════════════════════════════════
        //  UPDATE (Adaptive Music Fade)
        // ═══════════════════════════════════════════════════════════

        private void Update()
        {
            if (musicSource != null && musicSource.isPlaying)
            {
                musicSource.volume = Mathf.MoveTowards(
                    musicSource.volume,
                    targetMusicVolume,
                    musicFadeSpeed * Time.deltaTime
                );

                // Auto-play next track when current ends
                if (!musicSource.isPlaying && musicEnabled)
                {
                    PlayNextTrack();
                }
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  HAPTIC FEEDBACK
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Trigger haptic feedback (vibration) if enabled.
        /// </summary>
        public void TriggerHaptic()
        {
            var settings = GameManager.Instance?.PlayerData?.settings;
            if (settings != null && !settings.vibrationEnabled) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
            // iOS haptic via native plugin (requires implementation)
#endif
        }

        /// <summary>
        /// Light haptic for UI interactions.
        /// </summary>
        public void TriggerLightHaptic()
        {
            // Unity doesn't natively support haptic intensity.
            // Implement via native plugin for production.
            TriggerHaptic();
        }
    }

    /// <summary>
    /// Inspector-friendly audio clip entry.
    /// </summary>
    [System.Serializable]
    public class AudioClipEntry
    {
        public string name;
        public AudioClip clip;
    }
}
