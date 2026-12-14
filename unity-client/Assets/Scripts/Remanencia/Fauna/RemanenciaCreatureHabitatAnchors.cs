using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Binds and validates the 13 named Remanencia fauna habitat and route anchors
    /// created by RemanenciaFaunaHabitatBuilder (or mirrored in BehaviorLab).
    /// Resolves transforms once without adding renderers, colliders, lights, or rigidbodies.
    /// </summary>
    [Serializable]
    public sealed class RemanenciaCreatureHabitatAnchors
    {
        public const string DefaultAnchorsRootName = "Remanencia_Fauna_HabitatAnchors";

        public static readonly string[] RequiredAnchorNames =
        {
            "Remanencia_Fauna_MaleDen_UnfinishedBay",
            "Remanencia_Fauna_MaleTerritory_UnfinishedBay",
            "Remanencia_Fauna_MalePatrol_ServiceSpine",
            "Remanencia_Fauna_MalePatrol_MaintenanceWorkshop",
            "Remanencia_Fauna_MalePassage_M1",
            "Remanencia_Fauna_FemaleDen_SupplyStorage",
            "Remanencia_Fauna_FemaleHideout_Linen",
            "Remanencia_Fauna_FemaleHideout_Room201",
            "Remanencia_Fauna_FemaleHideout_Room203",
            "Remanencia_Fauna_FemalePassage_F1",
            "Remanencia_Fauna_FemalePassage_F2",
            "Remanencia_Fauna_FemalePassage_F3",
            "Remanencia_Fauna_FemaleVerticalChase",
        };

        [Header("Root")]
        [SerializeField] private Transform anchorsRoot;

        [Header("Male Territory & Patrol (5)")]
        [SerializeField] private Transform maleDenUnfinishedBay;
        [SerializeField] private Transform maleTerritoryUnfinishedBay;
        [SerializeField] private Transform malePatrolServiceSpine;
        [SerializeField] private Transform malePatrolMaintenanceWorkshop;
        [SerializeField] private Transform malePassageM1;

        [Header("Female Den, Hideouts & Routes (8)")]
        [SerializeField] private Transform femaleDenSupplyStorage;
        [SerializeField] private Transform femaleHideoutLinen;
        [SerializeField] private Transform femaleHideoutRoom201;
        [SerializeField] private Transform femaleHideoutRoom203;
        [SerializeField] private Transform femalePassageF1;
        [SerializeField] private Transform femalePassageF2;
        [SerializeField] private Transform femalePassageF3;
        [SerializeField] private Transform femaleVerticalChase;

        private readonly List<string> _validationErrors = new List<string>();

        public Transform AnchorsRoot => anchorsRoot;
        public Transform MaleDenUnfinishedBay => maleDenUnfinishedBay;
        public Transform MaleTerritoryUnfinishedBay => maleTerritoryUnfinishedBay;
        public Transform MalePatrolServiceSpine => malePatrolServiceSpine;
        public Transform MalePatrolMaintenanceWorkshop => malePatrolMaintenanceWorkshop;
        public Transform MalePassageM1 => malePassageM1;

        public Transform FemaleDenSupplyStorage => femaleDenSupplyStorage;
        public Transform FemaleHideoutLinen => femaleHideoutLinen;
        public Transform FemaleHideoutRoom201 => femaleHideoutRoom201;
        public Transform FemaleHideoutRoom203 => femaleHideoutRoom203;
        public Transform FemalePassageF1 => femalePassageF1;
        public Transform FemalePassageF2 => femalePassageF2;
        public Transform FemalePassageF3 => femalePassageF3;
        public Transform FemaleVerticalChase => femaleVerticalChase;

        public IReadOnlyList<string> ValidationErrors => _validationErrors;

        public bool IsMaleComplete =>
            maleDenUnfinishedBay != null &&
            maleTerritoryUnfinishedBay != null &&
            malePatrolServiceSpine != null &&
            malePatrolMaintenanceWorkshop != null &&
            malePassageM1 != null;

        public bool IsFemaleComplete =>
            femaleDenSupplyStorage != null &&
            femaleHideoutLinen != null &&
            femaleHideoutRoom201 != null &&
            femaleHideoutRoom203 != null &&
            femalePassageF1 != null &&
            femalePassageF2 != null &&
            femalePassageF3 != null &&
            femaleVerticalChase != null;

        public bool IsValid => _validationErrors.Count == 0 && IsMaleComplete && IsFemaleComplete;

        public Vector3 FemaleChaseBottomPosition
        {
            get
            {
                if (femaleVerticalChase == null || femaleHideoutLinen == null) return Vector3.zero;
                return new Vector3(
                    femaleVerticalChase.position.x,
                    femaleHideoutLinen.position.y,
                    femaleVerticalChase.position.z);
            }
        }

        public Vector3 FemaleChaseTopPosition
        {
            get
            {
                if (femaleVerticalChase == null || femaleHideoutRoom201 == null) return Vector3.zero;
                return new Vector3(
                    femaleVerticalChase.position.x,
                    femaleHideoutRoom201.position.y,
                    femaleVerticalChase.position.z);
            }
        }

        public Vector3 FemaleChaseWallFacingDirection
        {
            get
            {
                if (femaleVerticalChase == null || femaleHideoutLinen == null) return Vector3.left;
                Vector3 delta = femaleVerticalChase.position - femaleHideoutLinen.position;
                delta.y = 0f;
                return delta.sqrMagnitude > 1e-4f ? delta.normalized : Vector3.left;
            }
        }

        /// <summary>
        /// Searches the active scene once for Remanencia_Fauna_HabitatAnchors and binds all 13 anchors.
        /// </summary>
        public bool FindAndBindInScene(string rootName = DefaultAnchorsRootName)
        {
            GameObject found = GameObject.Find(string.IsNullOrEmpty(rootName) ? DefaultAnchorsRootName : rootName);
            return BindFromRoot(found != null ? found.transform : null);
        }

        /// <summary>
        /// Resolves all 13 named anchors under anchorsRoot once, validating missing and duplicated names.
        /// </summary>
        public bool BindFromRoot(Transform root)
        {
            ClearBindings();
            anchorsRoot = root;

            if (root == null)
            {
                _validationErrors.Add("Habitat anchors root Transform is null.");
                return false;
            }

            var lookup = new Dictionary<string, Transform>(StringComparer.Ordinal);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);

            Transform[] descendants = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < descendants.Length; i++)
            {
                Transform child = descendants[i];
                if (child == root) continue;

                if (counts.TryGetValue(child.name, out int currentCount))
                {
                    counts[child.name] = currentCount + 1;
                }
                else
                {
                    counts[child.name] = 1;
                    lookup[child.name] = child;
                }
            }

            for (int i = 0; i < RequiredAnchorNames.Length; i++)
            {
                string reqName = RequiredAnchorNames[i];
                if (!counts.TryGetValue(reqName, out int count))
                {
                    _validationErrors.Add($"Missing habitat anchor '{reqName}'.");
                }
                else if (count > 1)
                {
                    _validationErrors.Add($"Duplicate habitat anchor '{reqName}' ({count} instances).");
                }
            }

            lookup.TryGetValue("Remanencia_Fauna_MaleDen_UnfinishedBay", out maleDenUnfinishedBay);
            lookup.TryGetValue("Remanencia_Fauna_MaleTerritory_UnfinishedBay", out maleTerritoryUnfinishedBay);
            lookup.TryGetValue("Remanencia_Fauna_MalePatrol_ServiceSpine", out malePatrolServiceSpine);
            lookup.TryGetValue("Remanencia_Fauna_MalePatrol_MaintenanceWorkshop", out malePatrolMaintenanceWorkshop);
            lookup.TryGetValue("Remanencia_Fauna_MalePassage_M1", out malePassageM1);

            lookup.TryGetValue("Remanencia_Fauna_FemaleDen_SupplyStorage", out femaleDenSupplyStorage);
            lookup.TryGetValue("Remanencia_Fauna_FemaleHideout_Linen", out femaleHideoutLinen);
            lookup.TryGetValue("Remanencia_Fauna_FemaleHideout_Room201", out femaleHideoutRoom201);
            lookup.TryGetValue("Remanencia_Fauna_FemaleHideout_Room203", out femaleHideoutRoom203);
            lookup.TryGetValue("Remanencia_Fauna_FemalePassage_F1", out femalePassageF1);
            lookup.TryGetValue("Remanencia_Fauna_FemalePassage_F2", out femalePassageF2);
            lookup.TryGetValue("Remanencia_Fauna_FemalePassage_F3", out femalePassageF3);
            lookup.TryGetValue("Remanencia_Fauna_FemaleVerticalChase", out femaleVerticalChase);

            return IsValid;
        }

        public Bounds ComputeMaleTerritoryBounds(float horizontalPadding = 1.25f, float verticalSlack = 2.0f)
        {
            Bounds bounds = new Bounds();
            bool hasAny = false;
            Transform[] maleAnchors =
            {
                maleDenUnfinishedBay,
                maleTerritoryUnfinishedBay,
                malePatrolServiceSpine,
                malePatrolMaintenanceWorkshop,
                malePassageM1,
            };

            for (int i = 0; i < maleAnchors.Length; i++)
            {
                if (maleAnchors[i] == null) continue;
                if (!hasAny)
                {
                    bounds = new Bounds(maleAnchors[i].position, Vector3.zero);
                    hasAny = true;
                }
                else
                {
                    bounds.Encapsulate(maleAnchors[i].position);
                }
            }

            if (!hasAny) return new Bounds(Vector3.zero, Vector3.one * 2f);
            bounds.Expand(new Vector3(horizontalPadding * 2f, verticalSlack * 2f, horizontalPadding * 2f));
            return bounds;
        }

        private void ClearBindings()
        {
            _validationErrors.Clear();
            maleDenUnfinishedBay = null;
            maleTerritoryUnfinishedBay = null;
            malePatrolServiceSpine = null;
            malePatrolMaintenanceWorkshop = null;
            malePassageM1 = null;
            femaleDenSupplyStorage = null;
            femaleHideoutLinen = null;
            femaleHideoutRoom201 = null;
            femaleHideoutRoom203 = null;
            femalePassageF1 = null;
            femalePassageF2 = null;
            femalePassageF3 = null;
            femaleVerticalChase = null;
        }
    }
}
