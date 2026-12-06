using System;
using System.Collections;
using UnityEngine;

namespace Gamitech.Audio
{
    /// <summary>
    /// Singleton AudioManager using inspector arrays, ID-based playback,
    /// Main/BGM/SFX volume channels, and smooth BGM crossfade transitions.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Serializable]
        public struct SoundEntry
        {
            public string id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
            public bool loop;
        }

        private const string PrefMainVolume = "Audio_MainVolume";
        private const string PrefBgmVolume = "Audio_BgmVolume";
        private const string PrefSfxVolume = "Audio_SfxVolume";

        private static AudioManager _instance;

        /// <summary>
        /// Global singleton instance persisting across scene loads.
        /// </summary>
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<AudioManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("AudioManager");
                        _instance = go.AddComponent<AudioManager>();
                    }
                }

                return _instance;
            }
        }

        [Header("Audio Arrays (Lookup by ID)")]
        [SerializeField] private SoundEntry[] bgmTracks = new SoundEntry[]
        {
            new SoundEntry { id = "menu", volume = 0.65f, loop = true },
            new SoundEntry { id = "gameplay", volume = 0.65f, loop = true }
        };

        [SerializeField] private SoundEntry[] sfxClips = new SoundEntry[]
        {
            new SoundEntry { id = "click", volume = 0.85f, loop = false },
            new SoundEntry { id = "plate", volume = 0.90f, loop = false },
            new SoundEntry { id = "gate", volume = 0.70f, loop = false },
            new SoundEntry { id = "door_open", volume = 0.55f, loop = false },
            new SoundEntry { id = "jump", volume = 1.00f, loop = false },
            new SoundEntry { id = "footstep", volume = 0.70f, loop = false },
            new SoundEntry { id = "land", volume = 0.65f, loop = false },
            new SoundEntry { id = "spike_hit", volume = 0.95f, loop = false },
            new SoundEntry { id = "death", volume = 0.95f, loop = false },
            new SoundEntry { id = "self_sacrifice", volume = 0.95f, loop = false },
            new SoundEntry { id = "respawn", volume = 1.00f, loop = false },
            new SoundEntry { id = "lose", volume = 1.00f, loop = false },
            new SoundEntry { id = "ui_hover", volume = 0.22f, loop = false },
            new SoundEntry { id = "ui_close", volume = 1.00f, loop = false },
            new SoundEntry { id = "laser_active", volume = 0.045f, loop = true }
        };

        [Header("Transition & Pitch")]
        [SerializeField] private float defaultFadeDuration = 0.75f;
        [SerializeField, Range(0f, 0.25f)] private float sfxPitchVariation = 0.07f;

        private AudioSource _bgmSourceA;
        private AudioSource _bgmSourceB;
        private AudioSource _activeBgmSource;
        private AudioSource _sfxSource;
        private AudioSource _uiHoverSource;
        private AudioSource _loopSfxSource;

        private readonly System.Collections.Generic.HashSet<Hazard> _activeLasers = new System.Collections.Generic.HashSet<Hazard>();
        private Coroutine _fadeCoroutine;
        private string _currentBgmId;
        private float _activeBgmTrackBaseVolume = 1f;
        private float _fadeWeight = 1f;
        private float _loopSfxBaseVolume = 0.045f;
        private float _lastHoverSfxTime = -1f;
        private bool _prefsDirty;
        private float _prefsSaveTimer;

        public float MainVolume { get; private set; } = 1f;
        public float BgmVolume { get; private set; } = 1f;
        public float SfxVolume { get; private set; } = 1f;
        public string CurrentBgmId => _currentBgmId;
        public bool IsTransitioning => _fadeCoroutine != null;
        public float ActiveBgmOutputVolume => _activeBgmSource != null ? _activeBgmSource.volume : 0f;
        public SoundEntry[] BgmTracks => bgmTracks;
        public SoundEntry[] SfxClips => sfxClips;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeAudioSources();
            LoadVolumes();
            ApplyActiveBgmVolume();
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= OnSceneUnloaded;

            if (_prefsDirty)
            {
                PlayerPrefs.Save();
                _prefsDirty = false;
            }

            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void OnSceneUnloaded(UnityEngine.SceneManagement.Scene scene)
        {
            _activeLasers.RemoveWhere(h => h == null || !h.isActiveAndEnabled);
            UpdateLoopSfxState();
        }

        /// <summary>
        /// Stops all active looping hazard SFX and clears registered laser sources.
        /// </summary>
        public void StopAllLoopSfx()
        {
            _activeLasers.Clear();
            if (_loopSfxSource != null)
            {
                _loopSfxSource.Stop();
            }
        }

        private void Update()
        {
            // Debounced PlayerPrefs flush so WebGL IndexedDB persists slider changes reliably.
            if (_prefsDirty)
            {
                _prefsSaveTimer -= Time.unscaledDeltaTime;
                if (_prefsSaveTimer <= 0f)
                {
                    _prefsDirty = false;
                    PlayerPrefs.Save();
                }
            }

            // WebGL browser autoplay policy may suspend AudioContext until first user input.
            if (_activeBgmSource != null && !string.IsNullOrEmpty(_currentBgmId) &&
                _activeBgmSource.clip != null && !_activeBgmSource.isPlaying &&
                UnityEngine.InputSystem.Pointer.current != null &&
                (UnityEngine.InputSystem.Pointer.current.press.wasPressedThisFrame ||
                 (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.anyKey.wasPressedThisFrame)))
            {
                _activeBgmSource.Play();
            }

            // Auto-cut UI hover clip after 0.5s so trailing silence in SFX_UIHover doesn't linger
            if (_uiHoverSource != null && _uiHoverSource.isPlaying && _uiHoverSource.time >= 0.5f)
            {
                _uiHoverSource.Stop();
            }

            UpdateLoopSfxState();
        }

        /// <summary>
        /// Plays the UI hover tick cleanly on a dedicated voice with cooldown and no trailing silence.
        /// </summary>
        public bool PlayUIHover()
        {
            if (Time.unscaledTime - _lastHoverSfxTime < 0.06f || sfxClips == null || _uiHoverSource == null)
            {
                return false;
            }

            for (int i = 0; i < sfxClips.Length; i++)
            {
                if (string.Equals(sfxClips[i].id, "ui_hover", StringComparison.OrdinalIgnoreCase))
                {
                    if (sfxClips[i].clip != null)
                    {
                        _lastHoverSfxTime = Time.unscaledTime;
                        _uiHoverSource.Stop();
                        _uiHoverSource.clip = sfxClips[i].clip;
                        _uiHoverSource.volume = MainVolume * SfxVolume * Mathf.Clamp01(sfxClips[i].volume > 0f ? sfxClips[i].volume : 0.22f);
                        _uiHoverSource.pitch = 1f + UnityEngine.Random.Range(-0.04f, 0.04f);
                        _uiHoverSource.Play();
                    }
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Sets master/main volume (0..1) and updates active BGM and loop SFX output immediately.
        /// </summary>
        public void SetMainVolume(float value)
        {
            MainVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMainVolume, MainVolume);
            MarkPrefsDirty();
            ApplyActiveBgmVolume();
            ApplyLoopSfxVolume();
        }

        /// <summary>
        /// Sets BGM channel volume (0..1) and updates active BGM output immediately.
        /// </summary>
        public void SetBgmVolume(float value)
        {
            BgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefBgmVolume, BgmVolume);
            MarkPrefsDirty();
            ApplyActiveBgmVolume();
        }

        /// <summary>
        /// Sets SFX channel volume (0..1).
        /// </summary>
        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfxVolume, SfxVolume);
            MarkPrefsDirty();
            ApplyLoopSfxVolume();
        }

        /// <summary>
        /// Registers an active laser hazard so the shared looping laser SFX plays while lasers exist.
        /// </summary>
        public void RegisterLaserSource(Hazard laser)
        {
            if (laser != null)
            {
                _activeLasers.Add(laser);
            }
            UpdateLoopSfxState();
        }

        /// <summary>
        /// Unregisters a laser hazard when disabled or destroyed.
        /// </summary>
        public void UnregisterLaserSource(Hazard laser)
        {
            _activeLasers.Remove(laser);
            UpdateLoopSfxState();
        }

        private void MarkPrefsDirty()
        {
            _prefsDirty = true;
            _prefsSaveTimer = 0.25f;
        }

        /// <summary>
        /// Plays any audio entry (checks SFX array first, then BGM array) by its string ID.
        /// </summary>
        public bool PlayById(string id)
        {
            if (PlaySFX(id))
            {
                return true;
            }

            return PlayBGM(id);
        }

        /// <summary>
        /// Plays a one-shot SFX from the sfxClips array matching the given ID.
        /// </summary>
        public bool PlaySFX(string id)
        {
            if (string.IsNullOrEmpty(id) || sfxClips == null)
            {
                return false;
            }

            for (int i = 0; i < sfxClips.Length; i++)
            {
                if (string.Equals(sfxClips[i].id, id, StringComparison.OrdinalIgnoreCase))
                {
                    if (sfxClips[i].clip != null && _sfxSource != null)
                    {
                        float scale = MainVolume * SfxVolume * Mathf.Clamp01(sfxClips[i].volume > 0f ? sfxClips[i].volume : 1f);
                        _sfxSource.pitch = 1f + UnityEngine.Random.Range(-sfxPitchVariation, sfxPitchVariation);
                        _sfxSource.PlayOneShot(sfxClips[i].clip, scale);
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Transitions smoothly to a BGM track from the bgmTracks array matching the given ID.
        /// </summary>
        public bool PlayBGM(string id, float fadeDuration = -1f)
        {
            if (string.IsNullOrEmpty(id) || bgmTracks == null)
            {
                return false;
            }

            int foundIndex = -1;
            for (int i = 0; i < bgmTracks.Length; i++)
            {
                if (string.Equals(bgmTracks[i].id, id, StringComparison.OrdinalIgnoreCase))
                {
                    foundIndex = i;
                    break;
                }
            }

            if (foundIndex < 0)
            {
                return false;
            }

            SoundEntry entry = bgmTracks[foundIndex];
            if (string.Equals(_currentBgmId, entry.id, StringComparison.OrdinalIgnoreCase) &&
                _activeBgmSource != null && (_activeBgmSource.isPlaying || entry.clip == null))
            {
                return true;
            }

            float duration = fadeDuration >= 0f ? fadeDuration : defaultFadeDuration;
            _currentBgmId = entry.id;
            _activeBgmTrackBaseVolume = entry.volume > 0f ? entry.volume : 1f;

            AudioSource outgoing = _activeBgmSource;
            AudioSource incoming = (_activeBgmSource == _bgmSourceA) ? _bgmSourceB : _bgmSourceA;
            _activeBgmSource = incoming;

            incoming.clip = entry.clip;
            incoming.loop = entry.loop;
            incoming.volume = 0f;

            if (entry.clip != null)
            {
                incoming.Play();
            }

            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
            }

            if (duration <= 0.001f || !gameObject.activeInHierarchy)
            {
                if (outgoing != null)
                {
                    outgoing.Stop();
                    outgoing.volume = 0f;
                }

                _fadeWeight = 1f;
                ApplyActiveBgmVolume();
                _fadeCoroutine = null;
            }
            else
            {
                _fadeCoroutine = StartCoroutine(CrossfadeRoutine(outgoing, incoming, duration));
            }

            return true;
        }

        /// <summary>
        /// Fades out and stops the currently playing BGM.
        /// </summary>
        public void StopBGM(float fadeDuration = -1f)
        {
            float duration = fadeDuration >= 0f ? fadeDuration : defaultFadeDuration;
            _currentBgmId = null;

            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
            }

            if (duration <= 0.001f || !gameObject.activeInHierarchy)
            {
                if (_bgmSourceA != null) { _bgmSourceA.Stop(); _bgmSourceA.volume = 0f; }
                if (_bgmSourceB != null) { _bgmSourceB.Stop(); _bgmSourceB.volume = 0f; }
                _fadeCoroutine = null;
                return;
            }

            _fadeCoroutine = StartCoroutine(CrossfadeRoutine(_activeBgmSource, null, duration));
        }

        private IEnumerator CrossfadeRoutine(AudioSource outgoing, AudioSource incoming, float duration)
        {
            float elapsed = 0f;
            float outgoingStartVol = outgoing != null ? outgoing.volume : 0f;
            _fadeWeight = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _fadeWeight = t;

                if (outgoing != null)
                {
                    outgoing.volume = Mathf.Lerp(outgoingStartVol, 0f, t);
                }

                if (incoming != null)
                {
                    incoming.volume = MainVolume * BgmVolume * _activeBgmTrackBaseVolume * t;
                }

                yield return null;
            }

            if (outgoing != null)
            {
                outgoing.Stop();
                outgoing.volume = 0f;
            }

            _fadeWeight = 1f;
            ApplyActiveBgmVolume();
            _fadeCoroutine = null;
        }

        private void ApplyActiveBgmVolume()
        {
            if (_activeBgmSource != null)
            {
                _activeBgmSource.volume = MainVolume * BgmVolume * _activeBgmTrackBaseVolume * _fadeWeight;
            }
        }

        private void ApplyLoopSfxVolume()
        {
            if (_loopSfxSource != null)
            {
                _loopSfxSource.volume = MainVolume * SfxVolume * _loopSfxBaseVolume;
            }
        }

        private void UpdateLoopSfxState()
        {
            if (_loopSfxSource == null)
            {
                return;
            }

            _activeLasers.RemoveWhere(h => h == null || !h.isActiveAndEnabled);

            if (_activeLasers.Count == 0)
            {
                if (_loopSfxSource.isPlaying)
                {
                    _loopSfxSource.Stop();
                }
                return;
            }

            bool blockedByState = Time.timeScale <= 0.01f ||
                                  Gamitech.UI.PauseMenuUI.IsGamePaused ||
                                  Gamitech.UI.GameResultUI.IsResultOpen ||
                                  Gamitech.UI.SceneTransition.IsFading;

            if (blockedByState)
            {
                if (Gamitech.UI.SceneTransition.IsFading)
                {
                    _loopSfxSource.Stop();
                }
                else if (_loopSfxSource.isPlaying)
                {
                    _loopSfxSource.Pause();
                }
                return;
            }

            if (sfxClips != null)
            {
                for (int i = 0; i < sfxClips.Length; i++)
                {
                    if (string.Equals(sfxClips[i].id, "laser_active", StringComparison.OrdinalIgnoreCase) && sfxClips[i].clip != null)
                    {
                        if (_loopSfxSource.clip != sfxClips[i].clip)
                        {
                            _loopSfxSource.clip = sfxClips[i].clip;
                        }
                        _loopSfxBaseVolume = sfxClips[i].volume > 0f ? sfxClips[i].volume : 0.045f;
                        break;
                    }
                }
            }

            ApplyLoopSfxVolume();
            if (_loopSfxSource.clip != null && !_loopSfxSource.isPlaying)
            {
                _loopSfxSource.Play();
            }
        }

        private void InitializeAudioSources()
        {
            _bgmSourceA = gameObject.AddComponent<AudioSource>();
            _bgmSourceA.playOnAwake = false;
            _bgmSourceA.loop = true;

            _bgmSourceB = gameObject.AddComponent<AudioSource>();
            _bgmSourceB.playOnAwake = false;
            _bgmSourceB.loop = true;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;

            _uiHoverSource = gameObject.AddComponent<AudioSource>();
            _uiHoverSource.playOnAwake = false;
            _uiHoverSource.loop = false;

            _loopSfxSource = gameObject.AddComponent<AudioSource>();
            _loopSfxSource.playOnAwake = false;
            _loopSfxSource.loop = true;

            _activeBgmSource = _bgmSourceA;
        }

        private void LoadVolumes()
        {
            MainVolume = PlayerPrefs.GetFloat(PrefMainVolume, 1f);
            BgmVolume = PlayerPrefs.GetFloat(PrefBgmVolume, 1f);
            SfxVolume = PlayerPrefs.GetFloat(PrefSfxVolume, 1f);
        }
    }
}

