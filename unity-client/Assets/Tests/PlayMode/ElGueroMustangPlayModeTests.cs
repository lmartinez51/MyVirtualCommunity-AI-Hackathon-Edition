#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Tests.PlayMode
{
    public class ElGueroMustangPlayModeTests
    {
        [UnityTest]
        public IEnumerator ElGueroMustang_FollowsStreetOnlyRoute_HasWheel_AndBlocksInteraction()
        {
            var loadOp = SceneManager.LoadSceneAsync("BorderCorridorScene", LoadSceneMode.Single);
            while (!loadOp.isDone) yield return null;
            yield return null;

            var ctrl = ElGueroMustangRuntimeSpawner.EnsureSpawned(forceEvenOutsideBorderScene: false);
            Assert.IsNotNull(ctrl, "NPC_ElGueroMustang should spawn automatically in BorderCorridorScene.");
            Assert.IsNotNull(ctrl.SteeringWheelRoot, "Classic Ford Mustang steering wheel prop must exist.");
            Assert.IsFalse(ElGueroMustangRuntimeSpawner.EnablePlayerInteraction, "Interaction [E] must remain disabled by default.");

            var ip = ctrl.GetComponent<InteractionPoint>();
            Assert.IsNotNull(ip);
            Assert.IsTrue(ip.interactionTemporarilyDisabled, "InteractionPoint must flag interactionTemporarilyDisabled=true.");

            // Off stage before 10:00 AM
            ctrl.ApplyDeterministicSecondsOfDay(9 * 3600 + 59 * 60 + 50, forceResync: true);
            yield return null;
            Assert.IsFalse(ctrl.IsPresentInCorridor);

            // Sample full 10:00 AM route (every 10 seconds) verifying street-only asphalt Y < 0.08m
            bool sawJuarez = false, sawGardenias = false, sawMariscal = false;
            for (double s = 0; s < 195; s += 10)
            {
                ctrl.ApplyDeterministicSecondsOfDay(10 * 3600 + s, forceResync: true);
                yield return null;
                if (!ctrl.IsPresentInCorridor) continue;

                Assert.LessOrEqual(ctrl.transform.position.y, 0.08f,
                    $"El Güero Mustang must NEVER climb onto sidewalks (phase={ctrl.CurrentPresencePhase}, pos={ctrl.transform.position})");
                Assert.IsFalse(ip.canInteract, "canInteract must stay false while [E] is disabled.");
                Assert.IsFalse(ip.IsSuppressedOutsideServiceHours(), "Nameplate must stay visible while cruising.");

                if (ctrl.CurrentPresencePhase == "juarez_northbound_street")
                {
                    sawJuarez = true;
                    Assert.GreaterOrEqual(ctrl.transform.position.x, -1.65f);
                }
                else if (ctrl.CurrentPresencePhase == "gardenias_left_turn_and_westbound")
                {
                    sawGardenias = true;
                }
                else if (ctrl.CurrentPresencePhase == "mariscal_left_turn_and_southbound")
                {
                    sawMariscal = true;
                }
            }

            Assert.IsTrue(sawJuarez, "Must cruise north on Av. Juárez.");
            Assert.IsTrue(sawGardenias, "Must turn left onto Calle Gardenias.");
            Assert.IsTrue(sawMariscal, "Must turn left onto Calle Ignacio Mariscal.");
        }
    }
}
#endif
