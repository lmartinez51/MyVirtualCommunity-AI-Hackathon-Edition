using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent Editor builder for the illegal Sewer Tunnel ("El Señor de Los Suelos").
    /// Phase 0: scene skeleton only (SewerTunnel_Root). Tunnel geometry (entrance ramp,
    /// east + north runs, rest chamber, generator, El Paso exit) lands in later phases
    /// via MigrateInOpenScene.
    /// </summary>
    public static class SewerTunnelBuilder
    {
        public const string ScenePath = "Assets/Scenes/SewerTunnelScene.unity";
        public const string TunnelRootName = "SewerTunnel_Root";

        [MenuItem("My Virtual Community/Remanencia/Migrate Sewer Tunnel")]
        public static void MigrateSewerTunnelAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {ScenePath}.");
            }

            MigrateInOpenScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save {ScenePath}.");
            }

            Debug.Log("[SewerTunnelBuilder] Sewer Tunnel migrated and saved cleanly.");
        }

        public static void MigrateInOpenScene(Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Refusing migration outside {ScenePath}.");
            }

            // Phase 0: only ensure the tunnel root exists. Creates it if missing,
            // never destroys or disables anything (state-preserving).
            GameObject root = GameObject.Find(TunnelRootName);
            if (root == null)
            {
                root = new GameObject(TunnelRootName);
            }
        }
    }
}
