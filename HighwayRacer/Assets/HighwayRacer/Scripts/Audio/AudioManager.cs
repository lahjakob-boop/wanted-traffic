using UnityEngine;
using UnityEngine.Audio;

namespace HighwayRacer
{
    /// <summary>
    /// All game audio: engine (pitch follows speed), drift screech, nitro, wind, one-shot effects and
    /// the music loop. Volumes go through the Unity Audio Mixer (exposed parameters MasterVolume,
    /// SFXVolume, MusicVolume) and are saved permanently.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Mixer")]
        public AudioMixer mixer;
        public AudioMixerGroup sfxGroup;
        public AudioMixerGroup musicGroup;
        public string masterParam = "MasterVolume";
        public string sfxParam = "SFXVolume";
        public string musicParam = "MusicVolume";

        [Header("Loops")]
        public AudioClip engineLoop;
        public AudioClip driftLoop;
        public AudioClip nitroLoop;
        public AudioClip windLoop;
        public AudioClip sirenLoop;
        public AudioClip[] musicTracks;

        [Header("One-shots")]
        public AudioClip[] crashClips;
        public AudioClip scrapeClip;
        public AudioClip brakeClip;
        public AudioClip accelerateClip;
        public AudioClip pickupMoneyClip;
        public AudioClip pickupHealthClip;
        public AudioClip pickupNitroClip;
        public AudioClip multiplierUpClip;
        public AudioClip multiplierDownClip;
        public AudioClip spinClip;
        public AudioClip wantedClip;
        public AudioClip gameOverClip;
        public AudioClip uiClickClip;
        public AudioClip nitroStartClip;

        [Header("Engine")]
        public Vector2 enginePitch = new Vector2(0.75f, 1.9f);
        public float nitroPitchBoost = 0.18f;
        public float engineVolume = 0.55f;

        [Header("References")]
        public PlayerCarController player;
        public NitroSystem nitro;
        public DriftSystem drift;
        public StuntSystem stunt;
        public HealthSystem health;
        public PickupManager pickups;
        public MultiplierSystem multipliers;
        public WantedLevelManager wanted;

        public float MasterVolume { get; private set; }
        public float SfxVolume { get; private set; }
        public float MusicVolume { get; private set; }

        private AudioSource engineSrc, driftSrc, nitroSrc, windSrc, musicSrc;
        private AudioSource[] oneShots;
        private int nextOneShot;
        private int musicIndex;
        private bool mixerWorks;
        private float lastScrape;

        private void Awake()
        {
            Instance = this;
            engineSrc = MakeLoop("Engine", engineLoop, sfxGroup);
            driftSrc = MakeLoop("Drift", driftLoop, sfxGroup);
            nitroSrc = MakeLoop("Nitro", nitroLoop, sfxGroup);
            windSrc = MakeLoop("Wind", windLoop, sfxGroup);
            musicSrc = MakeLoop("Music", null, musicGroup);
            musicSrc.ignoreListenerPause = true;
            musicSrc.loop = true;
            oneShots = new AudioSource[14];
            for (int i = 0; i < oneShots.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.outputAudioMixerGroup = sfxGroup;
                s.spatialBlend = 0f;
                oneShots[i] = s;
            }
        }

