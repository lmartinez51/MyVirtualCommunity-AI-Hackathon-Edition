using System;
using MyVirtualCommunity.Client.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent migration for BackroomsLevel1Scene.unity:
    /// 1. Removes every item &amp; descriptor card inside Room 103 (RealityBridge_PayphoneTerminal, BackroomsProp_CardboardStack).
    /// 2. Wires RemanenciaElevatorShaftFallAudio onto Hotel_Elevator_Core for height-scaled Bay 2 elevator shaft fall audio.
    /// </summary>
    public static class Room103AndElevatorFallMigration
    {
        private const string ScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";

        [MenuItem("MyVirtualCommunity/Remanencia/Apply Room 103 Cleanup & Elevator Fall Audio")]
        public static void ApplyAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new InvalidOperationException($"Failed to open {ScenePath}.");

            int removed = 0;
            string[] room103Items =
            {
                "RealityBridge_PayphoneTerminal",
                "BackroomsProp_CardboardStack"
            };
            for (int i = 0; i < room103Items.Length; i++)
            {
                GameObject go = GameObject.Find(room103Items[i]);
                if (go != null)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                    removed++;
                }
            }

            // Wire height-scaled falling audio onto Hotel_Elevator_Core (Bay 2 out-of-service shaft)
            GameObject elevCore = GameObject.Find("Hotel_Elevator_Core");
            bool wired = false;
            if (elevCore != null)
            {
                var fallAudio = elevCore.GetComponent<RemanenciaElevatorShaftFallAudio>();
                if (fallAudio == null)
                {
                    fallAudio = elevCore.AddComponent<RemanenciaElevatorShaftFallAudio>();
                }
                EditorUtility.SetDirty(fallAudio);
                wired = true;
            }
            else
            {
                Debug.LogWarning("[Room103AndElevatorFallMigration] Hotel_Elevator_Core not found.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Failed to save {ScenePath}.");
            AssetDatabase.SaveAssets();
            Debug.Log($"[Room103AndElevatorFallMigration] Done: removedRoom103Items={removed}, wiredFallAudio={wired}");
        }
    }
}
