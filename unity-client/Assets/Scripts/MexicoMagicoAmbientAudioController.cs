using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Calm, low-volume ambient café music &amp; soft room-tone controller for México Mágico (Café Express-O):
    /// - Drives 1 spatialized 3D speaker AudioSource in the seating gallery with AudioLowPassFilter
    ///   plus 1 very quiet café room-tone AudioSource near the barista counter.
    /// - Intentionally much softer than La Esquina de Chihuas so guests can relax and converse over coffee.
    /// - Automatically fades music smoothly to silence when closed via
    ///   StorefrontDoorScheduleController.CurrentLightingOpenFactor, leaving only ultra-quiet room tone inside.
    /// </summary>
    public class MexicoMagicoAmbientAudioController : MonoBehaviour
    {
        [Header("Audio Clips")]
        public AudioClip[] musicTracks;
        public AudioClip roomToneClip;

        [Header("Speakers & Schedule Source")]
        public AudioSource mainSpeaker;
        public AudioLowPassFilter mainFilter;
        public AudioSource roomToneSource;
        public StorefrontDoorScheduleController scheduleDoorController;

        [Header("Tuning (Quiet Café Conversation Levels)")]
        [Range(0f, 1f)] public float interiorMusicVolume = 0.11f;
        [Range(0f, 1f)] public float exteriorBleedVolume = 0.032f;
        [Range(0f, 1f)] public float roomToneVolume = 0.024f;

        private FirstPersonPlayer cachedPlayer;
        private int currentTrackIndex = 0;
        private float trackElapsed = 0f;
        private float currentMusicGain = 0f;
        private float currentCutoffHz = 16500f;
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
            AudioSource speaker,
            AudioLowPassFilter filter,
            AudioSource rt,
            StorefrontDoorScheduleController doorCtrl)
        {
            musicTracks = tracks;
            roomToneClip = roomTone;
            mainSpeaker = speaker;
            mainFilter = filter;
            roomToneSource = rt;
            scheduleDoorController = doorCtrl;
            ConfigureSources();
        }

        private void ConfigureSources()
        {
            Setup3DSpeaker(mainSpeaker, 2.2f, 14.0f, 0.80f);
            Setup3DSpeaker(roomToneSource, 2.0f, 10.0f, 0.85f);
        }

        private static void Setup3DSpeaker(AudioSource src, float minDist, float maxDist, float spatialBlend)
        {
            if (src == null) return;
            src.playOnAwake = false;
            src.spatialBlend = spatialBlend;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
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

            if (mainSpeaker != null)
            {
                mainSpeaker.clip = clip;
                mainSpeaker.loop = false;
                mainSpeaker.Play();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;

            if (musicTracks != null && musicTracks.Length > 0)
            {
                AudioClip activeClip = musicTracks[currentTrackIndex % musicTracks.Length];
                if (activeClip != null)
                {
                    trackElapsed += dt;
                    if (trackElapsed >= activeClip.length - 0.05f ||
                        (mainSpeaker != null && !mainSpeaker.isPlaying && activeClip.length > 0.1f))
                    {
                        currentTrackIndex = (currentTrackIndex + 1) % musicTracks.Length;
                        StartCurrentTrack();
                    }
                }
            }

            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayer>();
            if (scheduleDoorController == null)
            {
                GameObject door = GameObject.Find("MexicoMagico_DoorLeaf_Pivot");
                if (door != null) scheduleDoorController = door.GetComponent<StorefrontDoorScheduleController>();
            }

            float openFactor = scheduleDoorController != null ? scheduleDoorController.CurrentLightingOpenFactor : 1.0f;

            float targetMusic = 0f;
            float targetCutoff = 900f;
            float targetRoom = 0f;

            if (cachedPlayer != null)
            {
                Vector3 p = cachedPlayer.transform.position;
                if (MexicoMagicoBaristaController.IsPointInsideMexicoMagicoInterior(p))
                {
                    targetMusic = interiorMusicVolume * openFactor;
                    targetCutoff = 16500f;
                    targetRoom = roomToneVolume * Mathf.Lerp(0.35f, 1.0f, openFactor);
                }
                else
                {
                    float dx = p.x - (-11.96f);
                    float dz = p.z - (-14.00f);
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist < 4.5f && openFactor > 0.05f)
                    {
                        float t = Mathf.Clamp01(1.0f - dist / 4.5f);
                        targetMusic = exteriorBleedVolume * t * t * openFactor;
                        targetCutoff = Mathf.Lerp(900f, 3800f, t);
                    }
                    targetRoom = 0f;
                }
            }

            currentMusicGain = Mathf.MoveTowards(currentMusicGain, targetMusic, dt * 0.25f);
            currentCutoffHz = Mathf.Lerp(currentCutoffHz, targetCutoff, Mathf.Clamp01(dt * 4.0f));
            currentRoomGain = Mathf.MoveTowards(currentRoomGain, targetRoom, dt * 0.20f);

            if (mainSpeaker != null) mainSpeaker.volume = currentMusicGain;
            if (mainFilter != null) mainFilter.cutoffFrequency = currentCutoffHz;
            if (roomToneSource != null) roomToneSource.volume = currentRoomGain;
        }
    }
}
