using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class RemanenciaFaunaHabitatTests
    {
        private const string ScenePath = BackroomsLevel1Builder.ScenePath;

        [Test]
        public void FaunaPassages_AreClearForCreatures_AndBlockPlayerCharacterController()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            Physics.SyncTransforms();

            // M-P1: Unfinished Bay <-> Electrical/Mechanical (X=-23.60, Z=21.00, Y=-50.00)
            Assert.IsFalse(Physics.Linecast(new Vector3(-23.60f, -49.77f, 20.40f), new Vector3(-23.60f, -49.77f, 21.60f), ~0, QueryTriggerInteraction.Ignore),
                "M-P1 must be open at animal height.");
            Assert.IsTrue(Physics.Linecast(new Vector3(-23.60f, -49.00f, 20.40f), new Vector3(-23.60f, -49.00f, 21.60f), ~0, QueryTriggerInteraction.Ignore),
                "M-P1 transom above opening must be solid.");
            AssertPlayerBlockedThrough(new Vector3(-23.60f, -50.00f, 20.20f), new Vector3(-23.60f, -50.00f, 21.80f), "M-P1");

            // F-P1: Supply Storage <-> Linen Room (X=-16.00, Z=26.10, Y=-50.00)
            Assert.IsFalse(Physics.Linecast(new Vector3(-16.60f, -49.82f, 26.10f), new Vector3(-15.40f, -49.82f, 26.10f), ~0, QueryTriggerInteraction.Ignore),
                "F-P1 must be open at animal height.");
            Assert.IsTrue(Physics.Linecast(new Vector3(-16.60f, -49.00f, 26.10f), new Vector3(-15.40f, -49.00f, 26.10f), ~0, QueryTriggerInteraction.Ignore),
                "F-P1 transom above opening must be solid.");
            AssertPlayerBlockedThrough(new Vector3(-16.70f, -50.00f, 26.10f), new Vector3(-15.30f, -50.00f, 26.10f), "F-P1");

            // F-P2: Room 201 <-> Room 202 (X=-14.70, Z=24.19, Y=-46.40)
            Assert.IsFalse(Physics.Linecast(new Vector3(-14.70f, -46.22f, 23.60f), new Vector3(-14.70f, -46.22f, 24.80f), ~0, QueryTriggerInteraction.Ignore),
                "F-P2 must be open at animal height.");
            Assert.IsTrue(Physics.Linecast(new Vector3(-14.70f, -45.40f, 23.60f), new Vector3(-14.70f, -45.40f, 24.80f), ~0, QueryTriggerInteraction.Ignore),
                "F-P2 transom above opening must be solid.");
            AssertPlayerBlockedThrough(new Vector3(-14.70f, -46.40f, 23.50f), new Vector3(-14.70f, -46.40f, 24.90f), "F-P2");

            // F-P3: Room 202 <-> Room 203 (X=-14.70, Z=19.69, Y=-46.40)
            Assert.IsFalse(Physics.Linecast(new Vector3(-14.70f, -46.22f, 19.10f), new Vector3(-14.70f, -46.22f, 20.30f), ~0, QueryTriggerInteraction.Ignore),
                "F-P3 must be open at animal height.");
            Assert.IsTrue(Physics.Linecast(new Vector3(-14.70f, -45.40f, 19.10f), new Vector3(-14.70f, -45.40f, 20.30f), ~0, QueryTriggerInteraction.Ignore),
                "F-P3 transom above opening must be solid.");
            AssertPlayerBlockedThrough(new Vector3(-14.70f, -46.40f, 19.00f), new Vector3(-14.70f, -46.40f, 20.40f), "F-P3");
        }

        [Test]
        public void VerticalChase_FR1_IsAlignedAndClearForCreature_AndBlocksPlayerFall()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            Physics.SyncTransforms();

            Vector3 top = new Vector3(RemanenciaFaunaHabitatBuilder.ChaseCenterX, -45.80f, RemanenciaFaunaHabitatBuilder.ChaseCenterZ);
            Vector3 bot = new Vector3(RemanenciaFaunaHabitatBuilder.ChaseCenterX, -48.50f, RemanenciaFaunaHabitatBuilder.ChaseCenterZ);
            bool hitChase = Physics.Linecast(top, bot, out RaycastHit chaseHit, ~0, QueryTriggerInteraction.Ignore);
            Assert.IsFalse(hitChase,
                $"F-R1 vertical chase center must be clear from Room 201 down to Linen Room (hit: {(hitChase ? chaseHit.collider.name + " @ " + chaseHit.point : "none")}).");

            Transform chaseRoot = GameObject.Find("Fauna_FR1_VerticalChase")?.transform;
            Assert.IsNotNull(chaseRoot);
            Assert.IsNotNull(chaseRoot.Find("FR1_ClimbLedge_0"));
            Assert.IsNotNull(chaseRoot.Find("FR1_ClimbLedge_1"));
            Assert.IsNotNull(chaseRoot.Find("FR1_ClimbLedge_2"));

            // Player CharacterController (radius=0.28 -> diameter=0.56m > 0.46m chase) cannot fall through
            var dummy = new GameObject("TempCC_FR1");
            var cc = dummy.AddComponent<CharacterController>();
            cc.height = 1.80f;
            cc.radius = 0.28f;
            cc.skinWidth = 0.04f;
            dummy.transform.position = new Vector3(RemanenciaFaunaHabitatBuilder.ChaseCenterX, -46.30f, RemanenciaFaunaHabitatBuilder.ChaseCenterZ);
            Physics.SyncTransforms();
            try
            {
                for (int i = 0; i < 10; i++) cc.Move(Vector3.down * 0.20f);
                Assert.GreaterOrEqual(dummy.transform.position.y, -46.50f,
                    "Player CharacterController must not fall through the 0.46m F-R1 chase.");
            }
            finally
            {
                Object.DestroyImmediate(dummy);
            }
        }

        [Test]
        public void HabitatAnchors_All13ExistAndAreLightweight()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            Transform anchorsRoot = GameObject.Find(RemanenciaFaunaHabitatBuilder.AnchorsRootName)?.transform;
            Assert.IsNotNull(anchorsRoot, "Remanencia_Fauna_HabitatAnchors root missing.");

            string[] expectedAnchors =
            {
                "Remanencia_Fauna_MaleDen_UnfinishedBay",
                "Remanencia_Fauna_MaleTerritory_UnfinishedBay",
                "Remanencia_Fauna_MalePatrol_ServiceSpine",
                "Remanencia_Fauna_MalePatrol_MaintenanceWorkshop",
                "Remanencia_Fauna_MalePassage_M1",
                "Remanencia_Fauna_FemaleDen_SupplyStorage",
                "Remanencia_Fauna_FemaleHideout_Linen",
                "Remanencia_Fauna_FemaleHideout_Room201",
                "Remanencia_Fauna_FemaleHideout_Room203",
                "Remanencia_Fauna_FemalePassage_F1",
                "Remanencia_Fauna_FemalePassage_F2",
                "Remanencia_Fauna_FemalePassage_F3",
                "Remanencia_Fauna_FemaleVerticalChase",
            };

            foreach (string anchorName in expectedAnchors)
            {
                Transform a = anchorsRoot.Find(anchorName);
                Assert.IsNotNull(a, $"Missing habitat anchor '{anchorName}'.");
                Assert.IsNull(a.GetComponent<Renderer>(), $"Anchor '{anchorName}' must have no Renderer.");
                Assert.IsNull(a.GetComponent<Collider>(), $"Anchor '{anchorName}' must have no Collider.");
                Assert.IsNull(a.GetComponent<Rigidbody>(), $"Anchor '{anchorName}' must have no Rigidbody.");
                Assert.IsNull(a.GetComponent<Animator>(), $"Anchor '{anchorName}' must have no Animator.");
                Assert.IsNull(a.GetComponent<Light>(), $"Anchor '{anchorName}' must have no Light.");
            }
        }

        [Test]
        public void ElRimanSkeletalLeg_IsSingleCombinedMesh_LegacyClutterRemoved_AndProgressionPersistsOnMove()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject legGo = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(legGo, "Hotel_Evidence_RiemannRemains missing.");
            Assert.AreEqual(0, legGo.transform.childCount, "Skeletal leg must be a single prop without child fragment clutter.");

            Assert.IsNull(GameObject.Find("Riemann_Cranium"));
            Assert.IsNull(GameObject.Find("Riemann_JawFragment"));
            Assert.IsNull(GameObject.Find("Riemann_RibArc_A"));
            Assert.IsNull(GameObject.Find("Riemann_DamagedBadge"));

            MeshFilter mf = legGo.GetComponent<MeshFilter>();
            MeshRenderer mr = legGo.GetComponent<MeshRenderer>();
            Assert.IsNotNull(mf);
            Assert.IsNotNull(mr);
            Assert.IsNotNull(mf.sharedMesh);
            Assert.Greater(mf.sharedMesh.vertexCount, 100);
            Vector3 size = mf.sharedMesh.bounds.size;
            Assert.Greater(size.z, 0.75f, "Leg mesh length must match El Riman (~1.73m NPC) proportions.");
            Assert.Less(size.z, 1.15f);

            foreach (Vector3 v in mf.sharedMesh.vertices)
            {
                Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z), "Leg mesh contains NaN vertex.");
            }

            var interactable = legGo.GetComponent<RemanenciaPrimaryClueInteractable>();
            Assert.IsNotNull(interactable);
            Assert.AreEqual(ProgressionIds.ClueRemanenciaHotelRiemannRemains06, interactable.EvidenceId);
            interactable.OpenInspection();
            Assert.IsTrue(interactable.CompleteLegExamination(recordToProgression: false));
            Assert.IsTrue(interactable.HasCompletedExamination);

            // Moving the physical leg prop must not reset or invalidate examination state
            legGo.transform.position = new Vector3(-14.50f, -46.40f, 26.20f);
            Assert.IsTrue(interactable.HasCompletedExamination);

            // 18-light invariant & idempotency
            Assert.AreEqual(18, Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
            Assert.IsNotNull(GameObject.Find("Housekeeping_SurveillanceConsole"));
            Assert.IsNotNull(GameObject.Find("NorthWing_FutureAnchor_WestFrameTop"));
            Assert.IsNotNull(GameObject.Find("WestAnnex_Unfinished_SealedWestFrame_Header"));
            Assert.IsNotNull(GameObject.Find("WestUpper_FutureRoom205Bay_SealedFrame_Header"));
        }

        private static void AssertPlayerBlockedThrough(Vector3 start, Vector3 target, string label)
        {
            var dummy = new GameObject($"TempCC_{label}");
            var cc = dummy.AddComponent<CharacterController>();
            cc.height = 1.80f;
            cc.radius = 0.28f;
            cc.skinWidth = 0.04f;
            dummy.transform.position = new Vector3(start.x, start.y + 0.05f, start.z);
            Physics.SyncTransforms();

            try
            {
                Vector3 dir = (new Vector3(target.x, 0f, target.z) - new Vector3(start.x, 0f, start.z)).normalized;
                for (int i = 0; i < 15; i++)
                {
                    cc.Move(dir * 0.12f);
                }
                float distToTarget = Vector2.Distance(
                    new Vector2(dummy.transform.position.x, dummy.transform.position.z),
                    new Vector2(target.x, target.z));
                Assert.Greater(distToTarget, 0.45f, $"Player CharacterController must NOT pass through animal-only passage {label}.");
            }
            finally
            {
                Object.DestroyImmediate(dummy);
            }
        }
    }
}
