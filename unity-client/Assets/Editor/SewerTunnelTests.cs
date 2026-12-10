using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class SewerTunnelTests
    {
        private const string ScenePath = SewerTunnelBuilder.ScenePath;

        [Test]
        public void SewerTunnelScene_IsEnabledInBuildSettings()
        {
            bool found = false;
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (string.Equals(s.path, ScenePath, System.StringComparison.OrdinalIgnoreCase))
                {
                    found = true;
                    Assert.IsTrue(s.enabled, "SewerTunnelScene must be enabled in Build Settings.");
                }
            }
            Assert.IsTrue(found, "SewerTunnelScene must be listed in Build Settings.");
        }

        [Test]
        public void SewerTunnel_Migrate_CreatesRootIdempotently()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            SewerTunnelBuilder.MigrateInOpenScene(scene);
            GameObject root = GameObject.Find(SewerTunnelBuilder.TunnelRootName);
            Assert.IsNotNull(root, "SewerTunnel_Root missing after migrate.");

            // A second migrate must not duplicate the root.
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            int count = 0;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == SewerTunnelBuilder.TunnelRootName) count++;
            }
            Assert.AreEqual(1, count, "Migrate must be idempotent: exactly one SewerTunnel_Root.");
        }
    }
}
