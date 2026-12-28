using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Character
{
    /// <summary>
    /// Constructs and manages the 3D presentation hierarchy for stylized Bobblehead characters.
    /// Handles mesh generation, material assignment, transform hierarchy, and asset cleanup.
    /// </summary>
    [ExecuteAlways]
    public class BobbleheadCharacter : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private BobbleheadConfig config;

        /// <summary>
        /// Project-owned character archetype identifier.
        /// </summary>
        public const string ArchetypeId = BobbleheadConfig.ArchetypeIdentifier;

        /// <summary>
        /// Reversible fallback switch: if set to true, reverts to the legacy pre-MVC_BobbleheadBase primitive assembly.
        /// </summary>
        public static bool UseLegacyPrimitiveAvatarFallback = false;

        // Named transform references for animation
        public Transform VisualRoot { get; private set; }
        public Transform Pelvis { get; private set; }
        public Transform Torso { get; private set; }
        public Transform HeadHinge { get; private set; }
        public Transform Head { get; private set; }
        public Transform LeftArmRoot { get; private set; }
        public Transform RightArmRoot { get; private set; }
        public Transform LeftForearm { get; private set; }
        public Transform RightForearm { get; private set; }
        public Transform LeftHand { get; private set; }
        public Transform RightHand { get; private set; }
        public Transform LeftLegRoot { get; private set; }
        public Transform RightLegRoot { get; private set; }
        public Transform LeftLowerLeg { get; private set; }
        public Transform RightLowerLeg { get; private set; }
        public Transform LeftFoot { get; private set; }
        public Transform RightFoot { get; private set; }
        public Transform LeftCrutchPivot { get; private set; }
        public Transform RightCrutchPivot { get; private set; }
        public BobbleheadConfig CurrentConfig => config;

        private readonly List<Mesh> _generatedMeshes = new List<Mesh>();
        private readonly Dictionary<string, Material> _materialCache = new Dictionary<string, Material>();

        public void Initialize(BobbleheadConfig characterConfig)
        {
            this.config = (characterConfig ?? BobbleheadConfig.CreatePlayerConfig()).Clone();
            BuildCharacter();
        }

        private void Awake()
        {
            EnsureCharacterBuilt();
        }

        private void OnEnable()
        {
            EnsureCharacterBuilt();
        }

        public void EnsureCharacterBuilt()
        {
            var existing = transform.Find("Avatar_Visual_Root");
            if (existing != null)
            {
                var mf = existing.GetComponentInChildren<MeshFilter>();
                var mr = existing.GetComponentInChildren<MeshRenderer>();
                if (mf != null && mf.sharedMesh != null && mr != null && mr.sharedMaterial != null)
                {
                    VisualRoot = existing;
                    CacheTransformReferences();
                    return;
                }
            }

            if (config != null)
            {
                BuildCharacter();
            }
        }

        public void CacheTransformReferences()
        {
            VisualRoot = transform.Find("Avatar_Visual_Root") ?? transform;
            Pelvis = FindChildRecursive(VisualRoot, "Pelvis");
            Torso = FindChildRecursive(VisualRoot, "Torso");
            HeadHinge = FindChildRecursive(VisualRoot, "Neck");
            Head = FindChildRecursive(VisualRoot, "Head");
            LeftArmRoot = FindChildRecursive(VisualRoot, "UpperArm_L") ?? FindChildRecursive(VisualRoot, "Left_Arm_Root");
            RightArmRoot = FindChildRecursive(VisualRoot, "UpperArm_R") ?? FindChildRecursive(VisualRoot, "Right_Arm_Root");
            LeftForearm = FindChildRecursive(VisualRoot, "Forearm_L");
            RightForearm = FindChildRecursive(VisualRoot, "Forearm_R");
            LeftHand = FindChildRecursive(VisualRoot, "Hand_L");
            RightHand = FindChildRecursive(VisualRoot, "Hand_R");
            LeftLegRoot = FindChildRecursive(VisualRoot, "Thigh_L") ?? FindChildRecursive(VisualRoot, "Left_Leg_Root");
            RightLegRoot = FindChildRecursive(VisualRoot, "Thigh_R") ?? FindChildRecursive(VisualRoot, "Right_Leg_Root");
            LeftLowerLeg = FindChildRecursive(VisualRoot, "Calf_L");
            RightLowerLeg = FindChildRecursive(VisualRoot, "Calf_R");
            LeftFoot = FindChildRecursive(VisualRoot, "Shoe_L");
            RightFoot = FindChildRecursive(VisualRoot, "Shoe_R");
            LeftCrutchPivot = FindChildRecursive(VisualRoot, "Crutch_Pivot_L");
            RightCrutchPivot = FindChildRecursive(VisualRoot, "Crutch_Pivot_R");
        }

        private Transform FindChildRecursive(Transform parent, string childName)
        {
            if (parent == null) return null;
            if (parent.name == childName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var res = FindChildRecursive(parent.GetChild(i), childName);
                if (res != null) return res;
            }
            return null;
        }

        private void CleanUpGeneratedMeshes()
        {
            for (int i = 0; i < _generatedMeshes.Count; i++)
            {
                if (_generatedMeshes[i] != null)
                {
                    if (Application.isPlaying) Destroy(_generatedMeshes[i]);
                    else DestroyImmediate(_generatedMeshes[i]);
                }
            }
            _generatedMeshes.Clear();
        }

        private void OnDestroy()
        {
            CleanUpGeneratedMeshes();

            foreach (var kvp in _materialCache)
            {
                if (kvp.Value != null)
                {
                    if (Application.isPlaying) Destroy(kvp.Value);
                    else DestroyImmediate(kvp.Value);
                }
            }
            _materialCache.Clear();
        }

        [ContextMenu("Rebuild Character")]
        public void BuildCharacter()
        {
            if (config == null) config = BobbleheadConfig.CreatePlayerConfig();

            // Clean up any procedural meshes from previous builds to prevent resource leaks
            CleanUpGeneratedMeshes();

            // Clear previous visual root if present
            var existing = transform.Find("Avatar_Visual_Root");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            GameObject root = new GameObject("Avatar_Visual_Root");
            root.transform.SetParent(transform, false);
            // If attached to a CharacterController, offset visual root by -skinWidth so shoe soles rest solidly on the floor
            var cc = GetComponentInParent<CharacterController>();
            float yOffset = cc != null ? -cc.skinWidth : 0f;
            root.transform.localPosition = new Vector3(0f, yOffset, 0f);
            root.transform.localRotation = Quaternion.identity;
            root.layer = 2; // Layer 2 = Ignore Raycast (camera never clips)
            VisualRoot = root.transform;

            bool isMvcPlayer = config.outfitType != BobbleheadOutfitType.WingSpotAttendant && !UseLegacyPrimitiveAvatarFallback;

            // Proportions adapted to body presentation while preserving ground level (0.00m) and target MVC_BobbleheadBase envelope
            float pelvisRadTop = 0.186f;
            float pelvisRadBot = 0.168f;
            float torsoRadTop = isMvcPlayer ? 0.218f : 0.23f;
            float torsoRadBot = isMvcPlayer ? 0.184f : 0.19f;

            if (config.bodyPresentation == BobbleheadBodyPresentation.Masculine)
            {
                pelvisRadTop = 0.185f;
                pelvisRadBot = 0.170f;
                torsoRadTop = isMvcPlayer ? 0.238f : 0.255f;
                torsoRadBot = 0.185f;
            }
            else if (config.bodyPresentation == BobbleheadBodyPresentation.Feminine)
            {
                pelvisRadTop = 0.196f;
                pelvisRadBot = 0.180f;
                torsoRadTop = isMvcPlayer ? 0.204f : 0.215f;
                torsoRadBot = 0.174f;
            }

            // 1. Pelvis / Waist (Y: 0.50m - aligns shoe soles precisely at Y = 0.00m, tucked cleanly inside jacket hem)
            Pelvis = CreatePart(root.transform, "Pelvis", new Vector3(0f, 0.50f, 0f));
            var pelvisMesh = TrackMesh(isMvcPlayer
                ? BobbleheadGeometry.CreateAnatomicalPelvisMesh(pelvisRadTop * 0.88f, pelvisRadTop * 0.70f, pelvisRadBot * 0.94f, pelvisRadBot * 0.76f, 0.16f, 8, 24)
                : BobbleheadGeometry.CreateTaperedCylinder(pelvisRadTop, pelvisRadBot, 0.16f, 18, false, true));
            AttachMeshRenderer(Pelvis.gameObject, pelvisMesh, GetMaterial("Pants", config.pantsColor, 0.12f));

            // Optional weathered former-professor overcoat hem around hips (seamless transition from torso, zero Z-fighting)
            if (config.hasWeatheredOvercoatSkirt)
            {
                var coatSkirt = CreatePart(Pelvis, "Overcoat_Skirt", new Vector3(0f, 0.012f, 0f));
                var coatSkirtMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(
                    pelvisRadTop * 1.03f,
                    pelvisRadBot * 1.15f,
                    0.215f,
                    22,
                    false,
                    false));
                AttachMeshRenderer(coatSkirt.gameObject, coatSkirtMesh, GetMaterial("Outerwear", config.outerwearColor, 0.12f));
            }

            // 2. Torso & Upper Clothing (Y: 0.14m from Pelvis) - contoured streetwear jacket silhouette
            Torso = CreatePart(Pelvis, "Torso", new Vector3(0f, 0.14f, 0f));
            var torsoMesh = TrackMesh(BobbleheadGeometry.CreateTorsoMesh(torsoRadTop * 1.08f, torsoRadTop * 0.76f, torsoRadBot, torsoRadBot * 0.82f, 0.34f, 24));
            AttachMeshRenderer(Torso.gameObject, torsoMesh, GetMaterial("Outerwear", config.outerwearColor, 0.12f));

            // 2a. Innerwear / Collar accent (framing neckline cleanly)
            var collarObj = CreatePart(Torso, "Collar_Accent", new Vector3(0f, 0.17f, 0.01f));
            var collarMesh = TrackMesh(BobbleheadGeometry.CreateCollarMesh(0.21f, 0.18f, 0.046f, 20));
            AttachMeshRenderer(collarObj.gameObject, collarMesh, GetMaterial("Innerwear", config.innerwearColor, 0.12f), false);

            // 2b. Name badge if configured
            if (config.hasNameBadge)
            {
                var badge = CreatePart(Torso, "Name_Badge", new Vector3(0.11f, 0.08f, 0.18f));
                badge.localScale = new Vector3(0.09f, 0.045f, 0.015f);
                var cubeMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.06f, 0.06f, 0.02f, 8));
                AttachMeshRenderer(badge.gameObject, cubeMesh, GetMaterial("GoldBadge", new Color(0.95f, 0.82f, 0.15f), 0.90f), false);

                // Floating text on badge
                var txtObj = new GameObject("Badge_Text");
                txtObj.transform.SetParent(badge, false);
                txtObj.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                var tm = txtObj.AddComponent<TextMesh>();
                tm.text = config.badgeText;
                tm.fontSize = 20;
                tm.characterSize = 0.015f;
                tm.alignment = TextAlignment.Center;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.color = Color.black;
            }

            // 2c. Gold chain + "BLC" pendant (El Señor de Los Suelos).
            // Torus ring around the neck base, a continuous chest-hugging Cuban
            // gold chain strand + interlocked links draped cleanly over the
            // torso front (computed directly from the exact torso surface +
            // clearance so ZERO segments sink inside the shirt), a bail loop,
            // and a flat gold plate with front-facing, depth-tested black "BLC"
            // text (never mirrored, never bleeding through the torso).
            if (config.hasGoldChain)
            {
                Material goldMat = GetEmissiveGoldMaterial();
                float torsoRxTop = torsoRadTop * 1.08f;
                float torsoRzTop = torsoRadTop * 0.76f;
                float torsoRxBot = torsoRadBot;
                float torsoRzBot = torsoRadBot * 0.82f;

                float SampleTorsoFrontZ(float x, float y)
                {
                    float t = Mathf.Clamp01((y + 0.17f) / 0.34f);
                    float profileT = t < 0.86f
                        ? Mathf.Pow(t / 0.86f, 0.85f)
                        : Mathf.Lerp(1.0f, 0.74f, (t - 0.86f) / 0.14f);
                    float rx = Mathf.Lerp(torsoRxBot, torsoRxTop, profileT);
                    float rz = Mathf.Lerp(torsoRzBot, torsoRzTop, profileT);
                    if (t > 0.28f && t < 0.88f)
                    {
                        float chestBulge = Mathf.Sin((t - 0.28f) / 0.60f * Mathf.PI) * 0.020f;
                        rz += chestBulge;
                        rx += chestBulge * 0.55f;
                    }
                    float sinP = Mathf.Clamp(x / Mathf.Max(0.05f, rx), -0.92f, 0.92f);
                    float cosP = Mathf.Sqrt(Mathf.Max(0.02f, 1f - sinP * sinP));
                    float frontSeam = (cosP > 0.92f && t < 0.88f) ? 0.004f * ((cosP - 0.92f) / 0.08f) : 0f;
                    return cosP * rz + frontSeam;
                }

                var chainTorus = CreatePart(Torso, "Gold_Chain_Torus", new Vector3(0f, 0.19f, 0.005f));
                var torusMesh = TrackMesh(BobbleheadGeometry.CreateTorusMesh(0.13f, 0.013f, 12, 28));
                AttachMeshRenderer(chainTorus.gameObject, torusMesh, goldMat, false);

                // Continuous V-shaped Cuban chain path from left collar torus,
                // over the upper chest, down into the pendant bail, and back up
                // to the right collar torus with +0.016 m clearance from chest.
                float chainClearance = 0.016f;
                Vector3[] chainPath = new[]
                {
                    new Vector3(-0.112f, 0.190f, 0.072f),
                    new Vector3(-0.108f, 0.184f, 0.122f),
                    new Vector3(-0.100f, 0.172f, SampleTorsoFrontZ(-0.100f, 0.170f) + chainClearance),
                    new Vector3(-0.088f, 0.152f, SampleTorsoFrontZ(-0.088f, 0.152f) + chainClearance),
                    new Vector3(-0.072f, 0.128f, SampleTorsoFrontZ(-0.072f, 0.128f) + chainClearance),
                    new Vector3(-0.054f, 0.102f, SampleTorsoFrontZ(-0.054f, 0.102f) + chainClearance),
                    new Vector3(-0.034f, 0.078f, SampleTorsoFrontZ(-0.034f, 0.078f) + chainClearance),
                    new Vector3(-0.014f, 0.060f, SampleTorsoFrontZ(-0.014f, 0.060f) + chainClearance),
                    new Vector3( 0.000f, 0.054f, SampleTorsoFrontZ( 0.000f, 0.054f) + chainClearance),
                    new Vector3( 0.014f, 0.060f, SampleTorsoFrontZ( 0.014f, 0.060f) + chainClearance),
                    new Vector3( 0.034f, 0.078f, SampleTorsoFrontZ( 0.034f, 0.078f) + chainClearance),
                    new Vector3( 0.054f, 0.102f, SampleTorsoFrontZ( 0.054f, 0.102f) + chainClearance),
                    new Vector3( 0.072f, 0.128f, SampleTorsoFrontZ( 0.072f, 0.128f) + chainClearance),
                    new Vector3( 0.088f, 0.152f, SampleTorsoFrontZ( 0.088f, 0.152f) + chainClearance),
                    new Vector3( 0.100f, 0.172f, SampleTorsoFrontZ( 0.100f, 0.170f) + chainClearance),
                    new Vector3( 0.108f, 0.184f, 0.122f),
                    new Vector3( 0.112f, 0.190f, 0.072f)
                };

                var chainStrand = CreatePart(Torso, "Gold_Chain_Strand", Vector3.zero);
                var strandMesh = TrackMesh(BobbleheadGeometry.CreateTubeAlongPath(chainPath, 0.010f, 10));
                AttachMeshRenderer(chainStrand.gameObject, strandMesh, goldMat, false);

                // Interlocked chunky Cuban links aligned smoothly along the continuous chain strand.
                var linkMesh = TrackMesh(BobbleheadGeometry.CreateStylizedLabelTag(0.024f, 0.015f, 0.012f));
                for (int i = 1; i < chainPath.Length - 1; i++)
                {
                    Vector3 segPos = Vector3.Lerp(chainPath[i], chainPath[i + 1], 0.5f);
                    Vector3 segDir = (chainPath[i + 1] - chainPath[i]).normalized;
                    if (segDir.sqrMagnitude < 1e-5f) continue;

                    Quaternion baseRot = Quaternion.LookRotation(Vector3.forward, segDir);
                    float roll = (i % 2 == 0) ? 18f : -18f;
                    var link = CreatePart(Torso, "Gold_Chain_Link", segPos);
                    link.localRotation = baseRot * Quaternion.Euler(0f, 0f, roll);
                    AttachMeshRenderer(link.gameObject, linkMesh, goldMat, false);
                }

                float pendantZ = SampleTorsoFrontZ(0f, 0.018f) + 0.017f;

                // Small bail ring joining the V apex of the chain directly into the pendant plate top.
                var bail = CreatePart(Torso, "Gold_Pendant_Bail", new Vector3(0f, 0.052f, pendantZ));
                var bailMesh = TrackMesh(BobbleheadGeometry.CreateStylizedLabelTag(0.022f, 0.016f, 0.014f));
                AttachMeshRenderer(bail.gameObject, bailMesh, goldMat, false);

                var pendant = CreatePart(Torso, "Gold_Pendant_Plate", new Vector3(0f, 0.016f, pendantZ));
                var plateMesh = TrackMesh(BobbleheadGeometry.CreateStylizedLabelTag(0.138f, 0.068f, 0.012f));
                AttachMeshRenderer(pendant.gameObject, plateMesh, goldMat, false);

                // Pendant lettering: rotated 180 deg around Y so Unity's -Z-facing TextMesh faces
                // outward (+Z) and reads "BLC" left-to-right from the front, placed 2 mm proud of
                // the plate's front face (+0.006 m) with a depth-tested, back-face-culled URP shader
                // so it never bleeds through the back of the character.
                var pendantTextObj = new GameObject("Pendant_Text");
                pendantTextObj.transform.SetParent(pendant, false);
                pendantTextObj.transform.localPosition = new Vector3(0f, 0f, 0.008f);
                pendantTextObj.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
                var pendantTm = pendantTextObj.AddComponent<TextMesh>();
                pendantTm.text = config.pendantText;
                pendantTm.fontSize = 32;
                pendantTm.characterSize = 0.02f;
                pendantTm.alignment = TextAlignment.Center;
                pendantTm.anchor = TextAnchor.MiddleCenter;
                pendantTm.color = Color.black;
                ApplyDepthTestedTextMaterial(pendantTm);
            }

            // 2d. Backpack if configured
            if (config.hasBackpack)
            {
                var backpack = CreatePart(Torso, "Backpack", new Vector3(0f, 0.04f, -0.16f));
                var backpackMesh = TrackMesh(BobbleheadGeometry.CreateBackpackMesh(0.28f, 0.32f, 0.14f));
                AttachMeshRenderer(backpack.gameObject, backpackMesh, GetMaterial("Backpack", config.backpackColor, 0.15f), false);
            }

            // 2e. Satchel if configured
            if (config.hasSatchel)
            {
                var satchel = CreatePart(Torso, "Satchel", new Vector3(0.22f, -0.06f, 0.04f), new Vector3(0f, 15f, -8f));
                var satchelMesh = TrackMesh(BobbleheadGeometry.CreateSatchelMesh(0.20f, 0.16f, 0.07f));
                AttachMeshRenderer(satchel.gameObject, satchelMesh, GetMaterial("Satchel", config.satchelColor, 0.25f), false);
            }

            // 3. Sculpted Anatomical Neck & Articulated Head Hinge
            var neck = CreatePart(Torso, "Neck", new Vector3(0f, 0.18f, 0f));
            var neckMesh = TrackMesh(isMvcPlayer
                ? BobbleheadGeometry.CreateAnatomicalNeckMesh(0.112f, 0.092f, 0.138f, 0.122f, 0.18f, 8, 20)
                : BobbleheadGeometry.CreateTaperedCylinder(0.08f, 0.09f, 0.09f, 14, false, false));
            AttachMeshRenderer(neck.gameObject, neckMesh, GetMaterial("Skin", config.skinColor, 0.18f));

            HeadHinge = CreatePart(neck, "Head_Hinge", new Vector3(0f, isMvcPlayer ? 0.055f : 0.06f, 0f));

            // 4. Stylized Bobblehead Head (MVC_BobbleheadBase target: ~44.8% head-to-height ratio, ~1.59m total height, zero neck gap)
            float effectiveHeadScale = isMvcPlayer ? config.headScale * 0.925f : config.headScale;
            float headLocalY = isMvcPlayer ? 0.320f * config.headScale : 0.25f * config.headScale;
            Head = CreatePart(HeadHinge, "Head", new Vector3(0f, headLocalY, 0f));
            Head.localScale = Vector3.one * effectiveHeadScale;
            var headMesh = TrackMesh(BobbleheadGeometry.CreateStylizedHead(config.faceShape));
            AttachMeshRenderer(Head.gameObject, headMesh, GetMaterial("Skin", config.skinColor, 0.18f));

            // 5. Facial Features (adapted to face shape)
            BuildFace(Head);

            // 5b. Facial Hair (stubble, mustache, goatee, full beard)
            BuildFacialHair(Head);

            // 6. Hair & Headwear (independently layered for MVC_BobbleheadBase)
            BuildHairAndHeadwear(Head);

            // 7. Left & Right Arms
            BuildArm(Torso, true);
            BuildArm(Torso, false);

            // 7b. Optional weathered matte-gray aluminum underarm crutches (hinged cleanly at Torso underarms)
            LeftCrutchPivot = null;
            RightCrutchPivot = null;
            if (config.hasUnderarmCrutches)
            {
                BuildUnderarmCrutch(Torso, true);
                BuildUnderarmCrutch(Torso, false);
            }

            // 8. Left & Right Legs
            BuildLeg(Pelvis, true);
            BuildLeg(Pelvis, false);
        }

        private void BuildFace(Transform headParent)
        {
            // Keep eye base smoothness matte/satin so directional flashlights at oblique
            // side angles never wash an entire iris/pupil solid white (the dedicated
            // Catchlight disc supplies the crisp eye highlight).
            Material scleraMat = GetMaterial("EyeWhite", new Color(0.98f, 0.98f, 0.98f), 0.18f);
            Material irisMat = GetMaterial("Iris", config.eyeColor, 0.15f);
            Material pupilMat = GetMaterial("Pupil", config.pupilColor, 0.10f);
            Material specMat = GetMaterial("Specular", Color.white, 0.20f);
            Material browMat = GetMaterial("Brow", config.eyebrowColor, 0.10f);
            Color noseColor = Color.Lerp(config.skinColor, new Color(0.88f, 0.65f, 0.58f), 0.12f);
            Material noseMat = GetMaterial("Nose", noseColor, 0.18f);
            Material lipMat = GetMaterial("Lip", config.lipColor, 0.25f);
            Color blendedBlush = Color.Lerp(config.skinColor, new Color(config.blushColor.r, config.blushColor.g, config.blushColor.b, 1f), config.blushColor.a * 0.40f);
            Material blushMat = GetMaterial("Blush", blendedBlush, 0.10f);

            // Strictly monotonic Z-layer bulges so sclera never protrudes through the iris or pupil at oblique angles.
            var eyeDiscMesh = TrackMesh(BobbleheadGeometry.CreateCurvedDisc(0.065f, 0.075f, 0.005f, 16));
            var irisDiscMesh = TrackMesh(BobbleheadGeometry.CreateCurvedDisc(0.045f, 0.052f, 0.0035f, 16));
            var pupilDiscMesh = TrackMesh(BobbleheadGeometry.CreateCurvedDisc(0.026f, 0.030f, 0.002f, 14));
            var specDiscMesh = TrackMesh(BobbleheadGeometry.CreateCurvedDisc(0.012f, 0.014f, 0.001f, 10));

            // Face-shape adapted feature positioning coordinates
            float eyeY = 0.02f;
            float eyeZ = 0.285f;
            float eyeX = 0.125f;
            float browY = 0.13f;
            float browZ = 0.295f;
            float mouthY = -0.125f;
            float mouthZ = 0.316f;
            float noseY = -0.020f;
            float noseZ = 0.312f;
            float blushY = -0.068f;
            float blushZ = 0.292f;
            float earX = 0.335f;
            float earY = 0.02f;

            if (config.faceShape == BobbleheadFaceShape.Oval)
            {
                eyeY = 0.030f;
                eyeX = 0.118f;
                browY = 0.145f;
                browZ = 0.268f;
                mouthY = -0.135f;
                mouthZ = 0.308f;
                noseZ = 0.308f;
                blushY = -0.072f;
                blushZ = 0.286f;
                earX = 0.310f;
                earY = 0.030f;
            }
            else if (config.faceShape == BobbleheadFaceShape.Angular)
            {
                eyeY = 0.020f;
                eyeX = 0.128f;
                browY = 0.130f;
                browZ = 0.298f;
                mouthY = -0.120f;
                mouthZ = 0.320f;
                noseZ = 0.316f;
                blushY = -0.065f;
                blushZ = 0.296f;
                earX = 0.340f;
            }

            // Left & Right Eye Pairs
            float[] eyeXs = { -eyeX, eyeX };
            for (int i = 0; i < 2; i++)
            {
                float x = eyeXs[i];
                float sign = i == 0 ? -1f : 1f;

                // Eye Socket / Sclera (no self-shadow)
                var eye = CreatePart(headParent, i == 0 ? "Eye_L" : "Eye_R", new Vector3(x, eyeY, eyeZ), new Vector3(0f, sign * 6f, 0f));
                AttachMeshRenderer(eye.gameObject, eyeDiscMesh, scleraMat, false);

                // Iris (base z=0.0065 strictly in front of sclera center peak z=0.005)
                var iris = CreatePart(eye, "Iris", new Vector3(0f, -0.004f, 0.0065f));
                AttachMeshRenderer(iris.gameObject, irisDiscMesh, irisMat, false);

                // Pupil (base z=0.0045 strictly in front of iris peak z=0.0035)
                var pupil = CreatePart(iris, "Pupil", new Vector3(0f, 0f, 0.0045f));
                AttachMeshRenderer(pupil.gameObject, pupilDiscMesh, pupilMat, false);

                // Specular Highlight (catchlight at top-right of pupil, base z=0.003 in front of pupil peak z=0.002)
                var spec = CreatePart(pupil, "Catchlight", new Vector3(0.012f, 0.014f, 0.003f));
                AttachMeshRenderer(spec.gameObject, specDiscMesh, specMat, false);

                // Arched 3D Eyebrow with tapered tail (rotated flush against Oval forehead brow ridge)
                Vector3 browRot = config.faceShape == BobbleheadFaceShape.Oval
                    ? new Vector3(-16f, sign * 18f, 0f)
                    : new Vector3(0f, sign * 6f, 0f);
                var brow = CreatePart(headParent, i == 0 ? "Brow_L" : "Brow_R", new Vector3(x, browY, browZ), browRot);
                var browMesh = TrackMesh(BobbleheadGeometry.CreateStylizedEyebrow(i == 0));
                AttachMeshRenderer(brow.gameObject, browMesh, browMat, false);

                // Cheerful blush accent resting conformally on cheek surface
                var blush = CreatePart(headParent, i == 0 ? "Blush_L" : "Blush_R", new Vector3(x * 1.24f, blushY, blushZ), new Vector3(6f, sign * 24f, 0f));
                var blushMesh = TrackMesh(BobbleheadGeometry.CreateCurvedDisc(0.044f, 0.026f, 0.008f, 14));
                AttachMeshRenderer(blush.gameObject, blushMesh, blushMat, false);
            }

            // Nose (sculpted nasal bridge + rounded tip + alar wings blending with face)
            var nose = CreatePart(headParent, "Nose", new Vector3(0f, noseY, noseZ));
            var noseMesh = TrackMesh(BobbleheadGeometry.CreateStylizedButtonNose());
            AttachMeshRenderer(nose.gameObject, noseMesh, noseMat, true);

            // Mouth (friendly upward-curving smile arc)
            var mouth = CreatePart(headParent, "Mouth", new Vector3(0f, mouthY, mouthZ));
            var mouthMesh = TrackMesh(BobbleheadGeometry.CreateStylizedMouth());
            AttachMeshRenderer(mouth.gameObject, mouthMesh, lipMat, false);

            // Left & Right Sculpted C-Cup Ears
            for (int i = 0; i < 2; i++)
            {
                bool isLeftEar = i == 0;
                float sign = isLeftEar ? -1f : 1f;
                var ear = CreatePart(headParent, isLeftEar ? "Ear_L" : "Ear_R", new Vector3(sign * (earX - 0.008f), earY, -0.01f), new Vector3(0f, sign * 14f, 0f));
                var earMesh = TrackMesh(BobbleheadGeometry.CreateStylizedEarMesh(isLeftEar));
                AttachMeshRenderer(ear.gameObject, earMesh, GetMaterial("Skin", config.skinColor, 0.18f), true);
            }

            // Glasses frame (if enabled)
            if (config.hasGlasses)
            {
                float glassesZ = config.hasUnderarmCrutches ? (eyeZ + 0.044f) : (eyeZ + 0.024f);
                float frameRad = config.hasUnderarmCrutches ? 0.068f : 0.054f;
                var glasses = CreatePart(headParent, "Glasses", new Vector3(0f, eyeY, glassesZ));
                var glassesMesh = TrackMesh(BobbleheadGeometry.CreateGlassesMesh(eyeX * 2f, frameRad, 0.013f, 0.24f));
                AttachMeshRenderer(glasses.gameObject, glassesMesh, GetMaterial("Glasses", config.glassesColor, 0.40f), false);
            }
        }

        private void BuildFacialHair(Transform headParent)
        {
            if (config.facialHair == BobbleheadFacialHair.None) return;

            Color effectiveFacialHairColor = config.facialHairColor.a > 0.01f
                ? config.facialHairColor
                : config.hairColor;
            Material facialHairMat = GetMaterial("FacialHair", effectiveFacialHairColor, 0.12f);
            float zOffset = config.faceShape == BobbleheadFaceShape.Angular ? 0.005f : 0f;
            float mouthY = config.faceShape == BobbleheadFaceShape.Oval ? -0.135f : (config.faceShape == BobbleheadFaceShape.Angular ? -0.120f : -0.125f);
            float mouthZ = config.faceShape == BobbleheadFaceShape.Angular ? 0.320f : (config.faceShape == BobbleheadFaceShape.Oval ? 0.308f : 0.316f);

            if (config.facialHair == BobbleheadFacialHair.SubtleStubble)
            {
                var stubble = CreatePart(headParent, "Stubble", Vector3.zero);
                var stubbleMesh = TrackMesh(BobbleheadGeometry.CreateStubbleMesh(0.334f, 0.314f, 0.13f));
                AttachMeshRenderer(stubble.gameObject, stubbleMesh, GetMaterial("Stubble", Color.Lerp(config.skinColor, config.hairColor, 0.55f), 0.08f), false);
            }
            else if (config.facialHair == BobbleheadFacialHair.Mustache)
            {
                var mustache = CreatePart(headParent, "Mustache", new Vector3(0f, mouthY + 0.045f, mouthZ + 0.018f + zOffset));
                var mustacheMesh = TrackMesh(BobbleheadGeometry.CreateMustacheMesh(0.13f, 0.032f, 0.025f));
                AttachMeshRenderer(mustache.gameObject, mustacheMesh, facialHairMat, false);
            }
            else if (config.facialHair == BobbleheadFacialHair.ThickMustache)
            {
                // Volumetric bushy chevron Mexican mustache rooted flush on the upper lip surface
                float headRx = config.faceShape == BobbleheadFaceShape.Angular ? 0.3366f : (config.faceShape == BobbleheadFaceShape.Oval ? 0.3069f : 0.33f);
                float headRy = config.faceShape == BobbleheadFaceShape.Angular ? 0.34475f : (config.faceShape == BobbleheadFaceShape.Oval ? 0.36575f : 0.35f);
                float headRz = config.faceShape == BobbleheadFaceShape.Angular ? 0.31465f : 0.31f;

                var mustache = CreatePart(headParent, "Mustache_Thick", Vector3.zero);
                var mustacheMesh = TrackMesh(BobbleheadGeometry.CreateSculptedThickMustacheMesh(headRx, headRy, headRz, config.faceShape));
                AttachMeshRenderer(mustache.gameObject, mustacheMesh, facialHairMat, false);
            }
            else if (config.facialHair == BobbleheadFacialHair.Goatee)
            {
                var goatee = CreatePart(headParent, "Goatee", new Vector3(0f, mouthY - 0.040f, mouthZ + 0.005f + zOffset));
                var goateeMesh = TrackMesh(BobbleheadGeometry.CreateGoateeMesh(0.065f, 0.065f, 0.028f));
                AttachMeshRenderer(goatee.gameObject, goateeMesh, facialHairMat, false);
            }
            else if (config.facialHair == BobbleheadFacialHair.FullBeard)
            {
                if (config.hasUnderarmCrutches)
                {
                    float headRx = config.faceShape == BobbleheadFaceShape.Angular ? 0.3366f : (config.faceShape == BobbleheadFaceShape.Oval ? 0.3069f : 0.33f);
                    float headRy = config.faceShape == BobbleheadFaceShape.Angular ? 0.34475f : (config.faceShape == BobbleheadFaceShape.Oval ? 0.36575f : 0.35f);
                    float headRz = config.faceShape == BobbleheadFaceShape.Angular ? 0.31465f : 0.31f;

                    var beard = CreatePart(headParent, "Beard", Vector3.zero);
                    var beardMesh = TrackMesh(BobbleheadGeometry.CreateSculptedFullBeardMesh(headRx, headRy, headRz));
                    AttachMeshRenderer(beard.gameObject, beardMesh, facialHairMat, false);

                    var mustache = CreatePart(headParent, "Mustache", new Vector3(0f, mouthY + 0.036f, mouthZ + 0.015f + zOffset));
                    mustache.localScale = new Vector3(1.18f, 1.15f, 1.05f);
                    var mustacheMesh = TrackMesh(BobbleheadGeometry.CreateMustacheMesh(0.135f, 0.034f, 0.024f));
                    AttachMeshRenderer(mustache.gameObject, mustacheMesh, facialHairMat, false);
                }
                else
                {
                    var beard = CreatePart(headParent, "Beard", Vector3.zero);
                    var beardMesh = TrackMesh(BobbleheadGeometry.CreateBeardMesh(0.338f, 0.318f, 0.16f));
                    AttachMeshRenderer(beard.gameObject, beardMesh, facialHairMat, false);

                    var mustache = CreatePart(headParent, "Mustache", new Vector3(0f, mouthY + 0.045f, mouthZ + 0.018f + zOffset));
                    var mustacheMesh = TrackMesh(BobbleheadGeometry.CreateMustacheMesh(0.13f, 0.032f, 0.025f));
                    AttachMeshRenderer(mustache.gameObject, mustacheMesh, facialHairMat, false);
                }
            }
        }

        private void BuildHairAndHeadwear(Transform headParent)
        {
            Material hairMat = GetMaterial("Hair", config.hairColor, 0.12f);
            Material headwearMat = GetMaterial("Headwear", config.headwearColor, 0.10f);
            Material accentMat = GetMaterial("HeadwearAccent", config.headwearAccentColor, 0.20f);

            float earX = config.faceShape == BobbleheadFaceShape.Oval ? 0.310f : (config.faceShape == BobbleheadFaceShape.Angular ? 0.340f : 0.335f);
            float browY = config.faceShape == BobbleheadFaceShape.Oval ? 0.145f : 0.130f;

            // Specialized clean fitted winter beanie + under-beanie temple/nape hair for El Riman
            // (eliminates hair-base & bang clipping through beanie brim)
            if (config.hasUnderarmCrutches && config.headwear == BobbleheadHeadwearType.WinterBeanie)
            {
                float headRx = config.faceShape == BobbleheadFaceShape.Angular ? 0.3366f : (config.faceShape == BobbleheadFaceShape.Oval ? 0.3069f : 0.33f);
                float headRy = config.faceShape == BobbleheadFaceShape.Angular ? 0.34475f : (config.faceShape == BobbleheadFaceShape.Oval ? 0.36575f : 0.35f);
                float headRz = config.faceShape == BobbleheadFaceShape.Angular ? 0.31465f : 0.31f;

                var fittedBeanie = CreatePart(headParent, "Beanie_Cap", Vector3.zero);
                var fittedBeanieMesh = TrackMesh(BobbleheadGeometry.CreateFittedKnitBeanieMesh(headRx, headRy, headRz));
                AttachMeshRenderer(fittedBeanie.gameObject, fittedBeanieMesh, headwearMat);

                // Neat salt-and-pepper sideburns emerging directly under the beanie brim into the full beard
                for (int i = 0; i < 2; i++)
                {
                    float sign = i == 0 ? -1f : 1f;
                    var sideburn = CreatePart(headParent, i == 0 ? "Sideburn_L" : "Sideburn_R",
                        new Vector3(sign * (headRx * 0.945f), 0.032f, 0.088f),
                        new Vector3(4f, sign * 15f, 0f));
                    sideburn.localScale = new Vector3(0.042f, 0.125f, 0.056f);
                    var sbMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.48f, 0.38f, 1.0f, 10, true, true));
                    AttachMeshRenderer(sideburn.gameObject, sbMesh, hairMat, false);
                }

                // Subtle nape hair tuck cleanly underneath the back edge of the beanie (no top clipping)
                var napeTuft = CreatePart(headParent, "Hair_Nape", new Vector3(0f, -0.008f, -headRz * 0.90f), new Vector3(14f, 0f, 0f));
                napeTuft.localScale = new Vector3(0.24f, 0.055f, 0.055f);
                var napeMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.85f, 0.72f, 1.0f, 14, true, true));
                AttachMeshRenderer(napeTuft.gameObject, napeMesh, hairMat, false);
                return;
            }

            // NPC / Elena Morales Exclusive Style (100% isolated from player headwear changes)
            if (config.hairStyle == BobbleheadHairType.AttendantBun)
            {
                // 1. Sleek Parted Hair Base
                var hairCap = CreatePart(headParent, "Hair_Base", new Vector3(0f, 0.07f, -0.03f));
                hairCap.localScale = new Vector3(1.02f, 1.02f, 1.04f);
                var hairCapMesh = TrackMesh(BobbleheadGeometry.CreateBeanieCap(0.335f, 0.31f, 0.06f, underHeadwear: true));
                AttachMeshRenderer(hairCap.gameObject, hairCapMesh, hairMat);

                // 2. High Attendant Bun at Crown / Rear
                var bun = CreatePart(headParent, "Attendant_Bun", new Vector3(0f, 0.26f, -0.22f));
                bun.localScale = new Vector3(1.0f, 1.0f, 1.0f);
                var bunMesh = TrackMesh(BobbleheadGeometry.CreateSleeveCap(0.11f, 0.09f, 16));
                AttachMeshRenderer(bun.gameObject, bunMesh, hairMat);

                // 3. Wing Spot Signature Red Visor / Headband (Only for Wing Spot Attendants)
                if (config.outfitType == BobbleheadOutfitType.WingSpotAttendant)
                {
                    var visorBand = CreatePart(headParent, "Visor_Band", new Vector3(0f, 0.155f, 0.00f), new Vector3(-6f, 0f, 0f));
                    visorBand.localScale = new Vector3(1.02f, 1.0f, 0.98f);
                    var bandMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.342f, 0.342f, 0.048f, 20));
                    AttachMeshRenderer(visorBand.gameObject, bandMesh, headwearMat);

                    // 4. Visor Bill
                    var visorBill = CreatePart(headParent, "Visor_Bill", new Vector3(0f, 0.150f, 0.25f), new Vector3(10f, 0f, 0f));
                    visorBill.localScale = new Vector3(1.45f, 1.0f, 1.10f);
                    var billMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.14f, 0.16f, 0.022f, 16));
                    AttachMeshRenderer(visorBill.gameObject, billMesh, headwearMat);
                }
                return;
            }

            // Resolve effective hairstyle & headwear (supporting legacy StreetBeanie enum if passed programmatically)
            BobbleheadHairType effectiveHair = config.hairStyle == BobbleheadHairType.StreetBeanie
                ? BobbleheadHairType.CasualShort
                : config.hairStyle;
            BobbleheadHeadwearType effectiveHeadwear = config.hairStyle == BobbleheadHairType.StreetBeanie
                ? BobbleheadHeadwearType.WinterBeanie
                : config.headwear;

            bool hasHat = effectiveHeadwear != BobbleheadHeadwearType.None;

            // =========================================================================
            // STEP 1: Build Selected Hairstyle (tucking upper crown when under headwear)
            // =========================================================================
            if (effectiveHair == BobbleheadHairType.CasualShort)
            {
                var hairCap = CreatePart(headParent, "Hair_Base", new Vector3(0f, 0.08f, -0.03f));
                hairCap.localScale = new Vector3(1.02f, 1.02f, 1.04f);
                var capMesh = TrackMesh(BobbleheadGeometry.CreateBeanieCap(earX * 1.01f, 0.31f, 0.05f, underHeadwear: hasHat));
                AttachMeshRenderer(hairCap.gameObject, capMesh, hairMat);

                // Neat side-swept front fringe peeking below cap/beanie band
                float fringeY = hasHat ? browY + 0.010f : browY + 0.015f;
                var fringe = CreatePart(headParent, "Hair_Fringe", new Vector3(-0.04f, fringeY, 0.278f), new Vector3(12f, 10f, -8f));
                fringe.localScale = new Vector3(0.22f, 0.046f, 0.04f);
                var fringeMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.11f, 0.07f, 0.055f, 12));
                AttachMeshRenderer(fringe.gameObject, fringeMesh, hairMat);

                for (int i = 0; i < 2; i++)
                {
                    float sign = i == 0 ? -1f : 1f;
                    var sideburn = CreatePart(headParent, i == 0 ? "Sideburn_L" : "Sideburn_R", new Vector3(sign * (earX - 0.035f), 0.04f, 0.12f));
                    sideburn.localScale = new Vector3(0.035f, 0.09f, 0.04f);
                    var sbMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.04f, 0.02f, 0.09f, 8));
                    AttachMeshRenderer(sideburn.gameObject, sbMesh, hairMat);
                }
            }
            else if (effectiveHair == BobbleheadHairType.ShortTexturedCrop)
            {
                var cropCap = CreatePart(headParent, "Hair_Crop", new Vector3(0f, 0.09f, -0.02f));
                cropCap.localScale = new Vector3(1.03f, 1.03f, 1.04f);
                var capMesh = TrackMesh(BobbleheadGeometry.CreateBeanieCap(earX * 1.02f, 0.32f, 0.04f, underHeadwear: hasHat));
                AttachMeshRenderer(cropCap.gameObject, capMesh, hairMat);

                float tuftY = hasHat ? browY + 0.012f : browY + 0.02f;
                var centerTuft = CreatePart(headParent, "Hair_Tuft_Center", new Vector3(0f, tuftY, 0.278f), new Vector3(18f, 0f, 0f));
                centerTuft.localScale = new Vector3(0.10f, 0.04f, 0.04f);
                var tuftMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.05f, 0.03f, 0.05f, 8));
                AttachMeshRenderer(centerTuft.gameObject, tuftMesh, hairMat);

                var leftTuft = CreatePart(headParent, "Hair_Tuft_L", new Vector3(-0.09f, tuftY - 0.005f, 0.268f), new Vector3(15f, -12f, 8f));
                leftTuft.localScale = new Vector3(0.08f, 0.04f, 0.04f);
                AttachMeshRenderer(leftTuft.gameObject, tuftMesh, hairMat);

                var rightTuft = CreatePart(headParent, "Hair_Tuft_R", new Vector3(0.09f, tuftY - 0.005f, 0.268f), new Vector3(15f, 12f, -8f));
                rightTuft.localScale = new Vector3(0.08f, 0.04f, 0.04f);
                AttachMeshRenderer(rightTuft.gameObject, tuftMesh, hairMat);

                for (int i = 0; i < 2; i++)
                {
                    float sign = i == 0 ? -1f : 1f;
                    var sideburn = CreatePart(headParent, i == 0 ? "Sideburn_L" : "Sideburn_R", new Vector3(sign * (earX - 0.035f), 0.04f, 0.12f));
                    sideburn.localScale = new Vector3(0.035f, 0.08f, 0.04f);
                    var sbMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.04f, 0.02f, 0.08f, 8));
                    AttachMeshRenderer(sideburn.gameObject, sbMesh, hairMat);
                }
            }
            else if (effectiveHair == BobbleheadHairType.AfroCurly)
            {
                var afro = CreatePart(headParent, "Hair_Afro", new Vector3(0f, 0.08f, -0.02f));
                var afroMesh = TrackMesh(BobbleheadGeometry.CreateAfroMesh(earX * 1.14f, 0.39f, 0.37f, 16, 24, underHeadwear: hasHat));
                AttachMeshRenderer(afro.gameObject, afroMesh, hairMat);
            }
            else if (effectiveHair == BobbleheadHairType.SidePartedWavy)
            {
                var hairCap = CreatePart(headParent, "Hair_Base", new Vector3(0f, 0.08f, -0.03f));
                hairCap.localScale = new Vector3(1.03f, 1.03f, 1.05f);
                var capMesh = TrackMesh(BobbleheadGeometry.CreateBeanieCap(earX * 1.02f, 0.32f, 0.05f, underHeadwear: hasHat));
                AttachMeshRenderer(hairCap.gameObject, capMesh, hairMat);

                float waveY = hasHat ? browY + 0.008f : browY + 0.03f;
                var wave = CreatePart(headParent, "Hair_Wavy", new Vector3(-0.11f, waveY, 0.21f), new Vector3(10f, 25f, -15f));
                wave.localScale = new Vector3(0.17f, hasHat ? 0.085f : 0.12f, 0.06f);
                var waveMesh = TrackMesh(BobbleheadGeometry.CreateCurvedDisc(0.18f, 0.12f, 0.04f, 14));
                AttachMeshRenderer(wave.gameObject, waveMesh, hairMat);

                for (int i = 0; i < 2; i++)
                {
                    float sign = i == 0 ? -1f : 1f;
                    var sideburn = CreatePart(headParent, i == 0 ? "Sideburn_L" : "Sideburn_R", new Vector3(sign * (earX - 0.035f), 0.03f, 0.10f));
                    sideburn.localScale = new Vector3(0.04f, 0.11f, 0.05f);
                    var sbMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.045f, 0.025f, 0.11f, 8));
                    AttachMeshRenderer(sideburn.gameObject, sbMesh, hairMat);
                }
            }
            else if (effectiveHair == BobbleheadHairType.HighPonytail)
            {
                var hairCap = CreatePart(headParent, "Hair_Base", new Vector3(0f, 0.08f, -0.03f));
                hairCap.localScale = new Vector3(1.02f, 1.02f, 1.04f);
                var capMesh = TrackMesh(BobbleheadGeometry.CreateBeanieCap(earX * 1.01f, 0.31f, 0.05f, underHeadwear: hasHat));
                AttachMeshRenderer(hairCap.gameObject, capMesh, hairMat);

                // When wearing a cap or beanie, the ponytail emerges cleanly through the rear hat opening
                float tieY = hasHat ? 0.16f : 0.22f;
                float tieZ = hasHat ? -0.31f : -0.30f;
                var hairTie = CreatePart(headParent, "Hair_Tie", new Vector3(0f, tieY, tieZ), new Vector3(-25f, 0f, 0f));
                hairTie.localScale = new Vector3(0.10f, 0.10f, 0.05f);
                var tieMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.05f, 0.05f, 0.04f, 12));
                AttachMeshRenderer(hairTie.gameObject, tieMesh, accentMat);

                var plume = CreatePart(headParent, "Hair_Ponytail", new Vector3(0f, tieY, tieZ - 0.02f), new Vector3(-20f, 0f, 0f));
                var plumeMesh = TrackMesh(BobbleheadGeometry.CreatePonytailPlume(0.32f, 0.085f, 0.10f, 0.04f));
                AttachMeshRenderer(plume.gameObject, plumeMesh, hairMat);

                for (int i = 0; i < 2; i++)
                {
                    float sign = i == 0 ? -1f : 1f;
                    var sideburn = CreatePart(headParent, i == 0 ? "Sideburn_L" : "Sideburn_R", new Vector3(sign * (earX - 0.035f), 0.03f, 0.10f));
                    sideburn.localScale = new Vector3(0.03f, 0.09f, 0.035f);
                    var sbMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.035f, 0.02f, 0.09f, 8));
                    AttachMeshRenderer(sideburn.gameObject, sbMesh, hairMat);
                }
            }
            else if (effectiveHair == BobbleheadHairType.LongShoulderHair)
            {
                // Layered, flowing golden-blonde long hair inspired by El Yuri ("La Yuri"):
                // swept-back forehead crown, solid continuous wavy back mane with feathered ends,
                // deeper honey underlayer, sun-bleached highlight ribbons, and forward shoulder locks.
                Material maneBaseMat = GetMaterial("Hair", config.hairColor, 0.24f);
                Material honeyShadowMat = GetMaterial(
                    "HairUnderLayer",
                    Color.Lerp(config.hairColor, new Color(0.68f, 0.50f, 0.20f), 0.34f),
                    0.22f);
                Material sunHighlightMat = GetMaterial(
                    "HairHighlight",
                    Color.Lerp(config.hairColor, new Color(1.0f, 0.94f, 0.68f), 0.42f),
                    0.26f);

                // 1. Sculpted swept-back hair crown (Widow's peak + entradas; castShadows=false eliminates horizontal self-shadow band)
                var hairCrown = CreatePart(headParent, "Hair_Crown", new Vector3(0f, 0.02f, -0.01f));
                var crownMesh = TrackMesh(BobbleheadGeometry.CreateLongSweptHairCrownMesh(earX * 1.040f, 0.365f, 0.334f, 16, 36));
                AttachMeshRenderer(hairCrown.gameObject, crownMesh, maneBaseMat, false);

                // 2. Continuous solid-thickness flowing mane wrapping back & sides well below the shoulders (casts ground shadow)
                var backMane = CreatePart(headParent, "Hair_BackMane", new Vector3(0f, 0.04f, -0.015f));
                var maneMesh = TrackMesh(BobbleheadGeometry.CreateLongFlowingManeMesh(earX * 1.028f, 0.326f, 0.68f, 18, 36));
                AttachMeshRenderer(backMane.gameObject, maneMesh, maneBaseMat, true);

                // 3. Deeper golden underlayer cleanly inset inward so it never pokes through mid-back
                var underLayer = CreatePart(headParent, "Hair_BackUnderLayer", new Vector3(0f, 0.02f, -0.032f));
                var underMesh = TrackMesh(BobbleheadGeometry.CreateLongFlowingManeMesh(earX * 0.91f, 0.280f, 0.69f, 14, 28));
                AttachMeshRenderer(underLayer.gameObject, underMesh, honeyShadowMat, false);

                // 4. Fuller vertical shoulder-draping wavy locks framing cheeks/shoulders without covering shirt text or clipping pole
                for (int s = -1; s <= 1; s += 2)
                {
                    string side = s < 0 ? "L" : "R";
                    var frontLock = CreatePart(
                        headParent,
                        $"Hair_FrontShoulder_{side}",
                        new Vector3(s * (earX * 0.87f), 0.01f, 0.025f),
                        new Vector3(-4f, s * 14f, -s * 4f));
                    var frontLockMesh = TrackMesh(BobbleheadGeometry.CreateFlowingHairLockRibbonMesh(
                        length: 0.42f,
                        width: 0.090f,
                        thickness: 0.042f,
                        waveAmp: 0.012f,
                        curlOut: 0.010f));
                    AttachMeshRenderer(frontLock.gameObject, frontLockMesh, s < 0 ? maneBaseMat : sunHighlightMat, false);

                    // Soft swept temple wisps tucked cleanly behind the receding "entradas" hairline
                    var templeWisp = CreatePart(
                        headParent,
                        $"Hair_TempleSweep_{side}",
                        new Vector3(s * (earX * 0.89f), 0.04f, 0.02f),
                        new Vector3(8f, s * 22f, -s * 6f));
                    var wispMesh = TrackMesh(BobbleheadGeometry.CreateFlowingHairLockRibbonMesh(
                        length: 0.24f,
                        width: 0.062f,
                        thickness: 0.028f,
                        waveAmp: 0.008f,
                        curlOut: -0.008f,
                        rings: 10,
                        sides: 8));
                    AttachMeshRenderer(templeWisp.gameObject, wispMesh, sunHighlightMat, false);
                }
            }
            else if (effectiveHair == BobbleheadHairType.MessyTousledBlonde)
            {
                // Sculpted disheveled sandy-blonde hair built from a textured shaggy crown
                // plus 26 tapered wavy hair lock ribbons (ZERO spheres/blobs!) matching media_1798410884884_e7d457fc.jpg
                Material baseMat = GetMaterial("Hair", config.hairColor, 0.14f);
                Material dirtyRootMat = GetMaterial(
                    "HairDirtyRoot",
                    Color.Lerp(config.hairColor, new Color(0.36f, 0.27f, 0.17f), 0.38f),
                    0.12f);
                Material sunTipMat = GetMaterial(
                    "HairSunTip",
                    Color.Lerp(config.hairColor, new Color(0.94f, 0.82f, 0.54f), 0.36f),
                    0.18f);

                // 1. Textured shaggy crown base with jagged hairline & strand ridges
                var crown = CreatePart(headParent, "Hair_MessyCrown", new Vector3(0f, 0.025f, -0.012f));
                var crownMesh = TrackMesh(BobbleheadGeometry.CreateMessyShaggyCrownMesh(
                    earX * 1.045f, 0.368f, 0.338f, 16, 36));
                AttachMeshRenderer(crown.gameObject, crownMesh, baseMat, false);

                Material PickTone(int idx) => idx == 2 ? sunTipMat : (idx == 1 ? dirtyRootMat : baseMat);

                void AddLock(string name, Vector3 pos, Vector3 rot, float len, float w, float th, float wave, float curl, int tone)
                {
                    var lockGo = CreatePart(headParent, name, pos, rot);
                    var lockMesh = TrackMesh(BobbleheadGeometry.CreateFlowingHairLockRibbonMesh(
                        length: len, width: w, thickness: th, waveAmp: wave, curlOut: curl, rings: 12, sides: 8));
                    AttachMeshRenderer(lockGo.gameObject, lockMesh, PickTone(tone), false);
                }

                // 2. 6 messy forehead bangs with roots TUCKED DEEP inside the crown so ONLY feathered tips sweep across brow!
                (float x, float y, float z, Vector3 rot, float len, float w, int tone)[] bangs =
                {
                    (-0.18f, 0.340f, 0.175f, new Vector3(-38f, -26f,  28f), 0.215f, 0.088f, 1),
                    (-0.10f, 0.358f, 0.195f, new Vector3(-42f, -14f,  20f), 0.205f, 0.090f, 2),
                    (-0.02f, 0.365f, 0.202f, new Vector3(-44f,   4f, -16f), 0.200f, 0.092f, 0),
                    ( 0.06f, 0.360f, 0.198f, new Vector3(-41f,  16f, -24f), 0.210f, 0.090f, 2),
                    ( 0.14f, 0.344f, 0.178f, new Vector3(-36f,  26f, -28f), 0.215f, 0.088f, 0),
                    ( 0.21f, 0.314f, 0.148f, new Vector3(-28f,  38f, -26f), 0.220f, 0.086f, 1)
                };
                for (int i = 0; i < bangs.Length; i++)
                {
                    AddLock($"Hair_Bang_{i}", new Vector3(bangs[i].x, bangs[i].y, bangs[i].z),
                        bangs[i].rot, bangs[i].len, bangs[i].w, 0.030f, 0.010f, 0.016f, bangs[i].tone);
                }

                // 3. 7 tousled crown locks tucked deeply into the top scalp sweeping backward/outward organically
                (Vector3 pos, Vector3 rot, float len, float w, int tone)[] crownLocks =
                {
                    (new Vector3( 0.00f, 0.362f,  0.02f), new Vector3(106f,   6f,  10f), 0.23f, 0.092f, 2),
                    (new Vector3(-0.08f, 0.355f,  0.04f), new Vector3( 98f, -24f,  18f), 0.22f, 0.088f, 0),
                    (new Vector3( 0.09f, 0.352f,  0.03f), new Vector3( 96f,  26f, -18f), 0.23f, 0.088f, 2),
                    (new Vector3(-0.04f, 0.360f, -0.04f), new Vector3(114f, -16f,  12f), 0.24f, 0.092f, 1),
                    (new Vector3( 0.05f, 0.358f, -0.05f), new Vector3(112f,  18f, -12f), 0.23f, 0.090f, 0),
                    (new Vector3(-0.14f, 0.326f, -0.04f), new Vector3( 96f, -52f,  28f), 0.22f, 0.086f, 2),
                    (new Vector3( 0.14f, 0.324f, -0.04f), new Vector3( 94f,  54f, -26f), 0.22f, 0.086f, 1)
                };
                for (int i = 0; i < crownLocks.Length; i++)
                {
                    AddLock($"Hair_CrownLock_{i}", crownLocks[i].pos, crownLocks[i].rot,
                        crownLocks[i].len, crownLocks[i].w, 0.032f, 0.012f, 0.020f, crownLocks[i].tone);
                }

                // 4. 6 shaggy side locks tucked into crown sides, fanning softly outward at tips (zero nubs!)
                for (int s = -1; s <= 1; s += 2)
                {
                    string side = s < 0 ? "L" : "R";
                    AddLock($"Hair_SideLock_{side}_0",
                        new Vector3(s * (earX * 0.86f), 0.275f,  0.07f),
                        new Vector3( -6f, s * 16f, -s * 24f), 0.23f, 0.084f, 0.032f, 0.010f, 0.020f, s < 0 ? 0 : 2);
                    AddLock($"Hair_SideLock_{side}_1",
                        new Vector3(s * (earX * 0.88f), 0.245f, -0.04f),
                        new Vector3(  2f, s * 78f, -s * 22f), 0.24f, 0.088f, 0.034f, 0.012f, 0.022f, 1);
                    AddLock($"Hair_SideLock_{side}_2",
                        new Vector3(s * (earX * 0.84f), 0.215f, -0.14f),
                        new Vector3( 10f, s * 114f, -s * 18f), 0.25f, 0.088f, 0.034f, 0.012f, 0.024f, s < 0 ? 2 : 0);
                }

                // 5. 6 layered rear/nape locks tucked cleanly inside back of crown, tapering to collar edge
                (float x, float y, float z, Vector3 rot, float len, int tone)[] rearLocks =
                {
                    (-0.19f, 0.22f, -0.20f, new Vector3( 22f, -142f,  14f), 0.26f, 1),
                    (-0.11f, 0.24f, -0.23f, new Vector3( 24f, -162f,   8f), 0.27f, 0),
                    (-0.04f, 0.25f, -0.24f, new Vector3( 25f, -174f,  -4f), 0.28f, 2),
                    ( 0.04f, 0.25f, -0.24f, new Vector3( 25f,  174f,   6f), 0.28f, 0),
                    ( 0.11f, 0.24f, -0.23f, new Vector3( 24f,  162f,  -8f), 0.27f, 1),
                    ( 0.19f, 0.22f, -0.20f, new Vector3( 22f,  142f, -14f), 0.26f, 2)
                };
                for (int i = 0; i < rearLocks.Length; i++)
                {
                    AddLock($"Hair_RearLock_{i}", new Vector3(rearLocks[i].x, rearLocks[i].y, rearLocks[i].z),
                        rearLocks[i].rot, rearLocks[i].len, 0.086f, 0.038f, 0.014f, 0.028f, rearLocks[i].tone);
                }

                // 6. Scruffy sideburns connecting shaggy sides smoothly into the face
                for (int i = 0; i < 2; i++)
                {
                    float sign = i == 0 ? -1f : 1f;
                    var sb = CreatePart(headParent, i == 0 ? "Sideburn_L" : "Sideburn_R",
                        new Vector3(sign * (earX - 0.032f), 0.02f, 0.10f), new Vector3(6f, 0f, -sign * 8f));
                    sb.localScale = new Vector3(0.040f, 0.115f, 0.048f);
                    var sbMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.042f, 0.022f, 0.115f, 8));
                    AttachMeshRenderer(sb.gameObject, sbMesh, dirtyRootMat, false);
                }
            }
            // BobbleheadHairType.Bald generates 0 hair pieces, leaving the clean skull

            // =========================================================================
            // STEP 2: Build Selected Independent Headwear (BaseballCap, WinterBeanie, None)
            // =========================================================================
            if (effectiveHeadwear == BobbleheadHeadwearType.BaseballCap)
            {
                float capRx = earX * 1.055f;
                float capRz = 0.340f;
                float capCrownH = 0.245f;

                var capCrown = CreatePart(headParent, "BaseballCap_Crown", new Vector3(0f, browY + 0.022f, -0.008f), new Vector3(-3f, 0f, 0f));
                var capMesh = TrackMesh(BobbleheadGeometry.CreateBaseballCapCrownAndVisorMesh(capRx, capRz, capCrownH));
                AttachMeshRenderer(capCrown.gameObject, capMesh, headwearMat);

                var capEmblem = CreatePart(capCrown, "BaseballCap_Emblem", Vector3.zero);
                var emblemMesh = TrackMesh(BobbleheadGeometry.CreateBaseballCapEmblemMesh(capRz, capCrownH));
                AttachMeshRenderer(capEmblem.gameObject, emblemMesh, accentMat, false);
            }
            else if (effectiveHeadwear == BobbleheadHeadwearType.WinterBeanie)
            {
                var beanie = CreatePart(headParent, "Beanie_Cap", new Vector3(0f, browY + 0.02f, -0.02f));
                beanie.localScale = Vector3.one * 1.04f;
                var beanieMesh = TrackMesh(BobbleheadGeometry.CreateStreetBeanieMesh(0.345f, 0.31f, 0.082f));
                AttachMeshRenderer(beanie.gameObject, beanieMesh, headwearMat);

                var tag = CreatePart(beanie, "Beanie_Label_Tag", new Vector3(-0.138f, 0.040f, 0.360f), new Vector3(0f, -22f, 0f));
                var tagMesh = TrackMesh(BobbleheadGeometry.CreateStylizedLabelTag(0.052f, 0.038f, 0.010f));
                AttachMeshRenderer(tag.gameObject, tagMesh, accentMat, false);
            }
            // BobbleheadHeadwearType.None generates 0 headwear objects
        }

        private void BuildArm(Transform torsoParent, bool isLeft)
        {
            float sign = isLeft ? -1f : 1f;
            string prefix = isLeft ? "Left" : "Right";
            string sfx = isLeft ? "_L" : "_R";

            Material sleeveMat = GetMaterial("Outerwear", config.outerwearColor, 0.12f);
            Material skinMat = GetMaterial("Skin", config.skinColor, 0.18f);

            bool isMvcPlayer = config.outfitType != BobbleheadOutfitType.WingSpotAttendant && !UseLegacyPrimitiveAvatarFallback;

            float armSpreadX = isMvcPlayer ? 0.228f : 0.26f;
            float upperArmRadTop = 0.078f;
            float upperArmRadBot = 0.066f;
            float forearmRadTop = 0.066f;
            float forearmRadBot = 0.056f;

            if (config.bodyPresentation == BobbleheadBodyPresentation.Masculine)
            {
                armSpreadX = isMvcPlayer ? 0.248f : 0.285f;
                upperArmRadTop = 0.084f;
                upperArmRadBot = 0.071f;
                forearmRadTop = 0.071f;
                forearmRadBot = 0.060f;
            }
            else if (config.bodyPresentation == BobbleheadBodyPresentation.Feminine)
            {
                armSpreadX = isMvcPlayer ? 0.212f : 0.235f;
                upperArmRadTop = 0.070f;
                upperArmRadBot = 0.060f;
                forearmRadTop = 0.060f;
                forearmRadBot = 0.051f;
            }

            // Shoulder / Arm Root
            var armRoot = CreatePart(torsoParent, $"{prefix}_Arm_Root", new Vector3(sign * armSpreadX, 0.12f, 0f));
            if (isLeft) LeftArmRoot = armRoot; else RightArmRoot = armRoot;

            // Upper Arm (contoured limb with rounded joint domes)
            var upperArm = CreatePart(armRoot, $"UpperArm{sfx}", new Vector3(0f, -0.11f, 0f));
            var upperArmMesh = TrackMesh(isMvcPlayer
                ? BobbleheadGeometry.CreateContouredLimbMesh(upperArmRadTop, upperArmRadBot, 0.22f, 0.006f, 12, 16)
                : BobbleheadGeometry.CreateTaperedCylinder(upperArmRadTop, upperArmRadBot, 0.22f, 14, false, false));
            AttachMeshRenderer(upperArm.gameObject, upperArmMesh, sleeveMat);

            // Shoulder sleeve cap bridging upper arm into torso
            var sleeveCap = CreatePart(upperArm, $"Sleeve_Cap{sfx}", new Vector3(0f, 0.105f, 0f));
            var sleeveCapMesh = TrackMesh(BobbleheadGeometry.CreateSleeveCap(upperArmRadTop * 1.08f, 0.052f));
            AttachMeshRenderer(sleeveCap.gameObject, sleeveCapMesh, sleeveMat);

            // Forearm & Elbow Hinge (contoured limb)
            var forearm = CreatePart(upperArm, $"Forearm{sfx}", new Vector3(0f, -0.18f, 0f));
            if (isLeft) LeftForearm = forearm; else RightForearm = forearm;
            var forearmMesh = TrackMesh(isMvcPlayer
                ? BobbleheadGeometry.CreateContouredLimbMesh(forearmRadTop, forearmRadBot, 0.18f, 0.005f, 12, 16)
                : BobbleheadGeometry.CreateTaperedCylinder(forearmRadTop, forearmRadBot, 0.18f, 14, false, false));
            AttachMeshRenderer(forearm.gameObject, forearmMesh, sleeveMat);

            // Wrist sleeve cuff framing the hand
            var wristCuff = CreatePart(forearm, $"Wrist_Cuff{sfx}", new Vector3(0f, -0.09f, 0f));
            wristCuff.localScale = new Vector3(forearmRadBot * 1.06f, 0.022f, forearmRadBot * 1.06f);
            var cuffMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(1f, 0.94f, 1f, 14, true, true));
            AttachMeshRenderer(wristCuff.gameObject, cuffMesh, sleeveMat);

            // Articulated 4-Finger Sculpted Hand with contoured palm
            var hand = CreatePart(forearm, $"Hand{sfx}", new Vector3(0f, -0.105f, 0f));
            if (isLeft) LeftHand = hand; else RightHand = hand;
            var handMesh = TrackMesh(BobbleheadGeometry.CreateStylizedHand(isLeft));
            AttachMeshRenderer(hand.gameObject, handMesh, skinMat);

            // 3D Sculpted Opposable Thumb angled naturally on the radial side of the palm
            float thumbSign = isLeft ? 1f : -1f;
            var thumb = CreatePart(hand, $"Thumb{sfx}", new Vector3(thumbSign * 0.032f, -0.026f, 0.014f), new Vector3(22f, thumbSign * 18f, -thumbSign * 26f));
            var thumbMesh = TrackMesh(BobbleheadGeometry.CreateSculptedThumbMesh(isLeft));
            AttachMeshRenderer(thumb.gameObject, thumbMesh, skinMat, false);
        }

        /// <summary>
        /// Builds a non-coplanar, zero-flickering weathered matte-gray aluminum underarm crutch
        /// hinged under the torso armpit so it swings in lockstep during crutch gait and stays
        /// firmly planted under the right armpit when extending the right arm/hand silently.
        /// </summary>
        private void BuildUnderarmCrutch(Transform torsoParent, bool isLeft)
        {
            float sign = isLeft ? -1f : 1f;
            string sfx = isLeft ? "_L" : "_R";

            float armSpreadX = config.bodyPresentation == BobbleheadBodyPresentation.Masculine
                ? 0.248f
                : (config.bodyPresentation == BobbleheadBodyPresentation.Feminine ? 0.212f : 0.228f);

            // Pivot positioned cleanly tucked beneath the armpit (inboard of the slightly abducted arm so
            // tubes clear the coat sleeve cleanly with zero clipping and rubber tip rests on Y = 0.00m).
            var crutchPivot = CreatePart(
                torsoParent,
                $"Crutch_Pivot{sfx}",
                new Vector3(sign * (armSpreadX - 0.044f), 0.058f, 0.004f),
                new Vector3(-1.5f, 0f, sign * 7.8f));
            if (isLeft) LeftCrutchPivot = crutchPivot; else RightCrutchPivot = crutchPivot;

            Material aluminumMat = GetMaterial("CrutchAluminum", config.crutchAluminumColor, 0.26f);
            Material collarMat = GetMaterial("CrutchCollar", config.crutchAluminumColor * 0.68f, 0.22f);
            Material rubberMat = GetMaterial("CrutchRubber", config.crutchRubberColor, 0.16f);

            // 1. Axillary Rubber Underarm Saddle (compact underarm profile -> zero sleeve poke-through)
            var pad = CreatePart(crutchPivot, $"Crutch_AxillaryPad{sfx}", new Vector3(0f, -0.014f, 0f), new Vector3(90f, 0f, 0f));
            var padMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.019f, 0.019f, 0.116f, 14, true, true));
            AttachMeshRenderer(pad.gameObject, padMesh, rubberMat);

            // 2. Parallel Upper Aluminum Side Tubes (Z = +/-0.040m, Y = -0.030m to -0.340m)
            var upperTubeMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.0095f, 0.0095f, 0.310f, 12, true, true));
            var upperFront = CreatePart(crutchPivot, $"Crutch_UpperTube_Front{sfx}", new Vector3(0f, -0.185f, 0.040f));
            AttachMeshRenderer(upperFront.gameObject, upperTubeMesh, aluminumMat);
            var upperBack = CreatePart(crutchPivot, $"Crutch_UpperTube_Back{sfx}", new Vector3(0f, -0.185f, -0.040f));
            AttachMeshRenderer(upperBack.gameObject, upperTubeMesh, aluminumMat);

            // 3. Handgrip Crossbar (dark worn rubber, Z in [-0.031, +0.031] strictly between side tubes -> zero overlap)
            var grip = CreatePart(crutchPivot, $"Crutch_Handgrip{sfx}", new Vector3(0f, -0.325f, 0f), new Vector3(90f, 0f, 0f));
            var gripMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.014f, 0.014f, 0.062f, 12, true, true));
            AttachMeshRenderer(grip.gameObject, gripMesh, rubberMat);

            // 4. Converging Mid Aluminum Struts (Y = -0.340m to -0.485m, narrower radius 0.0088m entering wide collar)
            var convergeMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.0088f, 0.0088f, 0.148f, 12, true, true));
            var convFront = CreatePart(crutchPivot, $"Crutch_Converge_Front{sfx}", new Vector3(0f, -0.4125f, 0.025f), new Vector3(11.6f, 0f, 0f));
            AttachMeshRenderer(convFront.gameObject, convergeMesh, aluminumMat);
            var convBack = CreatePart(crutchPivot, $"Crutch_Converge_Back{sfx}", new Vector3(0f, -0.4125f, -0.025f), new Vector3(-11.6f, 0f, 0f));
            AttachMeshRenderer(convBack.gameObject, convergeMesh, aluminumMat);

            // 5. Darker Anodized Clamping Collar (radius 0.0185m..0.0165m cleanly shrouds joints -> zero coplanar faces)
            var collar = CreatePart(crutchPivot, $"Crutch_MergeCollar{sfx}", new Vector3(0f, -0.492f, 0f));
            var collarMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.0185f, 0.0165f, 0.044f, 14, true, true));
            AttachMeshRenderer(collar.gameObject, collarMesh, collarMat);

            // 6. Single Lower Telescoping Aluminum Shaft (Y = -0.512m to -0.668m, radius 0.0110m)
            var lowerShaft = CreatePart(crutchPivot, $"Crutch_LowerShaft{sfx}", new Vector3(0f, -0.590f, 0f));
            var lowerShaftMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.0110f, 0.0108f, 0.156f, 12, true, true));
            AttachMeshRenderer(lowerShaft.gameObject, lowerShaftMesh, aluminumMat);

            // 7. Flared Anti-Slip Rubber Ferrule Tip (Y = -0.668m to -0.704m -> grounded cleanly at Y = 0.00m)
            var tip = CreatePart(crutchPivot, $"Crutch_RubberTip{sfx}", new Vector3(0f, -0.686f, 0f));
            var tipMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.0155f, 0.0225f, 0.036f, 14, true, true));
            AttachMeshRenderer(tip.gameObject, tipMesh, rubberMat);
        }

        private void BuildLeg(Transform pelvisParent, bool isLeft)
        {
            float sign = isLeft ? -1f : 1f;
            string prefix = isLeft ? "Left" : "Right";
            string sfx = isLeft ? "_L" : "_R";

            Material pantsMat = GetMaterial("Pants", config.pantsColor, 0.12f);
            Material shoeBaseMat = GetMaterial("ShoeBase", config.shoeBaseColor, 0.25f);
            Material shoeAccentMat = GetMaterial("ShoeAccent", config.shoeAccentColor, 0.30f);

            bool isMvcPlayer = config.outfitType != BobbleheadOutfitType.WingSpotAttendant && !UseLegacyPrimitiveAvatarFallback;

            float legSpreadX = 0.11f;
            float thighRadTop = 0.085f;
            float thighRadBot = 0.075f;
            float calfRadTop = 0.075f;
            float calfRadBot = 0.065f;

            if (config.bodyPresentation == BobbleheadBodyPresentation.Masculine)
            {
                legSpreadX = 0.115f;
                thighRadTop = 0.088f;
                thighRadBot = 0.078f;
                calfRadTop = 0.078f;
                calfRadBot = 0.068f;
            }
            else if (config.bodyPresentation == BobbleheadBodyPresentation.Feminine)
            {
                legSpreadX = 0.110f;
                thighRadTop = 0.082f;
                thighRadBot = 0.072f;
                calfRadTop = 0.072f;
                calfRadBot = 0.062f;
            }

            // Leg Root (hip joint penetrates inside pelvis at Y = 0.50m - 0.01m = 0.49m)
            var legRoot = CreatePart(pelvisParent, $"{prefix}_Leg_Root", new Vector3(sign * legSpreadX, -0.01f, 0f));
            if (isLeft) LeftLegRoot = legRoot; else RightLegRoot = legRoot;

            // Unilateral Left-Leg Amputation variant (El Riman): shortened upper thigh + pinned folded empty trouser cuff, no calf or shoe.
            if (isLeft && config.hasMissingLeftLeg)
            {
                var residualThigh = CreatePart(legRoot, "Thigh_L", new Vector3(0f, -0.072f, 0f));
                var residualMesh = TrackMesh(BobbleheadGeometry.CreateContouredLimbMesh(
                    thighRadTop, thighRadBot * 0.90f, 0.155f, 0.004f, 8, 16));
                AttachMeshRenderer(residualThigh.gameObject, residualMesh, pantsMat);

                // Folded empty trouser cuff tucked up with +4mm radial clearance (zero Z-fighting)
                var foldedCuff = CreatePart(legRoot, "Folded_TrouserCuff_L", new Vector3(0f, -0.140f, 0.014f), new Vector3(-16f, 0f, 0f));
                var cuffMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(
                    thighRadBot * 0.98f, thighRadBot * 0.86f, 0.048f, 14, true, true));
                AttachMeshRenderer(foldedCuff.gameObject, cuffMesh, GetMaterial("PantsCuff", config.pantsColor * 0.84f, 0.10f));

                // Small matte pewter safety pin / clasp securing the folded trouser cuff cleanly in front
                var pin = CreatePart(legRoot, "Trouser_Pin_L", new Vector3(0f, -0.126f, thighRadBot * 0.98f + 0.018f), new Vector3(0f, 0f, 90f));
                var pinMesh = TrackMesh(BobbleheadGeometry.CreateTaperedCylinder(0.0045f, 0.0045f, 0.036f, 8, true, true));
                AttachMeshRenderer(pin.gameObject, pinMesh, GetMaterial("CrutchAluminum", config.crutchAluminumColor, 0.28f), false);

                LeftLowerLeg = null;
                LeftFoot = null;
                return;
            }

            // Thigh (contoured trouser leg with rounded hip/knee domes)
            var thigh = CreatePart(legRoot, $"Thigh{sfx}", new Vector3(0f, -0.11f, 0f));
            var thighMesh = TrackMesh(isMvcPlayer
                ? BobbleheadGeometry.CreateContouredLimbMesh(thighRadTop, thighRadBot, 0.24f, 0.006f, 10, 16)
                : BobbleheadGeometry.CreateTaperedCylinder(thighRadTop, thighRadBot, 0.24f, 14, false, false));
            AttachMeshRenderer(thigh.gameObject, thighMesh, pantsMat);

            // Lower Leg / Calf
            var calf = CreatePart(thigh, $"Calf{sfx}", new Vector3(0f, -0.18f, 0f));
            if (isLeft) LeftLowerLeg = calf; else RightLowerLeg = calf;
            var calfMesh = TrackMesh(isMvcPlayer
                ? BobbleheadGeometry.CreateContouredLimbMesh(calfRadTop, calfRadBot, 0.22f, 0.005f, 10, 16)
                : BobbleheadGeometry.CreateTaperedCylinder(calfRadTop, calfRadBot, 0.22f, 14, false, false));
            AttachMeshRenderer(calf.gameObject, calfMesh, pantsMat);

            // Stylized Sneaker / Shoe (grounded precisely at Y = 0.00m: 0.50 - 0.01 - 0.11 - 0.18 - 0.20 = 0.00m)
            var shoe = CreatePart(calf, $"Shoe{sfx}", new Vector3(0f, -0.20f, 0.02f));
            if (isLeft) LeftFoot = shoe; else RightFoot = shoe;
            var shoeMesh = TrackMesh(BobbleheadGeometry.CreateStylizedShoe(0.155f, 0.105f, 0.265f));
            AttachMeshRenderer(shoe.gameObject, shoeMesh, shoeBaseMat);

            // Contrast shoe accent stripe
            var stripe = CreatePart(shoe, "Shoe_Stripe", Vector3.zero);
            var stripeMesh = TrackMesh(BobbleheadGeometry.CreateSneakerStripe(0.155f, 0.105f, 0.265f));
            AttachMeshRenderer(stripe.gameObject, stripeMesh, shoeAccentMat, false);
        }

        private Transform CreatePart(Transform parent, string name, Vector3 localPos, Vector3 localRot = default)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localEulerAngles = localRot;
            obj.layer = 2; // Layer 2 = Ignore Raycast
            return obj.transform;
        }

        private void AttachMeshRenderer(GameObject obj, Mesh mesh, Material mat, bool castShadow = true)
        {
            var filter = obj.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = castShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = true;
        }

        private Mesh TrackMesh(Mesh mesh)
        {
            if (mesh != null) _generatedMeshes.Add(mesh);
            return mesh;
        }

        private static Material _defaultMaterialTemplate;

        private static bool IsValidUrpLitMaterial(Material candidate)
        {
            if (candidate == null || candidate.shader == null) return false;
            string sName = candidate.shader.name ?? "";
            return sName.IndexOf("Universal Render Pipeline/Lit", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Material ResolveDefaultMaterialTemplate()
        {
            if (IsValidUrpLitMaterial(_defaultMaterialTemplate))
            {
                return _defaultMaterialTemplate;
            }

            // 1. Guaranteed serialized URP/Lit template bundled in Resources (prevents magenta shaders in standalone URP builds)
            Material resMat = Resources.Load<Material>("Materials/URP_Lit_Template");
            if (IsValidUrpLitMaterial(resMat))
            {
                _defaultMaterialTemplate = resMat;
                return _defaultMaterialTemplate;
            }

            // 2. Active RenderPipelineAsset defaultMaterial (URP/Lit in Unity 6)
            var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (rp != null && IsValidUrpLitMaterial(rp.defaultMaterial))
            {
                _defaultMaterialTemplate = rp.defaultMaterial;
                return _defaultMaterialTemplate;
            }

            // 3. Reuse any valid URP/Lit material already loaded in the active scene
            var sceneRenderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < sceneRenderers.Length; i++)
            {
                var sm = sceneRenderers[i] != null ? sceneRenderers[i].sharedMaterial : null;
                if (IsValidUrpLitMaterial(sm))
                {
                    _defaultMaterialTemplate = sm;
                    return _defaultMaterialTemplate;
                }
            }

            return null;
        }

        private Material GetMaterial(string key, Color color, float smoothness = 0.2f)
        {
            string cacheKey = $"{key}_{color.r:F2}_{color.g:F2}_{color.b:F2}_{smoothness:F2}";
            if (_materialCache.TryGetValue(cacheKey, out Material mat) && mat != null)
            {
                return mat;
            }

            Material template = ResolveDefaultMaterialTemplate();
            if (template != null)
            {
                mat = new Material(template);
            }
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                             ?? Shader.Find("Universal Render Pipeline/Unlit")
                             ?? Shader.Find("Standard")
                             ?? Shader.Find("Diffuse");
                mat = shader != null ? new Material(shader) : new Material(Shader.Find("Sprites/Default"));
            }

            mat.name = $"Mat_Bobblehead_{cacheKey}";

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            // Explicitly set metallic to 0.0f for cloth, skin, hair, and headwear to prevent metallic sheen.
            // Metallic is 0.85f for gold badge / gold chain, and 0.36f (weathered anodized matte) for aluminum crutches.
            float metallic = (key == "GoldBadge" || key == "GoldChain") ? 0.85f
                           : (key == "CrutchAluminum" || key == "CrutchCollar") ? 0.36f
                           : 0.0f;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            _materialCache[cacheKey] = mat;
            return mat;
        }

        /// <summary>
        /// Gold material for El Señor de Los Suelos' chain, links and pendant
        /// plate. Runtime material (same GetMaterial cache pattern as the gold
        /// badge — no .mat on disk, so it cannot drift and needs no hardening):
        /// metallic gold with a faint gold emission so the chain and the "BLC"
        /// plate stay legible in the dark sewer. The black pendant text on
        /// emissive gold supplies the contrast. Idempotent: re-enabling the
        /// keyword on the cached material is a no-op after the first call.
        /// </summary>
        private Material GetEmissiveGoldMaterial()
        {
            Material mat = GetMaterial("GoldChain", config.chainColor, 0.55f);
            if (mat != null)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", new Color(0.35f, 0.26f, 0.05f));
                }
            }
            return mat;
        }

        /// <summary>
        /// Replaces Unity's default GUI/Text Shader (which uses ZTest Always + Cull Off and
        /// causes TextMesh lettering to bleed through solid characters) with a depth-tested,
        /// back-face-culled URP shader bound to the TextMesh font atlas.
        /// </summary>
        private void ApplyDepthTestedTextMaterial(TextMesh textMesh)
        {
            if (textMesh == null) return;

            var renderer = textMesh.GetComponent<MeshRenderer>();
            if (renderer == null) return;

            if (textMesh.font != null && !string.IsNullOrEmpty(textMesh.text))
            {
                textMesh.font.RequestCharactersInTexture(textMesh.text, textMesh.fontSize, textMesh.fontStyle);
            }

            Shader depthTextShader = Resources.Load<Shader>("Shaders/DepthTestedTextMesh")
                                  ?? Shader.Find("MyVirtualCommunity/DepthTestedTextMesh");
            if (depthTextShader == null) return;

            Texture fontTex = textMesh.font != null && textMesh.font.material != null
                ? textMesh.font.material.mainTexture
                : (renderer.sharedMaterial != null ? renderer.sharedMaterial.mainTexture : null);

            string cacheKey = $"DepthTestedText_{(fontTex != null ? fontTex.GetInstanceID() : 0)}";
            if (!_materialCache.TryGetValue(cacheKey, out Material mat) || mat == null)
            {
                mat = new Material(depthTextShader)
                {
                    name = "Mat_Bobblehead_DepthTestedText"
                };
                if (fontTex != null)
                {
                    mat.mainTexture = fontTex;
                }
                if (mat.HasProperty("_Color"))
                {
                    mat.SetColor("_Color", Color.white);
                }
                _materialCache[cacheKey] = mat;
            }
            else if (fontTex != null && mat.mainTexture != fontTex)
            {
                mat.mainTexture = fontTex;
            }

            renderer.sharedMaterial = mat;
        }

        /// <summary>
        /// Phase C: Rebuilds character presentation with an updated configuration (hair, face shape, facial hair, body presentation).
        /// Recreates procedural visual components cleanly and cleans up old mesh assets.
        /// </summary>
        public void RebuildWithConfig(BobbleheadConfig newConfig)
        {
            if (newConfig == null) return;
            this.config = newConfig.Clone();
            BuildCharacter();
        }

        /// <summary>
        /// Phase B: Updates avatar colors in-place without destroying the GameObject hierarchy,
        /// without re-allocating procedural meshes, and without breaking bone/animator references.
        /// </summary>
        public void ApplyColors(BobbleheadConfig newConfig)
        {
            if (newConfig == null) return;

            if (this.config == null)
            {
                this.config = newConfig.Clone();
            }
            else
            {
                this.config.CopyColorsFrom(newConfig);
            }

            if (VisualRoot == null)
            {
                BuildCharacter();
                return;
            }

            var renderers = VisualRoot.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                string partName = r.gameObject.name;

                switch (partName)
                {
                    case "Pelvis":
                    case "Thigh_L":
                    case "Thigh_R":
                    case "Calf_L":
                    case "Calf_R":
                        r.sharedMaterial = GetMaterial("Pants", config.pantsColor, 0.12f);
                        break;

                    case "Torso":
                    case "UpperArm_L":
                    case "UpperArm_R":
                    case "Sleeve_Cap_L":
                    case "Sleeve_Cap_R":
                    case "Wrist_Cuff_L":
                    case "Wrist_Cuff_R":
                    case "Forearm_L":
                    case "Forearm_R":
                        r.sharedMaterial = GetMaterial("Outerwear", config.outerwearColor, 0.12f);
                        break;

                    case "Collar_Accent":
                        r.sharedMaterial = GetMaterial("Innerwear", config.innerwearColor, 0.12f);
                        break;

                    case "Head":
                    case "Neck":
                    case "Hand_L":
                    case "Hand_R":
                    case "Thumb_L":
                    case "Thumb_R":
                    case "Ear_L":
                    case "Ear_R":
                        r.sharedMaterial = GetMaterial("Skin", config.skinColor, 0.18f);
                        break;

                    case "Nose":
                        Color noseCol = Color.Lerp(config.skinColor, new Color(0.88f, 0.65f, 0.58f), 0.12f);
                        r.sharedMaterial = GetMaterial("Nose", noseCol, 0.18f);
                        break;

                    case "Mouth":
                        r.sharedMaterial = GetMaterial("Lip", config.lipColor, 0.25f);
                        break;

                    case "Brow_L":
                    case "Brow_R":
                        r.sharedMaterial = GetMaterial("Brow", config.eyebrowColor, 0.10f);
                        break;

                    case "Blush_L":
                    case "Blush_R":
                        Color blCol = Color.Lerp(config.skinColor, new Color(config.blushColor.r, config.blushColor.g, config.blushColor.b, 1f), config.blushColor.a * 0.40f);
                        r.sharedMaterial = GetMaterial("Blush", blCol, 0.10f);
                        break;

                    case "Eye_L":
                    case "Eye_R":
                        r.sharedMaterial = GetMaterial("EyeWhite", new Color(0.98f, 0.98f, 0.98f), 0.18f);
                        break;

                    case "Iris":
                        r.sharedMaterial = GetMaterial("Iris", config.eyeColor, 0.15f);
                        break;

                    case "Pupil":
                        r.sharedMaterial = GetMaterial("Pupil", config.pupilColor, 0.10f);
                        break;

                    case "Catchlight":
                        r.sharedMaterial = GetMaterial("Specular", Color.white, 0.20f);
                        break;

                    case "Hair_Fringe":
                    case "Sideburn_L":
                    case "Sideburn_R":
                    case "Hair_Base":
                    case "Attendant_Bun":
                    case "Hair_Crop":
                    case "Hair_Afro":
                    case "Hair_Wavy":
                    case "Hair_Ponytail":
                    case "Hair_Tuft_Center":
                    case "Hair_Tuft_L":
                    case "Hair_Tuft_R":
                    case "Mustache":
                    case "Goatee":
                    case "Beard":
                        r.sharedMaterial = GetMaterial("Hair", config.hairColor, 0.12f);
                        break;

                    case "Stubble":
                        r.sharedMaterial = GetMaterial("Stubble", Color.Lerp(config.skinColor, config.hairColor, 0.55f), 0.08f);
                        break;

                    case "Hair_Tie":
                    case "Beanie_Label_Tag":
                    case "BaseballCap_Emblem":
                        r.sharedMaterial = GetMaterial("HeadwearAccent", config.headwearAccentColor, 0.20f);
                        break;

                    case "Beanie_Cap":
                    case "BaseballCap_Crown":
                    case "Visor_Band":
                    case "Visor_Bill":
                        r.sharedMaterial = GetMaterial("Headwear", config.headwearColor, 0.10f);
                        break;

                    case "Shoe_L":
                    case "Shoe_R":
                        r.sharedMaterial = GetMaterial("ShoeBase", config.shoeBaseColor, 0.25f);
                        break;

                    case "Shoe_Stripe":
                        r.sharedMaterial = GetMaterial("ShoeAccent", config.shoeAccentColor, 0.30f);
                        break;

                    case "Name_Badge":
                        r.sharedMaterial = GetMaterial("GoldBadge", new Color(0.95f, 0.82f, 0.15f), 0.90f);
                        break;

                    case "Gold_Chain_Torus":
                    case "Gold_Chain_Strand":
                    case "Gold_Chain_Link":
                    case "Gold_Pendant_Bail":
                    case "Gold_Pendant_Plate":
                        r.sharedMaterial = GetEmissiveGoldMaterial();
                        break;

                    case "Glasses":
                        r.sharedMaterial = GetMaterial("Glasses", config.glassesColor, 0.40f);
                        break;

                    case "Backpack":
                        r.sharedMaterial = GetMaterial("Backpack", config.backpackColor, 0.15f);
                        break;

                    case "Satchel":
                        r.sharedMaterial = GetMaterial("Satchel", config.satchelColor, 0.25f);
                        break;
                }
            }
        }

        /// <summary>
        /// Reads the effective color applied to a specific part's renderer.
        /// Useful for testing, visual audits, and diagnostics.
        /// </summary>
        public Color GetRendererColor(string partName)
        {
            if (VisualRoot == null) return Color.clear;
            var renderers = VisualRoot.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].gameObject.name == partName)
                {
                    var mat = renderers[i].sharedMaterial;
                    if (mat != null)
                    {
                        if (mat.HasProperty("_BaseColor")) return mat.GetColor("_BaseColor");
                        if (mat.HasProperty("_Color")) return mat.GetColor("_Color");
                    }
                }
            }
            return Color.clear;
        }
    }
}
