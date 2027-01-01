using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor.Tests
{
    public class ElRimanVerificationTests
    {
        private const string BorderScenePath = "Assets/Scenes/BorderCorridorScene.unity";

        [Test]
        public void BorderCorridorScene_RemainsByteForByteUntouched()
        {
            // Fase 2: the whole-file SHA-256 cannot tell the intentional tunnel door
            // from a regression, so the surface-world guard is now structural.
            BorderCorridorScenePostDoorGuard.AssertPostDoorState();
        }

        [Test]
        public void ElRiman_3DCharacter_HasMissingLeftLeg_WeatheredAluminumCrutches_AndNoSatchel()
        {
            var go = new GameObject("Test_ElRiman_Character");
            try
            {
                var bobble = go.AddComponent<BobbleheadCharacter>();
                bobble.Initialize(BobbleheadConfig.CreateElRimanConfig());

                Assert.IsNotNull(bobble.VisualRoot);
                Assert.IsFalse(bobble.CurrentConfig.hasSatchel, "El Riman must NOT have a satchel.");
                Assert.IsTrue(bobble.CurrentConfig.hasMissingLeftLeg, "El Riman must be missing his left leg.");
                Assert.IsTrue(bobble.CurrentConfig.hasUnderarmCrutches, "El Riman must use underarm crutches.");

                // Intact right leg + missing left lower leg/foot + folded left trouser cuff
                Assert.IsNotNull(bobble.RightLowerLeg, "Right calf must exist.");
                Assert.IsNotNull(bobble.RightFoot, "Right shoe must exist.");
                Assert.IsNull(bobble.LeftLowerLeg, "Left calf must be omitted.");
                Assert.IsNull(bobble.LeftFoot, "Left shoe must be omitted.");
                Assert.IsNotNull(FindChildRecursive(bobble.VisualRoot, "Folded_TrouserCuff_L"), "Folded empty left trouser cuff must exist.");
                Assert.IsNull(FindChildRecursive(bobble.VisualRoot, "Satchel"), "Satchel must NOT exist on El Riman.");

                // Both weathered gray aluminum crutches present with non-overlapping parts
                Assert.IsNotNull(bobble.LeftCrutchPivot, "Left crutch pivot must exist.");
                Assert.IsNotNull(bobble.RightCrutchPivot, "Right crutch pivot must exist.");
                Assert.IsNotNull(bobble.RightHand, "Right hand reference must exist for silent begging gesture.");
                Assert.IsNotNull(FindChildRecursive(bobble.LeftCrutchPivot, "Crutch_RubberTip_L"));
                Assert.IsNotNull(FindChildRecursive(bobble.RightCrutchPivot, "Crutch_RubberTip_R"));

                // Verify Resources URP/Lit template exists and EVERY renderer on El Riman uses Universal Render Pipeline/Lit (zero magenta in standalone builds!)
                Material templateMat = Resources.Load<Material>("Materials/URP_Lit_Template");
                Assert.IsNotNull(templateMat, "Resources/Materials/URP_Lit_Template.mat must exist so standalone builds never turn magenta.");
                Assert.IsTrue(templateMat.shader != null && templateMat.shader.name.Contains("Universal Render Pipeline/Lit"),
                    $"Expected URP Lit shader on template, got {templateMat.shader?.name}");

                var allRenderers = bobble.VisualRoot.GetComponentsInChildren<MeshRenderer>(true);
                Assert.Greater(allRenderers.Length, 20);
                for (int i = 0; i < allRenderers.Length; i++)
                {
                    var r = allRenderers[i];
                    Assert.IsNotNull(r.sharedMaterial, $"Null material on {r.gameObject.name}");
                    Assert.IsNotNull(r.sharedMaterial.shader, $"Null shader on {r.gameObject.name}");
                    Assert.IsTrue(r.sharedMaterial.shader.name.Contains("Universal Render Pipeline/Lit"),
                        $"Part {r.gameObject.name} must use URP/Lit (got {r.sharedMaterial.shader.name}) so standalone builds never render magenta.");
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        Vector3 sz = mf.sharedMesh.bounds.size;
                        Assert.IsFalse(float.IsNaN(sz.x) || float.IsNaN(sz.y) || float.IsNaN(sz.z),
                            $"Mesh on {r.gameObject.name} contains NaN bounds!");
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ElRiman_ScheduleAndWallStation_ClearMexicoMagicoAndSecretKeypadDoor()
        {
            // Verify station sits cleanly in the wall bay Z in [-13.33, -12.66] without encroaching on Secret Door [-12.66, -11.32]
            Vector3 station = ElRimanPeripheralController.WallStationPosition;
            Assert.Less(station.z, -12.66f - 0.28f, "El Riman capsule must leave the Secret Keypad Door frame completely clear.");
            Assert.Greater(station.z, -13.45f + 0.28f, "El Riman capsule must leave México Mágico's frame completely clear.");
            Assert.Greater(station.x, -12.00f + 0.28f, "El Riman capsule must stand cleanly in front of the X=-12.00m wall.");

            var controller = ElRimanRuntimeSpawner.EnsureSpawned(forceEvenOutsideBorderScene: true);
            try
            {
                Assert.IsNotNull(controller);

                // 08:00 AM -> off_stage
                controller.ApplyDeterministicSecondsOfDay(8 * 3600);
                Assert.AreEqual("off_stage", controller.CurrentPresencePhase);
                Assert.IsFalse(controller.IsPresentInScene);
                Assert.IsTrue(controller.Point.IsSuppressedOutsideServiceHours());

                // 08:59:30 AM -> inbound_walk from south
                controller.ApplyDeterministicSecondsOfDay(8 * 3600 + 59 * 60 + 30);
                Assert.AreEqual("inbound_walk", controller.CurrentPresencePhase);
                Assert.IsTrue(controller.IsPresentInScene);
                Assert.IsFalse(controller.Point.IsSuppressedOutsideServiceHours());

                // 01:00 PM -> at_wall_station
                controller.ApplyDeterministicSecondsOfDay(13 * 3600);
                Assert.AreEqual("at_wall_station", controller.CurrentPresencePhase);
                Assert.IsTrue(controller.IsPresentInScene);
                Assert.AreEqual(station.x, controller.transform.position.x, 0.05f);
                Assert.AreEqual(station.z, controller.transform.position.z, 0.05f);

                // 08:00:30 PM -> outbound_walk heading south
                controller.ApplyDeterministicSecondsOfDay(20 * 3600 + 30);
                Assert.AreEqual("outbound_walk", controller.CurrentPresencePhase);
                Assert.IsTrue(controller.IsPresentInScene);

                // 09:00 PM -> off_stage
                controller.ApplyDeterministicSecondsOfDay(21 * 3600);
                Assert.AreEqual("off_stage", controller.CurrentPresencePhase);
                Assert.IsFalse(controller.IsPresentInScene);
                Assert.IsTrue(controller.Point.IsSuppressedOutsideServiceHours());
            }
            finally
            {
                if (controller != null) UnityEngine.Object.DestroyImmediate(controller.gameObject);
            }
        }

        [Test]
        public void ElRiman_SilentOutstretchedRightHand_ExtendsOnProximity_AndLowersImmediatelyOnDialogue()
        {
            var controller = ElRimanRuntimeSpawner.EnsureSpawned(forceEvenOutsideBorderScene: true);
            var fakePlayer = new GameObject("FakePasserby");
            try
            {
                controller.ApplyDeterministicSecondsOfDay(13 * 3600); // 1:00 PM stationary at wall
                var anim = controller.AnimationController;
                Assert.IsNotNull(anim);
                Assert.AreEqual(NpcAnimationRole.CrutchSavant, anim.AnimationRole);

                // Place passerby 2.4m in front of El Riman (+X)
                fakePlayer.transform.position = controller.transform.position + new Vector3(2.4f, 1.55f, 0.2f);
                anim.SetPlayerLookTarget(fakePlayer.transform);
                anim.SetPlayerDialogueActive(false);

                // Step animation for 1.0s -> right arm silently extends, right crutch remains planted!
                Quaternion crutchRestRot = controller.Character.RightCrutchPivot.localRotation;
                for (int i = 0; i < 60; i++) anim.StepPresentation(1f / 60f);

                Assert.IsTrue(anim.IsSilentBeggingHandExtended, "El Riman should silently extend his right hand when a passerby walks close.");
                Assert.Greater(anim.SilentBeggingBlendWeight, 0.90f);
                Assert.Less(Quaternion.Angle(crutchRestRot, controller.Character.RightCrutchPivot.localRotation), 2.5f,
                    "Right crutch must remain planted under his armpit while extending his right arm.");

                // Start conversation -> right hand MUST lower cleanly back to crutch grip!
                controller.NotifyDialogueState(true);
                for (int i = 0; i < 45; i++) anim.StepPresentation(1f / 60f);

                Assert.IsFalse(anim.IsSilentBeggingHandExtended, "El Riman must lower his right hand once conversation starts.");
                Assert.Less(anim.SilentBeggingBlendWeight, 0.05f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fakePlayer);
                if (controller != null) UnityEngine.Object.DestroyImmediate(controller.gameObject);
            }
        }

        [Test]
        public void CambiosBonanza_FacadeAndDeadExchangeBoard_MatchPhotoAndStayUnpowered()
        {
            var scene = EditorSceneManager.OpenScene(BorderScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "BorderCorridorScene must load cleanly.");

            // Grupo Billemex must NOT have a beige awning; Farmalivio + Cambios Bonanza share one continuous sloped awning
            Assert.IsNull(GameObject.Find("NWAnnex_Shop4_Awning"), "Grupo Billemex must NOT have a beige awning.");
            Assert.IsNotNull(GameObject.Find("NWAnnex_FarmalivioBonanza_Awning"), "Continuous Farmalivio + Cambios Bonanza awning must exist.");
            Assert.IsNotNull(GameObject.Find("NWAnnex_Bonanza_ClosedWhiteShutter"), "Cambios Bonanza closed white shutter must exist.");
            Assert.IsNotNull(GameObject.Find("Sign_CambiosBonanza"), "Cambios Bonanza terracotta plaque must exist.");

            // Dead unpowered Cambios Bonanza exchange board mounted on twin horizontal metal bars
            GameObject deadSignGo = GameObject.Find("CambiosBonanza_DeadExchangeSign");
            Assert.IsNotNull(deadSignGo, "CambiosBonanza_DeadExchangeSign must exist in BorderCorridorScene.");
            Assert.IsNotNull(GameObject.Find("CambiosBonanza_SupportBar_Top"), "Top horizontal metal support bar must exist.");
            Assert.IsNotNull(GameObject.Find("CambiosBonanza_SupportBar_Bottom"), "Bottom horizontal metal support bar must exist.");

            var ctrl = deadSignGo.GetComponent<BonanzaDeadExchangeSignController>();
            Assert.IsNotNull(ctrl, "BonanzaDeadExchangeSignController must be attached.");
            Assert.AreEqual("141347", ctrl.CurrentCode);
            Assert.AreEqual("14.1347", ctrl.CurrentFormattedRate);
            Assert.IsNotNull(ctrl.faceRenderers);
            Assert.AreEqual(2, ctrl.faceRenderers.Length, "Dead exchange board must have South and North display faces.");

            // Strictly UNPOWERED invariant: ZERO lights & ZERO _EMISSION on base material or faces
            Assert.AreEqual(0, deadSignGo.GetComponentsInChildren<Light>(true).Length,
                "Cambios Bonanza dead board must NEVER have any Light components.");
            Assert.IsNotNull(ctrl.baseUnlitBoardMaterial);
            Assert.IsFalse(ctrl.baseUnlitBoardMaterial.IsKeywordEnabled("_EMISSION"),
                "Cambios Bonanza dead board material must NEVER enable _EMISSION.");
            foreach (Renderer r in ctrl.faceRenderers)
            {
                Assert.IsNotNull(r);
                Assert.IsNotNull(r.sharedMaterial);
                Assert.IsFalse(r.sharedMaterial.IsKeywordEnabled("_EMISSION"),
                    $"Face renderer {r.name} must remain strictly unlit (no _EMISSION).");
            }
        }

        [Test]
        public void ElRiman_MorningWalk_SubtleUpwardGlanceTowardDeadBonanzaBoard()
        {
            var controller = ElRimanRuntimeSpawner.EnsureSpawned(forceEvenOutsideBorderScene: true);
            try
            {
                Assert.IsNotNull(controller);
                var anim = controller.AnimationController;
                Assert.IsNotNull(anim);

                // 08:59:46.5 AM -> El Riman is walking north past Cambios Bonanza (Z ~= -21.1m inside [-22.30, -20.20])
                controller.ApplyDeterministicSecondsOfDay(8 * 3600 + 59 * 60 + 46.5);
                Assert.AreEqual("inbound_walk", controller.CurrentPresencePhase);
                Assert.GreaterOrEqual(controller.transform.position.z, ElRimanPeripheralController.MorningGlanceStartZ);
                Assert.LessOrEqual(controller.transform.position.z, ElRimanPeripheralController.MorningGlanceEndZ);
                Assert.IsTrue(controller.IsPerformingMorningSignGlance,
                    $"El Riman should subtly glance up at the dead Bonanza board while passing Z={controller.transform.position.z:F2}.");
                Assert.IsTrue(anim.HasAmbientGlanceTarget, "Animation controller must receive ambient glance target.");

                // Step presentation while walking -> head pitches slightly upward (negative pitch) toward the dead board
                anim.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "", true, 0.72f, "community_player_proxy");
                for (int i = 0; i < 40; i++) anim.StepPresentation(1f / 60f);
                Assert.Less(anim.CurrentHeadPitchDegrees, -3.0f, "Head should subtly tilt upward toward the dead board.");

                // At wall station (09:00 AM) -> ambient glance clears completely
                controller.ApplyDeterministicSecondsOfDay(9 * 3600);
                Assert.IsFalse(controller.IsPerformingMorningSignGlance);
                Assert.IsFalse(anim.HasAmbientGlanceTarget);

                // Outbound evening walk (20:00:15) -> does NOT perform the morning glance
                controller.ApplyDeterministicSecondsOfDay(20 * 3600 + 15);
                Assert.IsFalse(controller.IsPerformingMorningSignGlance);
                Assert.IsFalse(anim.HasAmbientGlanceTarget);
            }
            finally
            {
                if (controller != null) UnityEngine.Object.DestroyImmediate(controller.gameObject);
            }
        }

        [Test]
        public void ElRiman_AndSecretKeypadDoor_GazePriorityAndSingleNorthLeafOpening_DoNotInterfere()
        {
            // 1. Shifted station gives >= 0.50m clearance from the south door jamb (-12.66) while staying clear of México Mágico (-13.45)
            Vector3 station = ElRimanPeripheralController.WallStationPosition;
            Assert.AreEqual(-13.04f, station.z, 0.01f);
            Assert.LessOrEqual(station.z, -12.66f - 0.38f, "El Riman must stand at least 0.38m south of the door frame.");
            Assert.Greater(station.z, -13.45f + 0.28f, "El Riman must remain clear of México Mágico's north wall.");

            // 2. Gaze priority cleanly separates [E] between the keypad door and El Riman
            Vector3 playerEye = new Vector3(-9.80f, 1.75f, -12.40f);
            Vector3 doorAnchor = new Vector3(-11.94f, 1.25f, -11.95f);
            Vector3 rimanLookPos = station + Vector3.up * 1.15f;

            Vector3 lookAtDoor = (doorAnchor - playerEye).normalized;
            Assert.IsTrue(
                FirstPersonPlayer.EvaluatePreferKeypadDoorOverNpc(playerEye, lookAtDoor, doorAnchor, rimanLookPos, true, false),
                "Looking directly at the keypad door must prioritize the door over El Riman.");
            Assert.IsTrue(
                FirstPersonPlayer.EvaluatePreferKeypadDoorOverNpc(playerEye, lookAtDoor, doorAnchor, rimanLookPos, false, false),
                "Facing the keypad door without raycast hit must still prioritize the door over El Riman.");

            Vector3 lookAtRiman = (rimanLookPos - playerEye).normalized;
            Assert.IsFalse(
                FirstPersonPlayer.EvaluatePreferKeypadDoorOverNpc(playerEye, lookAtRiman, doorAnchor, rimanLookPos, false, true),
                "Looking directly at El Riman must prioritize El Riman over the keypad door.");
            Assert.IsFalse(
                FirstPersonPlayer.EvaluatePreferKeypadDoorOverNpc(playerEye, lookAtRiman, doorAnchor, rimanLookPos, false, false),
                "Facing El Riman without raycast hit must still prioritize El Riman over the keypad door.");

            // 3. Tightened El Riman interaction radius (<= 2.25m)
            var controller = ElRimanRuntimeSpawner.EnsureSpawned(forceEvenOutsideBorderScene: true);
            try
            {
                Assert.IsNotNull(controller);
                Assert.LessOrEqual(controller.Point.interactionRadius, 2.25f, "El Riman's interaction radius should stay compact beside the door.");
            }
            finally
            {
                if (controller != null) UnityEngine.Object.DestroyImmediate(controller.gameObject);
            }

            // 4. Opening the double-leaf street door keeps South leaf latched shut (0 deg) and opens ONLY North handle leaf
            var scene = EditorSceneManager.OpenScene(BorderScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SecretKeypadDoorController doorCtrl = UnityEngine.Object.FindFirstObjectByType<SecretKeypadDoorController>();
            Assert.IsNotNull(doorCtrl);
            Assert.IsTrue(doorCtrl.keepSouthLeafLatchedWhenDouble);
            Assert.IsTrue(doorCtrl.TrySubmitCode(doorCtrl.activeAccessCode));
            for (int i = 0; i < 30; i++) doorCtrl.StepDoorForVerification(0.05f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(doorCtrl.southLeafPivot.localEulerAngles.y, 0f)), 0.5f,
                "South passive leaf must remain latched shut (0 deg) so it never swings toward El Riman.");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(doorCtrl.northLeafPivot.localEulerAngles.y, -doorCtrl.openAngleDegrees)), 1.5f,
                "North active handle/keypad leaf must swing cleanly outward.");
            doorCtrl.CloseAndRelock();
        }

        [Test]
        public void BackroomsLevel1Scene_AbandonedLeftShoe_RestsInMaleTerritorialStash()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/BackroomsLevel1Scene.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "BackroomsLevel1Scene must load cleanly.");

            GameObject stashGo = GameObject.Find(RemanenciaMaleTerritorialStashBuilder.StashRootName);
            GameObject shoeGo = GameObject.Find(RemanenciaMaleTerritorialStashBuilder.ShoeName);
            Assert.IsNotNull(stashGo, "Remanencia_MaleTerritorialStash must exist in BackroomsLevel1Scene.");
            Assert.IsNotNull(shoeGo, "ElRiman_AbandonedLeftShoe must exist inside the male territorial stash.");
            Assert.AreSame(stashGo.transform, shoeGo.transform.parent,
                "ElRiman_AbandonedLeftShoe must be parented directly under Remanencia_MaleTerritorialStash.");

            // Positioned at canonical 07.53B.1/07.53D stash coordinates and grounded on BaseY (-50.0m)
            Assert.AreEqual(-26.02f, shoeGo.transform.position.x, 0.02f);
            Assert.AreEqual(14.52f, shoeGo.transform.position.z, 0.02f);
            Assert.AreEqual(-50.00f, shoeGo.transform.position.y, 0.02f, "Shoe outsole must rest cleanly on the corridor floor.");
            Assert.LessOrEqual(
                Vector2.Distance(
                    new Vector2(shoeGo.transform.position.x, shoeGo.transform.position.z),
                    new Vector2(RemanenciaMaleTerritorialStashBuilder.StashAnchorWorldPos.x, RemanenciaMaleTerritorialStashBuilder.StashAnchorWorldPos.z)),
                0.50f,
                "Shoe must sit within 0.50 m of the male territorial stash anchor.");
            Assert.Less(
                Quaternion.Angle(shoeGo.transform.rotation, Quaternion.Euler(0f, -118f, 0f)),
                1.0f,
                "Shoe must preserve its canonical stash orientation.");

            var renderers = shoeGo.GetComponentsInChildren<MeshRenderer>(true);
            Assert.AreEqual(2, renderers.Length, "Shoe must have body and accent stripe renderers.");
            foreach (var r in renderers)
            {
                Assert.IsNotNull(r.sharedMaterial);
                Assert.IsTrue(r.sharedMaterial.shader.name.Contains("Universal Render Pipeline/Lit"),
                    $"Shoe part {r.name} must use URP/Lit shader.");
            }
        }

        /// <summary>
        /// Batchmode diagnostic capture utility rendering El Riman at his exact wall bay in BorderCorridorScene
        /// (without saving or modifying BorderCorridorScene.unity!) to visually inspect his single-leg silhouette,
        /// weathered matte-gray aluminum crutches, wardrobe (no satchel), and silent outstretched right hand.
        /// </summary>
        public static void CaptureElRimanDiagnosticRenders()
        {
            var scene = EditorSceneManager.OpenScene(BorderScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) return;

            const string outDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\renders_el_riman";
            Directory.CreateDirectory(outDir);

            var controller = ElRimanRuntimeSpawner.EnsureSpawned(forceEvenOutsideBorderScene: true);
            var fakePasserby = new GameObject("Temp_DiagPasserby");
            var camGo = new GameObject("Temp_ElRimanDiagCam");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.Skybox;

            try
            {
                controller.ApplyDeterministicSecondsOfDay(13 * 3600); // 1:00 PM at wall station (-11.52, 0.20, -13.05)
                Vector3 pos = controller.transform.position;

                // Shot 1: Wide context shot matching user's reference angle (México Mágico | El Riman | Secret Keypad Door)
                cam.fieldOfView = 48f;
                cam.transform.position = new Vector3(-6.8f, 1.55f, -12.6f);
                cam.transform.LookAt(new Vector3(-11.7f, 1.05f, -12.8f));
                RenderToFile(cam, 1280, 720, Path.Combine(outDir, "el_riman_01_wall_context_rest.png"));

                // Shot 2: Close-up 3/4 view showing missing left leg (folded trouser cuff), aluminum crutches, glasses, beard, no satchel
                cam.fieldOfView = 42f;
                cam.transform.position = pos + new Vector3(1.95f, 0.95f, 1.05f);
                cam.transform.LookAt(pos + new Vector3(0f, 0.78f, 0f));
                RenderToFile(cam, 1280, 720, Path.Combine(outDir, "el_riman_02_closeup_threequarter_rest.png"));

                // Shot 3: Silent outstretched right hand gesture when passerby approaches (with right crutch staying planted!)
                fakePasserby.transform.position = pos + new Vector3(2.2f, 1.55f, 0.15f);
                controller.AnimationController.SetPlayerLookTarget(fakePasserby.transform);
                controller.AnimationController.SetPlayerDialogueActive(false);
                for (int i = 0; i < 75; i++) controller.AnimationController.StepPresentation(1f / 60f);

                cam.fieldOfView = 42f;
                cam.transform.position = pos + new Vector3(1.85f, 1.00f, -1.00f);
                cam.transform.LookAt(pos + new Vector3(0.15f, 0.78f, 0f));
                RenderToFile(cam, 1280, 720, Path.Combine(outDir, "el_riman_03_silent_outstretched_hand.png"));

                // Shot 4: Tight portrait close-up of head, fitted knit beanie, sideburns, round spectacles, and sculpted full beard
                cam.fieldOfView = 34f;
                cam.transform.position = pos + new Vector3(1.10f, 1.30f, 0.65f);
                cam.transform.LookAt(pos + new Vector3(0f, 1.22f, 0f));
                RenderToFile(cam, 1280, 720, Path.Combine(outDir, "el_riman_04_head_beanie_beard_closeup.png"));

                Debug.Log($"[ElRimanVerificationTests] Diagnostic renders saved to {outDir}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(fakePasserby);
                if (controller != null) UnityEngine.Object.DestroyImmediate(controller.gameObject);
            }
        }

        private static void RenderToFile(Camera cam, int w, int h, string filePath)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render(); // Warm up URP frame buffers

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);

            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            if (parent == null) return null;
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChildRecursive(parent.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
