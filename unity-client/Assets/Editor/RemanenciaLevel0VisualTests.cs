using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Automated EditMode verification suite for Implementation 07.2 (Remanencia Nivel 0 — Hotel de las Palomas Visual Pivot).
    /// Verifies structural & gameplay preservation, re-authored concrete/plaster/soffit textures and materials,
    /// removal of mustard-yellow surface/atmosphere monoculture, industrial lighting constraints (16 fixture lights,
    /// 5 flicker controllers, zero shadow-casting point lights), IP-05 device texture preservation, and idempotency
    /// of BackroomsLevel1Builder.MigrateRemanenciaLevel0VisualsInOpenScene().
    /// </summary>
    [TestFixture]
    public class RemanenciaLevel0VisualTests
    {
        [Test]
        public void TargetScene_PreservesRequiredRootsStructuralCountsAndGameplayAnchors()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "BackroomsLevel1Scene must open cleanly.");

            GameObject root = FindRoot(scene, "BackroomsLevel1_Root");
            Assert.IsNotNull(root, "BackroomsLevel1_Root must remain present.");

            Transform shell = root.transform.Find("Backrooms_Architecture");
            Transform lights = root.transform.Find("Backrooms_FluorescentLights");
            Transform spawn = root.transform.Find("Backrooms_SpawnPoint");
            Transform exitDoor = root.transform.Find("Backrooms_ExitDoor_ToStreet");
            Transform props = root.transform.Find("Backrooms_OrdinaryLiminalProps");
            Transform reality = root.transform.Find("Backrooms_RealityBridgeObjects");
            Transform artifacts = root.transform.Find("Backrooms_DispersedArtifacts");

            Assert.IsNotNull(shell, "Backrooms_Architecture missing.");
            Assert.IsNotNull(lights, "Backrooms_FluorescentLights missing.");
            Assert.IsNotNull(spawn, "Backrooms_SpawnPoint missing.");
            Assert.IsNotNull(exitDoor, "Backrooms_ExitDoor_ToStreet missing.");
            Assert.IsNotNull(props, "Backrooms_OrdinaryLiminalProps missing.");
            Assert.IsNotNull(reality, "Backrooms_RealityBridgeObjects missing.");
            Assert.IsNotNull(artifacts, "Backrooms_DispersedArtifacts missing.");

            Assert.IsNotNull(exitDoor.GetComponent<BackroomsExitDoorTrigger>(), "Exit door trigger must remain attached.");
            Assert.Less(Vector3.Distance(spawn.position, new Vector3(17.80f, BackroomsLevel1Builder.BaseY + 0.06f, 8.80f)), 0.05f,
                "Spawn position must remain unchanged.");

            // Structural counts under Backrooms_Architecture
            int wallCount = 0, wallBaseboardCount = 0, pillarCount = 0, pillarBaseboardCount = 0;
            int missingVoidCount = 0, crookedHatchCount = 0;
            for (int i = 0; i < shell.childCount; i++)
            {
                string n = shell.GetChild(i).name;
                if (n.StartsWith("Wall_", StringComparison.Ordinal))
                {
                    if (n.EndsWith("_Baseboard", StringComparison.Ordinal)) wallBaseboardCount++;
                    else wallCount++;
                }
                else if (n.StartsWith("Pillar_", StringComparison.Ordinal))
                {
                    if (n.EndsWith("_Baseboard", StringComparison.Ordinal)) pillarBaseboardCount++;
                    else pillarCount++;
                }
                else if (n == "Backrooms_MissingTileVoid") missingVoidCount++;
                else if (n == "Backrooms_CrookedCeilingTile") crookedHatchCount++;
            }

            Assert.AreEqual(15, wallCount, "Expected exactly 15 retained structural perimeter/vault/portal/utility walls under Backrooms_Architecture.");
            Assert.AreEqual(15, wallBaseboardCount, "Expected exactly 15 retained wall baseboards.");
            Assert.AreEqual(11, pillarCount, "Expected exactly 11 structural columns (Room 101 & 102 freestanding pillars retired).");
            Assert.AreEqual(11, pillarBaseboardCount, "Expected exactly 11 column baseboards.");
            Assert.AreEqual(0, missingVoidCount, "Ceiling holes were sealed 2026-11-30: no missing-tile voids must remain.");
            Assert.AreEqual(0, crookedHatchCount, "Ceiling holes were sealed 2026-11-30: no crooked falling panels must remain.");
            Assert.IsNotNull(shell.Find(BackroomsLevel1Builder.HotelArchitectureRootName),
                "Expected Hotel_GroundFloor_Architecture under Backrooms_Architecture.");

            // Floor & Ceiling colliders preserved
            Transform floorTf = shell.Find("Backrooms_Floor");
            Transform ceilingTf = shell.Find("Backrooms_Ceiling");
            Assert.IsNotNull(floorTf);
            Assert.IsNotNull(ceilingTf);
            Assert.IsNotNull(floorTf.GetComponent<Collider>(), "Floor collider must remain intact.");
            Assert.IsNotNull(ceilingTf.GetComponent<Collider>(), "Ceiling collider must remain intact.");

            // 07.35 retired legacy vault/portal/board/Alexa/BorderClockTerminal; preserved & neutralized Reality-Bridge props remain
            Assert.IsNull(artifacts.Find("SecretRoom_HeavyVaultSafe"), "Level-Omega Safe retired in 07.35.");
            Assert.IsNull(artifacts.Find("Portal_DimensionalMirror_Root"), "Dimensional Passage root retired in 07.35.");
            Assert.IsNull(artifacts.Find("Artifact_EvidenceCorkboard"), "Evidence Board PDN-00 retired in 07.35.");
            Assert.IsNull(reality.Find("RealityBridge_ThermalPrinter"), "Thermal printer retired in 07.35A.");
            Assert.AreEqual(5, reality.childCount, "Preserved & neutralized Reality-Bridge props (5 remaining after 07.35A cleanup) must match.");

            // Progression IDs preserved
            Assert.AreEqual("safe:backrooms-level1-omega-vault", ProgressionIds.SafeBackroomsOmegaVault);
            Assert.AreEqual("milestone:backrooms-entered", ProgressionIds.MilestoneBackroomsEntered);
            Assert.AreEqual("checkpoint:backrooms-entered", ProgressionIds.CheckpointBackroomsEntered);
            Assert.AreEqual("portal:umbral-de-lasser", ProgressionIds.PortalUmbralDeLasser);
        }

        [Test]
        public void ArchitecturalMaterialsAndTextures_ReplaceMustardYellowWithConcretePlasterPalette()
        {
            AssertSurfaceMaterialNonMustard(BackroomsLevel1Builder.WallConcreteMatPath, BackroomsLevel1Builder.WallConcreteTexPath, maxYellowExcess: 0.10f);
            AssertSurfaceMaterialNonMustard(BackroomsLevel1Builder.FloorConcreteMatPath, BackroomsLevel1Builder.FloorConcreteTexPath, maxYellowExcess: 0.10f);
            AssertSurfaceMaterialNonMustard(BackroomsLevel1Builder.CeilingSoffitMatPath, BackroomsLevel1Builder.CeilingSoffitTexPath, maxYellowExcess: 0.08f);
            AssertSurfaceMaterialNonMustard(BackroomsLevel1Builder.ColumnConcreteMatPath, BackroomsLevel1Builder.ColumnConcreteTexPath, maxYellowExcess: 0.08f);
            AssertSurfaceMaterialNonMustard(BackroomsLevel1Builder.PlasterWallMatPath, BackroomsLevel1Builder.PlasterWallTexPath, maxYellowExcess: 0.14f);

            // Scene renderers reference the expected re-authored materials
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            GameObject root = FindRoot(scene, "BackroomsLevel1_Root");
            Transform shell = root.transform.Find("Backrooms_Architecture");

            Material wallConcrete = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.WallConcreteMatPath);
            Material wallPlaster = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.PlasterWallMatPath);
            Material colConcrete = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.ColumnConcreteMatPath);
            Material floorConcrete = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.FloorConcreteMatPath);
            Material ceilingSoffit = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.CeilingSoffitMatPath);
            Material industrialMetal = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.IndustrialMetalMatPath);

            Assert.AreEqual(floorConcrete, shell.Find("Backrooms_Floor").GetComponent<Renderer>().sharedMaterial);
            Assert.AreEqual(ceilingSoffit, shell.Find("Backrooms_Ceiling").GetComponent<Renderer>().sharedMaterial);

            int concreteWalls = 0, plasterWalls = 0, concreteColumns = 0, metalHatches = 0;
            for (int i = 0; i < shell.childCount; i++)
            {
                Transform c = shell.GetChild(i);
                Renderer r = c.GetComponent<Renderer>();
                if (r == null) continue;

                if (c.name.StartsWith("Wall_", StringComparison.Ordinal) && !c.name.EndsWith("_Baseboard", StringComparison.Ordinal))
                {
                    if (r.sharedMaterial == wallConcrete) concreteWalls++;
                    else if (r.sharedMaterial == wallPlaster) plasterWalls++;
                    else Assert.Fail($"Unexpected wall material '{r.sharedMaterial?.name}' on '{c.name}'.");
                }
                else if (c.name.StartsWith("Pillar_", StringComparison.Ordinal) && !c.name.EndsWith("_Baseboard", StringComparison.Ordinal))
                {
                    Assert.AreEqual(colConcrete, r.sharedMaterial, $"Column '{c.name}' must use Remanencia reinforced concrete column material.");
                    concreteColumns++;
                }
                else if (c.name == "Backrooms_CrookedCeilingTile")
                {
                    Assert.AreEqual(industrialMetal, r.sharedMaterial, "Repurposed ceiling access hatch must use industrial metal material.");
                    metalHatches++;
                }
            }

            Assert.Greater(concreteWalls, 0, "Expected unfinished formwork concrete walls.");
            Assert.Greater(plasterWalls, 0, "Expected weathered plaster/terracotta partition walls for architectural variation.");
            Assert.AreEqual(15, concreteWalls + plasterWalls);
            Assert.AreEqual(11, concreteColumns);
            Assert.AreEqual(0, metalHatches, "Ceiling holes were sealed 2026-11-30: no crooked hatch panels must remain.");

            // Runtime atmosphere palette must be cool-neutral concrete haze (not yellow-brown)
            Color amb = SecretBackroomsTransitionController.RemanenciaLevel0AmbientLight;
            Color fog = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
            Assert.GreaterOrEqual(amb.b, amb.r, "Ambient concrete shadow light should not be yellow-shifted.");
            Assert.GreaterOrEqual(fog.b, fog.r, "Enclosed concrete fog should not be yellow-brown.");
            Assert.Less(SecretBackroomsTransitionController.RemanenciaLevel0FogDensity, 0.036f,
                "Fog density should remain lighter/more readable than the legacy yellow fog.");
        }

        [Test]
        public void IndustrialLighting_PreservesCountsZeroShadowsAndFlickerAssignments()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            GameObject root = FindRoot(scene, "BackroomsLevel1_Root");
            Transform lightsRoot = root.transform.Find("Backrooms_FluorescentLights");

            int groundPanels = 0;
            for (int i = 0; i < lightsRoot.childCount; i++)
            {
                if (lightsRoot.GetChild(i).name.StartsWith("Backrooms_FluorPanel_", System.StringComparison.Ordinal))
                {
                    groundPanels++;
                }
            }
            Assert.AreEqual(24, groundPanels, "Expected exactly 24 ground-floor industrial ceiling fixtures.");
            Transform upperNorthLights = lightsRoot.Find("Backrooms_UpperAndNorthAtmosphereLights");
            Assert.IsNotNull(upperNorthLights, "Reassigned upper-floor & North Wing lighting subgroup must exist.");

            Light[] fixtureLights = lightsRoot.GetComponentsInChildren<Light>(includeInactive: true);
            Assert.AreEqual(16, fixtureLights.Length, "Fixture point-light count (12 ground + 4 reassigned upper/North) must remain exactly 16.");

            Light[] allLights = root.GetComponentsInChildren<Light>(includeInactive: true);
            Assert.AreEqual(18, allLights.Length, "Total scene light count (16 fixtures + portal + signal monitor) must remain 18.");

            foreach (Light l in allLights)
            {
                Assert.AreEqual(LightShadows.None, l.shadows, $"Light '{l.gameObject.name}' must not cast shadows (2 GB VRAM budget).");
            }

            BackroomsAmbientFlicker[] flickers = lightsRoot.GetComponentsInChildren<BackroomsAmbientFlicker>(includeInactive: true);
            Assert.AreEqual(12, flickers.Length, "Expected all 12 abandoned-hotel BackroomsAmbientFlicker controllers (ballast + short-circuit + emissive proxies).");
            int shortCircuitCount = 0;
            foreach (BackroomsAmbientFlicker fl in flickers)
            {
                Assert.IsNotNull(fl.panelRenderer, $"Flicker on '{fl.gameObject.name}' must retain panelRenderer.");
                if (fl.mode == BackroomsAmbientFlicker.FlickerMode.ShortCircuit) shortCircuitCount++;
            }
            Assert.GreaterOrEqual(shortCircuitCount, 5, "Expected at least 5 ShortCircuit intermittent-fault fixtures across the hotel.");

            // Verify stripped empty lamp holders have disabled tube/bulb renderers while retaining their socket housings
            foreach (int emptyIdx in new[] { 6, 11, 17, 20, 23 })
            {
                Transform ep = lightsRoot.Find($"Backrooms_FluorPanel_{emptyIdx}");
                Assert.IsNotNull(ep);
                Assert.IsFalse(ep.GetComponent<MeshRenderer>().enabled, $"Empty holder fixture #{emptyIdx} must hide its tube/bulb mesh.");
            }

            // Confirm fixtures are re-themed away from old 1.22 x 0.58 office troffers
            for (int i = 0; i < 24; i++)
            {
                Transform panel = lightsRoot.Find($"Backrooms_FluorPanel_{i}");
                Assert.IsNotNull(panel, $"Missing fixture panel Backrooms_FluorPanel_{i}.");
                Assert.IsNotNull(panel.Find($"Backrooms_FluorFrame_{i}"), $"Missing fixture housing Backrooms_FluorFrame_{i}.");
                Assert.Less(panel.localScale.z, 0.30f, $"Fixture Backrooms_FluorPanel_{i} should not retain 0.58m wide office troffer proportions.");
            }

            Assert.IsTrue(BackroomsLevel1Builder.RunVerificationChecks(), "BackroomsLevel1Builder.RunVerificationChecks() must pass.");
        }

        [Test]
        public void Ip05DeviceScreenMaterialsAndTextures_RemainUnchanged()
        {
            // The Diario iPad screen is retired: its replacement is the Umbral Fronterizo
            // front-page material on the newspaper pedestal (approved in Unity 2026-11-30).
            Material umbralMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Backrooms_UmbralFronterizo.mat");
            Material laptopMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Backrooms_LaptopScreen.mat");
            Material alexaMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Backrooms_AlexaCyanRing.mat");

            Assert.IsNotNull(umbralMat);
            Assert.IsNotNull(laptopMat);
            Assert.IsNotNull(alexaMat);

            Assert.AreEqual(
                "Assets/Textures/Environment/T_Backrooms_UmbralFronterizo_FrontPage.png",
                AssetDatabase.GetAssetPath(umbralMat.GetTexture("_BaseMap")),
                "IP-05 Umbral front-page texture assignment must remain unchanged.");
            Assert.AreEqual(
                "Assets/Textures/Environment/T_Backrooms_Laptop_Screen.png",
                AssetDatabase.GetAssetPath(laptopMat.GetTexture("_BaseMap")),
                "IP-05 Laptop screen texture assignment must remain unchanged.");
        }

        [Test]
        public void VisualMigration_IsIdempotentAndRejectsNonTargetScenes()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            GameObject root = FindRoot(scene, "BackroomsLevel1_Root");
            int initialTransformCount = root.GetComponentsInChildren<Transform>(includeInactive: true).Length;
            int initialLightCount = root.GetComponentsInChildren<Light>(includeInactive: true).Length;
            int initialFlickerCount = root.GetComponentsInChildren<BackroomsAmbientFlicker>(includeInactive: true).Length;

            // Run migration again in memory without saving; counts must remain identical
            BackroomsLevel1Builder.MigrateRemanenciaLevel0VisualsInOpenScene(scene);

            int afterTransformCount = root.GetComponentsInChildren<Transform>(includeInactive: true).Length;
            int afterLightCount = root.GetComponentsInChildren<Light>(includeInactive: true).Length;
            int afterFlickerCount = root.GetComponentsInChildren<BackroomsAmbientFlicker>(includeInactive: true).Length;

            Assert.AreEqual(initialTransformCount, afterTransformCount, "Re-running visual migration must not duplicate or remove objects.");
            Assert.AreEqual(initialLightCount, afterLightCount, "Re-running visual migration must preserve exact light count.");
            Assert.AreEqual(initialFlickerCount, afterFlickerCount, "Re-running visual migration must preserve exact flicker count.");

            // Reload clean scene from disk so dirty in-memory state does not leak
            EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);

            // Verify guard rejects a non-target scene
            Scene emptyScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Assert.Throws<InvalidOperationException>(
                () => BackroomsLevel1Builder.MigrateRemanenciaLevel0VisualsInOpenScene(emptyScene),
                "Visual migration must refuse to operate on scenes other than BackroomsLevel1Scene.unity.");
        }

        [Test]
        public void ReceptionAmbiencePilot_RemovesCanopyAndAddsPilotPropsIdempotently()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            GameObject root = FindRoot(scene, "BackroomsLevel1_Root");
            Assert.IsNotNull(root, "BackroomsLevel1_Root must remain present.");

            Transform shell = root.transform.Find("Backrooms_Architecture");
            Transform hotelRoot = shell.Find(BackroomsLevel1Builder.HotelArchitectureRootName);
            Assert.IsNotNull(hotelRoot, "Hotel_GroundFloor_Architecture missing.");

            // Apply the pilot migration in memory without saving.
            BackroomsLevel1Builder.MigrateReceptionAmbiencePilotInOpenScene(scene);

            // A1: the floating reception canopy is gone; the exposed structure replaces it.
            Transform lobbyGroup = hotelRoot.Find("Hotel_Lobby_Reception");
            Assert.IsNull(lobbyGroup.Find("Hotel_Reception_CanopySoffit"), "Pilot must remove the floating reception canopy soffit.");
            Assert.IsNull(lobbyGroup.Find("Hotel_Reception_CanopyValenceTrim"), "Pilot must remove the canopy valence trim.");
            Assert.IsNotNull(lobbyGroup.Find("Hotel_Reception_ExposedBeamN"), "Pilot must add the exposed north steel beam.");
            Assert.IsNotNull(lobbyGroup.Find("Hotel_Reception_ExposedBeamS"), "Pilot must add the exposed south steel beam.");
            Assert.IsNotNull(lobbyGroup.Find("Hotel_Reception_ExposedDuct"), "Pilot must add the exposed air duct.");
            // A1 (removed 2026-11-30): the yellowish insulation strips are gone —
            // Lorenzo never liked them; they read as yellow squares falling from
            // the ceiling and blocked the view. All strips must be null.
            Assert.IsNull(lobbyGroup.Find("Hotel_Reception_Insulation_A"), "Pilot must remove insulation strip A.");
            Assert.IsNull(lobbyGroup.Find("Hotel_Reception_Insulation_A_Fray"), "Pilot must remove insulation strip A frayed tip.");
            Assert.IsNull(lobbyGroup.Find("Hotel_Reception_Insulation_B"), "Pilot must remove insulation strip B.");
            Assert.IsNull(lobbyGroup.Find("Hotel_Reception_Insulation_B_Fray"), "Pilot must remove insulation strip B frayed tip.");
            Assert.IsNull(lobbyGroup.Find("Hotel_Reception_Insulation_C"), "Pilot must remove the extra insulation panel C.");
            Assert.IsNull(lobbyGroup.Find("Hotel_Reception_Insulation_D"), "Pilot must remove the extra insulation panel D.");
            Assert.IsNull(lobbyGroup.Find("Hotel_Reception_Insulation_E"), "Pilot must remove the extra insulation panel E.");

            // A2/A3/A5/C1/C3/C4: pilot props under the new subgroup.
            Transform pilotRoot = hotelRoot.Find("Hotel_Reception_AmbiencePilot");
            Assert.IsNotNull(pilotRoot, "Pilot subgroup Hotel_Reception_AmbiencePilot missing.");
            Assert.IsNotNull(pilotRoot.Find("PilotFloorDust_Entrance"), "Pilot floor dust at the entrance missing.");
            Assert.IsNotNull(pilotRoot.Find("PilotFeatherMass_Reception"), "Pilot feather mass under the reception missing.");
            // A3 (corrected 2026-11-30): graffiti decal directly on the north wall, just
            // below the RECEPCIÓN sign — same plane as the sign, no floating plane.
            Transform graffiti = pilotRoot.Find("PilotGraffiti_Prayer");
            Assert.IsNotNull(graffiti, "Pilot prayer graffiti missing.");
            Assert.AreEqual(10.8f, graffiti.position.x, 0.05f, "Graffiti must sit under the RECEPCIÓN sign (X 10.8).");
            Assert.AreEqual(BackroomsLevel1Builder.BaseY + 1.375f, graffiti.position.y, 0.05f, "Graffiti must sit just below the sign.");
            Assert.AreEqual(11.82f, graffiti.position.z, 0.05f, "Graffiti must sit flush on the wall, same plane as the sign.");
            // A5 (corrected 2026-11-30, second round): exactly TWO damp stains on the
            // reception walls — one big, one small, in asymmetric accidental spots.
            // No mirrored pair, nothing repetitive.
            Transform stainBig = pilotRoot.Find("PilotPillarStain_W_A");
            Transform stainSmall = pilotRoot.Find("PilotPillarStain_E_Small");
            Assert.IsNotNull(stainBig, "Pilot big west pilaster stain missing.");
            Assert.IsNotNull(stainSmall, "Pilot small east pilaster stain missing.");
            Assert.IsNull(pilotRoot.Find("PilotPillarStain_W_B"), "Pilot must remove the second west stain (no symmetric pair).");
            Assert.IsNull(pilotRoot.Find("PilotPillarStain_E_A"), "Pilot must remove the second east stain (no symmetric pair).");
            Assert.IsNull(pilotRoot.Find("PilotPillarStain_E_B"), "Pilot must remove the old east stain B (replaced by the single small east stain).");
            Assert.Greater(Mathf.Abs(stainBig.position.y - stainSmall.position.y), 0.3f, "The two stains must sit at clearly different heights (asymmetric, not mirrored).");
            Assert.Greater(Mathf.Abs(stainBig.position.z - stainSmall.position.z), 0.3f, "The two stains must sit at clearly different depths (asymmetric, not mirrored).");
            float stainBigArea = stainBig.localScale.x * stainBig.localScale.y;
            float stainSmallArea = stainSmall.localScale.x * stainSmall.localScale.y;
            Assert.Greater(stainBigArea, stainSmallArea * 1.5f, "One stain must be clearly bigger than the other (big + small, not a pair).");
            Assert.IsNotNull(pilotRoot.Find("ReceptionAmbience_DeadFixture_A_Frame"), "Pilot dead lamp housing A missing.");
            Assert.IsNotNull(pilotRoot.Find("ReceptionAmbience_DeadFixture_B_Frame"), "Pilot dead lamp housing B missing.");
            Assert.IsNotNull(pilotRoot.Find("ReceptionAmbience_DeadFixture_C_Frame"), "Pilot dead lamp housing C missing.");
            // C1 (corrected 2026-11-30): explicit light-grey particle material, few motes
            // in occasional bursts — never a continuous magenta stream.
            Transform dust = pilotRoot.Find("ReceptionAmbience_DustMotes");
            Assert.IsNotNull(dust, "Pilot dust-mote object missing.");
            ParticleSystem dustPs = dust.GetComponent<ParticleSystem>();
            Assert.IsNotNull(dustPs, "ReceptionAmbience_DustMotes must carry a ParticleSystem.");
            ParticleSystemRenderer dustRenderer = dust.GetComponent<ParticleSystemRenderer>();
            Assert.IsNotNull(dustRenderer, "ReceptionAmbience_DustMotes must carry a ParticleSystemRenderer.");
            Material dustMat = dustRenderer.sharedMaterial;
            Assert.IsNotNull(dustMat, "Dust ParticleSystemRenderer must have an explicit material (missing = magenta).");
            Assert.IsTrue(dustMat.shader.name.Contains("Particles"), $"Dust material must use a particle shader, got '{dustMat.shader.name}'.");
            Color dustCol = dustMat.HasProperty("_BaseColor") ? dustMat.GetColor("_BaseColor") : dustMat.color;
            Assert.Greater(dustCol.r, 0.7f, "Dust material must be light grey, not magenta.");
            Assert.Greater(dustCol.g, 0.7f, "Dust material must be light grey, not magenta.");
            Assert.Greater(dustCol.b, 0.7f, "Dust material must be light grey, not magenta.");
            Assert.LessOrEqual(dustPs.main.maxParticles, 25, "Dust must stay sparse (max 25 particles).");
            Assert.AreEqual(0f, dustPs.emission.rateOverTime.constant, 0.01f, "Dust must not stream continuously.");
            ParticleSystem.Burst[] dustBursts = new ParticleSystem.Burst[4];
            int dustBurstCount = dustPs.emission.GetBursts(dustBursts);
            Assert.Greater(dustBurstCount, 0, "Dust must emit in occasional bursts.");
            Assert.Greater(dustBursts[0].repeatInterval, 0f, "Dust bursts must repeat at an interval.");
            Assert.IsNotNull(pilotRoot.Find("ReceptionAmbience_TennisBall"), "Pilot tennis ball missing.");
            Assert.IsNotNull(pilotRoot.Find("ReceptionAmbience_CardboardBox"), "Pilot generic cardboard box missing.");
            Assert.IsNotNull(pilotRoot.Find("ReceptionAmbience_Pigeon_A"), "Pilot pigeon A missing.");
            Assert.IsNotNull(pilotRoot.Find("ReceptionAmbience_Pigeon_B"), "Pilot pigeon B missing.");
            Assert.IsNotNull(pilotRoot.Find("ReceptionAmbience_Pigeon_C"), "Pilot pigeon C missing.");

            // Extra 2: plug holes on both reception outlet plates.
            Transform envRoot = hotelRoot.Find(BackroomsLevel1Builder.HotelEnvironmentalIdentityRootName);
            Transform elecGroup = envRoot.Find("Hotel_Infra_Electrical");
            Assert.IsNotNull(elecGroup.Find("Hotel_Elec_ReceptionOutletL_SlotA"), "Left outlet slot A missing.");
            Assert.IsNotNull(elecGroup.Find("Hotel_Elec_ReceptionOutletL_SlotB"), "Left outlet slot B missing.");
            Assert.IsNotNull(elecGroup.Find("Hotel_Elec_ReceptionOutletR_SlotA"), "Right outlet slot A missing.");
            Assert.IsNotNull(elecGroup.Find("Hotel_Elec_ReceptionOutletR_SlotB"), "Right outlet slot B missing.");

            // A4: fixture #1 (NE Baffle Corridor) is now a dead tube; ambient is lowered; no light added.
            Transform lightsRoot = root.transform.Find("Backrooms_FluorescentLights");
            Transform panel1 = lightsRoot.Find("Backrooms_FluorPanel_1");
            Material fluorOff = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.FluorOffMatPath);
            Assert.AreEqual(fluorOff, panel1.GetComponent<Renderer>().sharedMaterial, "Fixture #1 panel must use FluorOff after the pilot (stolen bulb).");
            Assert.AreEqual(BackroomsLevel1Builder.ReceptionAmbienceAmbientIntensity, RenderSettings.ambientIntensity, 0.001f,
                "Pilot must lower the uniform ambient light intensity.");
            Light[] allLights = root.GetComponentsInChildren<Light>(includeInactive: true);
            Assert.AreEqual(18, allLights.Length, "Pilot must not add lights (total stays 18).");

            // A3: graffiti material references the embedded PIL texture.
            Material graffitiMat = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.ReceptionGraffitiMatPath);
            Assert.IsNotNull(graffitiMat, "Reception graffiti material missing.");
            Assert.AreEqual(
                BackroomsLevel1Builder.ReceptionGraffitiTexPath,
                AssetDatabase.GetAssetPath(graffitiMat.GetTexture("_BaseMap")),
                "Graffiti material must reference the embedded reception graffiti texture.");
            // Second-round correction (2026-11-30): the decal quad yawed 180 deg
            // mirrors the texture for the player south of the wall (verified
            // in-game: the text read backwards), so the graffiti material
            // pre-flips its texture horizontally to cancel the mirror. The PNG
            // itself reads correctly and must NOT be regenerated mirrored.
            Vector2 graffitiTexScale = graffitiMat.GetTextureScale("_BaseMap");
            Assert.AreEqual(-1f, graffitiTexScale.x, 0.001f, "Graffiti texture must be pre-flipped horizontally (scale.x -1) to cancel the decal yaw mirror.");
            Assert.AreEqual(1f, graffitiTexScale.y, 0.001f, "Graffiti texture must not flip vertically.");
            Vector2 graffitiTexOffset = graffitiMat.GetTextureOffset("_BaseMap");
            Assert.AreEqual(1f, graffitiTexOffset.x, 0.001f, "Graffiti texture offset.x must be 1 with the horizontal flip.");
            Assert.AreEqual(0f, graffitiTexOffset.y, 0.001f, "Graffiti texture offset.y must be 0.");

            // C2: the reception sign hangs 2 degrees crooked (up-vector dot product; eulerAngles are non-unique).
            Transform signGroup = envRoot.Find("Hotel_Identity_Signage");
            Transform sign = signGroup.Find("Hotel_Sign_ReceptionBackdrop");
            Assert.IsNotNull(sign, "Reception backdrop sign missing.");
            float upDot = Vector3.Dot(sign.up, Vector3.up);
            Assert.Greater(upDot, 0.99f, $"Reception sign up-vector dot must stay above 0.99 (got {upDot:F4}).");
            Assert.Less(upDot, 0.9999f, $"Reception sign must hang crooked (up-vector dot must be below 0.9999, got {upDot:F4}).");
            Assert.Greater(sign.position.y, graffiti.position.y, "Graffiti must sit below the RECEPCIÓN sign.");
            // Second-round correction (2026-11-30): the graffiti must read correctly
            // from the player's side — same face toward the player as the RECEPCIÓN
            // sign (which reads correctly), i.e. the same forward direction.
            float graffitiSignForwardDot = Vector3.Dot(graffiti.forward, sign.forward);
            Assert.Greater(graffitiSignForwardDot, 0.999f, $"Graffiti decal must face the player like the RECEPCIÓN sign (forward dot {graffitiSignForwardDot:F4}).");

            // Relocated & upgraded fire extinguishers (2026-12-01): ground floor mounted cleanly on
            // Hotel_ElevatorCore_SouthWall (Z=4.20) + matching second unit on 1st-floor elevator lobby East wall (X=6.20).
            Transform propsRoot = root.transform.Find("Backrooms_OrdinaryLiminalProps");
            Assert.IsNotNull(propsRoot, "Backrooms_OrdinaryLiminalProps missing.");
            Transform extinguisher = propsRoot.Find("BackroomsProp_FireExtinguisher");
            Assert.IsNotNull(extinguisher, "Ground-floor fire extinguisher missing.");
            Assert.AreEqual(2.65f, extinguisher.position.x, 0.05f, "Ground-floor extinguisher must sit on ElevatorCore South wall (X 2.65).");
            Assert.AreEqual(BackroomsLevel1Builder.BaseY + 1.05f, extinguisher.position.y, 0.05f, "Extinguisher must stay at its mounting height.");
            Assert.AreEqual(4.09f, extinguisher.position.z, 0.05f, "Ground-floor extinguisher must be mounted flush on ElevatorCore South wall (Z 4.09).");
            Transform upperExt = propsRoot.Find("BackroomsProp_FireExtinguisher_UpperFloor");
            Assert.IsNotNull(upperExt, "First-floor fire extinguisher missing.");
            Assert.AreEqual(6.09f, upperExt.position.x, 0.05f, "First-floor extinguisher must sit flush on Upper Waiting Area East wall (X 6.09).");
            Assert.AreEqual(-45.35f, upperExt.position.y, 0.05f, "First-floor extinguisher must sit at mounting height Y=-45.35.");
            Assert.AreEqual(6.80f, upperExt.position.z, 0.05f, "First-floor extinguisher must sit opposite the upper elevators (Z 6.80).");
            Transform expandedStains = hotelRoot.Find("Hotel_DampStains_Expanded");
            Assert.IsNotNull(expandedStains, "Expanded hotel damp stains subgroup missing.");
            Assert.AreEqual(14, expandedStains.childCount, "Expected 14 expanded damp stains across ground and first floors.");
            Transform extBody = extinguisher.Find("FireExtinguisher_Body");
            Assert.IsNotNull(extBody, "Extinguisher must have a cylinder body.");
            MeshFilter extBodyMesh = extBody.GetComponent<MeshFilter>();
            Assert.IsNotNull(extBodyMesh, "Extinguisher body must carry a MeshFilter.");
            Assert.AreEqual("Cylinder", extBodyMesh.sharedMesh.name, "Extinguisher body must be a cylinder, not a box prism.");
            Assert.IsNotNull(extinguisher.Find("FireExtinguisher_Label"), "Extinguisher must carry its printed label.");
            Assert.IsNotNull(extinguisher.Find("FireExtinguisher_Hose"), "Extinguisher must carry its hose.");
            Assert.IsNotNull(extinguisher.Find("FireExtinguisher_Gauge"), "Extinguisher must carry its pressure gauge.");
            Material labelMat = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.ExtinguisherLabelMatPath);
            Assert.IsNotNull(labelMat, "Extinguisher label material missing.");
            Assert.AreEqual(
                BackroomsLevel1Builder.ExtinguisherLabelTexPath,
                AssetDatabase.GetAssetPath(labelMat.GetTexture("_BaseMap")),
                "Extinguisher label material must reference the embedded label texture.");

            // Error audit (2026-11-30): z-fighting fixes — coplanar faces moved 5 mm apart.
            Transform beamMid = lobbyGroup.Find("Hotel_Lobby_Beam_Mid");
            Assert.IsNotNull(beamMid, "Lobby beam Mid missing.");
            Assert.AreEqual(0.29f, beamMid.localScale.x, 0.001f, "Beam Mid must be 0.29 wide (5 mm clear of the portal pier faces).");
            Transform beamSouth = lobbyGroup.Find("Hotel_Lobby_Beam_South");
            Assert.IsNotNull(beamSouth, "Lobby beam South missing.");
            Assert.AreEqual(BackroomsLevel1Builder.CeilingY - 0.175f, beamSouth.position.y, 0.001f, "Beam South must sit 5 mm lower (bottom faces no longer coplanar).");
            Transform transom101 = hotelRoot.Find("Hotel_GuestRoom_101/Hotel_Room101_CorridorWall_Transom");
            Assert.IsNotNull(transom101, "Room 101 doorway transom missing.");
            Assert.AreEqual(0.21f, transom101.localScale.z, 0.001f, "Doorway transoms must be 0.01 thinner (faces 5 mm inside the wall faces).");
            // Hotel_NorthWing_M1 is a child of Backrooms_Architecture (shell),
            // not of Hotel_GroundFloor_Architecture (hotelRoot) — the slab lookup
            // must start from shell, like the Room 111B slabs below.
            Transform nwFloor = shell.Find("Hotel_NorthWing_M1/NorthWing_Connection_Lobby/NorthWing_FloorSlab");
            Assert.IsNotNull(nwFloor, "NorthWing floor slab missing.");
            Assert.AreEqual(BackroomsLevel1Builder.BaseY - 0.155f, nwFloor.position.y, 0.001f, "NorthWing floor slab must sit 5 mm below the Backrooms floor top.");
            Transform nwCeilS = shell.Find("Hotel_NorthWing_M1/NorthWing_Connection_Lobby/NorthWing_CeilingSlab_South");
            Assert.IsNotNull(nwCeilS, "NorthWing south ceiling slab missing.");
            Assert.AreEqual(BackroomsLevel1Builder.CeilingY + 0.105f, nwCeilS.position.y, 0.001f, "NorthWing south ceiling slab must sit 5 mm above the Backrooms ceiling bottom.");
            Transform corrFloor = shell.Find("Hotel_Room111B_Anomaly/Room111B_EastCorridor/Room111B_EastCorr_FloorSlab");
            Assert.IsNotNull(corrFloor, "Room 111B east corridor floor slab missing.");
            Assert.AreEqual(BackroomsLevel1Builder.BaseY - 0.160f, corrFloor.position.y, 0.001f, "Room 111B floor slab must sit 5 mm below the NorthWing floor slab.");
            Transform corrCeil = shell.Find("Hotel_Room111B_Anomaly/Room111B_EastCorridor/Room111B_EastCorr_CeilingSlab");
            Assert.IsNotNull(corrCeil, "Room 111B east corridor ceiling slab missing.");
            Assert.AreEqual(BackroomsLevel1Builder.CeilingY + 0.107f, corrCeil.position.y, 0.001f, "Room 111B ceiling slab must sit 5 mm above the NorthWing ceiling slabs.");

            // Error audit (2026-11-30): the HABITACIONES sign read backwards from
            // the corridor — it must now read correctly from BOTH sides.
            Transform signEast = signGroup.Find("Hotel_Sign_GuestRoomsWayfinding_EastFace");
            Transform signWest = signGroup.Find("Hotel_Sign_GuestRoomsWayfinding_WestFace");
            Assert.IsNotNull(signEast, "Guest-rooms sign east face missing.");
            Assert.IsNotNull(signWest, "Guest-rooms sign west face missing.");
            Assert.AreEqual(10.380f, signEast.position.x, 0.001f, "Sign east face must sit 5 mm east of the cube.");
            Assert.AreEqual(10.350f, signWest.position.x, 0.001f, "Sign west face must sit 5 mm west of the cube.");
            Assert.Greater(Vector3.Dot(signEast.forward, Vector3.right), 0.999f, "Sign east face must face east (readable from the lobby).");
            Assert.Greater(Vector3.Dot(signWest.forward, Vector3.left), 0.999f, "Sign west face must face west (readable from the corridor).");
            // Second visual error (2026-12-01): the quads read mirrored because the
            // procedural decal quad's UVs are mirrored relative to a cube face — the
            // migrate must wire them to the DEDICATED pre-flipped material, not the
            // shared SignGuestRooms material (whose cube faces read fine).
            Material facesMat = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.SignGuestRoomsFacesMatPath);
            Assert.IsNotNull(facesMat, "Guest-rooms sign faces material missing.");
            Assert.AreEqual(facesMat, signEast.GetComponent<Renderer>().sharedMaterial, "Sign east face must use the dedicated pre-flipped faces material.");
            Assert.AreEqual(facesMat, signWest.GetComponent<Renderer>().sharedMaterial, "Sign west face must use the dedicated pre-flipped faces material.");
            Assert.AreEqual(-1f, facesMat.GetTextureScale("_BaseMap").x, 0.001f, "Faces texture must be pre-flipped horizontally (scale.x -1).");
            Assert.AreEqual(1f, facesMat.GetTextureOffset("_BaseMap").x, 0.001f, "Faces texture offset.x must be 1 with the horizontal flip.");

            // White-line fix (2026-12-01, second visual error): the doorway side
            // walls used to extend 55 mm into the opening past the dark jambs,
            // exposing a strip of near-white plaster/concrete that read as a thin
            // bright white line on every door frame (and the solid wall collider
            // intruded into the doorway). After the migrate the side walls must
            // end exactly flush at the opening — Room 101 (X-variant, door
            // -1.14..0.26), Room 109 interconnect (Z-variant, door 30.0..31.3),
            // and the hotel entrance arch piers (opening Z 6.8..10.8).
            Transform r101Left = hotelRoot.Find("Hotel_GuestRoom_101/Hotel_Room101_CorridorWall_Left");
            Transform r101Right = hotelRoot.Find("Hotel_GuestRoom_101/Hotel_Room101_CorridorWall_Right");
            Assert.IsNotNull(r101Left, "Room 101 corridor wall left segment missing.");
            Assert.IsNotNull(r101Right, "Room 101 corridor wall right segment missing.");
            Assert.LessOrEqual(r101Left.GetComponent<Renderer>().bounds.max.x, -1.14f + 0.001f, "Room 101 left wall must end flush at the door (no white plaster past the jamb into the opening).");
            Assert.GreaterOrEqual(r101Right.GetComponent<Renderer>().bounds.min.x, 0.26f - 0.001f, "Room 101 right wall must start flush at the door (no white plaster past the jamb into the opening).");
            Transform r109South = shell.Find("Hotel_NorthWing_M1/NorthWing_GuestRooms_107_110/Hotel_GuestRoom_109/Hotel_Room109_InterconnectWallW_South");
            Transform r109North = shell.Find("Hotel_NorthWing_M1/NorthWing_GuestRooms_107_110/Hotel_GuestRoom_109/Hotel_Room109_InterconnectWallW_North");
            Assert.IsNotNull(r109South, "Room 109 interconnect wall south segment missing.");
            Assert.IsNotNull(r109North, "Room 109 interconnect wall north segment missing.");
            Assert.LessOrEqual(r109South.GetComponent<Renderer>().bounds.max.z, 30.0f + 0.001f, "Room 109 south wall must end flush at the door (Z-variant).");
            Assert.GreaterOrEqual(r109North.GetComponent<Renderer>().bounds.min.z, 31.3f - 0.001f, "Room 109 north wall must start flush at the door (Z-variant).");
            Transform archPierS = hotelRoot.Find("Hotel_Entrance_Vestibule/Hotel_Entrance_ArchPierS");
            Transform archPierN = hotelRoot.Find("Hotel_Entrance_Vestibule/Hotel_Entrance_ArchPierN");
            Assert.IsNotNull(archPierS, "Entrance arch south pier missing.");
            Assert.IsNotNull(archPierN, "Entrance arch north pier missing.");
            Assert.LessOrEqual(archPierS.GetComponent<Renderer>().bounds.max.z, 6.8f + 0.001f, "Entrance arch south pier must end flush at the opening (no white concrete past the PortalTrim).");
            Assert.GreaterOrEqual(archPierN.GetComponent<Renderer>().bounds.min.z, 10.8f - 0.001f, "Entrance arch north pier must start flush at the opening (no white concrete past the PortalTrim).");

            // Elevator regression (2026-11-30): the architecture migrate
            // re-enabled the legacy static Bay 1/Bay 2 door leaves' colliders
            // via EnsureHotelBox (keepCollider: true forces col.enabled =
            // true), undoing the 07.29 DoorsBuilder disable — the leaves
            // became invisible walls across the doorway and the player could
            // no longer enter Bay 1. The migrate must re-apply the disable,
            // so the static leaves stay mesh-off + collider-off while the
            // working 07.29 doors control passage.
            Transform doorsRoot = shell.Find(BackroomsLevel1Builder.UpperPassengerElevatorDoorsRootName);
            Assert.IsNotNull(doorsRoot, "Working 07.29 elevator doors root missing.");
            Transform lowerLanding = doorsRoot.Find("Bay1Doors_LowerLanding");
            Assert.IsNotNull(lowerLanding, "Working Bay 1 lower landing doors missing.");
            Transform lowerFast = lowerLanding.Find("LowerDoor_FastLeaf");
            Transform lowerSlow = lowerLanding.Find("LowerDoor_SlowLeaf");
            Assert.IsNotNull(lowerFast, "Working Bay 1 lower fast door leaf missing.");
            Assert.IsNotNull(lowerSlow, "Working Bay 1 lower slow door leaf missing.");
            Assert.IsTrue(lowerFast.GetComponent<BoxCollider>() != null && lowerFast.GetComponent<BoxCollider>().enabled,
                "Working Bay 1 fast leaf must keep its collider enabled.");
            Assert.IsTrue(lowerSlow.GetComponent<BoxCollider>() != null && lowerSlow.GetComponent<BoxCollider>().enabled,
                "Working Bay 1 slow leaf must keep its collider enabled.");
            Transform elevGroup = hotelRoot.Find("Hotel_Elevator_Core");
            Assert.IsNotNull(elevGroup, "Hotel_Elevator_Core missing.");
            AssertStaticElevatorLeafDisabled(elevGroup, "Hotel_ElevatorBay_1_DoorLeafS");
            AssertStaticElevatorLeafDisabled(elevGroup, "Hotel_ElevatorBay_1_DoorLeafN");
            AssertStaticElevatorLeafDisabled(elevGroup, "Hotel_ElevatorBay_2_DoorLeafS");
            AssertStaticElevatorLeafDisabled(elevGroup, "Hotel_ElevatorBay_2_DoorLeafN");
            Transform bay1Seam = elevGroup.Find("Hotel_ElevatorBay_1_CenterSeam");
            Assert.IsNotNull(bay1Seam, "Bay 1 center seam missing.");
            Assert.IsFalse(bay1Seam.GetComponent<MeshRenderer>().enabled, "Bay 1 center seam mesh must stay disabled.");
            Transform bay1HallPanel = doorsRoot.Find("Bay1Door_Interact_LowerHallPanel");
            Assert.IsNotNull(bay1HallPanel, "Bay 1 lower hall interactable missing.");
            Assert.IsNotNull(bay1HallPanel.GetComponent<RemanenciaElevatorDoorInteractable>(),
                "Bay 1 lower hall panel must carry the door interactable (player presses E to open).");
            Transform cabinRoot = shell.Find(BackroomsLevel1Builder.UpperPassengerElevatorCabinRootName);
            Assert.IsNotNull(cabinRoot, "Passenger elevator cabin root missing.");

            // Method change (2026-11-30): helpers must PRESERVE the state of
            // existing objects. Re-running the broad architecture rebuild
            // ALONE — without the pilot migrate's elevator re-apply safety
            // net — must NOT re-enable a deliberately disabled collider.
            // This is the exact 2026-11-30 elevator regression: EnsureHotelBox
            // used to force col.enabled = true on existing objects, turning
            // the 07.29-disabled static leaves into invisible walls.
            BackroomsLevel1Builder.MigrateRemanenciaHotelArchitectureInOpenScene(scene);
            AssertStaticElevatorLeafDisabled(elevGroup, "Hotel_ElevatorBay_1_DoorLeafS");
            AssertStaticElevatorLeafDisabled(elevGroup, "Hotel_ElevatorBay_1_DoorLeafN");
            AssertStaticElevatorLeafDisabled(elevGroup, "Hotel_ElevatorBay_2_DoorLeafS");
            AssertStaticElevatorLeafDisabled(elevGroup, "Hotel_ElevatorBay_2_DoorLeafN");

            // Ceiling holes sealed (2026-11-30): the two missing-tile black
            // voids + crooked falling panels are gone; the continuous
            // Backrooms_Ceiling slab underneath is intact.
            Assert.IsNull(shell.Find("Backrooms_MissingTileVoid"), "Sealed ceiling hole: no missing-tile void must remain.");
            Assert.IsNull(shell.Find("Backrooms_CrookedCeilingTile"), "Sealed ceiling hole: no crooked falling panel must remain.");
            Transform ceilingTf = shell.Find("Backrooms_Ceiling");
            Assert.IsNotNull(ceilingTf, "Backrooms_Ceiling slab missing.");
            Assert.IsNotNull(ceilingTf.GetComponent<Collider>(), "Ceiling collider must remain intact after sealing the holes.");

            // Idempotency: re-running the pilot migration must not duplicate or remove objects.
            int pilotTransformCount = root.GetComponentsInChildren<Transform>(includeInactive: true).Length;
            int pilotLightCount = root.GetComponentsInChildren<Light>(includeInactive: true).Length;
            BackroomsLevel1Builder.MigrateReceptionAmbiencePilotInOpenScene(scene);
            Assert.AreEqual(pilotTransformCount, root.GetComponentsInChildren<Transform>(includeInactive: true).Length,
                "Re-running the pilot migration must not duplicate or remove objects.");
            Assert.AreEqual(pilotLightCount, root.GetComponentsInChildren<Light>(includeInactive: true).Length,
                "Re-running the pilot migration must preserve exact light count.");

            Assert.IsTrue(BackroomsLevel1Builder.RunVerificationChecks(), "BackroomsLevel1Builder.RunVerificationChecks() must pass.");

            // Reload clean scene from disk so dirty in-memory state does not leak
            EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);

            // Verify guard rejects a non-target scene
            Scene emptyScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Assert.Throws<InvalidOperationException>(
                () => BackroomsLevel1Builder.MigrateReceptionAmbiencePilotInOpenScene(emptyScene),
                "Pilot migration must refuse to operate on scenes other than BackroomsLevel1Scene.unity.");
        }

        private static void AssertSurfaceMaterialNonMustard(string matPath, string expectedTexPath, float maxYellowExcess)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Assert.IsNotNull(mat, $"Missing material at {matPath}.");

            Texture tex = mat.GetTexture("_BaseMap");
            Assert.IsNotNull(tex, $"Material '{matPath}' missing _BaseMap.");
            Assert.AreEqual(expectedTexPath, AssetDatabase.GetAssetPath(tex), $"Material '{matPath}' should reference '{expectedTexPath}'.");

            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", expectedTexPath));
            Assert.IsTrue(File.Exists(fullPath), $"Missing PNG texture on disk at {fullPath}.");

            Texture2D raw = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                Assert.IsTrue(raw.LoadImage(File.ReadAllBytes(fullPath)), $"Failed to decode PNG at {expectedTexPath}.");
                Assert.GreaterOrEqual(raw.width, 512, $"Re-authored texture '{expectedTexPath}' should be at least 512px wide.");
                Assert.GreaterOrEqual(raw.height, 512, $"Re-authored texture '{expectedTexPath}' should be at least 512px tall.");

                Color32[] pixels = raw.GetPixels32();
                double rSum = 0, gSum = 0, bSum = 0;
                for (int i = 0; i < pixels.Length; i++)
                {
                    rSum += pixels[i].r / 255.0;
                    gSum += pixels[i].g / 255.0;
                    bSum += pixels[i].b / 255.0;
                }
                double n = pixels.Length;
                Color tint = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                float avgR = (float)(rSum / n) * tint.r;
                float avgG = (float)(gSum / n) * tint.g;
                float avgB = (float)(bSum / n) * tint.b;

                float luminance = 0.2126f * avgR + 0.7152f * avgG + 0.0722f * avgB;
                float yellowBias = Mathf.Min(avgR, avgG) - avgB;

                Assert.GreaterOrEqual(luminance, 0.25f, $"Surface '{matPath}' is too dark (lum={luminance:F3}).");
                Assert.LessOrEqual(luminance, 0.80f, $"Surface '{matPath}' is overly washed out (lum={luminance:F3}).");
                Assert.LessOrEqual(yellowBias, maxYellowExcess,
                    $"Surface '{matPath}' still shows excessive yellow/mustard bias (R={avgR:F3}, G={avgG:F3}, B={avgB:F3}, yellowBias={yellowBias:F3}).");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(raw);
            }
        }

        private static void AssertStaticElevatorLeafDisabled(Transform elevGroup, string leafName)
        {
            Transform leaf = elevGroup.Find(leafName);
            Assert.IsNotNull(leaf, $"Legacy static elevator leaf '{leafName}' missing.");
            MeshRenderer mr = leaf.GetComponent<MeshRenderer>();
            Assert.IsNotNull(mr, $"Legacy static elevator leaf '{leafName}' must carry a MeshRenderer.");
            Assert.IsFalse(mr.enabled, $"Legacy static elevator leaf '{leafName}' mesh must stay disabled (invisible).");
            BoxCollider col = leaf.GetComponent<BoxCollider>();
            Assert.IsTrue(col == null || !col.enabled,
                $"Legacy static elevator leaf '{leafName}' collider must stay disabled — an enabled collider is an invisible wall across the doorway.");
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == rootName) return go;
            }
            return null;
        }
    }
}
