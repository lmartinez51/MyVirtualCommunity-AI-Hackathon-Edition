using System;
using System.IO;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor.Tests
{
    /// <summary>
    /// Validation suite for Implementation 07.35: Remanencia — Retire Legacy Reality Bridge Mechanics.
    /// Verifies controlled retirement, environmental prop neutralization, protected asset preservation,
    /// idempotent migration safety, exact 18-light budget, and schema v1 save backward compatibility.
    /// </summary>
    public class RemanenciaRetireLegacyRealityBridgeTests
    {
        private const string BorderScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ExpectedBorderSceneSha256 = "BF26A299F6E47065B7AEDF4C779DC94EDAABE31435542F40347D8E3BC953FC92";

        [Test]
        public void RetiredObjectsAreAbsent_NeutralizedAndProtectedPropsRemainIntact()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            Assert.IsNotNull(root);
            Transform artifacts = root.transform.Find("Backrooms_DispersedArtifacts");
            Transform reality = root.transform.Find("Backrooms_RealityBridgeObjects");
            Transform narrative = root.transform.Find("Hotel_Narrative_Evidence");
            Transform arch = root.transform.Find("Backrooms_Architecture");
            Assert.IsNotNull(artifacts);
            Assert.IsNotNull(reality);
            Assert.IsNotNull(narrative);
            Assert.IsNotNull(arch);

            // 1. All 7 approved retired objects are absent
            Assert.IsNull(artifacts.Find("Artifact_EvidenceCorkboard"), "PDN-00 evidence board must be retired.");
            Assert.IsNull(artifacts.Find("SecretRoom_HeavyVaultSafe"), "Level-Omega vault safe must be retired.");
            Assert.IsNull(GameObject.Find("VaultSafe_AstrolabeKeystone"), "Ojo del Umbral must be retired.");
            Assert.IsNull(artifacts.Find("Portal_DimensionalMirror_Root"), "Lasser dimensional portal must be retired.");
            Assert.IsNull(artifacts.Find("Artifact_SealedNotebook"), "Sealed notebook must be retired.");
            Assert.IsNull(artifacts.Find("Artifact_SignalMonitor_Root"), "Signal monitor must be retired.");
            Assert.IsNull(reality.Find("RealityBridge_BorderClockTerminal"), "Border clock/data terminal must be retired.");
            Assert.IsNull(reality.Find("RealityBridge_AlexaCornerStand"), "Alexa corner stand must be retired.");
            Assert.IsNull(UnityEngine.Object.FindFirstObjectByType<SecretRoomDimensionVaultController>(),
                "Active SecretRoomDimensionVaultController must be removed with the safe.");

            // 2. Workstation, FM Radio, and CCTV remain visible as neutralized environmental props
            Transform workstation = reality.Find("RealityBridge_LaptopWorkstation");
            Transform fmRadio = reality.Find("RealityBridge_FmRadioTable");
            Transform cctv = reality.Find("RealityBridge_CctvPhotoFrame");
            Assert.IsNotNull(workstation);
            Assert.IsNotNull(fmRadio);
            Assert.IsNotNull(cctv);
            Assert.IsNull(workstation.GetComponentInChildren<SecretContainmentArtifactDescriptor>(true),
                "Workstation/Laptop must have no Reality Bridge inspection descriptor.");
            Assert.IsNull(fmRadio.GetComponentInChildren<SecretContainmentArtifactDescriptor>(true),
                "FM Radio must have no Reality Bridge inspection descriptor.");
            Assert.IsNull(cctv.GetComponentInChildren<SecretContainmentArtifactDescriptor>(true),
                "CCTV frame must have no Reality Bridge inspection descriptor.");
            Assert.IsNotNull(workstation.Find("BackroomsProp_OfficeDesk/Desk_Top")?.GetComponent<Collider>(),
                "Workstation desk must keep environmental blocking collider.");
            Assert.IsNotNull(fmRadio.Find("RadioTable_Top")?.GetComponent<Collider>(),
                "FM radio table must keep environmental blocking collider.");
            Assert.IsNotNull(cctv.Find("CctvFrame_Bezel")?.GetComponent<Collider>(),
                "CCTV bezel must keep non-trigger collider.");
            Assert.IsFalse(cctv.Find("CctvFrame_Bezel").GetComponent<Collider>().isTrigger);

            // 3. Newspaper pedestal & El Riman's abandoned left shoe intact
            Assert.IsNotNull(reality.Find("RealityBridge_UmbralFronterizoPedestal"));
            Assert.IsNotNull(root.transform.Find(
                $"{BackroomsLevel1Builder.HotelRoom111BGuestInteriorRootName}/Room111B_NorthCorridorDirectory/ElRiman_AbandonedLeftShoe"));

            // 4. All 4 hotel narrative evidence objects intact
            Assert.IsNotNull(narrative.Find("Hotel_Evidence_UnfinishedProjectPlan"));
            Assert.IsNotNull(narrative.Find("Hotel_Evidence_RoomRegistrationRecord"));
            Assert.IsNotNull(narrative.Find("Hotel_Evidence_MaintenanceRecord"));
            Assert.IsNotNull(narrative.Find("Hotel_Evidence_Cobalt60RumorNote"));

            // 5. Reception intercom & payphone candidate intact
            Assert.IsNotNull(artifacts.Find("Artifact_ServiceIntercom"));
            Assert.IsNotNull(reality.Find("RealityBridge_PayphoneTerminal"));

            // 6. Room 111-B & Threshold of Trust intact
            Assert.IsNotNull(root.transform.Find(BackroomsLevel1Builder.HotelRoom111BGuestInteriorRootName));
            Assert.IsNotNull(arch.Find(BackroomsLevel1Builder.HotelRoom111BRootName));

            // 7. Entry-only hotel door intact
            Transform exitDoor = root.transform.Find("Backrooms_ExitDoor_ToStreet");
            Assert.IsNotNull(exitDoor);
            Assert.IsNotNull(exitDoor.GetComponentInChildren<BackroomsExitDoorTrigger>(true));

            // 8. Ecology & microfauna intact
            Assert.IsNotNull(root.transform.Find(BackroomsLevel1Builder.HotelEarlyEcologyRootName));
            Assert.IsNotNull(root.transform.Find(BackroomsLevel1Builder.HotelFirstLivingMicrofaunaRootName));
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<RemanenciaAmbientMicrofaunaController>());

            // 9. Elevator core intact (35 children)
            Transform elev = GameObject.Find("Hotel_Elevator_Core")?.transform;
            Assert.IsNotNull(elev);
            Assert.AreEqual(35, elev.childCount);

            // 10. Exact 18 Unity Light components (16 under Backrooms_FluorescentLights + 2 disabled reserve lights, 0 shadow-casting)
            Transform lightsRoot = root.transform.Find("Backrooms_FluorescentLights");
            Assert.IsNotNull(lightsRoot);
            Assert.AreEqual(16, lightsRoot.GetComponentsInChildren<Light>(true).Length);
            Light[] allLights = root.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(18, allLights.Length);
            foreach (Light l in allLights)
            {
                Assert.AreEqual(LightShadows.None, l.shadows);
            }

            Assert.IsTrue(BackroomsLevel1Builder.RunVerificationChecks());
        }

        [Test]
        public void MigrationsAreIdempotentAndNeverRecreateRetiredObjects()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            int beforeTransforms = root.GetComponentsInChildren<Transform>(true).Length;
            int beforeLights = root.GetComponentsInChildren<Light>(true).Length;

            BackroomsLevel1Builder.MigrateIp01ArtifactsInOpenScene(scene);
            BackroomsLevel1Builder.RetireLegacyRealityBridgeMechanicsInOpenScene(scene);

            Assert.AreEqual(beforeTransforms, root.GetComponentsInChildren<Transform>(true).Length,
                "Running migrations must remain strictly idempotent.");
            Assert.AreEqual(beforeLights, root.GetComponentsInChildren<Light>(true).Length,
                "Migrations must keep exact 18 Lights.");
            Assert.IsNull(GameObject.Find("Artifact_SealedNotebook"));
            Assert.IsNull(GameObject.Find("Artifact_SignalMonitor_Root"));
            Assert.IsNull(GameObject.Find("SecretRoom_HeavyVaultSafe"));
            Assert.IsNull(GameObject.Find("Portal_DimensionalMirror_Root"));
            Assert.IsNotNull(GameObject.Find("Artifact_ServiceIntercom"));
        }

        [Test]
        public void LegacySchemaV1SavesRemainCompatible_AndBuildingASouthRemainsUnaffected()
        {
            Assert.AreEqual(1, ProgressionSaveData.CurrentSchemaVersion);
            Assert.IsTrue(ProgressionIds.IsRetiredRealityBridgeEvidence(ProgressionIds.ArtifactEvidenceBoardPdn00));
            Assert.IsTrue(ProgressionIds.IsRetiredRealityBridgeEvidence(ProgressionIds.ArtifactOjoDelUmbral));
            Assert.IsTrue(ProgressionIds.IsRetiredRealityBridgeEvidence(ProgressionIds.PortalUmbralDeLasser));
            Assert.IsFalse(ProgressionIds.IsRetiredRealityBridgeEvidence(ProgressionIds.ClueRemanenciaHotelPlan01));
            Assert.IsFalse(ProgressionIds.IsRetiredRealityBridgeEvidence(ProgressionIds.ClueSewerSectorC0));
            Assert.AreEqual("581926", ProgressionIds.DefaultBuildingASouthAccessCode);

            // Historical entries still resolve localized journal metadata for old saves
            Assert.IsTrue(DiscoveryJournalCatalog.TryGetEvidence(ProgressionIds.ArtifactEvidenceBoardPdn00, out _));
            Assert.IsTrue(DiscoveryJournalCatalog.TryGetEvidence(ProgressionIds.ArtifactOjoDelUmbral, out _));
        }

        [Test]
        public void BorderCorridorScene_RemainsCompletelyUntouched()
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", BorderScenePath));
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(fullPath))
            {
                string hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
                Assert.AreEqual(ExpectedBorderSceneSha256, hash, "BorderCorridorScene.unity must remain untouched.");
            }
        }
    }
}
