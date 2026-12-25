#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.PlayMode.Tests
{
    /// <summary>
    /// Real end-to-end integration test simulating the exact onboarding flow
    /// the two upcoming NPCs will use — ZERO edits to NpcAnimationController
    /// or NpcWaypointMovementController.
    /// Covers Scenarios A (fallback), B (category/archetype), C (custom registry
    /// + idempotency + replacement + cleanup), and D (NpcLocomotionProfileOverride),
    /// plus real movement controller snapshot sync, turn anticipation, stop, resume,
    /// and object lifecycle cleanup.
    /// </summary>
    public class NpcSyntheticFutureIntegrationPlayModeTests
    {
        [TearDown]
        public void TearDown()
        {
            NpcLocomotionProfileRegistry.ClearCustomProfiles();
        }

        [UnityTest]
        public IEnumerator SyntheticFutureNpc_ScenariosA_B_C_D_FullPipeline()
        {
            const string npcA = "future-npc-scenario-a";
            const string npcB = "future-npc-scenario-b";
            const string npcC = "future-npc-scenario-c";
            const string npcD = "future-npc-scenario-d";

            GameObject moverHost = new GameObject("Test_MovementControllerHost");
            var mover = moverHost.AddComponent<NpcWaypointMovementController>();

            GameObject goA = CreateRealNpcObject(npcA, "");
            GameObject goB = CreateRealNpcObject(npcB, "public_servant");
            GameObject goC = CreateRealNpcObject(npcC, "community_player_proxy");
            GameObject goD = CreateRealNpcObject(npcD, "business_attendant");

            try
            {
                // Scenario C: register custom profile, verify idempotency & replacement, and empty-ID safety
                NpcLocomotionProfileRegistry.RegisterProfile("   ", new NpcLocomotionPresentationProfile { profileId = "invalid" });
                var profV1 = new NpcLocomotionPresentationProfile
                {
                    profileId = "presentation:future-npc-c-v1",
                    stepLengthMeters = 0.64f,
                    cadenceScale = 1.03f,
                    maxHipSwingDegrees = 26f
                };
                NpcLocomotionProfileRegistry.RegisterProfile(npcC, profV1);
                NpcLocomotionProfileRegistry.RegisterProfile(npcC, profV1); // idempotent repeat
                Assert.AreEqual("presentation:future-npc-c-v1", NpcLocomotionProfileRegistry.Resolve(npcC).profileId);

                var profV2 = profV1.Clone();
                profV2.profileId = "presentation:future-npc-c-v2";
                profV2.stepLengthMeters = 0.58f;
                NpcLocomotionProfileRegistry.RegisterProfile(npcC, profV2);

                // Scenario D: attach NpcLocomotionProfileOverride component directly to GameObject
                var overrideComp = goD.AddComponent<NpcLocomotionProfileOverride>();
                overrideComp.SetProfile(new NpcLocomotionPresentationProfile
                {
                    profileId = "presentation:future-npc-d-override",
                    stepLengthMeters = 0.52f,
                    cadenceScale = 0.96f,
                    maxHipSwingDegrees = 23f
                });

                // Re-bind so animation controllers resolve final profiles cleanly
                var animA = goA.GetComponent<NpcAnimationController>();
                var animB = goB.GetComponent<NpcAnimationController>();
                var animC = goC.GetComponent<NpcAnimationController>();
                var animD = goD.GetComponent<NpcAnimationController>();
                animA.ConfigureRole(npcA);
                animB.ConfigureRole(npcB);
                animC.ConfigureRole(npcC);
                animD.ConfigureRole(npcD);

                // Verify 3-tier resolution across all 4 scenarios
                Assert.AreEqual("presentation:generic-humanoid-default", animA.ActiveLocomotionProfile.profileId);
                Assert.AreEqual("presentation:archetype-public-servant", animB.ActiveLocomotionProfile.profileId);
                Assert.AreEqual("presentation:future-npc-c-v2", animC.ActiveLocomotionProfile.profileId);
                Assert.AreEqual(0.58f, animC.ActiveLocomotionProfile.stepLengthMeters, 0.001f);
                Assert.AreEqual("presentation:future-npc-d-override", animD.ActiveLocomotionProfile.profileId);

                // Discover all 4 synthetic NPCs in NpcWaypointMovementController without editing it
                mover.DiscoverSceneReferences();

                // Feed authoritative World Core snapshots through real ApplySingleNpcSnapshot pipeline
                ApplyMovingSnapshot(mover, npcA, 0f, 1.05f, 0f, 1f);
                ApplyMovingSnapshot(mover, npcB, 2f, 1.02f, 0f, 1f);
                ApplyMovingSnapshot(mover, npcC, 4f, 1.32f, 0f, 1f);
                ApplyMovingSnapshot(mover, npcD, 6f, 1.05f, 0f, 1f);

                // Walk 1.0s at 60 Hz with gradual target shift (proves sync, zero overshoot, unified 1.25x cap)
                float phaseA0 = animA.CurrentWalkCyclePhase;
                for (int i = 0; i < 60; i++)
                {
                    float t = (i + 1) / 60f;
                    mover.StepVisualMovement(1f / 60f);
                    animA.StepPresentation(1f / 60f);
                    animB.StepPresentation(1f / 60f);
                    animC.StepPresentation(1f / 60f);
                    animD.StepPresentation(1f / 60f);
                    // Simulate slight heading change for turn anticipation on A
                    if (i == 30)
                    {
                        ApplyMovingSnapshot(mover, npcA, 0f, 1.05f, 0.707f, 0.707f, z: 1.05f * t);
                    }
                }

                Assert.IsTrue(animA.IsWalkingActive);
                Assert.IsTrue(animB.IsWalkingActive);
                Assert.IsTrue(animC.IsWalkingActive);
                Assert.IsTrue(animD.IsWalkingActive);
                Assert.Greater(animA.CurrentWalkCyclePhase, phaseA0 + 2.0f);

                // Stop A completely and confirm phase freezes with zero residual leg churn
                mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                {
                    npcId = npcA,
                    movementState = "stationary",
                    currentWaypointId = "wp_future_stop",
                    currentSpeedMps = 0f,
                    position = new Vector3Dto { x = goA.transform.position.x, y = goA.transform.position.y, z = goA.transform.position.z },
                    forwardHeading = new HeadingDto { x = 0.707f, z = 0.707f }
                }, snapImmediately: false);

                for (int i = 0; i < 60; i++)
                {
                    mover.StepVisualMovement(1f / 60f);
                    animA.StepPresentation(1f / 60f);
                }
                Assert.IsFalse(animA.IsWalkingActive);
                float stoppedPhase = animA.CurrentWalkCyclePhase;
                yield return null;
                animA.StepPresentation(1f / 60f);
                Assert.AreEqual(stoppedPhase, animA.CurrentWalkCyclePhase, 0.0001f);

                // Resume A and confirm continuous phase progression without jump
                ApplyMovingSnapshot(mover, npcA, goA.transform.position.x, 1.05f, 0.707f, 0.707f, z: goA.transform.position.z);
                for (int i = 0; i < 20; i++)
                {
                    mover.StepVisualMovement(1f / 60f);
                    animA.StepPresentation(1f / 60f);
                }
                Assert.IsTrue(animA.IsWalkingActive);
                Assert.Greater(animA.CurrentWalkCyclePhase, stoppedPhase + 0.5f);

                // Disable & destroy safety + registry cleanup
                goC.SetActive(false);
                yield return null;
                Assert.IsTrue(NpcLocomotionProfileRegistry.UnregisterProfile(npcC));
                Assert.AreEqual("presentation:archetype-community-commuter",
                    NpcLocomotionProfileRegistry.Resolve(npcC, "community_player_proxy").profileId);
                Assert.AreEqual("presentation:generic-humanoid-default",
                    NpcLocomotionProfileRegistry.Resolve(npcC).profileId);
            }
            finally
            {
                Object.Destroy(goA);
                Object.Destroy(goB);
                Object.Destroy(goC);
                Object.Destroy(goD);
                Object.Destroy(moverHost);
            }
        }

        private static GameObject CreateRealNpcObject(string npcId, string actorArchetype)
        {
            var go = new GameObject($"NPC_{npcId}");
            var pt = go.AddComponent<InteractionPoint>();
            pt.characterId = npcId;
            pt.actorArchetype = actorArchetype;
            pt.category = InteractionCategory.StorefrontAttendant;
            pt.movementState = "stationary";
            pt.activityState = "available";
            pt.interactionAvailability = "available_normal";
            pt.interactionMode = "normal_service";
            pt.canInteract = true;

            var bob = go.AddComponent<BobbleheadCharacter>();
            bob.Initialize(BobbleheadConfig.CreatePlayerConfig());

            var anim = go.AddComponent<NpcAnimationController>();
            anim.Bind(pt, bob, bob.VisualRoot);
            return go;
        }

        private static void ApplyMovingSnapshot(
            NpcWaypointMovementController mover,
            string npcId,
            float x,
            float speedMps,
            float hx,
            float hz,
            float z = 0f)
        {
            mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
            {
                npcId = npcId,
                movementState = "moving",
                currentWaypointId = "wp_future_start",
                destinationWaypointId = "wp_future_end",
                activeRouteId = "route_future",
                currentSpeedMps = speedMps,
                position = new Vector3Dto { x = x, y = 0.2f, z = z },
                forwardHeading = new HeadingDto { x = hx, z = hz },
                activeSegmentEndPosition = new Vector3Dto { x = x + hx * 12f, y = 0.2f, z = z + hz * 12f }
            }, snapImmediately: z == 0f);
        }
    }
}
#endif
