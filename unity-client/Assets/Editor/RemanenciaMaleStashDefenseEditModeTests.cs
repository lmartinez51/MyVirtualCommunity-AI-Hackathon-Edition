using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEngine;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class RemanenciaMaleStashDefenseEditModeTests
    {
        [Test]
        public void LocalizedStashDefense_ConfigAndLeashValidation_WorksWithoutEnablingTerritorialMode()
        {
            var maleGo = new GameObject("TestMale_StashDefense");
            var anchorGo = new GameObject("Remanencia_Fauna_MaleStashAnchor");
            var playerGo = new GameObject("TestPlayer_Root");
            try
            {
                anchorGo.transform.position = new Vector3(-26.15f, -50.00f, 14.35f);
                maleGo.AddComponent<RemanenciaCreatureLocomotionMotor>();
                var sensor = maleGo.AddComponent<RemanenciaCreaturePerceptionSensor>();
                var male = maleGo.AddComponent<RemanenciaMaleTerritorialBehavior>();

                // Missing anchor disables cleanly
                male.ConfigureLocalizedStashDefense(null, enable: true);
                Assert.IsFalse(male.IsLocalizedStashDefenseEnabled);
                Assert.IsFalse(male.IsTerritorialModeEnabled);

                // Valid anchor enables localized stash defense while keeping territorialModeEnabled == false
                male.ConfigureLocalizedStashDefense(anchorGo.transform, enable: true);
                Assert.IsTrue(male.IsLocalizedStashDefenseEnabled);
                Assert.IsFalse(male.IsTerritorialModeEnabled);
                Assert.AreEqual(anchorGo.transform, male.StashAnchor);

                // Leash checks measured from stash anchor
                Assert.IsTrue(male.IsInsideStashLeash(anchorGo.transform.position + new Vector3(2.0f, 0f, 0f)));
                Assert.IsFalse(male.IsInsideStashLeash(anchorGo.transform.position + new Vector3(5.0f, 0f, 0f)));

                // ResolvedObserverRoot exposed on sensor
                sensor.SetObserverTarget(playerGo.transform, playerGo.transform);
                Assert.AreEqual(playerGo.transform, sensor.ResolvedObserverRoot);

                // Without perception flag, intrusion is false even if positioned inside radius
                playerGo.transform.position = anchorGo.transform.position + new Vector3(1.0f, 0f, 0f);
                Assert.IsFalse(male.IsPlayerIntrudingStash());
            }
            finally
            {
                Object.DestroyImmediate(maleGo);
                Object.DestroyImmediate(anchorGo);
                Object.DestroyImmediate(playerGo);
            }
        }
    }
}
