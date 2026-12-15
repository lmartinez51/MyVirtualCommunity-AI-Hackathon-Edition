using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Deterministic, idempotent production initializer for the Female Remanencia creature
    /// inside BackroomsLevel1Scene. Binds existing habitat anchors and initializes evasion,
    /// carry, and dormant scavenging without modifying protected evidence or spawning a Male.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RemanenciaProductionFemaleBootstrap : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform habitatAnchorsRoot;
        [SerializeField] private GameObject femaleCreatureInstance;
        [SerializeField] private Transform productionDenCachePoint;
        [SerializeField] private Transform[] productionForagingPoints;
        [SerializeField] private bool initializeOnStart = true;

        private readonly RemanenciaCreatureHabitatAnchors _anchors = new RemanenciaCreatureHabitatAnchors();
        private RemanenciaCreaturePerceptionSensor _sensor;
        private RemanenciaFemaleEvasiveBehavior _evasive;
        private RemanenciaFemaleRemnantCarryBehavior _carry;
        private RemanenciaFemaleScavengingBehavior _scavenging;
        private bool _initialized;
        private int _initializationCount;

        public Transform HabitatAnchorsRoot => habitatAnchorsRoot;
        public GameObject FemaleCreatureInstance => femaleCreatureInstance;
        public Transform ProductionDenCachePoint => productionDenCachePoint;
        public IReadOnlyList<Transform> ProductionForagingPoints => productionForagingPoints;
        public RemanenciaCreatureHabitatAnchors BoundAnchors => _anchors;
        public RemanenciaCreaturePerceptionSensor FemalePerceptionSensor => _sensor;
        public RemanenciaFemaleEvasiveBehavior FemaleEvasiveBehavior => _evasive;
        public RemanenciaFemaleRemnantCarryBehavior FemaleCarryBehavior => _carry;
        public RemanenciaFemaleScavengingBehavior FemaleScavengingBehavior => _scavenging;
        public bool IsInitialized => _initialized;
        public int InitializationCount => _initializationCount;

        private void Start()
        {
            if (initializeOnStart)
            {
                InitializeProductionFemale();
            }
        }

        public void ConfigureReferences(
            Transform anchorsRoot,
            GameObject femaleInstance,
            Transform cachePoint = null,
            Transform[] foragingPoints = null)
        {
            habitatAnchorsRoot = anchorsRoot;
            femaleCreatureInstance = femaleInstance;
            if (cachePoint != null)
            {
                productionDenCachePoint = cachePoint;
            }
            if (foragingPoints != null)
            {
                productionForagingPoints = foragingPoints;
            }
        }

        public void ConfigureProductionEcology(Transform cachePoint, Transform[] foragingPoints)
        {
            productionDenCachePoint = cachePoint;
            productionForagingPoints = foragingPoints;
        }

        public bool InitializeProductionFemale()
        {
            if (_initialized)
            {
                return true;
            }

            if (habitatAnchorsRoot == null)
            {
                GameObject foundAnchors = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
                if (foundAnchors != null)
                {
                    habitatAnchorsRoot = foundAnchors.transform;
                }
            }

            if (habitatAnchorsRoot == null || !_anchors.BindFromRoot(habitatAnchorsRoot) || !_anchors.IsFemaleComplete)
            {
                Debug.LogWarning($"[{nameof(RemanenciaProductionFemaleBootstrap)}] Failed to bind production habitat anchors.", this);
                return false;
            }

            if (femaleCreatureInstance == null)
            {
                Debug.LogWarning($"[{nameof(RemanenciaProductionFemaleBootstrap)}] Missing production Female instance reference.", this);
                return false;
            }

            _sensor = femaleCreatureInstance.GetComponent<RemanenciaCreaturePerceptionSensor>();
            _evasive = femaleCreatureInstance.GetComponent<RemanenciaFemaleEvasiveBehavior>();
            _carry = femaleCreatureInstance.GetComponent<RemanenciaFemaleRemnantCarryBehavior>();

            if (_sensor == null || _evasive == null || _carry == null)
            {
                Debug.LogWarning($"[{nameof(RemanenciaProductionFemaleBootstrap)}] Production Female instance is missing required runtime components.", femaleCreatureInstance);
                return false;
            }

            _scavenging = femaleCreatureInstance.GetComponent<RemanenciaFemaleScavengingBehavior>();
            if (_scavenging == null)
            {
                _scavenging = femaleCreatureInstance.AddComponent<RemanenciaFemaleScavengingBehavior>();
            }

            if (!_evasive.Initialize(_anchors, _sensor))
            {
                Debug.LogWarning($"[{nameof(RemanenciaProductionFemaleBootstrap)}] Failed to initialize FemaleEvasiveBehavior.", this);
                return false;
            }

            if (!_carry.Initialize())
            {
                Debug.LogWarning($"[{nameof(RemanenciaProductionFemaleBootstrap)}] Failed to initialize FemaleRemnantCarryBehavior.", this);
                return false;
            }

            // Production 07.48B invariant: cache & ordered F1->Linen route wired, autonomous scavenging still dormant by default.
            if (!_scavenging.Initialize(
                    _anchors,
                    productionDenCachePoint,
                    enableAutonomous: false,
                    productionForagingPoints))
            {
                Debug.LogWarning($"[{nameof(RemanenciaProductionFemaleBootstrap)}] Failed to initialize FemaleScavengingBehavior.", this);
                return false;
            }

            _initialized = true;
            _initializationCount++;
            return true;
        }
    }
}
