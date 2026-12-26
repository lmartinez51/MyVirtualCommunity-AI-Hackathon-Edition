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

            var crossing = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 98.0, "2026-11-04T19:01:38.000Z");
            Assert.AreEqual("cross_gardenias_to_west", crossing.presencePhase);

            var westWalk = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 120.0, "2026-11-04T19:02:00.000Z");
            Assert.AreEqual("southbound_west_walk", westWalk.presencePhase);

            var azuShout = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 172.0, "2026-11-04T19:02:52.000Z");
            Assert.AreEqual("azucenas_corner_shout", azuShout.presencePhase);
            Assert.IsTrue(azuShout.isShouting);

            var southExit = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 190.0, "2026-11-04T19:03:10.000Z");
            Assert.AreEqual("south_exit_walk", southExit.presencePhase);

            var after = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + 260.0, "2026-11-04T19:04:20.000Z");
            Assert.AreEqual("off_stage", after.presencePhase);

            // 4. Verify 30-peso purchase decrements pole stock visually
            int beforeStock = ctrl.CottonCandiesRemaining;
            Assert.AreEqual(ElYuriPeripheralController.MaxPoleStock, beforeStock);
            Assert.IsTrue(ctrl.NotifyLocalCottonCandyPurchased());
            Assert.AreEqual(beforeStock - 1, ctrl.CottonCandiesRemaining);
            Assert.AreEqual(1, ctrl.CottonCandiesBoughtByPlayer);

            Object.DestroyImmediate(ctrl.gameObject);
        }
    }
}
#endif
