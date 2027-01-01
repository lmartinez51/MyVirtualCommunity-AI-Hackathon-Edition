using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Force-Text ScriptableObject container storing procedural Mesh sub-assets
    /// keyed by deterministic, unique hierarchy+mesh keys.
    /// Lives in the runtime assembly so standalone player builds include all sub-assets.
    /// </summary>
    public sealed class ProceduralMeshLibrary : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string key;
            public Mesh mesh;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        public bool TryGet(string key, out Mesh mesh)
        {
            if (!string.IsNullOrEmpty(key))
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (string.Equals(entries[i].key, key, StringComparison.Ordinal))
                    {
                        mesh = entries[i].mesh;
                        return mesh != null;
                    }
                }
            }
            mesh = null;
            return false;
        }

        public void Set(string key, Mesh mesh)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Mesh library key must be non-empty.", nameof(key));

            for (int i = 0; i < entries.Count; i++)
            {
                if (string.Equals(entries[i].key, key, StringComparison.Ordinal))
                {
                    entries[i] = new Entry { key = key, mesh = mesh };
                    return;
                }
            }
            entries.Add(new Entry { key = key, mesh = mesh });
        }
    }
}
