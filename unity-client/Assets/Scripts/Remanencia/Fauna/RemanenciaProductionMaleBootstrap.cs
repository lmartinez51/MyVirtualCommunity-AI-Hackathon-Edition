using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Deterministic, idempotent production initializer for the Male Remanencia creature
    /// inside BackroomsLevel1Scene. Binds existing habitat anchors and initializes Male locomotion,
    /// animation driver, perception sensor, and territorial state machine independently of Female runtime.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RemanenciaProductionMaleBootstrap : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform habitatAnchorsRoot;
        [SerializeField] private GameObject maleCreatureInstance;
        [SerializeField] private bool initializeOnStart = true;

        private readonly RemanenciaCreatureHabitatAnchors _anchors = new RemanenciaCreatureHabitatAnchors();
        private RemanenciaCreatureLocomotionMotor _motor;
        private RemanenciaCreatureAnimationDriver _driver;
        private RemanenciaCreaturePerceptionSensor _sensor;
        private RemanenciaMaleTerritorialBehavior _territorial;
        private RemanenciaAmbientFaunaBehavior _ambientFauna;
        private RemanenciaFaunaRouteGraph _routeGraph;
        private bool _initialized;
        private int _initializationCount;

        public Transform HabitatAnchorsRoot => habitatAnchorsRoot;
        public GameObject MaleCreatureInstance => maleCreatureInstance;
        public RemanenciaCreatureHabitatAnchors BoundAnchors => _anchors;
        public RemanenciaCreatureLocomotionMotor MaleLocomotionMotor => _motor;
        public RemanenciaCreatureAnimationDriver MaleAnimationDriver => _driver;
        public RemanenciaCreaturePerceptionSensor MalePerceptionSensor => _sensor;
        public RemanenciaMaleTerritorialBehavior MaleTerritorialBehavior => _territorial;
        public RemanenciaAmbientFaunaBehavior MaleAmbientFaunaBehavior => _ambientFauna;
        public RemanenciaFaunaRouteGraph MaleRouteGraph => _routeGraph;
        public bool IsInitialized => _initialized;
        public int InitializationCount => _initializationCount;

        private void Start()
        {
            if (initializeOnStart)
            {
                InitializeProductionMale();
            }
        }

        public void ConfigureReferences(Transform anchorsRoot, GameObject maleInstance)
        {
            habitatAnchorsRoot = anchorsRoot;
            maleCreatureInstance = maleInstance;
        }

        public bool InitializeProductionMale()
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

            if (habitatAnchorsRoot == null || !_anchors.BindFromRoot(habitatAnchorsRoot) || !_anchors.IsMaleComplete)
            {
                Debug.LogWarning($"[{nameof(RemanenciaProductionMaleBootstrap)}] Failed to bind production Male habitat anchors.", this);
                return false;
            }

            if (maleCreatureInstance == null)
            {
                Debug.LogWarning($"[{nameof(RemanenciaProductionMaleBootstrap)}] Missing production Male instance reference.", this);
                return false;
            }

            _motor = maleCreatureInstance.GetComponent<RemanenciaCreatureLocomotionMotor>();
            _driver = maleCreatureInstance.GetComponent<RemanenciaCreatureAnimationDriver>();
            _sensor = maleCreatureInstance.GetComponent<RemanenciaCreaturePerceptionSensor>();
            _territorial = maleCreatureInstance.GetComponent<RemanenciaMaleTerritorialBehavior>();

            if (_motor == null || _driver == null || _sensor == null || _territorial == null)
            {
                Debug.LogWarning($"[{nameof(RemanenciaProductionMaleBootstrap)}] Production Male instance is missing required runtime components.", maleCreatureInstance);
                return false;
            }

            _routeGraph = RemanenciaFaunaRouteGraph.CreateProductionMaleGraph(_anchors);

            // 07.53C.6: Retire localized stash defense and territorial confrontation in production.
            // Male runs solely as ambient roaming & player-evasion fauna.
            _territorial.enabled = false;

            _ambientFauna = maleCreatureInstance.GetComponent<RemanenciaAmbientFaunaBehavior>();
            if (_ambientFauna == null)
            {
                _ambientFauna = maleCreatureInstance.AddComponent<RemanenciaAmbientFaunaBehavior>();
            }
            if (!_ambientFauna.Initialize(
                    _routeGraph,
                    _sensor,
                    RemanenciaAmbientFaunaProfile.CreateMaleDefault()))
            {
                Debug.LogWarning($"[{nameof(RemanenciaProductionMaleBootstrap)}] Failed to initialize Male AmbientFaunaBehavior.", this);
                return false;
            }

            _initialized = true;
            _initializationCount++;
            return true;
        }
    }
}
