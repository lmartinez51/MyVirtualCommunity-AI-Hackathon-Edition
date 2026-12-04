using System;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Targeted, idempotent scene migration for Implementation 07.39 (Remanencia Temporal Optical Reveal).
    /// Modifies ONLY RealityBridge_LaptopWorkstation inside Assets/Scenes/BackroomsLevel1Scene.unity.
    /// Never calls BuildBackroomsLevel1Scene() and preserves all lighting and hierarchy invariants.
    /// </summary>
    public static class RemanenciaOpticalRevealMigration
    {
        private const string ScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private const string WorkstationPath = "BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation";
        private const string AuxPhoneName = "Hotel_AuxDeskPhone";
        private const string PhoneMatPath = "Assets/Settings/Hotel_AuxDeskPhone_Mat.mat";

        [MenuItem("MyVirtualCommunity/Remanencia/07.39 Apply Temporal Optical Reveal Prototype")]
        public static void ApplyToBackroomsScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Could not open scene: {ScenePath}");
            }

            GameObject workstation = GameObject.Find(WorkstationPath);
            if (workstation == null)
            {
                throw new InvalidOperationException($"Missing required workstation object: {WorkstationPath}");
            }

            Transform laptopTr = workstation.transform.Find("RealityBridge_Laptop");
            if (laptopTr == null)
            {
                throw new InvalidOperationException("Missing RealityBridge_Laptop under RealityBridge_LaptopWorkstation.");
            }

            Transform screenTr = laptopTr.Find("Laptop_LidPivot/Laptop_DisplayScreen");
            if (screenTr == null)
            {
                throw new InvalidOperationException("Missing Laptop_DisplayScreen under Laptop_LidPivot.");
            }

            MeshRenderer screenRenderer = screenTr.GetComponent<MeshRenderer>();
            if (screenRenderer == null)
            {
                throw new InvalidOperationException("Laptop_DisplayScreen has no MeshRenderer.");
            }

            Shader revealShader = Shader.Find("Remanencia/TemporalOpticalReveal");
            if (revealShader == null)
            {
                throw new InvalidOperationException("Shader 'Remanencia/TemporalOpticalReveal' not found.");
            }

            // 1. Attach/configure RemanenciaTemporalOpticalReveal on RealityBridge_Laptop
            RemanenciaTemporalOpticalReveal reveal = laptopTr.GetComponent<RemanenciaTemporalOpticalReveal>();
            if (reveal == null)
            {
                reveal = laptopTr.gameObject.AddComponent<RemanenciaTemporalOpticalReveal>();
            }
            reveal.TargetScreenRenderer = screenRenderer;
            reveal.RevealShader = revealShader;
            reveal.DevelopmentOptInEnabled = true;
            reveal.MessagePayload = "111-B";
            reveal.ModulationDepthM = RemanenciaTemporalOpticalReveal.DefaultValidatedDepthM;
            EditorUtility.SetDirty(reveal);

            // 2. Create/update auxiliary 1990s-style vintage desk telephone on the right side of the desk
            Transform existingPhone = workstation.transform.Find(AuxPhoneName);
            if (existingPhone != null)
            {
                UnityEngine.Object.DestroyImmediate(existingPhone.gameObject);
            }

            GameObject phoneRoot = BuildAuxVintageDeskPhone(workstation.transform);
            RemanenciaAuxDeskPhone auxPhone = phoneRoot.GetComponent<RemanenciaAuxDeskPhone>();

            // 3. Attach/configure isolated sequence controller on RealityBridge_LaptopWorkstation
            RemanenciaOpticalRevealSequence sequence = workstation.GetComponent<RemanenciaOpticalRevealSequence>();
            if (sequence == null)
            {
                sequence = workstation.AddComponent<RemanenciaOpticalRevealSequence>();
            }
            sequence.OpticalReveal = reveal;
            sequence.AuxDeskPhone = auxPhone;
            sequence.ProximityAnchor = workstation.transform;
            sequence.ProximityRadius = 2.6f;
            sequence.RevealStartDelaySeconds = 2.0f;
            sequence.RevealDurationSeconds = 30.0f;
            EditorUtility.SetDirty(sequence);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Remanencia 07.39] Temporal optical reveal prototype applied and saved to BackroomsLevel1Scene.unity.");
        }

        private static GameObject BuildAuxVintageDeskPhone(Transform workstationParent)
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>(PhoneMatPath);
            if (bodyMat == null)
            {
                bodyMat = new Material(litShader) { name = "Hotel_AuxDeskPhone_Mat" };
                if (bodyMat.HasProperty("_BaseColor")) bodyMat.SetColor("_BaseColor", new Color(0.18f, 0.17f, 0.16f, 1f));
                if (bodyMat.HasProperty("_Smoothness")) bodyMat.SetFloat("_Smoothness", 0.25f);
                AssetDatabase.CreateAsset(bodyMat, PhoneMatPath);
            }

            // Desk_Top sits at local Y=0.74, height=0.05 -> surface at Y=0.765; laptop is at X=-0.06.
            // Place compact 1990s desk phone cleanly on the right side of the desk (X=+0.42, Z=+0.06).
            GameObject root = new GameObject(AuxPhoneName);
            root.transform.SetParent(workstationParent, false);
            root.transform.localPosition = new Vector3(0.42f, 0.765f, 0.06f);
            root.transform.localRotation = Quaternion.Euler(0f, -18f, 0f);
            root.AddComponent<RemanenciaAuxDeskPhone>();

            CreatePhonePart("AuxPhone_Base", root.transform, new Vector3(0f, 0.032f, 0f), new Vector3(0.16f, 0.064f, 0.19f), Quaternion.identity, bodyMat);
            CreatePhonePart("AuxPhone_KeypadSlope", root.transform, new Vector3(0f, 0.068f, -0.025f), new Vector3(0.13f, 0.014f, 0.10f), Quaternion.Euler(18f, 0f, 0f), bodyMat);
            CreatePhonePart("AuxPhone_CradleL", root.transform, new Vector3(-0.055f, 0.078f, 0.055f), new Vector3(0.018f, 0.032f, 0.030f), Quaternion.identity, bodyMat);
            CreatePhonePart("AuxPhone_CradleR", root.transform, new Vector3(0.055f, 0.078f, 0.055f), new Vector3(0.018f, 0.032f, 0.030f), Quaternion.identity, bodyMat);
            CreatePhonePart("AuxPhone_HandsetBar", root.transform, new Vector3(0f, 0.102f, 0.055f), new Vector3(0.19f, 0.026f, 0.036f), Quaternion.identity, bodyMat);
            CreatePhonePart("AuxPhone_HandsetEarL", root.transform, new Vector3(-0.088f, 0.092f, 0.055f), new Vector3(0.044f, 0.042f, 0.044f), Quaternion.identity, bodyMat);
            CreatePhonePart("AuxPhone_HandsetMicR", root.transform, new Vector3(0.088f, 0.092f, 0.055f), new Vector3(0.044f, 0.042f, 0.044f), Quaternion.identity, bodyMat);

            return root;
        }

        private static void CreatePhonePart(
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localRotation = localRot;
            part.transform.localScale = localScale;
            Collider col = part.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            part.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
