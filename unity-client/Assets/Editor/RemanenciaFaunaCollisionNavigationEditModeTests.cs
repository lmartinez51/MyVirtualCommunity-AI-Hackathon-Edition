using System.Collections.Generic;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class RemanenciaFaunaCollisionNavigationEditModeTests
    {
        private const string BehaviorLabScenePath = "Assets/Scenes/Dev/RemanenciaCreatureBehaviorLab.unity";

        [Test]
        public void MovementProfiles_HaveValidated3DCollisionEnvelopes_AndHydrateLegacyZeroedDefaults()
        {
            RemanenciaCreatureMovementProfile male = RemanenciaCreatureMovementProfile.CreateMaleDefault();
            Assert.AreEqual(RemanenciaCreatureMovementProfile.CurrentCollisionProfileVersion, male.collisionProfileVersion);
            Assert.IsTrue(male.enableCollisionAvoidance);
            Assert.AreEqual(0.165f, male.capsuleRadius, 1e-4f);
            Assert.AreEqual(0.180f, male.capsuleCenterY, 1e-4f);
            Assert.AreEqual(0.200f, male.capsuleFrontPoleOffset, 1e-4f);
            Assert.AreEqual(0.210f, male.capsuleRearPoleOffset, 1e-4f);
            Assert.AreEqual(0.740f, male.TotalCapsuleLength, 1e-4f);
            Assert.AreEqual(0.015f, male.collisionSkinWidth, 1e-4f);
            Assert.IsFalse(male.useCargoCollisionSphereWhenCarrying);
            Assert.AreEqual(2.0f, male.rotationSweepStepDeg, 1e-4f);
            Assert.AreEqual(1.5f, RemanenciaCreatureMovementProfile.DefaultNarrowOrCarryRotationSweepStepDeg, 1e-4f);
            Assert.AreEqual(3.0f, male.dynamicBlockGraceSeconds, 1e-4f);
            Assert.AreEqual(Physics.DefaultRaycastLayers, male.collisionMask.value);

            RemanenciaCreatureMovementProfile female = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            Assert.AreEqual(RemanenciaCreatureMovementProfile.CurrentCollisionProfileVersion, female.collisionProfileVersion);
            Assert.IsTrue(female.enableCollisionAvoidance);
            Assert.AreEqual(0.150f, female.capsuleRadius, 1e-4f);
            Assert.AreEqual(0.165f, female.capsuleCenterY, 1e-4f);
            Assert.AreEqual(0.215f, female.capsuleFrontPoleOffset, 1e-4f);
            Assert.AreEqual(0.220f, female.capsuleRearPoleOffset, 1e-4f);
            Assert.AreEqual(0.735f, female.TotalCapsuleLength, 1e-4f);
            Assert.AreEqual(0.015f, female.collisionSkinWidth, 1e-4f);
            Assert.IsTrue(female.useCargoCollisionSphereWhenCarrying);
            Assert.AreEqual(0.000f, female.carryCargoLocalOffset.x, 1e-4f);
            Assert.AreEqual(0.210f, female.carryCargoLocalOffset.y, 1e-4f);
            Assert.AreEqual(-0.362f, female.carryCargoLocalOffset.z, 1e-4f);
            Assert.AreEqual(0.100f, female.carryCargoRadius, 1e-4f);
            Assert.AreEqual(Physics.DefaultRaycastLayers, female.collisionMask.value);

            // Simulate corrupted/zeroed collision fields on a legacy profile.
            var legacyZeroedMale = new RemanenciaCreatureMovementProfile
            {
                walkSpeed = 1.95f,
                capsuleRadius = 0f,
                capsuleCenterY = 0f,
                capsuleFrontPoleOffset = 0f,
                capsuleRearPoleOffset = 0f,
                collisionSkinWidth = 0f,
                rotationSweepStepDeg = 0f,
                dynamicBlockGraceSeconds = 0f,
                defaultTranslationHeadingToleranceDeg = 0f,
                collisionMask = 0,
                carryCargoRadius = 0f,
            };
            legacyZeroedMale.EnsureValidCollisionDefaults(isFemaleVariant: false);
            Assert.AreEqual(RemanenciaCreatureMovementProfile.CurrentCollisionProfileVersion, legacyZeroedMale.collisionProfileVersion);
            Assert.AreEqual(1.95f, legacyZeroedMale.walkSpeed, 1e-4f, "Custom serialized speeds must be preserved.");
            Assert.AreEqual(0.165f, legacyZeroedMale.capsuleRadius, 1e-4f);
            Assert.AreEqual(0.180f, legacyZeroedMale.capsuleCenterY, 1e-4f);
            Assert.AreEqual(0.200f, legacyZeroedMale.capsuleFrontPoleOffset, 1e-4f);
            Assert.AreEqual(0.210f, legacyZeroedMale.capsuleRearPoleOffset, 1e-4f);
            Assert.AreEqual(0.015f, legacyZeroedMale.collisionSkinWidth, 1e-4f);
            Assert.AreEqual(2.0f, legacyZeroedMale.rotationSweepStepDeg, 1e-4f);
            Assert.AreEqual(3.0f, legacyZeroedMale.dynamicBlockGraceSeconds, 1e-4f);
            Assert.AreEqual(Physics.DefaultRaycastLayers, legacyZeroedMale.collisionMask.value);

            RemanenciaCreatureMovementProfile femaleClone = female.Clone();
            Assert.AreEqual(female.collisionProfileVersion, femaleClone.collisionProfileVersion);
            Assert.AreEqual(female.capsuleRadius, femaleClone.capsuleRadius, 1e-4f);
            Assert.AreEqual(female.capsuleFrontPoleOffset, femaleClone.capsuleFrontPoleOffset, 1e-4f);
            Assert.AreEqual(female.capsuleRearPoleOffset, femaleClone.capsuleRearPoleOffset, 1e-4f);
            Assert.AreEqual(female.useCargoCollisionSphereWhenCarrying, femaleClone.useCargoCollisionSphereWhenCarrying);
            Assert.AreEqual(female.carryCargoLocalOffset, femaleClone.carryCargoLocalOffset);
            Assert.AreEqual(female.carryCargoRadius, femaleClone.carryCargoRadius, 1e-4f);
            Assert.AreEqual(female.collisionMask.value, femaleClone.collisionMask.value);
        }

        [Test]
        public void MovementProfile_LegacyFemalePrefabMigration_ReplacesMaleFieldInitializersWithFemaleEnvelope_AndPreservesSpeeds()
        {
            // Accurately represent untouched baseline Remanencia_FemaleCreature.prefab YAML:
            // legacy movement speeds are deserialized, while newly added 07.49G.1 fields retain
            // their C# field-initializer values (Male defaults) and collisionProfileVersion remains 0.
            var legacyFemalePrefab = new RemanenciaCreatureMovementProfile
            {
                walkSpeed = 0.48f,
                creepSpeed = 0.24f,
                runSpeed = 1.42f,
                carrySpeed = 0.36f,
                climbSpeed = 0.40f,
                carryClimbSpeed = 0.28f,
                rotationSpeedDeg = 270f,
                arrivalTolerance = 0.06f,
            };

            Assert.AreEqual(RemanenciaCreatureMovementProfile.LegacyCollisionProfileVersion, legacyFemalePrefab.collisionProfileVersion);
            Assert.AreEqual(0.165f, legacyFemalePrefab.capsuleRadius, 1e-4f, "Precondition: code field initializer supplies Male radius.");
            Assert.IsFalse(legacyFemalePrefab.useCargoCollisionSphereWhenCarrying, "Precondition: code field initializer disables cargo sphere.");

            legacyFemalePrefab.EnsureValidCollisionDefaults(isFemaleVariant: true);

            Assert.AreEqual(RemanenciaCreatureMovementProfile.CurrentCollisionProfileVersion, legacyFemalePrefab.collisionProfileVersion);
            Assert.IsTrue(legacyFemalePrefab.enableCollisionAvoidance);
            Assert.AreEqual(0.150f, legacyFemalePrefab.capsuleRadius, 1e-4f);
            Assert.AreEqual(0.165f, legacyFemalePrefab.capsuleCenterY, 1e-4f);
            Assert.AreEqual(0.215f, legacyFemalePrefab.capsuleFrontPoleOffset, 1e-4f);
            Assert.AreEqual(0.220f, legacyFemalePrefab.capsuleRearPoleOffset, 1e-4f);
            Assert.AreEqual(0.735f, legacyFemalePrefab.TotalCapsuleLength, 1e-4f);
            Assert.AreEqual(0.015f, legacyFemalePrefab.collisionSkinWidth, 1e-4f);
            Assert.IsTrue(legacyFemalePrefab.useCargoCollisionSphereWhenCarrying);
            Assert.AreEqual(0.100f, legacyFemalePrefab.carryCargoRadius, 1e-4f);
            Assert.AreEqual(0.000f, legacyFemalePrefab.carryCargoLocalOffset.x, 1e-4f);
            Assert.AreEqual(0.210f, legacyFemalePrefab.carryCargoLocalOffset.y, 1e-4f);
            Assert.AreEqual(-0.362f, legacyFemalePrefab.carryCargoLocalOffset.z, 1e-4f);
            Assert.AreEqual(20f, legacyFemalePrefab.defaultTranslationHeadingToleranceDeg, 1e-4f);
            Assert.AreEqual(2.0f, legacyFemalePrefab.rotationSweepStepDeg, 1e-4f);
            Assert.AreEqual(3.0f, legacyFemalePrefab.dynamicBlockGraceSeconds, 1e-4f);
            Assert.AreEqual(Physics.DefaultRaycastLayers, legacyFemalePrefab.collisionMask.value);

            // All original serialized Female prefab speeds and parameters must remain unchanged.
            Assert.AreEqual(0.48f, legacyFemalePrefab.walkSpeed, 1e-4f);
            Assert.AreEqual(0.24f, legacyFemalePrefab.creepSpeed, 1e-4f);
            Assert.AreEqual(1.42f, legacyFemalePrefab.runSpeed, 1e-4f);
            Assert.AreEqual(0.36f, legacyFemalePrefab.carrySpeed, 1e-4f);
            Assert.AreEqual(0.40f, legacyFemalePrefab.climbSpeed, 1e-4f);
            Assert.AreEqual(0.28f, legacyFemalePrefab.carryClimbSpeed, 1e-4f);
            Assert.AreEqual(270f, legacyFemalePrefab.rotationSpeedDeg, 1e-4f);
            Assert.AreEqual(0.06f, legacyFemalePrefab.arrivalTolerance, 1e-4f);
        }

        [Test]
        public void MovementProfile_LegacyMalePrefabMigration_AndCurrentVersionCustomOverridePreservation()
        {
            // Accurately represent untouched baseline Remanencia_MaleCreature.prefab YAML.
            var legacyMalePrefab = new RemanenciaCreatureMovementProfile
            {
                walkSpeed = 0.42f,
                creepSpeed = 0.20f,
                runSpeed = 1.25f,
                climbSpeed = 0.34f,
                rotationSpeedDeg = 220f,
                arrivalTolerance = 0.06f,
            };

            Assert.AreEqual(RemanenciaCreatureMovementProfile.LegacyCollisionProfileVersion, legacyMalePrefab.collisionProfileVersion);

            legacyMalePrefab.EnsureValidCollisionDefaults(isFemaleVariant: false);

            Assert.AreEqual(RemanenciaCreatureMovementProfile.CurrentCollisionProfileVersion, legacyMalePrefab.collisionProfileVersion);
            Assert.IsTrue(legacyMalePrefab.enableCollisionAvoidance);
            Assert.AreEqual(0.165f, legacyMalePrefab.capsuleRadius, 1e-4f);
            Assert.AreEqual(0.180f, legacyMalePrefab.capsuleCenterY, 1e-4f);
            Assert.AreEqual(0.200f, legacyMalePrefab.capsuleFrontPoleOffset, 1e-4f);
            Assert.AreEqual(0.210f, legacyMalePrefab.capsuleRearPoleOffset, 1e-4f);
            Assert.AreEqual(0.740f, legacyMalePrefab.TotalCapsuleLength, 1e-4f);
            Assert.AreEqual(0.015f, legacyMalePrefab.collisionSkinWidth, 1e-4f);
            Assert.IsFalse(legacyMalePrefab.useCargoCollisionSphereWhenCarrying);
            Assert.AreEqual(25f, legacyMalePrefab.defaultTranslationHeadingToleranceDeg, 1e-4f);
            Assert.AreEqual(2.0f, legacyMalePrefab.rotationSweepStepDeg, 1e-4f);
            Assert.AreEqual(3.0f, legacyMalePrefab.dynamicBlockGraceSeconds, 1e-4f);
            Assert.AreEqual(Physics.DefaultRaycastLayers, legacyMalePrefab.collisionMask.value);

            Assert.AreEqual(0.42f, legacyMalePrefab.walkSpeed, 1e-4f);
            Assert.AreEqual(0.20f, legacyMalePrefab.creepSpeed, 1e-4f);
            Assert.AreEqual(1.25f, legacyMalePrefab.runSpeed, 1e-4f);
            Assert.AreEqual(0.34f, legacyMalePrefab.climbSpeed, 1e-4f);
            Assert.AreEqual(220f, legacyMalePrefab.rotationSpeedDeg, 1e-4f);
            Assert.AreEqual(0.06f, legacyMalePrefab.arrivalTolerance, 1e-4f);

            // Current-version custom collision settings must NOT be overwritten by EnsureValidCollisionDefaults.
            RemanenciaCreatureMovementProfile customFemale = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            customFemale.capsuleRadius = 0.190f;
            customFemale.capsuleCenterY = 0.205f;
            customFemale.capsuleFrontPoleOffset = 0.250f;
            customFemale.capsuleRearPoleOffset = 0.240f;
            customFemale.useCargoCollisionSphereWhenCarrying = false;
            customFemale.collisionMask = 1 << 0;

            RemanenciaCreatureMovementProfile clonedCustom = customFemale.Clone();
            Assert.AreEqual(RemanenciaCreatureMovementProfile.CurrentCollisionProfileVersion, clonedCustom.collisionProfileVersion);
            clonedCustom.EnsureValidCollisionDefaults(isFemaleVariant: true);

            Assert.AreEqual(0.190f, clonedCustom.capsuleRadius, 1e-4f);
            Assert.AreEqual(0.205f, clonedCustom.capsuleCenterY, 1e-4f);
            Assert.AreEqual(0.250f, clonedCustom.capsuleFrontPoleOffset, 1e-4f);
            Assert.AreEqual(0.240f, clonedCustom.capsuleRearPoleOffset, 1e-4f);
            Assert.IsFalse(clonedCustom.useCargoCollisionSphereWhenCarrying);
            Assert.AreEqual(1 << 0, clonedCustom.collisionMask.value);
        }

        [Test]
        public void MovementProfile_CollisionLayerMaskInvariant_ExcludesIgnoreRaycast_AndPreservesDefaultLayer()
        {
            const int ignoreRaycastBit = 1 << 2;
            const int defaultLayerBit = 1 << 0;

            RemanenciaCreatureMovementProfile male = RemanenciaCreatureMovementProfile.CreateMaleDefault();
            RemanenciaCreatureMovementProfile female = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            var migratedFemale = new RemanenciaCreatureMovementProfile { walkSpeed = 0.48f, collisionMask = 0 };
            migratedFemale.EnsureValidCollisionDefaults(isFemaleVariant: true);

            Assert.AreEqual(Physics.DefaultRaycastLayers, RemanenciaCreatureMovementProfile.DefaultCollisionMask);
            Assert.AreEqual(Physics.DefaultRaycastLayers, male.collisionMask.value);
            Assert.AreEqual(Physics.DefaultRaycastLayers, female.collisionMask.value);
            Assert.AreEqual(Physics.DefaultRaycastLayers, migratedFemale.collisionMask.value);

            Assert.AreEqual(0, male.collisionMask.value & ignoreRaycastBit,
                "Male collisionMask must exclude Unity's Ignore Raycast layer (layer 2).");
            Assert.AreEqual(0, female.collisionMask.value & ignoreRaycastBit,
                "Female collisionMask must exclude Unity's Ignore Raycast layer (layer 2).");
            Assert.AreEqual(0, migratedFemale.collisionMask.value & ignoreRaycastBit,
                "Migrated collisionMask must exclude Unity's Ignore Raycast layer (layer 2).");

            Assert.AreNotEqual(0, male.collisionMask.value & defaultLayerBit,
                "Male collisionMask must include Default layer (layer 0) used by production architecture and player.");
            Assert.AreNotEqual(0, female.collisionMask.value & defaultLayerBit,
                "Female collisionMask must include Default layer (layer 0) used by production architecture and player.");
            Assert.AreNotEqual(0, migratedFemale.collisionMask.value & defaultLayerBit,
                "Migrated collisionMask must include Default layer (layer 0).");
        }

        [Test]
        public void LocomotionMotor_WorldCapsuleAndCargoSphereMath_FollowsSnoutForwardOrientation()
        {
            RemanenciaCreatureMovementProfile female = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            Vector3 rootPos = new Vector3(-16.0f, -50.0f, 26.75f);

            // Facing +X (snoutDir = (1, 0, 0)): front pole must lie at +X, rear pole at -X, cargo sphere ahead at +X.
            RemanenciaCreatureLocomotionMotor.ComputeBodyCapsuleWorld(
                rootPos,
                Vector3.right,
                female,
                out Vector3 frontPole,
                out Vector3 rearPole);

            Assert.AreEqual(0.150f, female.capsuleRadius, 1e-4f);
            Assert.AreEqual(rootPos.x + 0.215f, frontPole.x, 1e-4f);
            Assert.AreEqual(rootPos.y + 0.165f, frontPole.y, 1e-4f);
            Assert.AreEqual(rootPos.z, frontPole.z, 1e-4f);
            Assert.AreEqual(rootPos.x - 0.220f, rearPole.x, 1e-4f);
            Assert.AreEqual(rootPos.y + 0.165f, rearPole.y, 1e-4f);
            Assert.AreEqual(rootPos.z, rearPole.z, 1e-4f);

            Vector3 cargoEast = RemanenciaCreatureLocomotionMotor.ComputeCargoSphereWorld(rootPos, Vector3.right, female);
            Assert.AreEqual(rootPos.x + 0.362f, cargoEast.x, 1e-4f);
            Assert.AreEqual(rootPos.y + 0.210f, cargoEast.y, 1e-4f);
            Assert.AreEqual(rootPos.z, cargoEast.z, 1e-4f);

            // Facing -Z (local forward = -Z snout): cargo sphere must project to -Z by 0.362 m.
            Vector3 cargoSouth = RemanenciaCreatureLocomotionMotor.ComputeCargoSphereWorld(rootPos, Vector3.back, female);
            Assert.AreEqual(rootPos.x, cargoSouth.x, 1e-4f);
            Assert.AreEqual(rootPos.y + 0.210f, cargoSouth.y, 1e-4f);
            Assert.AreEqual(rootPos.z - 0.362f, cargoSouth.z, 1e-4f);
        }

        [Test]
        public void ProductionMaleRouteGraph_ResolvesAllHabitatRoutesDeterministically_AndRejectsInvalidOrDisconnectedTargets()
        {
            UnityEditor.SceneManagement.SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                var maleBootstrap = UnityEngine.Object.FindFirstObjectByType<RemanenciaProductionMaleBootstrap>(FindObjectsInactive.Include);
                Assert.IsNotNull(maleBootstrap);
                Assert.IsNotNull(maleBootstrap.HabitatAnchorsRoot);

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(maleBootstrap.HabitatAnchorsRoot),
                    $"Production habitat anchors incomplete: {string.Join("; ", anchors.ValidationErrors)}");

                RemanenciaFaunaRouteGraph graph = RemanenciaFaunaRouteGraph.CreateProductionMaleGraph(anchors);
                Assert.IsNotNull(graph);
                Assert.AreEqual("Production_Male_BackroomsLevel1", graph.GraphName);
                Assert.AreEqual(RemanenciaFaunaVariantKind.Male, graph.Variant);

                // Den -> UnfinishedBay Territory must route around LowBlockworkStub & MidColumn (not a single straight leg).
                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.MaleDenUnfinishedBay.position,
                    anchors.MaleTerritoryUnfinishedBay.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult denToTerritoryFirst),
                    $"Expected valid Den -> Territory route, got {denToTerritoryFirst.FailureReason}: {denToTerritoryFirst.DiagnosticMessage}");
                Assert.IsTrue(denToTerritoryFirst.Success);
                Assert.GreaterOrEqual(denToTerritoryFirst.Waypoints.Count, 3,
                    "Production Male Den -> Territory must route via west/north clear lanes around LowBlockworkStub and MidColumn.");

                // Repeated calls must be strictly deterministic.
                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.MaleDenUnfinishedBay.position,
                    anchors.MaleTerritoryUnfinishedBay.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult denToTerritorySecond));
                Assert.AreEqual(denToTerritoryFirst.Waypoints.Count, denToTerritorySecond.Waypoints.Count);
                for (int i = 0; i < denToTerritoryFirst.Waypoints.Count; i++)
                {
                    Assert.AreEqual(denToTerritoryFirst.Waypoints[i].position, denToTerritorySecond.Waypoints[i].position);
                    Assert.AreEqual(denToTerritoryFirst.Waypoints[i].maxHeadingErrorDeg, denToTerritorySecond.Waypoints[i].maxHeadingErrorDeg, 1e-4f);
                }

                // UnfinishedBay -> ServiceSpine -> MaintenanceWorkshop must route cleanly through doorway thresholds.
                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.MaleTerritoryUnfinishedBay.position,
                    anchors.MalePatrolServiceSpine.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult toSpine),
                    $"Expected valid Territory -> ServiceSpine route: {toSpine.DiagnosticMessage}");
                Assert.IsTrue(HasAnyHeadingLimit(toSpine.Waypoints, RemanenciaFaunaRouteGraph.StandardDoorwayMaxHeadingErrorDeg),
                    "Territory -> ServiceSpine must apply StandardDoorwayMaxHeadingErrorDeg through the east doorway.");

                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.MalePatrolServiceSpine.position,
                    anchors.MalePatrolMaintenanceWorkshop.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult toWorkshop),
                    $"Expected valid ServiceSpine -> MaintenanceWorkshop route: {toWorkshop.DiagnosticMessage}");
                Assert.IsTrue(HasAnyHeadingLimit(toWorkshop.Waypoints, RemanenciaFaunaRouteGraph.StandardDoorwayMaxHeadingErrorDeg),
                    "ServiceSpine -> MaintenanceWorkshop must apply StandardDoorwayMaxHeadingErrorDeg through the workshop doorway.");

                // M-P1 portal route into ElecMech must enforce 15 deg alignment.
                Vector3 elecMechTarget = anchors.MalePassageM1.position + new Vector3(0f, 0f, 0.70f);
                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.MaleTerritoryUnfinishedBay.position,
                    elecMechTarget,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult throughMP1),
                    $"Expected valid route through M-P1: {throughMP1.DiagnosticMessage}");
                Assert.IsTrue(HasAnyHeadingLimit(throughMP1.Waypoints, RemanenciaFaunaRouteGraph.MaleMP1MaxHeadingErrorDeg),
                    "M-P1 transit must enforce MaleMP1MaxHeadingErrorDeg (15 deg).");

                // Unmapped target outside zones (e.g. inside solid north wing / far outside) must fail explicitly.
                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.MaleDenUnfinishedBay.position,
                    new Vector3(-10.0f, -50.0f, 22.0f),
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult outsideTarget));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.TargetOutsideMappedZones, outsideTarget.FailureReason);

                // Unmapped start must fail explicitly.
                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    new Vector3(-40.0f, -50.0f, 5.0f),
                    anchors.MaleDenUnfinishedBay.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult outsideStart));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.StartOutsideMappedZones, outsideStart.FailureReason);

                // Floor elevation mismatch must fail explicitly.
                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.MaleDenUnfinishedBay.position,
                    anchors.FemaleHideoutRoom201.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult floorMismatch));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.FloorElevationMismatch, floorMismatch.FailureReason);

                // Missing graph must fail explicitly.
                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    null,
                    anchors.MaleDenUnfinishedBay.position,
                    anchors.MaleTerritoryUnfinishedBay.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult missingGraph));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.MissingGraph, missingGraph.FailureReason);

                // Disconnected islands on same floor must fail with NoConnectedGraphPath.
                var disconnected = new RemanenciaFaunaRouteGraph("Synthetic_Disconnected", RemanenciaFaunaVariantKind.Male);
                disconnected.AddZone("IslandA", -2f, 2f, -2f, 2f, 0f);
                disconnected.AddZone("IslandB", 8f, 12f, -2f, 2f, 0f);
                disconnected.AddNode("A", "IslandA", Vector3.zero);
                disconnected.AddNode("B", "IslandB", new Vector3(10f, 0f, 0f));
                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    disconnected,
                    Vector3.zero,
                    new Vector3(10f, 0f, 0f),
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult noPath));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.NoConnectedGraphPath, noPath.FailureReason);
            }
            finally
            {
                RestoreEditorSceneSetup(previousSetup);
            }
        }

        [Test]
        public void ProductionFemaleRouteGraph_IncludesExternalTargetsAndPassageAlignment_AndSeparatesFloors()
        {
            UnityEditor.SceneManagement.SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                var femaleBootstrap = UnityEngine.Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>(FindObjectsInactive.Include);
                Assert.IsNotNull(femaleBootstrap);
                Assert.IsNotNull(femaleBootstrap.HabitatAnchorsRoot);
                Assert.IsNotNull(femaleBootstrap.ProductionDenCachePoint);
                Assert.GreaterOrEqual(femaleBootstrap.ProductionForagingPoints.Count, 3);

                GameObject fragment = GameObject.Find("Remanencia_Fauna_ScavengedFragment_01");
                Assert.IsNotNull(fragment);

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(femaleBootstrap.HabitatAnchorsRoot),
                    $"Production habitat anchors incomplete: {string.Join("; ", anchors.ValidationErrors)}");

                RemanenciaFaunaRouteGraph graph = RemanenciaFaunaRouteGraph.CreateProductionFemaleGraph(anchors);
                Assert.IsNotNull(graph);
                Assert.AreEqual("Production_Female_BackroomsLevel1", graph.GraphName);
                Assert.AreEqual(RemanenciaFaunaVariantKind.Female, graph.Variant);

                // Verify F-P1 staging nodes sit at +/-0.630 m for positive carrying 360-deg turn clearance and resolve to room zones.
                Assert.IsTrue(graph.TryGetNode("F1_West", out RemanenciaFaunaRouteNode f1West));
                Assert.IsTrue(graph.TryGetNode("F1_East", out RemanenciaFaunaRouteNode f1East));
                Assert.AreEqual(anchors.FemalePassageF1.position.x - RemanenciaFaunaRouteGraph.FemaleBreachStagingOffset, f1West.Position.x, 1e-4f);
                Assert.AreEqual(anchors.FemalePassageF1.position.x + RemanenciaFaunaRouteGraph.FemaleBreachStagingOffset, f1East.Position.x, 1e-4f);
                Assert.AreEqual("Female_SupplyStorage", graph.ResolveZone(f1West.Position)?.Id);
                Assert.AreEqual("Female_LinenWing", graph.ResolveZone(f1East.Position)?.Id);

                // Ground foraging and carrying round-trip through F-P1 must resolve all external targets cleanly.
                Transform linenForaging = femaleBootstrap.ProductionForagingPoints[2];
                Assert.IsNotNull(linenForaging);

                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.FemaleDenSupplyStorage.position,
                    linenForaging.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult denToForaging),
                    $"Den -> LinenForagingPoint failed: {denToForaging.DiagnosticMessage}");
                Assert.IsTrue(HasAnyHeadingLimit(denToForaging.Waypoints, RemanenciaFaunaRouteGraph.FemaleFP1MaxHeadingErrorDeg),
                    "Den -> LinenForagingPoint must enforce FemaleFP1MaxHeadingErrorDeg (5 deg) through F-P1.");

                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    fragment.transform.position,
                    femaleBootstrap.ProductionDenCachePoint.position,
                    RemanenciaCreatureGait.Carry,
                    out RemanenciaRoutePlanResult fragToCache,
                    requireCarryCompatible: true),
                    $"Carry route Fragment -> ProductionDenCachePoint failed: {fragToCache.DiagnosticMessage}");
                Assert.IsTrue(HasAnyHeadingLimit(fragToCache.Waypoints, RemanenciaFaunaRouteGraph.FemaleFP1MaxHeadingErrorDeg),
                    "Carry return through F-P1 must enforce FemaleFP1MaxHeadingErrorDeg (5 deg).");

                // Upper floor Room 201 -> Room 203 must transit F-P2 (6 deg) and F-P3 (5 deg).
                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.FemaleHideoutRoom201.position,
                    anchors.FemaleHideoutRoom203.position,
                    RemanenciaCreatureGait.Run,
                    out RemanenciaRoutePlanResult upperRetreat),
                    $"Upper floor Room201 -> Room203 failed: {upperRetreat.DiagnosticMessage}");
                Assert.IsTrue(HasAnyHeadingLimit(upperRetreat.Waypoints, RemanenciaFaunaRouteGraph.FemaleFP2MaxHeadingErrorDeg),
                    "Upper floor retreat must enforce FemaleFP2MaxHeadingErrorDeg (6 deg) through F-P2.");
                Assert.IsTrue(HasAnyHeadingLimit(upperRetreat.Waypoints, RemanenciaFaunaRouteGraph.FemaleFP3MaxHeadingErrorDeg),
                    "Upper floor retreat must enforce FemaleFP3MaxHeadingErrorDeg (5 deg) through F-P3.");

                // Ground -> upper floor must never be fabricated as a ground route (F-R1 uses ClimbTo).
                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    graph,
                    anchors.FemaleHideoutLinen.position,
                    anchors.FemaleHideoutRoom201.position,
                    RemanenciaCreatureGait.Run,
                    out RemanenciaRoutePlanResult crossFloor));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.FloorElevationMismatch, crossFloor.FailureReason);
            }
            finally
            {
                RestoreEditorSceneSetup(previousSetup);
            }
        }

        [Test]
        public void BehaviorLabRouteGraphs_AreDistinctFromProduction_AndPreserveDirectLabLayouts()
        {
            UnityEditor.SceneManagement.SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            Scene labScene = EditorSceneManager.OpenScene(BehaviorLabScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(labScene.IsValid());
                var harness = UnityEngine.Object.FindFirstObjectByType<RemanenciaCreatureBehaviorLabHarness>(FindObjectsInactive.Include);
                Assert.IsNotNull(harness);
                Transform anchorsRoot = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName)?.transform;
                Assert.IsNotNull(anchorsRoot, "BehaviorLab_HabitatAnchors missing in BehaviorLab scene.");

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(anchorsRoot),
                    $"BehaviorLab habitat anchors incomplete: {string.Join("; ", anchors.ValidationErrors)}");

                RemanenciaFaunaRouteGraph labMale = RemanenciaFaunaRouteGraph.CreateBehaviorLabMaleGraph(anchors);
                RemanenciaFaunaRouteGraph labFemale = RemanenciaFaunaRouteGraph.CreateBehaviorLabFemaleGraph(anchors);
                Assert.IsNotNull(labMale);
                Assert.IsNotNull(labFemale);
                Assert.AreEqual("BehaviorLab_Male", labMale.GraphName);
                Assert.AreEqual("BehaviorLab_Female", labFemale.GraphName);

                // In BehaviorLab, Male Den and Territory share the same open south zone with no Production detours.
                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    labMale,
                    anchors.MaleDenUnfinishedBay.position,
                    anchors.MaleTerritoryUnfinishedBay.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult labMaleRoute),
                    $"BehaviorLab Male Den -> Territory failed: {labMaleRoute.DiagnosticMessage}");
                Assert.AreEqual(1, labMaleRoute.Waypoints.Count,
                    "BehaviorLab Male Den -> Territory must remain a direct single-leg route without Production wall detours.");

                // BehaviorLab Female still stages through F-P1 (5 deg) and upper F-P2 (6 deg) / F-P3 (5 deg).
                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    labFemale,
                    anchors.FemaleDenSupplyStorage.position,
                    anchors.FemaleHideoutLinen.position,
                    RemanenciaCreatureGait.Run,
                    out RemanenciaRoutePlanResult labFemaleF1),
                    $"BehaviorLab Female Den -> Linen failed: {labFemaleF1.DiagnosticMessage}");
                Assert.IsTrue(HasAnyHeadingLimit(labFemaleF1.Waypoints, RemanenciaFaunaRouteGraph.FemaleFP1MaxHeadingErrorDeg));

                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    labFemale,
                    anchors.FemaleHideoutRoom201.position,
                    anchors.FemaleHideoutRoom203.position,
                    RemanenciaCreatureGait.Run,
                    out RemanenciaRoutePlanResult labFemaleUpper),
                    $"BehaviorLab Female Room201 -> Room203 failed: {labFemaleUpper.DiagnosticMessage}");
                Assert.IsTrue(HasAnyHeadingLimit(labFemaleUpper.Waypoints, RemanenciaFaunaRouteGraph.FemaleFP2MaxHeadingErrorDeg));
                Assert.IsTrue(HasAnyHeadingLimit(labFemaleUpper.Waypoints, RemanenciaFaunaRouteGraph.FemaleFP3MaxHeadingErrorDeg));
            }
            finally
            {
                RestoreEditorSceneSetup(previousSetup);
            }
        }

        private static void RestoreEditorSceneSetup(UnityEditor.SceneManagement.SceneSetup[] previousSetup)
        {
            if (previousSetup != null && previousSetup.Length > 0)
            {
                EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
            }
            else
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static bool HasAnyHeadingLimit(IReadOnlyList<RemanenciaCreatureWaypoint> waypoints, float expectedMaxDeg)
        {
            if (waypoints == null) return false;
            for (int i = 0; i < waypoints.Count; i++)
            {
                if (waypoints[i].maxHeadingErrorDeg > 0f && Mathf.Abs(waypoints[i].maxHeadingErrorDeg - expectedMaxDeg) <= 0.05f)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
