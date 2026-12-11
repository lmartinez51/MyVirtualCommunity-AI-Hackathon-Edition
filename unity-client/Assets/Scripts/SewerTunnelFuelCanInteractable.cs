using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Interactive gasoline jerrycan placed in the Sewer Tunnel rest chamber (Phase 3).
    /// Pressing [E] near a full can picks it up so the player can pour it into the
    /// nearby SewerTunnelGeneratorController. Once collected, the can tips over / empties
    /// visually so the chamber still looks natural and lived-in.
    /// </summary>
    public class SewerTunnelFuelCanInteractable : MonoBehaviour
    {
        public float interactionRadius = 2.10f;
        public SewerTunnelGeneratorController generator;

        private bool isCollected = false;
        private AudioSource audioSource;
        private AudioClip pickupClip;

        public bool IsCollected => isCollected;

        private void Awake()
        {
            if (Application.isPlaying)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0.85f;
                audioSource.volume = 0.65f;
                pickupClip = CreateCanClinkClip();
            }
        }

        public bool IsPlayerInRange(Vector3 playerPos)
        {
            if (isCollected) return false;
            return Vector3.Distance(playerPos, transform.position) <= interactionRadius;
        }

        public string GetPromptText(bool isSpanish)
        {
            if (isCollected) return "";
            return isSpanish
                ? "[E] Recoger bidón de gasolina"
                : "[E] Pick up gasoline can";
        }

        public bool Collect()
        {
            if (isCollected) return false;
            isCollected = true;

            SewerTunnelGeneratorController targetGen = generator != null
                ? generator
                : FindFirstObjectByType<SewerTunnelGeneratorController>();
            if (targetGen != null)
            {
                targetGen.AddCarriedFuelCan(1);
            }

            if (Application.isPlaying && audioSource != null && pickupClip != null)
            {
                audioSource.PlayOneShot(pickupClip, 0.72f);
            }

            // Tip the empty can onto its side on the dirt floor instead of vanishing into thin air.
            transform.localRotation = transform.localRotation * Quaternion.Euler(0f, 0f, 78f);
            transform.localPosition += new Vector3(0.08f, -0.09f, 0f);
            return true;
        }

        private static AudioClip CreateCanClinkClip()
        {
            int sr = 22050;
            float dur = 0.24f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            System.Random rng = new System.Random(3321);
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 16f);
                p1 += 2f * Mathf.PI * 320f / sr;
                p2 += 2f * Mathf.PI * 490f / sr;
                float slosh = ((float)rng.NextDouble() * 2f - 1f) * 0.25f * Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                data[i] = ((Mathf.Sin(p1) * 0.45f + Mathf.Sin(p2) * 0.28f) * env + slosh) * 0.65f;
            }
            AudioClip clip = AudioClip.Create("FuelCanPickupClink", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
