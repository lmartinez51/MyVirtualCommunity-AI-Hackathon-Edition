using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class RemanenciaFemaleNarrativeCarryEditModeTests
    {
        [Test]
        public void PrimaryClue_TemporaryCarryGating_BlocksAndRestoresInteraction_WithoutChangingEvidenceId()
        {
            var go = new GameObject("TempRemainsTest");
            try
            {
                var clue = go.AddComponent<RemanenciaPrimaryClueInteractable>();
                clue.Configure(PrimaryClueKind.RiemannRemains);

                Assert.AreEqual(ProgressionIds.ClueRemanenciaHotelRiemannRemains06, clue.EvidenceId);
                Assert.IsTrue(clue.IsActiveGameplayInteractable);
                Assert.IsFalse(clue.IsTemporarilyUnavailableWhileCarried);

                clue.OpenInspection();
                Assert.IsTrue(clue.IsOpen);

                clue.SetTemporarilyUnavailableWhileCarried(true);
                Assert.IsFalse(clue.IsActiveGameplayInteractable);
                Assert.IsTrue(clue.IsTemporarilyUnavailableWhileCarried);
                Assert.IsFalse(clue.IsOpen, "Carrying must close any active inspection state.");

                clue.SetTemporarilyUnavailableWhileCarried(false);
                Assert.IsTrue(clue.IsActiveGameplayInteractable);
                Assert.IsFalse(clue.IsTemporarilyUnavailableWhileCarried);
                Assert.AreEqual(ProgressionIds.ClueRemanenciaHotelRiemannRemains06, clue.EvidenceId);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ProductionScene_OriginalRiemannRemains_IsUnique_AndMaleHasNoCarryComponent()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());

                var clues = Object.FindObjectsByType<RemanenciaPrimaryClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                int remainsCount = 0;
                RemanenciaPrimaryClueInteractable remainsClue = null;
                foreach (var c in clues)
                {
                    if (c.gameObject.name == "Hotel_Evidence_RiemannRemains")
                    {
                        remainsCount++;
                        remainsClue = c;
                    }
                }
                Assert.AreEqual(1, remainsCount, "Production scene must contain exactly one Hotel_Evidence_RiemannRemains.");
                Assert.IsNotNull(remainsClue);
                Assert.AreEqual(ProgressionIds.ClueRemanenciaHotelRiemannRemains06, remainsClue.EvidenceId);
                Assert.IsTrue(remainsClue.IsActiveGameplayInteractable);
                Assert.IsNull(remainsClue.GetComponent<RemanenciaScavengingTarget>(),
                    "Narrative remains must remain distinct from generic RemanenciaScavengingTarget objects.");

                var males = Object.FindObjectsByType<RemanenciaMaleTerritorialBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.AreEqual(1, males.Length);
                Assert.IsNull(males[0].GetComponent<RemanenciaFemaleRemnantCarryBehavior>(),
                    "Male creature must never carry Female remnant carry component.");
                Assert.IsNull(males[0].GetComponent<RemanenciaFemaleNarrativeCarryController>(),
                    "Male creature must never carry Female narrative carry controller.");

                Assert.IsNotNull(GameObject.Find("ElRiman_AbandonedLeftShoe"),
                    "ElRiman_AbandonedLeftShoe must remain intact in production scene.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ProductionFemaleRouteGraph_ConnectsDenToRiemannRemains_AndCarryReturnToCache()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                GameObject anchorsRoot = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
                GameObject remainsGo = GameObject.Find("Hotel_Evidence_RiemannRemains");
                GameObject cacheGo = GameObject.Find("Remanencia_FemaleProductionDenCachePoint");
                Assert.IsNotNull(anchorsRoot);
                Assert.IsNotNull(remainsGo);
                Assert.IsNotNull(cacheGo);

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(anchorsRoot.transform), string.Join("; ", anchors.ValidationErrors));

                RemanenciaFaunaRouteGraph graph = RemanenciaFaunaRouteGraph.CreateProductionFemaleGraph(anchors);
                Assert.IsNotNull(graph);

                // Outbound route: FemaleDen -> Hotel_Evidence_RiemannRemains
                bool outOk = RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.FemaleDenSupplyStorage.position,
                    remainsGo.transform.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult outPlan,
                    requireCarryCompatible: false);
                Assert.IsTrue(outOk, $"Outbound narrative route failed: {outPlan.DiagnosticMessage}");
                Assert.IsNotNull(outPlan.Waypoints);
                Assert.GreaterOrEqual(outPlan.Waypoints.Count, 4);

                // Return route while carrying: Hotel_Evidence_RiemannRemains -> ProductionDenCachePoint
                bool retOk = RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    remainsGo.transform.position,
                    cacheGo.transform.position,
                    RemanenciaCreatureGait.Carry,
                    out RemanenciaRoutePlanResult retPlan,
                    requireCarryCompatible: true);
                Assert.IsTrue(retOk, $"Return carry narrative route failed: {retPlan.DiagnosticMessage}");
                Assert.IsNotNull(retPlan.Waypoints);
                Assert.GreaterOrEqual(retPlan.Waypoints.Count, 4);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void DiscoveryEvent_LocksNarrativeController_WithoutManualNotify()
        {
            PlayerProgressionService.ResetSharedForTesting();
            var service = PlayerProgressionService.Shared;
            var femaleGo = new GameObject("TestFemale_DiscoveryEvent");
            var remainsGo = new GameObject("TestRemains_DiscoveryEvent");
            var anchorGo = new GameObject("TestAnchor_DiscoveryEvent");
            try
            {
                service.CurrentData.permanent.discoveredEvidenceIds.Remove(RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId);
                femaleGo.AddComponent<RemanenciaCreatureLocomotionMotor>();
                femaleGo.AddComponent<RemanenciaFemaleRemnantCarryBehavior>();
                var controller = femaleGo.AddComponent<RemanenciaFemaleNarrativeCarryController>();
                Assert.IsTrue(controller.Initialize(remainsGo, anchorGo.transform, enableAutoAcquire: true));
                Assert.IsFalse(controller.IsEvidenceDiscoveredByPlayer);

                // Simulate canonical discovery pipeline registration without calling NotifyPlayerDiscoveredEvidence.
                bool recorded = service.RecordEvidenceInspected(
                    RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId,
                    autoSave: false);
                Assert.IsTrue(recorded);
                Assert.IsTrue(service.HasDiscoveredEvidence(RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId));
                Assert.IsTrue(controller.IsEvidenceDiscoveredByPlayer);

                bool pickupStarted = controller.TryBeginNarrativePickup(out string rejectReason);
                Assert.IsFalse(pickupStarted);
                StringAssert.Contains("already discovered", rejectReason);
            }
            finally
            {
                Object.DestroyImmediate(femaleGo);
                Object.DestroyImmediate(remainsGo);
                Object.DestroyImmediate(anchorGo);
                PlayerProgressionService.ResetSharedForTesting();
            }
        }

        [Test]
        public void DiscoveryEvent_UnrelatedEvidenceId_DoesNotLockNarrativeController()
        {
            PlayerProgressionService.ResetSharedForTesting();
            var service = PlayerProgressionService.Shared;
            var femaleGo = new GameObject("TestFemale_Unrelated");
            var remainsGo = new GameObject("TestRemains_Unrelated");
            var anchorGo = new GameObject("TestAnchor_Unrelated");
            try
            {
                service.CurrentData.permanent.discoveredEvidenceIds.Remove(RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId);
                femaleGo.AddComponent<RemanenciaCreatureLocomotionMotor>();
                femaleGo.AddComponent<RemanenciaFemaleRemnantCarryBehavior>();
                var controller = femaleGo.AddComponent<RemanenciaFemaleNarrativeCarryController>();
                Assert.IsTrue(controller.Initialize(remainsGo, anchorGo.transform, enableAutoAcquire: true));

                service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05, autoSave: false);
                Assert.IsFalse(controller.IsEvidenceDiscoveredByPlayer);
            }
            finally
            {
                Object.DestroyImmediate(femaleGo);
                Object.DestroyImmediate(remainsGo);
                Object.DestroyImmediate(anchorGo);
                PlayerProgressionService.ResetSharedForTesting();
            }
        }

        [Test]
        public void Initialize_RecognizesPersistedDiscoveredEvidence_AndRejectsPickup()
        {
            PlayerProgressionService.ResetSharedForTesting();
            var service = PlayerProgressionService.Shared;
            var femaleGo = new GameObject("TestFemale_Persisted");
            var remainsGo = new GameObject("TestRemains_Persisted");
            var anchorGo = new GameObject("TestAnchor_Persisted");
            try
            {
                service.RecordEvidenceInspected(
                    RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId,
                    autoSave: false);

                femaleGo.AddComponent<RemanenciaCreatureLocomotionMotor>();
                femaleGo.AddComponent<RemanenciaFemaleRemnantCarryBehavior>();
                var controller = femaleGo.AddComponent<RemanenciaFemaleNarrativeCarryController>();
                Assert.IsTrue(controller.Initialize(remainsGo, anchorGo.transform, enableAutoAcquire: true));

                Assert.IsTrue(controller.IsEvidenceDiscoveredByPlayer);
                Assert.IsFalse(controller.TryBeginNarrativePickup(out string rejectReason));
                StringAssert.Contains("already discovered", rejectReason);
            }
            finally
            {
                Object.DestroyImmediate(femaleGo);
                Object.DestroyImmediate(remainsGo);
                Object.DestroyImmediate(anchorGo);
                PlayerProgressionService.ResetSharedForTesting();
            }
        }

        [Test]
        public void SpatialCornering_StaticFailure_IsNotClassifiedAsCornering()
        {
            bool cornered = RemanenciaFaunaRoutePlanner.EvaluatePlayerCornering(
                graph: null,
                Vector3.zero,
                Vector3.right * 5f,
                Vector3.right * 2.5f,
                blockingRadius: 0.6f,
                requireCarryCompatible: true,
                out string diag);
            Assert.IsFalse(cornered);
            StringAssert.Contains("static failure", diag.ToLowerInvariant());
        }

        [Test]
        public void SpatialCornering_PlayerBlockingChokepoint_ReturnsTrue_WhileClearPlayerReturnsFalse()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/BackroomsLevel1Scene.unity", OpenSceneMode.Single);
            try
            {
                GameObject anchorsRoot = GameObject.Find("Remanencia_Fauna_HabitatAnchors");
                GameObject remainsGo = GameObject.Find("Hotel_Evidence_RiemannRemains");
                GameObject cacheGo = GameObject.Find("Remanencia_FemaleProductionDenCachePoint");
                Assert.IsNotNull(anchorsRoot);
                Assert.IsNotNull(remainsGo);
                Assert.IsNotNull(cacheGo);

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(anchorsRoot.transform));
                RemanenciaFaunaRouteGraph graph = RemanenciaFaunaRouteGraph.CreateProductionFemaleGraph(anchors);

                // Player standing far away does NOT block the cargo-compatible return route.
                bool clearBlocked = RemanenciaFaunaRoutePlanner.EvaluatePlayerCornering(
                    graph,
                    remainsGo.transform.position,
                    cacheGo.transform.position,
                    new Vector3(-25f, -50f, -15f),
                    blockingRadius: 0.6f,
                    requireCarryCompatible: true,
                    out _);
                Assert.IsFalse(clearBlocked);

                // Player physically occupying the F1 breach chokepoint blocks the cargo-compatible return route.
                bool f1Blocked = RemanenciaFaunaRoutePlanner.EvaluatePlayerCornering(
                    graph,
                    remainsGo.transform.position,
                    cacheGo.transform.position,
                    anchors.FemalePassageF1.position,
                    blockingRadius: 0.6f,
                    requireCarryCompatible: true,
                    out string diag);
                Assert.IsTrue(f1Blocked, diag);

                // Vertically separated player (upper floor, same XZ) must NOT block the ground route.
                Vector3 upperFloorPos = anchors.FemalePassageF1.position + Vector3.up * 4.0f;
                bool upperBlocked = RemanenciaFaunaRoutePlanner.EvaluatePlayerCornering(
                    graph,
                    remainsGo.transform.position,
                    cacheGo.transform.position,
                    upperFloorPos,
                    blockingRadius: 0.6f,
                    requireCarryCompatible: true,
                    out _);
                Assert.IsFalse(upperBlocked, "Vertically separated player must not block lower-floor passage.");

                // Player near the passage but outside clearance padding must NOT block the route.
                Vector3 nearOffsetPos = anchors.FemalePassageF1.position + Vector3.forward * 1.6f;
                bool nearBlocked = RemanenciaFaunaRoutePlanner.EvaluatePlayerCornering(
                    graph,
                    remainsGo.transform.position,
                    cacheGo.transform.position,
                    nearOffsetPos,
                    blockingRadius: 0.6f,
                    requireCarryCompatible: true,
                    out _);
                Assert.IsFalse(nearBlocked, "Player outside passage clearance must not block route.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void NarrativeOwnership_BlocksGenericScavenging_AndReleasesAfterDiscoveryLock()
        {
            PlayerProgressionService.ResetSharedForTesting();
            var service = PlayerProgressionService.Shared;
            var femaleGo = new GameObject("TestFemale_Ownership");
            var remainsGo = new GameObject("TestRemains_Ownership");
            var anchorGo = new GameObject("TestAnchor_Ownership");
            try
            {
                service.CurrentData.permanent.discoveredEvidenceIds.Remove(
                    RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId);

                femaleGo.AddComponent<RemanenciaCreatureLocomotionMotor>();
                femaleGo.AddComponent<RemanenciaFemaleRemnantCarryBehavior>();
                var controller = femaleGo.AddComponent<RemanenciaFemaleNarrativeCarryController>();
                Assert.IsTrue(controller.Initialize(remainsGo, anchorGo.transform, enableAutoAcquire: true));
                Assert.IsTrue(controller.HasActiveOwnership, "Narrative controller must hold ownership while remains are undiscovered.");

                // Legitimate player discovery locks narrative carry and releases ownership for generic scavenging.
                service.RecordEvidenceInspected(
                    RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId,
                    autoSave: false);
                Assert.IsTrue(controller.IsEvidenceDiscoveredByPlayer);
                Assert.IsFalse(controller.HasActiveOwnership, "Narrative ownership must release once player discovers remains.");
            }
            finally
            {
                Object.DestroyImmediate(femaleGo);
                Object.DestroyImmediate(remainsGo);
                Object.DestroyImmediate(anchorGo);
                PlayerProgressionService.ResetSharedForTesting();
            }
        }
    }
}
