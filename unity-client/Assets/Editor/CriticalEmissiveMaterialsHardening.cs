using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Re-affirms the 8 critical emissive materials (hotel lights + vault LED).
    ///
    /// Problem: local re-serialization can silently drop the _EMISSION keyword
    /// (and/or zero the _EmissionColor) from a .mat file. It happened twice to
    /// West_SecretVault_SafeLedAmber, and the test
    /// WesternExpansion_CriticalMaterialsRetainEmissionBlendingAndQueues catches
    /// it and blocks the build. The migrate now self-heals this drift instead
    /// of relying on a manual `git checkout` of the .mat.
    ///
    /// Called at the start of SewerTunnelBuilder.MigrateInOpenScene, BEFORE the
    /// tunnel geometry is built, so it runs whenever Lorenzo executes the
    /// migrate on the tunnel branch — and, critically, BEFORE the tests run:
    /// migrate and tests execute in separate Unity processes (the frozen
    /// one-liner launches each with its own Start-Process), so the repair must
    /// be persisted to disk with AssetDatabase.SaveAssets() — an in-memory-only
    /// fix would be lost when the migrate process exits and the test would
    /// still fail.
    ///
    /// Scope is deliberately narrow: only the _EMISSION keyword and a black
    /// _EmissionColor are repaired. Blending and render queues are NOT touched
    /// (they are separate asserts of the same test and are not the drift
    /// problem).
    /// </summary>
    public static class CriticalEmissiveMaterialsHardening
    {
        // The 8 critical emissive materials, in load order. Values verified
        // against the remote .mat files on feat/tunel-alcantarillado.
        public static readonly string[] CriticalMaterialPaths = new[]
        {
            "Assets/Settings/Remanencia_Level0_UtilityWarmOn.mat",
            "Assets/Settings/Backrooms_FluorescentOn.mat",
            "Assets/Settings/Remanencia_ElevatorCallButton_Lit.mat",
            "Assets/Settings/Remanencia_ElevatorIndicator_Active.mat",
            "Assets/Settings/Remanencia_ElevatorIndicator_SinServicio.mat",
            "Assets/Settings/Remanencia_Level0_LightwellDiffuser.mat",
            "Assets/Settings/Remanencia_Threshold_OvercastHaze.mat",
            "Assets/Settings/West_SecretVault_SafeLedAmber.mat",
        };

        // Correct _EmissionColor per material, same order as CriticalMaterialPaths.
        // HDR values (> 1) are intentional — these are the values the .mat files
        // carry on the remote branch.
        private static readonly Color[] CriticalEmissionColors = new[]
        {
            new Color(2.0640001f, 1.677f, 1.075f, 2.15f),        // Remanencia_Level0_UtilityWarmOn
            new Color(1.9739999f, 2.162f, 2.303f, 2.35f),        // Backrooms_FluorescentOn
            new Color(1.296f, 0.837f, 0.27f, 1.35f),             // Remanencia_ElevatorCallButton_Lit
            new Color(1.392f, 0.92800003f, 0.348f, 1.45f),       // Remanencia_ElevatorIndicator_Active
            new Color(1.3299999f, 0.336f, 0.22399999f, 1.4f),    // Remanencia_ElevatorIndicator_SinServicio
            new Color(0.36799997f, 0.414f, 0.47149998f, 1.15f),  // Remanencia_Level0_LightwellDiffuser
            new Color(0.74f, 0.78f, 0.82f, 1f),                 // Remanencia_Threshold_OvercastHaze
            new Color(2.4f, 1.488f, 0.24000001f, 2.4f),          // West_SecretVault_SafeLedAmber
        };

        // Below this summed RGB a material's emission is treated as black (drifted).
        private const float BlackEmissionThreshold = 0.01f;

        /// <summary>
        /// Re-enables _EMISSION on every critical material and restores a black
        /// _EmissionColor to its correct value. Missing materials only log a
        /// warning — the migrate must not fail because one material is absent.
        /// Persists the repair to disk (AssetDatabase.SaveAssets) so it survives
        /// into the separate test process.
        /// </summary>
        public static void EnsureCriticalEmissiveMaterials()
        {
            int restoredColors = 0;
            int missing = 0;

            for (int i = 0; i < CriticalMaterialPaths.Length; i++)
            {
                string path = CriticalMaterialPaths[i];
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    Debug.LogWarning($"[CriticalEmissiveMaterialsHardening] Critical emissive material missing, skipping: {path}");
                    missing++;
                    continue;
                }

                mat.EnableKeyword("_EMISSION");

                // Belt and suspenders: EnableKeyword alone did NOT reliably persist
                // the keyword to the .mat file — Remanencia_Threshold_OvercastHaze
                // lost _EMISSION again even after this helper ran (in the migrate
                // AND in the hardening test that calls the helper and then checks).
                // Directly edit the serialized m_ValidKeywords / m_InvalidKeywords
                // so the keyword is in the file on disk, not just in memory.
                EnsureKeywordInSerializedKeywords(mat, "_EMISSION");

                if (mat.HasProperty("_EmissionColor"))
                {
                    Color emission = mat.GetColor("_EmissionColor");
                    if (emission.r + emission.g + emission.b <= BlackEmissionThreshold)
                    {
                        mat.SetColor("_EmissionColor", CriticalEmissionColors[i]);
                        restoredColors++;
                    }
                }

                EditorUtility.SetDirty(mat);
            }

            // CRITICAL: persist to disk. Migrate and tests run in separate Unity
            // processes, so without this the repair dies with the migrate process
            // and the emission test still fails.
            AssetDatabase.SaveAssets();

            // Verify on disk and repair by direct file edit if needed.
            // EnableKeyword + SerializedObject did NOT reliably persist for
            // West_SecretVault_SafeLedAmber (3rd drift: the hardening test
            // itself, which calls this helper and then checks, still failed
            // on it, while Threshold_OvercastHaze was repaired by the
            // SerializedObject fix). So if a .mat file still lacks the keyword
            // after the API fix, the file text itself is edited and the asset
            // reimported. This runs only when the API fix did not stick.
            int yamlFixed = 0;
            foreach (string path in CriticalMaterialPaths)
            {
                if (EnsureEmissionKeywordInMatFile(path, "_EMISSION"))
                    yamlFixed++;
            }

            Debug.Log($"[CriticalEmissiveMaterialsHardening] Checked {CriticalMaterialPaths.Length} critical emissive materials " +
                      $"({restoredColors} emission color(s) restored, {missing} missing, {yamlFixed} file(s) repaired by direct .mat edit).");
        }

        /// <summary>
        /// Directly ensures a keyword is in the material's serialized
        /// m_ValidKeywords and absent from m_InvalidKeywords. EnableKeyword
        /// alone does not reliably persist to the .mat file (Threshold_OvercastHaze
        /// lost _EMISSION even after this helper ran), so the serialized lists
        /// are edited explicitly and applied.
        /// </summary>
        private static void EnsureKeywordInSerializedKeywords(Material mat, string keyword)
        {
            SerializedObject so = new SerializedObject(mat);
            SerializedProperty valid = so.FindProperty("m_ValidKeywords");
            SerializedProperty invalid = so.FindProperty("m_InvalidKeywords");
            if (valid == null || invalid == null) return;

            bool changed = false;
            for (int k = invalid.arraySize - 1; k >= 0; k--)
            {
                if (invalid.GetArrayElementAtIndex(k).stringValue == keyword)
                {
                    invalid.DeleteArrayElementAtIndex(k);
                    changed = true;
                }
            }
            bool hasValid = false;
            for (int k = 0; k < valid.arraySize; k++)
            {
                if (valid.GetArrayElementAtIndex(k).stringValue == keyword) { hasValid = true; break; }
            }
            if (!hasValid)
            {
                valid.arraySize++;
                valid.GetArrayElementAtIndex(valid.arraySize - 1).stringValue = keyword;
                changed = true;
            }
            if (changed) so.ApplyModifiedProperties();
        }

        /// <summary>
        /// Last-resort repair: ensures a keyword is in the .mat file's
        /// m_ValidKeywords (and absent from m_InvalidKeywords) by editing the
        /// file text directly, then reimports the asset so the in-memory
        /// material reflects the file. Used when EnableKeyword +
        /// SerializedObject do not persist (observed with
        /// West_SecretVault_SafeLedAmber: the keyword was still missing from
        /// the file after both). Returns true if the file was changed.
        /// Only touches the two keyword lists; the rest of the YAML is
        /// preserved byte-for-byte.
        /// </summary>
        private static bool EnsureEmissionKeywordInMatFile(string assetPath, string keyword)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            if (!File.Exists(fullPath)) return false;

            var lines = new List<string>(File.ReadAllLines(fullPath));
            bool changed = false;

            // m_ValidKeywords: add the keyword if it is missing.
            int validIndex = FindYamlKeyLine(lines, "m_ValidKeywords");
            if (validIndex >= 0)
            {
                if (lines[validIndex].TrimEnd().EndsWith("[]"))
                {
                    // Empty inline list: expand to a one-item list.
                    lines[validIndex] = "  m_ValidKeywords:";
                    lines.Insert(validIndex + 1, "  - " + keyword);
                    changed = true;
                }
                else
                {
                    int itemEnd = validIndex + 1;
                    bool hasKeyword = false;
                    while (itemEnd < lines.Count && IsYamlListItem(lines[itemEnd]))
                    {
                        if (lines[itemEnd].Trim() == "- " + keyword) hasKeyword = true;
                        itemEnd++;
                    }
                    if (!hasKeyword)
                    {
                        lines.Insert(itemEnd, "  - " + keyword);
                        changed = true;
                    }
                }
            }

            // m_InvalidKeywords: remove the keyword if it is listed there.
            int invalidIndex = FindYamlKeyLine(lines, "m_InvalidKeywords");
            if (invalidIndex >= 0 && !lines[invalidIndex].TrimEnd().EndsWith("[]"))
            {
                int itemStart = invalidIndex + 1;
                int itemEnd = itemStart;
                int keywordLine = -1;
                int itemCount = 0;
                while (itemEnd < lines.Count && IsYamlListItem(lines[itemEnd]))
                {
                    if (lines[itemEnd].Trim() == "- " + keyword) keywordLine = itemEnd;
                    itemCount++;
                    itemEnd++;
                }
                if (keywordLine >= 0)
                {
                    lines.RemoveAt(keywordLine);
                    changed = true;
                    if (itemCount == 1)
                        lines[invalidIndex] = "  m_InvalidKeywords: []";
                }
            }

            if (!changed) return false;

            File.WriteAllLines(fullPath, lines.ToArray());
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            Debug.Log($"[CriticalEmissiveMaterialsHardening] Repaired {assetPath} by direct .mat edit (keyword '{keyword}' was missing from m_ValidKeywords).");
            return true;
        }

        private static int FindYamlKeyLine(List<string> lines, string key)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].TrimStart().StartsWith(key + ":", System.StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        private static bool IsYamlListItem(string line)
        {
            return line.TrimStart().StartsWith("- ", System.StringComparison.Ordinal);
        }
    }
}
