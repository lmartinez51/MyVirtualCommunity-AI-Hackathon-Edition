#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.PlayMode.Tests
{
    public class ElYuriPlayModeTests
    {
        private static Vector3[] ReadRouteWaypoints(string fieldName)
        {
            FieldInfo field = typeof(ElYuriPeripheralController).GetField(
                fieldName, BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field, $"Expected ElYuriPeripheralController.{fieldName} route array.");
            var pts = field.GetValue(null) as Vector3[];
            Assert.IsNotNull(pts, $"Expected non-null Vector3[] for {fieldName}.");
            Assert.GreaterOrEqual(pts.Length, 2, $"Route {fieldName} must contain at least 2 waypoints.");
            return pts;
        }

        private static double PolylineLength(Vector3[] waypoints)
        {
            double total = 0.0;
            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                total += Vector3.Distance(waypoints[i], waypoints[i + 1]);
            }
            return total;
        }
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

            // 3. Verify all 7 deterministic noon phases using durations derived from route length & speed
            Vector3[] eastNorth = ReadRouteWaypoints("EastNorthWaypoints");
            Vector3[] gardeniasCross = ReadRouteWaypoints("GardeniasCrossWaypoints");
            Vector3[] westSouth = ReadRouteWaypoints("WestSouthWaypoints");
            Vector3[] southExit = ReadRouteWaypoints("SouthExitWaypoints");

            double eastDur = PolylineLength(eastNorth) / ElYuriPeripheralController.WalkSpeedMps;
            double crossDur = PolylineLength(gardeniasCross) / ElYuriPeripheralController.WalkSpeedMps;
            double westDur = PolylineLength(westSouth) / ElYuriPeripheralController.WalkSpeedMps;
            double exitDur = PolylineLength(southExit) / ElYuriPeripheralController.WalkSpeedMps;
            double shoutDur = ElYuriPeripheralController.CornerShoutDurationSeconds;

            double t1 = eastDur;
            double t2 = t1 + shoutDur;
            double t3 = t2 + crossDur;
            double t4 = t3 + westDur;
            double t5 = t4 + shoutDur;
            double t6 = t5 + exitDur;

            double noon = 12.0 * 3600.0;
            DateTime noonUtc = DateTime.SpecifyKind(new DateTime(2026, 11, 4, 19, 0, 0), DateTimeKind.Utc);
            Assert.AreEqual("off_stage", ctrl.EvaluateLocalFallbackSecondsOfDay(noon - 1.0, noonUtc.AddSeconds(-1.0).ToString("O")).presencePhase);

            double startOffset = eastDur * 0.05;
            var start = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + startOffset, noonUtc.AddSeconds(startOffset).ToString("O"));
            Assert.AreEqual("northbound_east_walk", start.presencePhase);
            Assert.IsTrue(start.isPresentInCorridor);

            double gardShoutOffset = t1 + shoutDur * 0.5;
            var gardShout = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + gardShoutOffset, noonUtc.AddSeconds(gardShoutOffset).ToString("O"));
            Assert.AreEqual("gardenias_corner_shout", gardShout.presencePhase);
            Assert.IsTrue(gardShout.isShouting);
            Assert.AreEqual(ElYuriPeripheralController.ShoutText, gardShout.activeShoutText);
            Vector3 expectedGardCorner = eastNorth[eastNorth.Length - 1];
            Assert.AreEqual(expectedGardCorner.x, gardShout.position.x, 0.01f);
            Assert.AreEqual(expectedGardCorner.z, gardShout.position.z, 0.01f);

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

            double crossOffset = t2 + crossDur * 0.5;
            var crossing = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + crossOffset, noonUtc.AddSeconds(crossOffset).ToString("O"));
            Assert.AreEqual("cross_gardenias_to_west", crossing.presencePhase);
            ctrl.ApplyAuthoritativeState(crossing, forceResync: true, NpcSnapshotAuthority.LocalFallback);
            Assert.IsFalse(ip.isWorldBubbleActive, "InteractionPoint.isWorldBubbleActive must be false while walking.");

            double westOffset = t3 + westDur * 0.5;
            var westWalk = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + westOffset, noonUtc.AddSeconds(westOffset).ToString("O"));
            Assert.AreEqual("southbound_west_walk", westWalk.presencePhase);

            double azuShoutOffset = t4 + shoutDur * 0.5;
            var azuShout = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + azuShoutOffset, noonUtc.AddSeconds(azuShoutOffset).ToString("O"));
            Assert.AreEqual("azucenas_corner_shout", azuShout.presencePhase);
            Assert.IsTrue(azuShout.isShouting);
            Vector3 expectedAzuCorner = westSouth[westSouth.Length - 1];
            Assert.AreEqual(expectedAzuCorner.x, azuShout.position.x, 0.01f);
            Assert.AreEqual(expectedAzuCorner.z, azuShout.position.z, 0.01f);

            double exitOffset = t5 + exitDur * 0.25;
            var southExitState = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + exitOffset, noonUtc.AddSeconds(exitOffset).ToString("O"));
            Assert.AreEqual("south_exit_walk", southExitState.presencePhase);
            Assert.GreaterOrEqual(southExitState.position.x, -5.5f, "South exit must stay on Sidewalk_West_SouthOfAzucenas.");
            Assert.LessOrEqual(southExitState.position.x, -3.0f, "South exit must stay on Sidewalk_West_SouthOfAzucenas.");

            double afterOffset = t6 + 5.0;
            var after = ctrl.EvaluateLocalFallbackSecondsOfDay(noon + afterOffset, noonUtc.AddSeconds(afterOffset).ToString("O"));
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
            UnityEngine.Object.DestroyImmediate(lookTarget);

            UnityEngine.Object.DestroyImmediate(ctrl.gameObject);
        }
    }
}
#endif
