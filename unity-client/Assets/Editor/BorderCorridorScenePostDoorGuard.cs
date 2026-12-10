using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Structural guard for BorderCorridorScene.unity after the Fase 2 tunnel door.
    ///
    /// Why this replaces the whole-file SHA-256: the whole-file hash cannot tell an
    /// INTENTIONAL scene change (the SewerTunnel_Door, approved in Fase 2) from an
    /// accidental regression, so it fails on every approved change to the surface
    /// world. This guard verifies instead, by reading the saved .unity file as
    /// text (no scene is opened, so it never disturbs the active scene):
    ///   - SewerTunnel_Door is present at (21.0, -3.20, 29.70) (the intentional change)
    ///   - EndGrate_Gardenias_East is intact (the grate the door preserves as cover)
    ///   - Underground_Sewer_Network_Root is intact (the sewer network root)
    /// The door's runtime behaviour is covered by SewerTunnelDoorTests; this guard
    /// verifies the door is in the saved scene and the key preserved structures
    /// are still there.
    /// </summary>
    public static class BorderCorridorScenePostDoorGuard
    {
        public const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";

        // Fase 2 door: north wall of Gardenias East (SewerTunnelDoorBuilder).
        public static readonly Vector3 DoorPosition = new Vector3(21.0f, -3.20f, 29.70f);
        private const float PositionTolerance = 0.01f;

        public static void AssertPostDoorState()
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ScenePath));
            Assert.IsTrue(File.Exists(fullPath), $"Expected scene at {fullPath}");
            string text = File.ReadAllText(fullPath);

            Assert.IsTrue(text.Contains("m_Name: SewerTunnel_Door"),
                "BorderCorridorScene.unity must contain the Fase 2 tunnel door SewerTunnel_Door.");
            Assert.IsTrue(text.Contains("m_Name: EndGrate_Gardenias_East"),
                "BorderCorridorScene.unity must keep EndGrate_Gardenias_East intact (the CLAUSURADO cover).");
            Assert.IsTrue(text.Contains("m_Name: Underground_Sewer_Network_Root"),
                "BorderCorridorScene.unity must keep Underground_Sewer_Network_Root intact.");

            AssertDoorPosition(text);
        }

        private static void AssertDoorPosition(string sceneText)
        {
            // Split the .unity YAML into documents. Each document starts with
            // "--- !u!<type> &<fileID>".
            var docs = new List<(string fileId, string type, string body)>();
            string currentFileId = null;
            string currentType = null;
            var currentBody = new System.Text.StringBuilder();
            foreach (string line in sceneText.Split('\n'))
            {
                string trimmed = line.TrimStart();
                if (trimmed.StartsWith("--- ", StringComparison.Ordinal))
                {
                    if (currentFileId != null)
                        docs.Add((currentFileId, currentType, currentBody.ToString()));
                    currentBody.Clear();
                    // Header form: --- !u!1 &12345678
                    int amp = trimmed.IndexOf('&');
                    int bang = trimmed.IndexOf("!u!", StringComparison.Ordinal);
                    currentFileId = amp >= 0 ? trimmed.Substring(amp + 1).Trim() : null;
                    currentType = bang >= 0 ? trimmed.Substring(bang, 4) : null;
                }
                else if (currentFileId != null)
                {
                    currentBody.AppendLine(line);
                }
            }
            if (currentFileId != null)
                docs.Add((currentFileId, currentType, currentBody.ToString()));

            // Find the SewerTunnel_Door GameObject document (!u!1) and its first
            // component (the Transform — Unity always lists it first).
            string transformFileId = null;
            foreach (var doc in docs)
            {
                if (doc.type != "!u!1") continue;
                if (!doc.body.Contains("m_Name: SewerTunnel_Door")) continue;
                int comp = doc.body.IndexOf("component: {fileID: ", StringComparison.Ordinal);
                Assert.IsTrue(comp >= 0, "SewerTunnel_Door GameObject has no components.");
                int start = comp + "component: {fileID: ".Length;
                int end = doc.body.IndexOf('}', start);
                Assert.IsTrue(end > start, "Could not parse SewerTunnel_Door Transform fileID.");
                transformFileId = doc.body.Substring(start, end - start).Trim();
                break;
            }
            Assert.IsNotNull(transformFileId, "SewerTunnel_Door GameObject not found in BorderCorridorScene.unity.");

            // Find that Transform document (!u!4) and read m_LocalPosition.
            string localPos = null;
            foreach (var doc in docs)
            {
                if (doc.fileId != transformFileId) continue;
                foreach (string line in doc.body.Split('\n'))
                {
                    string t = line.Trim();
                    if (t.StartsWith("m_LocalPosition:", StringComparison.Ordinal))
                    {
                        localPos = t.Substring("m_LocalPosition:".Length).Trim();
                        break;
                    }
                }
                if (localPos != null) break;
            }
            Assert.IsNotNull(localPos, $"Transform {transformFileId} of SewerTunnel_Door has no m_LocalPosition.");

            // Form: {x: 21, y: -3.2, z: 29.7}
            Vector3 actual = ParseVector3(localPos);
            Assert.AreEqual(DoorPosition.x, actual.x, PositionTolerance,
                $"SewerTunnel_Door X must be {DoorPosition.x} (got {actual.x}).");
            Assert.AreEqual(DoorPosition.y, actual.y, PositionTolerance,
                $"SewerTunnel_Door Y must be {DoorPosition.y} (got {actual.y}).");
            Assert.AreEqual(DoorPosition.z, actual.z, PositionTolerance,
                $"SewerTunnel_Door Z must be {DoorPosition.z} (got {actual.z}).");
        }

        private static Vector3 ParseVector3(string text)
        {
            // "{x: 21, y: -3.2, z: 29.7}" -> (21, -3.2, 29.7)
            float x = 0f, y = 0f, z = 0f;
            string inner = text.Trim().TrimStart('{').TrimEnd('}');
            foreach (string part in inner.Split(','))
            {
                string[] kv = part.Split(':');
                if (kv.Length != 2) continue;
                string key = kv[0].Trim();
                if (!float.TryParse(kv[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                    continue;
                if (key == "x") x = v;
                else if (key == "y") y = v;
                else if (key == "z") z = v;
            }
            return new Vector3(x, y, z);
        }
    }
}