        private AudioSource MakeLoop(string name, AudioClip clip, AudioMixerGroup group)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.volume = 0f;
            s.spatialBlend = 0f;
            s.outputAudioMixerGroup = group;
            return s;
        }

        private void Start()
        {
            // Mixer parameters can only be set from Start onwards.
            var d = SaveSystem.Data;
            SetMasterVolume(d.masterVolume, false);
            SetSfxVolume(d.sfxVolume, false);
            SetMusicVolume(d.musicVolume, false);

            if (nitro != null) nitro.BoostStarted += () => Play(nitroStartClip, 0.8f);
            if (stunt != null) stunt.SpinFinished += (ok, n) => { if (ok) Play(spinClip, 0.9f); };
            if (health != null) health.Damaged += OnDamaged;
            if (player != null) player.WallScrape += side => { if (Time.time - lastScrape > 0.25f) { lastScrape = Time.time; Play(scrapeClip, 0.35f, Random.Range(0.9f, 1.1f)); } };
            if (pickups != null) pickups.Collected += OnPickup;
            if (multipliers != null) multipliers.AnyChanged += (m, o, n) => Play(n > o ? multiplierUpClip : multiplierDownClip, n > o ? 0.6f : 0.35f, n > o ? 1f + Mathf.Min(0.5f, (n - 2) * 0.05f) : 1f);
            if (wanted != null) wanted.LevelChanged += lvl => { if (lvl > 0) Play(wantedClip, 0.7f); };

            StartMusic();
        }

        public void OnRunStarted()
        {
            foreach (var s in new[] { engineSrc, driftSrc, nitroSrc, windSrc })
                if (s != null && s.clip != null && !s.isPlaying) s.Play();
            if (musicSrc != null) musicSrc.pitch = 1f;
        }

        public void OnGameOver()
        {
            Play(gameOverClip, 0.9f);
            if (musicSrc != null) musicSrc.pitch = 0.85f;
        }

        public void SetPaused(bool paused)
        {
            AudioListener.pause = paused;
        }

        private void StartMusic()
        {
            if (musicTracks == null || musicTracks.Length == 0 || musicSrc == null) return;
            musicSrc.clip = musicTracks[musicIndex % musicTracks.Length];
            musicSrc.volume = 1f;
            musicSrc.loop = musicTracks.Length == 1;
            musicSrc.Play();
        }

        private void OnDamaged(float amount, Vector3 point)
        {
            if (amount < 2f) return;
            if (crashClips != null && crashClips.Length > 0)
                Play(crashClips[Random.Range(0, crashClips.Length)], Mathf.Clamp(0.5f + amount / 25f, 0.5f, 1f), Random.Range(0.9f, 1.08f));
        }

        private void OnPickup(Pickup p)
        {
            switch (p.type)
            {
                case PickupType.Money: Play(pickupMoneyClip, 0.55f, Random.Range(0.97f, 1.06f)); break;
                case PickupType.Health: Play(pickupHealthClip, 0.7f); break;
                case PickupType.Nitro: Play(pickupNitroClip, 0.7f); break;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // next music track
            if (musicTracks != null && musicTracks.Length > 1 && musicSrc != null && !musicSrc.isPlaying && !AudioListener.pause)
            {
                musicIndex++;
                StartMusic();
            }

            if (player == null) return;
            var gm = GameManager.Instance;
            bool playing = gm == null || gm.State != GameState.GameOver;

            float s01 = Mathf.Clamp01(player.Speed01);
            bool boosting = nitro != null && nitro.IsBoosting;
            float overTop = Mathf.Clamp01((player.Speed - player.MaxSpeed) / Mathf.Max(1f, player.NitroMaxSpeed - player.MaxSpeed));

            if (engineSrc != null)
            {
                float pitch = Mathf.Lerp(enginePitch.x, enginePitch.y, s01) + overTop * nitroPitchBoost * 2f + (player.IsAccelerating ? 0.05f : 0f);
                engineSrc.pitch = Mathf.Lerp(engineSrc.pitch, pitch, 1f - Mathf.Exp(-6f * dt));
                float vol = playing ? engineVolume * (player.IsAccelerating || boosting ? 1f : 0.8f) : 0f;
                engineSrc.volume = Mathf.MoveTowards(engineSrc.volume, vol, dt * 2f);
            }
            if (driftSrc != null)
            {
                bool screech = playing && drift != null && (drift.IsDrifting || (stunt != null && stunt.IsSpinning));
                driftSrc.volume = Mathf.MoveTowards(driftSrc.volume, screech ? 0.5f : 0f, dt * 4f);
                driftSrc.pitch = 0.9f + s01 * 0.2f;
            }
            if (nitroSrc != null) nitroSrc.volume = Mathf.MoveTowards(nitroSrc.volume, playing && boosting ? 0.55f : 0f, dt * 5f);
            if (windSrc != null)
            {
                windSrc.volume = Mathf.Lerp(windSrc.volume, playing ? 0.05f + s01 * 0.25f + overTop * 0.15f : 0f, 1f - Mathf.Exp(-3f * dt));
                windSrc.pitch = 0.8f + s01 * 0.5f;
            }

            if (playing && player.ControlEnabled && Time.timeScale > 0f)
            {
                if (InputReader.AcceleratePressed) Play(accelerateClip, 0.45f);
                if (InputReader.BrakePressed && player.SpeedKmh > player.minSpeedKmh + 15f) Play(brakeClip, 0.4f);
            }
        }

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || oneShots == null) return;
            var s = oneShots[nextOneShot];
            nextOneShot = (nextOneShot + 1) % oneShots.Length;
            s.pitch = pitch;
            s.volume = volume * (mixerWorks ? 1f : SfxVolume);
            s.clip = clip;
            s.Play();
        }

        public void PlayUiClick() => Play(uiClickClip, 0.6f);

        /// <summary>Configures a 3D siren source on a police car (mixer SFX group).</summary>
        public void SetupSiren(AudioSource src)
        {
            if (src == null) return;
            src.clip = sirenLoop;
            src.loop = true;
            src.outputAudioMixerGroup = sfxGroup;
            src.spatialBlend = 1f;
            src.minDistance = 8f;
            src.maxDistance = 120f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.dopplerLevel = 0.6f;
            src.volume = mixerWorks ? 0.7f : 0.7f * SfxVolume;
        }

        // ---------------- volume (0..1) ----------------

        public void SetMasterVolume(float v, bool save = true)
        {
            MasterVolume = Mathf.Clamp01(v);
            mixerWorks = SetMixer(masterParam, MasterVolume);
            if (!mixerWorks) AudioListener.volume = MasterVolume;
            if (save) { SaveSystem.Data.masterVolume = MasterVolume; SaveSystem.Save(); }
        }

        public void SetSfxVolume(float v, bool save = true)
        {
            SfxVolume = Mathf.Clamp01(v);
            mixerWorks = SetMixer(sfxParam, SfxVolume);
            if (save) { SaveSystem.Data.sfxVolume = SfxVolume; SaveSystem.Save(); }
        }

        public void SetMusicVolume(float v, bool save = true)
        {
            MusicVolume = Mathf.Clamp01(v);
            bool ok = SetMixer(musicParam, MusicVolume);
            if (!ok && musicSrc != null) musicSrc.volume = MusicVolume;
            if (save) { SaveSystem.Data.musicVolume = MusicVolume; SaveSystem.Save(); }
        }

        private bool SetMixer(string param, float linear)
        {
            if (mixer == null) return false;
            float db = linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
            return mixer.SetFloat(param, db);
        }
    }
}
