using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Spatialized ambient Rock Latino audio & bar room-tone controller for La Esquina de Chihuas:
    /// - Drives 2 synchronized 3D speaker AudioSources (Salón 1 & Salón 2) with AudioLowPassFilters
    ///   plus 1 subtle refrigerator/AC room-tone AudioSource.
    /// - Automatically fades music smoothly to silence when closed (02:00–13:00) using
    ///   StorefrontDoorScheduleController.CurrentLightingOpenFactor, leaving quiet room tone inside.
    /// - Adjusts low-pass filtering and volume by acoustic zone:
    ///     * Inside Salón 1 / Salón 2: crisp warm music.
    ///     * Inside BAÑOS / Entry Pasillo: gently muffled.
    ///     * Outside Av. Juárez near open door: soft warm bleed fading to 0 by 6m (0 when closed).
    /// </summary>
    public class ChihuasAmbientAudioController : MonoBehaviour
    {
        [Header("Audio Clips")]
        public AudioClip[] musicTracks;
        public AudioClip roomToneClip;

        [Header("Speakers & Schedule Source")]
        public AudioSource salon1Speaker;
        public AudioLowPassFilter salon1Filter;
        public AudioSource salon2Speaker;
        public AudioLowPassFilter salon2Filter;
        public AudioSource roomToneSource;
        public StorefrontDoorScheduleController scheduleDoorController;

        [Header("Tuning")]
        [Range(0f, 1f)] public float interiorMusicVolume = 0.17f;
        [Range(0f, 1f)] public float corridorMusicVolume = 0.115f;
        [Range(0f, 1f)] public float exteriorBleedVolume = 0.055f;
        [Range(0f, 1f)] public float roomToneVolume = 0.042f;

        private FirstPersonPlayer cachedPlayer;
        private int currentTrackIndex = 0;
        private float trackElapsed = 0f;
        private float currentMusicGain = 0f;
        private float currentCutoffHz = 22000f;
        private float currentRoomGain = 0f;

        private void Awake()
        {
            ConfigureSources();
        }

        private void Start()
        {
            StartCurrentTrack();
            if (roomToneSource != null && roomToneClip != null && !roomToneSource.isPlaying)
            {
                roomToneSource.clip = roomToneClip;
                roomToneSource.loop = true;
                roomToneSource.volume = 0f;
                roomToneSource.Play();
            }
        }

        public void Configure(
            AudioClip[] tracks,
            AudioClip roomTone,
            AudioSource s1,
            AudioLowPassFilter f1,
            AudioSource s2,
            AudioLowPassFilter f2,
            AudioSource rt,
            StorefrontDoorScheduleController doorCtrl)
        {
            musicTracks = tracks;
            roomToneClip = roomTone;
            salon1Speaker = s1;
            salon1Filter = f1;
            salon2Speaker = s2;
            salon2Filter = f2;
            roomToneSource = rt;
            scheduleDoorController = doorCtrl;
            ConfigureSources();
        }

        private void ConfigureSources()
        {
            Setup3DSpeaker(salon1Speaker, 2.5f, 18.0f);
            Setup3DSpeaker(salon2Speaker, 2.5f, 18.0f);
            Setup3DSpeaker(roomToneSource, 3.0f, 14.0f);
        }

        private static void Setup3DSpeaker(AudioSource src, float minDist, float maxDist)
        {
            if (src == null) return;
            src.playOnAwake = false;
            src.spatialBlend = 0.85f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            src.dopplerLevel = 0f;
        }

        private void StartCurrentTrack()
        {
            if (musicTracks == null || musicTracks.Length == 0) return;
            AudioClip clip = musicTracks[currentTrackIndex % musicTracks.Length];
            if (clip == null) return;
            trackElapsed = 0f;

            if (salon1Speaker != null)
            {
                salon1Speaker.clip = clip;
                salon1Speaker.loop = false;
                salon1Speaker.Play();
            }
            if (salon2Speaker != null)
            {
                salon2Speaker.clip = clip;
                salon2Speaker.loop = false;
                salon2Speaker.Play();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;

            // Advance playlist seamlessly
            if (musicTracks != null && musicTracks.Length > 0)
            {
                AudioClip activeClip = musicTracks[currentTrackIndex % musicTracks.Length];
                if (activeClip != null)
                {
                    trackElapsed += dt;
                    if (trackElapsed >= activeClip.length - 0.05f ||
                        (salon1Speaker != null && !salon1Speaker.isPlaying && activeClip.length > 0.1f))
                    {
                        currentTrackIndex = (currentTrackIndex + 1) % musicTracks.Length;
                        StartCurrentTrack();
                    }
                }
            }

            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayer>();
            if (scheduleDoorController == null)
            {
                GameObject dN = GameObject.Find("EsqChihuas_DoorLeaf_N_Pivot");
                if (dN != null) scheduleDoorController = dN.GetComponent<StorefrontDoorScheduleController>();
            }

            float openFactor = scheduleDoorController != null ? scheduleDoorController.CurrentLightingOpenFactor : 1.0f;

            float targetVol = 0f;
            float targetCutoff = 850f;
            float targetRoom = 0f;

            if (cachedPlayer != null)
            {
                Vector3 p = cachedPlayer.transform.position;
                bool insideSalons = IsInsideSalon(p);
                bool insideCorridor = IsInsideCorridorOrPasillo(p);
                bool insideAny = insideSalons || insideCorridor;

                if (insideSalons)
                {
                    targetVol = interiorMusicVolume * openFactor;
                    targetCutoff = 22000f;
                    targetRoom = roomToneVolume;
                }
                else if (insideCorridor)
                {
                    targetVol = corridorMusicVolume * openFactor;
                    targetCutoff = 3600f;
                    targetRoom = roomToneVolume * 0.7f;
                }
                else if (!insideAny)
                {
                    // Soft warm bleed outside Av. Juárez open entrance (0 when closed!)
                    float distToDoor = Vector3.Distance(p, new Vector3(-12.00f, 1.40f, -17.33f));
                    float bleed = Mathf.Clamp01(1.0f - distToDoor / 6.5f);
                    targetVol = exteriorBleedVolume * bleed * openFactor;
                    targetCutoff = 950f;
                    targetRoom = 0f;
                }
            }

            currentMusicGain = Mathf.MoveTowards(currentMusicGain, targetVol, dt * 0.35f);
            currentCutoffHz = Mathf.Lerp(currentCutoffHz, targetCutoff, Mathf.Clamp01(dt * 4.5f));
            currentRoomGain = Mathf.MoveTowards(currentRoomGain, targetRoom, dt * 0.25f);

            if (salon1Speaker != null) salon1Speaker.volume = currentMusicGain;
            if (salon2Speaker != null) salon2Speaker.volume = currentMusicGain;
            if (salon1Filter != null) salon1Filter.cutoffFrequency = currentCutoffHz;
            if (salon2Filter != null) salon2Filter.cutoffFrequency = currentCutoffHz;
            if (roomToneSource != null) roomToneSource.volume = currentRoomGain;
        }

        private static bool IsInsideSalon(Vector3 p)
        {
            if (p.y < -0.5f || p.y > 5.0f) return false;
            // Salón 1
            if (p.x >= -35.10f && p.x <= -18.10f && p.z >= -22.85f && p.z <= -15.40f) return true;
            // Salón 2
            if (p.x >= -51.65f && p.x <= -41.55f && p.z >= -28.85f && p.z <= -22.00f) return true;
            return false;
        }

        private static bool IsInsideCorridorOrPasillo(Vector3 p)
        {
            if (p.y < -0.5f || p.y > 4.5f) return false;
            // Entry Alcove & Pasillo
            if (p.x >= -18.20f && p.x <= -12.00f && p.z >= -18.60f && p.z <= -15.40f) return true;
            // BAÑOS corridor
            if (p.x >= -43.45f && p.x <= -34.95f && p.z >= -22.10f && p.z <= -20.70f) return true;
            return false;
        }
    }
}
