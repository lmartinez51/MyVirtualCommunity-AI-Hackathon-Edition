#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.PlayMode.Tests
{
    public class ElYuriPlayModeTests
    {
        [UnityTest]
        public IEnumerator ElYuri_Spawns_RegistersProfile_FollowsNoonRoute_AndSellsCottonCandy()
        {
            var ctrl = ElYuriRuntimeSpawner.EnsureSpawned(forceEvenOutsideBorderScene: true);
            Assert.IsNotNull(ctrl, "ElYuriRuntimeSpawner must create NPC_ElYuri.");
            yield return null;

            // 1. Extensible locomotion profile registered without modifying NpcAnimationController
            var profile = NpcLocomotionProfileRegistry.Resolve(ElYuriRuntimeSpawner.CharacterId, "community_player_proxy");
            Assert.AreEqual("presentation:el-yuri-vendor", profile.profileId);

            // 2. Bobblehead visual identity traits
            Assert.IsNotNull(ctrl.Character);
            Assert.AreEqual(BobbleheadHairType.LongShoulderHair, ctrl.Character.CurrentConfig.hairStyle);
            Assert.AreEqual(BobbleheadFacialHair.ThickMustache, ctrl.Character.CurrentConfig.facialHair);
            Assert.IsNotNull(ctrl.Character.Torso.Find("ElYuri_ShirtPrint"), "White shirt chest print must exist.");
            Assert.IsNotNull(ctrl.Character.Torso.Find("Algodones_Pole_Root"), "Cotton candy pole must exist.");

            // 3. Verify all 7 deterministic noon phases
            double noon = 12.0 * 3600.0;
            Assert.AreEqual("off_stage", ctrl.EvaluateLocalFallbackSecondsOfDay(noon - 1.0, "2026-11-04T18:59:59.000Z").presencePhase);

            var start = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 2.0, "2026-11-04T19:00:02.000Z");
            Assert.AreEqual("northbound_east_walk", start.presencePhase);
            Assert.IsTrue(start.isPresentInCorridor);

            var gardShout = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 82.0, "2026-11-04T19:01:22.000Z");
            Assert.AreEqual("gardenias_corner_shout", gardShout.presencePhase);
            Assert.IsTrue(gardShout.isShouting);
            Assert.AreEqual(ElYuriPeripheralController.ShoutText, gardShout.activeShoutText);

            // Verify world bubble active flag hides floating nameplate cleanly during shout and resets during walk/dialogue
            var ip = ctrl.GetComponent<InteractionPoint>();
            Assert.IsNotNull(ip);
            Assert.AreEqual(NpcBubbleStyle.Speech, ip.dialogueBubbleStyle, "Default NPC dialogue bubble style must be Speech.");

            var dayBurst = NpcComicBubbleRenderer.GetShoutBurstTexture(isNight: false);
            var nightBurst = NpcComicBubbleRenderer.GetShoutBurstTexture(isNight: true);
            Assert.IsNotNull(dayBurst);
            Assert.IsNotNull(nightBurst);
            Assert.AreEqual(NpcComicBubbleRenderer.ShoutTextureWidth, dayBurst.width);
            Assert.AreEqual(NpcComicBubbleRenderer.ShoutTextureHeight, dayBurst.height);
            Assert.Less(dayBurst.GetPixel(0, 0).a, 0.01f, "Shout bubble corners must remain transparent.");
            Assert.Greater(dayBurst.GetPixel(dayBurst.width / 2, dayBurst.height / 2).a, 0.9f, "Shout bubble interior must be opaque.");
            Assert.Greater(nightBurst.GetPixel(nightBurst.width / 2, nightBurst.height / 2).a, 0.9f, "Night shout bubble interior must be opaque.");

            ctrl.ApplyAuthoritativeState(gardShout, forceResync: true, NpcSnapshotAuthority.LocalFallback);
            Assert.IsTrue(ctrl.IsShoutBubbleVisible, "Shout bubble must be visible immediately upon entering shout phase.");
            Assert.IsTrue(ip.isWorldBubbleActive, "InteractionPoint.isWorldBubbleActive must be true while shouting.");

            ctrl.NotifyDialogueState(true);
            Assert.IsFalse(ip.isWorldBubbleActive, "InteractionPoint.isWorldBubbleActive must clear when dialogue opens.");
            ctrl.NotifyDialogueState(false);

            var crossing = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 98.0, "2026-11-04T19:01:38.000Z");
            Assert.AreEqual("cross_gardenias_to_west", crossing.presencePhase);
            ctrl.ApplyAuthoritativeState(crossing, forceResync: true, NpcSnapshotAuthority.LocalFallback);
            Assert.IsFalse(ip.isWorldBubbleActive, "InteractionPoint.isWorldBubbleActive must be false while walking.");

            var westWalk = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 120.0, "2026-11-04T19:02:00.000Z");
            Assert.AreEqual("southbound_west_walk", westWalk.presencePhase);

            var azuShout = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 178.0, "2026-11-04T19:02:58.000Z");
            Assert.AreEqual("azucenas_corner_shout", azuShout.presencePhase);
            Assert.IsTrue(azuShout.isShouting);
            Assert.AreEqual(-4.2f, azuShout.position.x, 0.01f);
            Assert.AreEqual(-38.8f, azuShout.position.z, 0.01f);

            var southExit = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 195.0, "2026-11-04T19:03:15.000Z");
            Assert.AreEqual("south_exit_walk", southExit.presencePhase);
            Assert.GreaterOrEqual(southExit.position.x, -5.5f, "South exit must stay on Sidewalk_West_SouthOfAzucenas.");
            Assert.LessOrEqual(southExit.position.x, -3.0f, "South exit must stay on Sidewalk_West_SouthOfAzucenas.");

            var after = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 260.0, "2026-11-04T19:04:20.000Z");
            Assert.AreEqual("off_stage", after.presencePhase);

            // 4. Verify 30-peso purchase decrements pole stock visually
            int beforeStock = ctrl.CottonCandiesRemaining;
            Assert.AreEqual(ElYuriPeripheralController.MaxPoleStock, beforeStock);
            Assert.IsTrue(ctrl.NotifyLocalCottonCandyPurchased());
            Assert.AreEqual(beforeStock - 1, ctrl.CottonCandiesRemaining);
            Assert.AreEqual(1, ctrl.CottonCandiesBoughtByPlayer);

            // 5. Verify 360° dialogue turning & head look-at when player initiates chat from behind/side
            ctrl.ApplyAuthoritativeState(gardShout, forceResync: true, NpcSnapshotAuthority.LocalFallback);
            ctrl.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            var lookTarget = new GameObject("TestPlayerLookTarget");
            lookTarget.transform.position = ctrl.transform.position + new Vector3(-2.0f, 1.6f, -2.0f);
            ctrl.DebugLookTargetOverride = lookTarget.transform;
            ctrl.NotifyDialogueState(true);
            for (int i = 0; i < 45; i++) yield return null;
            Vector3 expectedDirXZ = new Vector3(-2.0f, 0f, -2.0f).normalized;
            Assert.Greater(
                Vector3.Dot(ctrl.transform.forward, expectedDirXZ),
                0.85f,
                $"El Yuri must turn to face player during dialogue from any angle. forward={ctrl.transform.forward}, expected={expectedDirXZ}");
            ctrl.NotifyDialogueState(false);
            ctrl.DebugLookTargetOverride = null;
            Object.DestroyImmediate(lookTarget);

            Object.DestroyImmediate(ctrl.gameObject);
        }
    }
}
#endif
