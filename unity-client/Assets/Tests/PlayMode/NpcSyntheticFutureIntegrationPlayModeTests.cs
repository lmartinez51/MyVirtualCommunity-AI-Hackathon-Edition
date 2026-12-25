#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.PlayMode.Tests
{
    /// <summary>
    /// Contract validation consuming a real World Core resolver-generated fixture
    /// (`worldcore_synthetic_npc_snapshots.json`, emitted by
    /// `tests/domain/npc-locomotion-profiles.test.ts`).
    ///
    /// NOTE ON INTEGRATION SCOPE:
    /// This test validates the World Core -> Unity JSON/DTO contract using output from
    /// the real TypeScript `registerNpcLocomotionProfile()` / `resolveNpcLocomotionProfile()`
    /// resolver without live HTTP transport between Node.js and Unity.
    ///
    /// Also verifies the explicit lifecycle contract of:
    /// - `NpcLocomotionProfileRegistry` (GLOBAL definitions persisting across GameObject destruction)
    /// - `NpcLocomotionProfileOverride` (PER-INSTANCE override destroyed with its GameObject)
    /// </summary>
    public class NpcSyntheticFutureIntegrationPlayModeTests
    {
        private const string FixtureRelativePath = "Assets/Tests/PlayMode/worldcore_synthetic_npc_snapshots.json";

        [TearDown]
        public void TearDown()
        {
            NpcLocomotionProfileRegistry.ClearCustomProfiles();
        }

        [UnityTest]
        public IEnumerator SyntheticFutureNpc_WorldCoreFixture_ScenariosA_B_C_D_AndLifecycle()
        {
            Assert.IsTrue(File.Exists(FixtureRelativePath), $"Missing World Core resolver fixture: {FixtureRelativePath}");
            string json = File.ReadAllText(FixtureRelativePath);
            var fixture = JsonUtility.FromJson<NpcRosterMovementResponseDto>(json);
            Assert.IsNotNull(fixture);
            Assert.IsNotNull(fixture.npcsList);
            Assert.AreEqual(4, fixture.npcsList.Length, "Fixture must contain Scenarios A, B, C, D from World Core resolver.");

            var dtoById = new Dictionary<string, NpcMovementSnapshotDto>();
            foreach (var d in fixture.npcsList)
            {
                dtoById[d.npcId] = d;
            }

            const string npcA = "future-npc-scenario-a";
            const string npcB = "future-npc-scenario-b";
            const string npcC = "future-npc-scenario-c";
            const string npcD = "future-npc-scenario-d";

            // Verify exact TS -> C# contractual parity on every fixture DTO
            foreach (var kvp in dtoById)
            {
                float expectedMax = NpcLocomotionRecoveryPolicy.ComputeContractMaxCatchUpSpeed(kvp.Value.currentSpeedMps);
                Assert.AreEqual(
                    expectedMax,
                    kvp.Value.maxCatchUpSpeedMps,
                    0.0001f,
                    $"TS/C# maxCatchUpSpeedMps parity mismatch for {kvp.Key}");
            }

            GameObject moverHost = new GameObject("Test_MovementControllerHost");
            var mover = moverHost.AddComponent<NpcWaypointMovementController>();

            GameObject goA = CreateRealNpcObject(npcA, dtoById[npcA].actorArchetype);
            GameObject goB = CreateRealNpcObject(npcB, dtoById[npcB].actorArchetype);
            GameObject goC = CreateRealNpcObject(npcC, dtoById[npcC].actorArchetype);
            GameObject goD = CreateRealNpcObject(npcD, dtoById[npcD].actorArchetype);
            GameObject goCRespawn = null;
            GameObject goDRespawn = null;

            try
            {
                // Scenario C: register global presentation profile (idempotency, replacement, empty-ID guard)
                NpcLocomotionProfileRegistry.RegisterProfile("   ", new NpcLocomotionPresentationProfile { profileId = "invalid" });
                var profV1 = new NpcLocomotionPresentationProfile
                {
                    profileId = "presentation:future-npc-c-v1",
                    stepLengthMeters = 0.64f,
                    cadenceScale = 1.03f,
                    maxHipSwingDegrees = 26f
                };
                NpcLocomotionProfileRegistry.RegisterProfile(npcC, profV1);
                NpcLocomotionProfileRegistry.RegisterProfile(npcC, profV1); // idempotent
                Assert.AreEqual("presentation:future-npc-c-v1", NpcLocomotionProfileRegistry.Resolve(npcC).profileId);

                var profV2 = profV1.Clone();
                profV2.profileId = "presentation:future-npc-c-v2";
                profV2.stepLengthMeters = 0.58f;
                NpcLocomotionProfileRegistry.RegisterProfile(npcC, profV2);

                // Scenario D: per-instance override component
                var overrideComp = goD.AddComponent<NpcLocomotionProfileOverride>();
                overrideComp.SetProfile(new NpcLocomotionPresentationProfile
                {
                    profileId = "presentation:future-npc-d-override",
                    stepLengthMeters = 0.52f,
                    cadenceScale = 0.96f,
                    maxHipSwingDegrees = 23f
                });

                var animA = goA.GetComponent<NpcAnimationController>();
                var animB = goB.GetComponent<NpcAnimationController>();
                var animC = goC.GetComponent<NpcAnimationController>();
                var animD = goD.GetComponent<NpcAnimationController>();
                animA.ConfigureRole(npcA);
                animB.ConfigureRole(npcB);
                animC.ConfigureRole(npcC);
                animD.ConfigureRole(npcD);

                Assert.AreEqual("presentation:generic-humanoid-default", animA.ActiveLocomotionProfile.profileId);
                Assert.AreEqual("presentation:archetype-public-servant", animB.ActiveLocomotionProfile.profileId);
                Assert.AreEqual("presentation:future-npc-c-v2", animC.ActiveLocomotionProfile.profileId);
                Assert.AreEqual("presentation:future-npc-d-override", animD.ActiveLocomotionProfile.profileId);

                mover.DiscoverSceneReferences();

                // Feed authoritative DTOs parsed directly from World Core resolver fixture
                mover.ApplySingleNpcSnapshot(dtoById[npcA], snapImmediately: true);
                mover.ApplySingleNpcSnapshot(dtoById[npcB], snapImmediately: true);
                mover.ApplySingleNpcSnapshot(dtoById[npcC], snapImmediately: true);
                mover.ApplySingleNpcSnapshot(dtoById[npcD], snapImmediately: true);

                Assert.AreEqual(1.31f, mover.GetTargetAuthoritativeMaxCatchUpSpeed(npcA), 0.0001f);
                Assert.AreEqual(1.28f, mover.GetTargetAuthoritativeMaxCatchUpSpeed(npcB), 0.0001f);
                Assert.AreEqual(1.48f, mover.GetTargetAuthoritativeMaxCatchUpSpeed(npcC), 0.0001f);
                Assert.AreEqual(1.31f, mover.GetTargetAuthoritativeMaxCatchUpSpeed(npcD), 0.0001f);

                // Step 1.0s at 60 Hz and measure real speed & cadence synchronization
                Vector3 startC = goC.transform.position;
                float phaseC0 = animC.CurrentWalkCyclePhase;
                float phaseA0 = animA.CurrentWalkCyclePhase;
                for (int i = 0; i < 60; i++)
                {
                    mover.StepVisualMovement(1f / 60f);
                    animA.StepPresentation(1f / 60f);
                    animB.StepPresentation(1f / 60f);
                    animC.StepPresentation(1f / 60f);
                    animD.StepPresentation(1f / 60f);
                }

                float movedC = Vector2.Distance(
                    new Vector2(startC.x, startC.z),
                    new Vector2(goC.transform.position.x, goC.transform.position.z));
                Assert.AreEqual(dtoById[npcC].currentSpeedMps, movedC, 0.08f,
                    "Measured visual displacement of Scenario C must match World Core resolved speed (1.18 m/s).");

                float expectedCycleRateC = animC.ActiveLocomotionProfile.ComputeCyclePhaseRateRadPerSec(dtoById[npcC].currentSpeedMps);
                Assert.Greater(animC.CurrentWalkCyclePhase - phaseC0, expectedCycleRateC * 0.70f,
                    "Animation phase progression must track World Core profile cadence.");
                Assert.Greater(animA.CurrentWalkCyclePhase - phaseA0, 2.0f);

                // Stop A & verify phase freeze
                var stopA = new NpcMovementSnapshotDto
                {
                    npcId = npcA,
                    movementState = "stationary",
                    currentWaypointId = "wp_future_stop",
                    currentSpeedMps = 0f,
                    maxCatchUpSpeedMps = dtoById[npcA].maxCatchUpSpeedMps,
                    position = new Vector3Dto { x = goA.transform.position.x, y = goA.transform.position.y, z = goA.transform.position.z },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f }
                };
                mover.ApplySingleNpcSnapshot(stopA, snapImmediately: false);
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

                // --- Lifecycle verification ---
                // (a) Destroying GameObject with GLOBAL registry profile MUST preserve global definition
                Object.Destroy(goC);
                // (b) Destroying GameObject with PER-INSTANCE override MUST discard override without affecting global registry
                Object.Destroy(goD);
                yield return null;

                goCRespawn = CreateRealNpcObject(npcC, dtoById[npcC].actorArchetype);
                var animCRespawn = goCRespawn.GetComponent<NpcAnimationController>();
                Assert.AreEqual("presentation:future-npc-c-v2", animCRespawn.ActiveLocomotionProfile.profileId,
                    "Global profile in NpcLocomotionProfileRegistry must persist after destroying an instance GameObject.");

                goDRespawn = CreateRealNpcObject(npcD, dtoById[npcD].actorArchetype);
                var animDRespawn = goDRespawn.GetComponent<NpcAnimationController>();
                Assert.AreEqual("presentation:archetype-business-attendant", animDRespawn.ActiveLocomotionProfile.profileId,
                    "Per-instance NpcLocomotionProfileOverride must be discarded when its GameObject is destroyed.");

                // Explicit global removal returns C to its archetype/generic fallback
                Assert.IsTrue(NpcLocomotionProfileRegistry.UnregisterProfile(npcC));
                Assert.AreEqual("presentation:archetype-community-commuter",
                    NpcLocomotionProfileRegistry.Resolve(npcC, "community_player_proxy").profileId);
                Assert.AreEqual("presentation:generic-humanoid-default",
                    NpcLocomotionProfileRegistry.Resolve(npcC).profileId);
            }
            finally
            {
                if (goA != null) Object.Destroy(goA);
                if (goB != null) Object.Destroy(goB);
                if (goC != null) Object.Destroy(goC);
                if (goD != null) Object.Destroy(goD);
                if (goCRespawn != null) Object.Destroy(goCRespawn);
                if (goDRespawn != null) Object.Destroy(goDRespawn);
                if (moverHost != null) Object.Destroy(moverHost);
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
    }
}
#endif
