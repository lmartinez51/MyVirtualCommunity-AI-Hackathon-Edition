using System;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Targeted, idempotent scene migration for Implementation 07.39A (Direct CCTV Temporal Optical Reveal).
    /// Configures CctvFrame_Feed for automatic, indefinite ORE-03 temporal modulation and disables
    /// the previous 07.39 laptop/phone components without deleting or moving any objects.
    /// </summary>
    public static class RemanenciaOpticalRevealMigration
    {
        private const string ScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private const string CctvFeedPath = "BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed";
        private const string WorkstationPath = "BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation";

        [MenuItem("MyVirtualCommunity/Remanencia/07.39A Apply Direct CCTV Temporal Reveal")]
        public static void ApplyCctvReveal0739AToBackroomsScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Could not open scene: {ScenePath}");
            }

            // 1. Configure CctvFrame_Feed directly
            GameObject cctvFeed = GameObject.Find(CctvFeedPath);
            if (cctvFeed == null)
            {
                throw new InvalidOperationException($"Missing required CCTV feed object: {CctvFeedPath}");
            }

            MeshRenderer feedRenderer = cctvFeed.GetComponent<MeshRenderer>();
            if (feedRenderer == null)
            {
                throw new InvalidOperationException("CctvFrame_Feed has no MeshRenderer.");
            }

            Shader revealShader = Shader.Find("Remanencia/TemporalOpticalReveal");
            if (revealShader == null)
            {
                throw new InvalidOperationException("Shader 'Remanencia/TemporalOpticalReveal' not found.");
            }

            RemanenciaTemporalOpticalReveal cctvReveal = cctvFeed.GetComponent<RemanenciaTemporalOpticalReveal>();
            if (cctvReveal == null)
            {
                cctvReveal = cctvFeed.AddComponent<RemanenciaTemporalOpticalReveal>();
            }
            cctvReveal.enabled = true;
            cctvReveal.TargetScreenRenderer = feedRenderer;
            cctvReveal.RevealShader = revealShader;
            cctvReveal.ScreenAspect = RemanenciaTemporalOpticalReveal.CctvFeedAspect;
            cctvReveal.FrontFaceNormalSign = 1.0f; // Verified local +Z front face on CctvFrame_Feed
            // Validated surveillance station optical settings (0a67866): payload "108-B",
            // depth 0.150 (MinValidatedDepthM), no horizontal flip. Do not revert these to
            // the original 07.39A values ("111-B" / 0.174 / flip) or the station tests break.
            cctvReveal.FlipHorizontalUv = false;
            cctvReveal.AutoStartOnLoad = true;
            cctvReveal.MessagePayload = "108-B";
            cctvReveal.ModulationDepthM = RemanenciaTemporalOpticalReveal.MinValidatedDepthM;
            EditorUtility.SetDirty(cctvReveal);

            // 2. Isolate & disable previous 07.39 laptop/phone components without deleting or moving any object
            GameObject workstation = GameObject.Find(WorkstationPath);
            if (workstation != null)
            {
                RemanenciaOpticalRevealSequence seq = workstation.GetComponent<RemanenciaOpticalRevealSequence>();
                if (seq != null)
                {
                    seq.enabled = false;
                    EditorUtility.SetDirty(seq);
                }

                Transform laptopTr = workstation.transform.Find("RealityBridge_Laptop");
                if (laptopTr != null)
                {
                    RemanenciaTemporalOpticalReveal laptopReveal = laptopTr.GetComponent<RemanenciaTemporalOpticalReveal>();
                    if (laptopReveal != null)
                    {
                        laptopReveal.AutoStartOnLoad = false;
                        laptopReveal.enabled = false;
                        EditorUtility.SetDirty(laptopReveal);
                    }
                }

                Transform auxPhoneTr = workstation.transform.Find("Hotel_AuxDeskPhone");
                if (auxPhoneTr != null)
                {
                    RemanenciaAuxDeskPhone auxPhone = auxPhoneTr.GetComponent<RemanenciaAuxDeskPhone>();
                    if (auxPhone != null)
                    {
                        auxPhone.enabled = false;
                        EditorUtility.SetDirty(auxPhone);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Remanencia 07.39A] Direct CCTV temporal reveal applied on CctvFrame_Feed; laptop & aux phone disabled.");
        }
    }
}
