using System.Collections.Generic;
using UnityEngine;

namespace NightfallUltra
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource rainSource;
        AudioSource droneSource;
        AudioSource heartbeatSource;
        AudioSource uiSource;
        readonly List<AudioSource> sfxPool = new List<AudioSource>();

        public float masterVolume = 0.85f;
        public float sfxVolume = 0.90f;
        public float ambienceVolume = 0.65f;

        float thunderTimer = 14f;
        float heartbeatTimer;
        bool lowHealthPulse;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            LoadVolumes();
            LoadAllClips();

            rainSource = MakeSource("AmbienceRain", loop: true, spatial: false);
            droneSource = MakeSource("AmbienceDrone", loop: true, spatial: false);
            heartbeatSource = MakeSource("Heartbeat", loop: false, spatial: false);
            uiSource = MakeSource("UISfx", loop: false, spatial: false);

            for (int i = 0; i < 12; i++)
                sfxPool.Add(MakeSource($"SfxPool_{i}", loop: false, spatial: true));

            StartAmbience();
        }

        void LoadVolumes()
        {
            masterVolume = PlayerPrefs.GetFloat("vol_master", 0.85f);
            sfxVolume = PlayerPrefs.GetFloat("vol_sfx", 0.90f);
            ambienceVolume = PlayerPrefs.GetFloat("vol_amb", 0.65f);
            AudioListener.volume = masterVolume;
        }

        public void SetVolumes(float master, float sfx, float ambience)
        {
            masterVolume = Mathf.Clamp01(master);
            sfxVolume = Mathf.Clamp01(sfx);
            ambienceVolume = Mathf.Clamp01(ambience);
            AudioListener.volume = masterVolume;
            if (rainSource) rainSource.volume = 0.42f * ambienceVolume;
            if (droneSource) droneSource.volume = 0.30f * ambienceVolume;
            PlayerPrefs.SetFloat("vol_master", masterVolume);
            PlayerPrefs.SetFloat("vol_sfx", sfxVolume);
            PlayerPrefs.SetFloat("vol_amb", ambienceVolume);
        }

        void LoadAllClips()
        {
            string[] names =
            {
                "ambience_rain", "ambience_horror_drone", "sfx_pistol", "sfx_shotgun",
                "sfx_rifle", "sfx_empty_click", "sfx_reload", "sfx_footstep_stone",
                "sfx_footstep_wood", "sfx_pickup", "sfx_door_locked", "sfx_door_open",
                "sfx_power_on", "sfx_puzzle_ok", "sfx_puzzle_fail", "sfx_hit_enemy",
                "sfx_hit_player", "sfx_enemy_alert", "sfx_boss_roar", "sfx_thunder",
                "sfx_heartbeat", "sfx_ui_click", "sfx_flashlight", "sfx_heal"
            };
            foreach (var n in names)
            {
                var c = Resources.Load<AudioClip>("Audio/" + n);
                if (c != null) clips[n] = c;
            }
        }

        AudioSource MakeSource(string label, bool loop, bool spatial)
        {
            var g = new GameObject(label);
            g.transform.SetParent(transform, false);
            var src = g.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = spatial ? 0.85f : 0f;
            src.minDistance = 2.5f;
            src.maxDistance = 36f;
            src.rolloffMode = AudioRolloffMode.Linear;
            return src;
        }

        public void StartAmbience()
        {
            if (clips.TryGetValue("ambience_rain", out var rain))
            {
                rainSource.clip = rain;
                rainSource.volume = 0.42f * ambienceVolume;
                rainSource.Play();
            }
            if (clips.TryGetValue("ambience_horror_drone", out var drone))
            {
                droneSource.clip = drone;
                droneSource.volume = 0.30f * ambienceVolume;
                droneSource.Play();
            }
        }

        public void SetLowHealth(bool active) => lowHealthPulse = active;

        public void Play2D(string name, float volume = 1f, float pitch = 1f)
        {
            if (!clips.TryGetValue(name, out var clip) || !uiSource) return;
            uiSource.pitch = pitch;
            uiSource.PlayOneShot(clip, Mathf.Clamp01(volume * sfxVolume));
        }

        public void Play3D(string name, Vector3 position, float volume = 1f, float pitchJitter = 0.06f)
        {
            if (!clips.TryGetValue(name, out var clip)) return;
            AudioSource chosen = null;
            foreach (var s in sfxPool)
            {
                if (!s.isPlaying) { chosen = s; break; }
            }
            if (chosen == null) chosen = sfxPool[0];
            chosen.transform.position = position;
            chosen.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            chosen.volume = Mathf.Clamp01(volume * sfxVolume);
            chosen.clip = clip;
            chosen.Play();
        }

        void Update()
        {
            // Random distant thunder rolls
            thunderTimer -= Time.unscaledDeltaTime;
            if (thunderTimer <= 0f)
            {
                thunderTimer = Random.Range(18f, 34f);
                Play2D("sfx_thunder", 0.55f * ambienceVolume, Random.Range(0.88f, 1.08f));
                if (GameManager.Instance != null) GameManager.Instance.TriggerLightningFlash();
            }

            // Low-HP heartbeat pulse
            if (lowHealthPulse && GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
            {
                heartbeatTimer -= Time.deltaTime;
                if (heartbeatTimer <= 0f)
                {
                    heartbeatTimer = 1.05f;
                    if (clips.TryGetValue("sfx_heartbeat", out var hb))
                        heartbeatSource.PlayOneShot(hb, 0.72f * sfxVolume);
                }
            }
        }
    }
}
