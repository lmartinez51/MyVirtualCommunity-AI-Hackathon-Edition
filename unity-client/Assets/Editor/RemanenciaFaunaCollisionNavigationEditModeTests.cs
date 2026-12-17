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
            Assert.AreEqual(-0.090f, female.carryCargoLocalOffset.x, 1e-4f);
            Assert.AreEqual(0.261f, female.carryCargoLocalOffset.y, 1e-4f);
            Assert.AreEqual(-0.309f, female.carryCargoLocalOffset.z, 1e-4f);
            Assert.AreEqual(0.180f, female.carryCargoRadius, 1e-4f);

            // Current-version female profiles with an invalid cargo radius must repair to the
            // measured full-cycle envelope, not the retired pre-G.3C cargo sphere.
            RemanenciaCreatureMovementProfile invalidCurrentFemaleCargo = female.Clone();
            invalidCurrentFemaleCargo.carryCargoLocalOffset = Vector3.zero;
            invalidCurrentFemaleCargo.carryCargoRadius = 0f;
            invalidCurrentFemaleCargo.EnsureValidCollisionDefaults(isFemaleVariant: true);
            Assert.AreEqual(new Vector3(-0.090f, 0.261f, -0.309f), invalidCurrentFemaleCargo.carryCargoLocalOffset);
            Assert.AreEqual(0.180f, invalidCurrentFemaleCargo.carryCargoRadius, 1e-4f);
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
            Assert.IsFalse(legacyFemalePrefab.useCargoCollisionSphereWhenCarrying, "Precondition: legacy cargo migration flag field initializer is disabled.");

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
            Assert.AreEqual(0.180f, legacyFemalePrefab.carryCargoRadius, 1e-4f);
            Assert.AreEqual(-0.090f, legacyFemalePrefab.carryCargoLocalOffset.x, 1e-4f);
            Assert.AreEqual(0.261f, legacyFemalePrefab.carryCargoLocalOffset.y, 1e-4f);
            Assert.AreEqual(-0.309f, legacyFemalePrefab.carryCargoLocalOffset.z, 1e-4f);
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

            // Facing +X (snoutDir = (1, 0, 0)): capsule poles remain aligned to +X/-X; the calibrated cargo center preserves its root-local lateral and vertical offsets.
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
            Assert.AreEqual(rootPos.x + 0.309f, cargoEast.x, 1e-4f);
            Assert.AreEqual(rootPos.y + 0.261f, cargoEast.y, 1e-4f);
            Assert.AreEqual(rootPos.z - 0.090f, cargoEast.z, 1e-4f);

            // Facing -Z (local forward = -Z snout): preserve the same calibrated local offsets in world space.
            Vector3 cargoSouth = RemanenciaCreatureLocomotionMotor.ComputeCargoSphereWorld(rootPos, Vector3.back, female);
            Assert.AreEqual(rootPos.x - 0.090f, cargoSouth.x, 1e-4f);
            Assert.AreEqual(rootPos.y + 0.261f, cargoSouth.y, 1e-4f);
            Assert.AreEqual(rootPos.z - 0.309f, cargoSouth.z, 1e-4f);
        }

        [Test]
        public void GroundNavigation_UsesBodyCapsuleOnlyWhileCarrying_AndStillRejectsBodyBlockers()
        {
            UnityEditor.SceneManagement.SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject cargoOnlyBlocker = null;
            GameObject bodyBlocker = null;
            try
            {
                Vector3 rootPos = Vector3.zero;
                RemanenciaCreatureLocomotionMotor motor = CreatePhysXValidationMotor(
                    "PhysXCarryBodyAuthority_Motor",
                    rootPos,
                    Vector3.right,
                    isFemale: true);
                motor.IsCarryGaitEnforced = true;

                RemanenciaCreatureMovementProfile profile = motor.Profile;
                Vector3 cargoCenter = RemanenciaCreatureLocomotionMotor.ComputeCargoSphereWorld(
                    rootPos,
                    Vector3.right,
                    profile);
                RemanenciaCreatureLocomotionMotor.ComputeBodyCapsuleWorld(
                    rootPos,
                    Vector3.right,
                    profile,
                    out Vector3 frontPole,
                    out Vector3 rearPole);

                cargoOnlyBlocker = new GameObject("CargoOnlyBlocker");
                cargoOnlyBlocker.transform.position = cargoCenter + new Vector3(0f, 0f, -0.15f);
                SphereCollider cargoCollider = cargoOnlyBlocker.AddComponent<SphereCollider>();
                cargoCollider.radius = 0.005f;
                Physics.SyncTransforms();

                Vector3 bodyAxis = frontPole - rearPole;
                float bodyAxisT = Mathf.Clamp01(Vector3.Dot(cargoOnlyBlocker.transform.position - rearPole, bodyAxis) / bodyAxis.sqrMagnitude);
                Vector3 nearestBodyAxisPoint = rearPole + bodyAxis * bodyAxisT;
                Assert.Less(Vector3.Distance(cargoOnlyBlocker.transform.position, cargoCenter) + cargoCollider.radius, profile.carryCargoRadius,
                    "The test blocker must lie inside the calibrated cargo envelope.");
                Assert.Greater(Vector3.Distance(cargoOnlyBlocker.transform.position, nearestBodyAxisPoint), profile.capsuleRadius + cargoCollider.radius,
                    "The test blocker must remain outside the body capsule at the starting pose.");

                Vector3 closestRootPos = rootPos + Vector3.right * (cargoOnlyBlocker.transform.position.x - frontPole.x);
                RemanenciaCreatureLocomotionMotor.ComputeBodyCapsuleWorld(
                    closestRootPos,
                    Vector3.right,
                    profile,
                    out Vector3 closestFrontPole,
                    out Vector3 closestRearPole);
                Vector3 closestAxis = closestFrontPole - closestRearPole;
                float closestAxisT = Mathf.Clamp01(Vector3.Dot(cargoOnlyBlocker.transform.position - closestRearPole, closestAxis) / closestAxis.sqrMagnitude);
                Vector3 closestAxisPoint = closestRearPole + closestAxis * closestAxisT;
                Assert.Greater(Vector3.Distance(cargoOnlyBlocker.transform.position, closestAxisPoint), profile.capsuleRadius + cargoCollider.radius,
                    "The test blocker must remain outside the body capsule at the closest point along the tested route.");

                bool cargoOnlyOverlap = motor.HasBlockingOverlapAtPose(rootPos, Vector3.right, out Collider cargoReportedBlocker, out _);
                Assert.IsFalse(cargoOnlyOverlap,
                    $"A cargo-only overlap must not block live ground movement (reported {cargoReportedBlocker}).");
                bool cargoOnlySegmentValid = motor.ValidateGroundSegment(
                    rootPos,
                    rootPos + Vector3.right * 0.5f,
                    Vector3.right,
                    0f,
                    true,
                    false,
                    out RemanenciaGroundTraversalCheckResult cargoSegmentResult);
                Assert.IsTrue(cargoOnlySegmentValid,
                    $"Legacy includeCargoSphere=true must not make a body-clear ground segment fail: {cargoSegmentResult.BlockingCollider}.");

                Object.DestroyImmediate(cargoOnlyBlocker);
                cargoOnlyBlocker = null;
                Physics.SyncTransforms();

                bodyBlocker = new GameObject("BodyCapsuleBlocker");
                bodyBlocker.transform.position = frontPole;
                SphereCollider bodyCollider = bodyBlocker.AddComponent<SphereCollider>();
                bodyCollider.radius = 0.01f;
                Physics.SyncTransforms();

                Assert.IsTrue(motor.HasBlockingOverlapAtPose(rootPos, Vector3.right, out Collider reportedBodyBlocker, out _));
                Assert.AreSame(bodyCollider, reportedBodyBlocker,
                    "Body-capsule collisions must remain authoritative while carrying.");
                Assert.IsFalse(motor.ValidateGroundSegment(
                    rootPos,
                    rootPos,
                    Vector3.right,
                    0f,
                    true,
                    false,
                    out RemanenciaGroundTraversalCheckResult bodySegmentResult));
                Assert.AreSame(bodyCollider, bodySegmentResult.BlockingCollider);
            }
            finally
            {
                if (cargoOnlyBlocker != null) Object.DestroyImmediate(cargoOnlyBlocker);
                if (bodyBlocker != null) Object.DestroyImmediate(bodyBlocker);
                RestoreEditorSceneSetup(previousSetup);
            }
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

        [Test]
        public void RoutePlanner_PhysXValidation_RejectsBlockedDirectStartEdgeAndFinalConnectors()
        {
            UnityEditor.SceneManagement.SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                RemanenciaCreatureLocomotionMotor motor = CreatePhysXValidationMotor(
                    "PhysXRouteTest_Motor",
                    new Vector3(-2.0f, 0f, 0f),
                    Vector3.right);

                // 1. Same-zone direct route rejected when blocked.
                var sameZoneGraph = new RemanenciaFaunaRouteGraph("Test_SameZone", RemanenciaFaunaVariantKind.Male);
                sameZoneGraph.AddZone("Zone_Open", -4.0f, 4.0f, -3.0f, 3.0f, 0f);
                sameZoneGraph.AddNode("Open_Start", "Zone_Open", new Vector3(-2.0f, 0f, 0f));

                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    sameZoneGraph,
                    new Vector3(-2.0f, 0f, 0f),
                    new Vector3(2.0f, 0f, 0f),
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult clearDirect,
                    collisionValidator: motor),
                    $"Clear same-zone route must succeed: {clearDirect.DiagnosticMessage}");
                Assert.AreEqual(1, clearDirect.Waypoints.Count);
                Assert.AreEqual(4.0f, clearDirect.TotalCost, 0.01f);

                GameObject directWall = CreateStaticBlockerBox("Wall_Direct", new Vector3(0f, 0.5f, 0f), new Vector3(0.30f, 1.0f, 2.0f));
                Collider directWallCol = directWall.GetComponent<Collider>();
                Physics.SyncTransforms();

                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    sameZoneGraph,
                    new Vector3(-2.0f, 0f, 0f),
                    new Vector3(2.0f, 0f, 0f),
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult blockedDirect,
                    collisionValidator: motor));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.PhysicallyBlocked, blockedDirect.FailureReason);
                Assert.AreSame(directWallCol, blockedDirect.BlockingCollider);
                UnityEngine.Object.DestroyImmediate(directWall);
                Physics.SyncTransforms();

                // 2-4. Multi-zone graph testing start connector, graph edge, and final connector.
                var linearGraph = new RemanenciaFaunaRouteGraph("Test_Linear", RemanenciaFaunaVariantKind.Male);
                linearGraph.AddZone("Zone_Start", -4.0f, 1.0f, -2.0f, 2.0f, 0f);
                linearGraph.AddZone("Zone_Target", 3.0f, 7.0f, -2.0f, 2.0f, 0f);
                linearGraph.AddNode("N_Start", "Zone_Start", new Vector3(0f, 0f, 0f));
                linearGraph.AddNode("N_Target", "Zone_Target", new Vector3(4.0f, 0f, 0f));
                linearGraph.AddBidirectionalEdge("N_Start", "N_Target");

                Vector3 startPos = new Vector3(-2.0f, 0f, 0f);
                Vector3 targetPos = new Vector3(6.0f, 0f, 0f);

                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    linearGraph,
                    startPos,
                    targetPos,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult clearLinear,
                    collisionValidator: motor),
                    $"Clear multi-zone route must succeed: {clearLinear.DiagnosticMessage}");
                Assert.AreEqual(8.0f, clearLinear.TotalCost, 0.01f);

                // 2. Start connector blocked (-2 -> 0).
                GameObject startWall = CreateStaticBlockerBox("Wall_StartConnector", new Vector3(-1.0f, 0.5f, 0f), new Vector3(0.30f, 1.0f, 2.0f));
                Collider startWallCol = startWall.GetComponent<Collider>();
                Physics.SyncTransforms();

                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    linearGraph,
                    startPos,
                    targetPos,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult blockedStart,
                    collisionValidator: motor));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.PhysicallyBlocked, blockedStart.FailureReason);
                Assert.AreSame(startWallCol, blockedStart.BlockingCollider);
                UnityEngine.Object.DestroyImmediate(startWall);
                Physics.SyncTransforms();

                // 3. Graph edge blocked (0 -> 4).
                GameObject edgeWall = CreateStaticBlockerBox("Wall_GraphEdge", new Vector3(2.0f, 0.5f, 0f), new Vector3(0.30f, 1.0f, 2.0f));
                Collider edgeWallCol = edgeWall.GetComponent<Collider>();
                Physics.SyncTransforms();

                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    linearGraph,
                    startPos,
                    targetPos,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult blockedEdge,
                    collisionValidator: motor));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.PhysicallyBlocked, blockedEdge.FailureReason);
                Assert.AreSame(edgeWallCol, blockedEdge.BlockingCollider);
                UnityEngine.Object.DestroyImmediate(edgeWall);
                Physics.SyncTransforms();

                // 4. Final connector blocked (4 -> 6).
                GameObject finalWall = CreateStaticBlockerBox("Wall_FinalConnector", new Vector3(5.0f, 0.5f, 0f), new Vector3(0.30f, 1.0f, 2.0f));
                Collider finalWallCol = finalWall.GetComponent<Collider>();
                Physics.SyncTransforms();

                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    linearGraph,
                    startPos,
                    targetPos,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult blockedFinal,
                    collisionValidator: motor));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.PhysicallyBlocked, blockedFinal.FailureReason);
                Assert.AreSame(finalWallCol, blockedFinal.BlockingCollider);

                // Verify motor state remained completely untouched by all non-mutating validation calls.
                Assert.AreEqual(0, motor.MovementRequestId);
                Assert.AreEqual(RemanenciaLocomotionOutcome.None, motor.MovementOutcome);
                Assert.IsFalse(motor.IsMoving);
                Assert.LessOrEqual(Vector3.Distance(new Vector3(-2.0f, 0f, 0f), motor.transform.position), 0.0001f);
            }
            finally
            {
                RestoreEditorSceneSetup(previousSetup);
            }
        }

        [Test]
        public void RoutePlanner_PhysXValidation_SelectsClearAlternative_FailsWhenAllBlocked_AndTieBreaksDeterministically()
        {
            UnityEditor.SceneManagement.SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                Vector3 startPos = new Vector3(0f, 0f, 0f);
                Vector3 goalPos = new Vector3(6.0f, 0f, 0f);
                RemanenciaCreatureLocomotionMotor motor = CreatePhysXValidationMotor(
                    "PhysXDiamond_Motor",
                    startPos,
                    Vector3.right);

                // Asymmetric diamond: ShortMid (3, 0, +0.6) is shorter than AltMid (3, 0, -2.5).
                var diamondGraph = new RemanenciaFaunaRouteGraph("Test_AsymmetricDiamond", RemanenciaFaunaVariantKind.Male);
                diamondGraph.AddZone("Z_Start", -1.0f, 1.0f, -1.0f, 1.0f, 0f);
                diamondGraph.AddZone("Z_Short", 2.0f, 4.0f, -0.5f, 1.5f, 0f);
                diamondGraph.AddZone("Z_Alt", 2.0f, 4.0f, -3.5f, -1.5f, 0f);
                diamondGraph.AddZone("Z_Goal", 5.0f, 7.0f, -1.0f, 1.0f, 0f);

                diamondGraph.AddNode("N_Start", "Z_Start", startPos);
                diamondGraph.AddNode("N_Short", "Z_Short", new Vector3(3.0f, 0f, 0.6f));
                diamondGraph.AddNode("N_Alt", "Z_Alt", new Vector3(3.0f, 0f, -2.5f));
                diamondGraph.AddNode("N_Goal", "Z_Goal", goalPos);

                diamondGraph.AddBidirectionalEdge("N_Start", "N_Short");
                diamondGraph.AddBidirectionalEdge("N_Short", "N_Goal");
                diamondGraph.AddBidirectionalEdge("N_Start", "N_Alt");
                diamondGraph.AddBidirectionalEdge("N_Alt", "N_Goal");

                // Unblocked: picks shorter N_Short route.
                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    diamondGraph,
                    startPos,
                    goalPos,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult unblockedPlan,
                    collisionValidator: motor));
                Assert.IsTrue(HasWaypointNear(unblockedPlan.Waypoints, new Vector3(3.0f, 0f, 0.6f), 0.10f),
                    "Unblocked diamond graph must pick the shorter N_Short branch.");

                // 5. Block shorter branch -> planner must select clear alternative N_Alt.
                GameObject shortWall = CreateStaticBlockerBox("Wall_ShortBranch", new Vector3(1.5f, 0.5f, 0.30f), new Vector3(0.30f, 1.0f, 1.2f));
                Physics.SyncTransforms();

                Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    diamondGraph,
                    startPos,
                    goalPos,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult altPlan,
                    collisionValidator: motor),
                    $"Planner must select clear alternative branch when shorter branch is blocked: {altPlan.DiagnosticMessage}");
                Assert.IsTrue(HasWaypointNear(altPlan.Waypoints, new Vector3(3.0f, 0f, -2.5f), 0.10f),
                    "Alternative route must pass through N_Alt.");
                Assert.IsFalse(HasWaypointNear(altPlan.Waypoints, new Vector3(3.0f, 0f, 0.6f), 0.10f),
                    "Blocked N_Short branch must be excluded.");
                Assert.Greater(altPlan.TotalCost, unblockedPlan.TotalCost);
                Assert.IsTrue(motor.ValidateGroundRoute(
                    startPos,
                    motor.CurrentSnoutDirXZ,
                    altPlan.Waypoints,
                    includeCargoSphere: false,
                    ignoreDynamicBlockers: true,
                    out _),
                    "Selected alternative route must pass full ValidateGroundRoute verification.");

                // 6. Block alternative branch as well -> no route returned (PhysicallyBlocked).
                GameObject altWall = CreateStaticBlockerBox("Wall_AltBranch", new Vector3(1.5f, 0.5f, -1.25f), new Vector3(0.30f, 1.0f, 1.4f));
                Physics.SyncTransforms();

                Assert.IsFalse(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    diamondGraph,
                    startPos,
                    goalPos,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult allBlockedPlan,
                    collisionValidator: motor));
                Assert.AreEqual(RemanenciaRoutePlanFailureReason.PhysicallyBlocked, allBlockedPlan.FailureReason);
                Assert.IsNull(allBlockedPlan.Waypoints);
                Assert.IsNotNull(allBlockedPlan.BlockingCollider);

                UnityEngine.Object.DestroyImmediate(shortWall);
                UnityEngine.Object.DestroyImmediate(altWall);
                Physics.SyncTransforms();

                // 7. Equal-cost symmetric routes -> deterministic tie-break selects lower node-order branch every time.
                var equalGraph = new RemanenciaFaunaRouteGraph("Test_SymmetricEqualCost", RemanenciaFaunaVariantKind.Male);
                equalGraph.AddZone("Z_Start", -1.0f, 1.0f, -1.0f, 1.0f, 0f);
                equalGraph.AddZone("Z_Upper", 2.0f, 4.0f, 1.0f, 3.0f, 0f);
                equalGraph.AddZone("Z_Lower", 2.0f, 4.0f, -3.0f, -1.0f, 0f);
                equalGraph.AddZone("Z_Goal", 5.0f, 7.0f, -1.0f, 1.0f, 0f);

                equalGraph.AddNode("N_Start", "Z_Start", startPos);
                equalGraph.AddNode("N_UpperFirst", "Z_Upper", new Vector3(3.0f, 0f, 2.0f));
                equalGraph.AddNode("N_LowerSecond", "Z_Lower", new Vector3(3.0f, 0f, -2.0f));
                equalGraph.AddNode("N_Goal", "Z_Goal", goalPos);

                equalGraph.AddBidirectionalEdge("N_Start", "N_UpperFirst");
                equalGraph.AddBidirectionalEdge("N_UpperFirst", "N_Goal");
                equalGraph.AddBidirectionalEdge("N_Start", "N_LowerSecond");
                equalGraph.AddBidirectionalEdge("N_LowerSecond", "N_Goal");

                for (int run = 0; run < 3; run++)
                {
                    Assert.IsTrue(RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                        equalGraph,
                        startPos,
                        goalPos,
                        RemanenciaCreatureGait.Walk,
                        out RemanenciaRoutePlanResult tiePlan,
                        collisionValidator: motor));
                    Assert.IsTrue(HasWaypointNear(tiePlan.Waypoints, new Vector3(3.0f, 0f, 2.0f), 0.10f),
                        "Equal-cost tie-break must deterministically select N_UpperFirst (lower graph node order).");
                    Assert.IsFalse(HasWaypointNear(tiePlan.Waypoints, new Vector3(3.0f, 0f, -2.0f), 0.10f));
                }
            }
            finally
            {
                RestoreEditorSceneSetup(previousSetup);
            }
        }

        private static RemanenciaCreatureLocomotionMotor CreatePhysXValidationMotor(
            string name,
            Vector3 position,
            Vector3 snoutDirXZ,
            bool isFemale = false)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            Vector3 flat = new Vector3(snoutDirXZ.x, 0f, snoutDirXZ.z);
            if (flat.sqrMagnitude < 1e-6f) flat = Vector3.back;
            go.transform.rotation = Quaternion.LookRotation(-flat.normalized, Vector3.up);
            go.AddComponent<RemanenciaCreatureAnimationDriver>();
            var motor = go.AddComponent<RemanenciaCreatureLocomotionMotor>();
            motor.ConfigureProfile(isFemale
                ? RemanenciaCreatureMovementProfile.CreateFemaleDefault()
                : RemanenciaCreatureMovementProfile.CreateMaleDefault());
            return motor;
        }

        private static GameObject CreateStaticBlockerBox(string name, Vector3 center, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.layer = 0;
            box.transform.position = center;
            box.transform.localScale = size;
            return box;
        }

        private static bool HasWaypointNear(IReadOnlyList<RemanenciaCreatureWaypoint> waypoints, Vector3 target, float tolerance)
        {
            if (waypoints == null) return false;
            for (int i = 0; i < waypoints.Count; i++)
            {
                if (Vector2.Distance(
                        new Vector2(waypoints[i].position.x, waypoints[i].position.z),
                        new Vector2(target.x, target.z)) <= tolerance)
                {
                    return true;
                }
            }
            return false;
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
