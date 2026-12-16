using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Isolated development-only harness for RemanenciaCreatureBehaviorLab.unity.
    /// Coordinates the 13 test anchors, controllable dummy observer + simulated flashlight,
    /// Male territorial mode toggle, and deterministic scenario resets without debug GUI clutter.
    /// </summary>
    public sealed class RemanenciaCreatureBehaviorLabHarness : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private RemanenciaMaleTerritorialBehavior maleBehavior;
        [SerializeField] private RemanenciaFemaleEvasiveBehavior femaleBehavior;
        [SerializeField] private RemanenciaFemaleRemnantCarryBehavior femaleCarryBehavior;
        [SerializeField] private RemanenciaFemaleScavengingBehavior femaleScavengingBehavior;
        [SerializeField] private GameObject labRemnant;
        [SerializeField] private Transform femaleDenCachePoint;
        [SerializeField] private Transform[] femaleForagingPoints;
        [SerializeField] private Transform anchorsRoot;
        [SerializeField] private Transform dummyObserver;
        [SerializeField] private Transform observerEye;
        [SerializeField] private Light simulatedFlashlight;
        [SerializeField] private Camera labCamera;
        [SerializeField] private bool initializeOnStart = true;
        [SerializeField] private bool autonomousScavengingEnabled = false;

        private readonly RemanenciaCreatureHabitatAnchors _anchors = new RemanenciaCreatureHabitatAnchors();
        private RemanenciaFaunaRouteGraph _maleRouteGraph;
        private RemanenciaFaunaRouteGraph _femaleRouteGraph;
        private bool _illuminationOn;
        private Vector3 _initialRemnantPosition;
        private Quaternion _initialRemnantRotation;
        private Transform _initialRemnantParent;
        private bool _initialRemnantPoseCaptured;

        public RemanenciaMaleTerritorialBehavior MaleBehavior => maleBehavior;
        public RemanenciaFemaleEvasiveBehavior FemaleBehavior => femaleBehavior;
        public RemanenciaFemaleRemnantCarryBehavior FemaleCarryBehavior => femaleCarryBehavior;
        public RemanenciaFemaleScavengingBehavior FemaleScavengingBehavior => femaleScavengingBehavior;
        public bool IsAutonomousScavengingEnabled => autonomousScavengingEnabled;
        public GameObject LabRemnant => labRemnant;
        public Transform FemaleDenCachePoint => femaleDenCachePoint;
        public IReadOnlyList<Transform> FemaleForagingPoints => femaleForagingPoints;
        public RemanenciaCreatureHabitatAnchors Anchors => _anchors;
        public RemanenciaFaunaRouteGraph MaleRouteGraph => _maleRouteGraph;
        public RemanenciaFaunaRouteGraph FemaleRouteGraph => _femaleRouteGraph;
        public Transform DummyObserver => dummyObserver;
        public Transform ObserverEye => observerEye;
        public Light SimulatedFlashlight => simulatedFlashlight;
        public Camera LabCamera => labCamera;
        public bool IsIlluminationEnabled => _illuminationOn;

        private void Start()
        {
            if (initializeOnStart)
            {
                InitializeLab();
            }
        }

        public void ConfigureReferences(
            RemanenciaMaleTerritorialBehavior male,
            RemanenciaFemaleEvasiveBehavior female,
            Transform anchorsRootTransform,
            Transform observerRootTransform,
            Transform observerEyeTransform,
            Light flashlightLight,
            Camera mainCam)
        {
            maleBehavior = male;
            femaleBehavior = female;
            anchorsRoot = anchorsRootTransform;
            dummyObserver = observerRootTransform;
            observerEye = observerEyeTransform;
            simulatedFlashlight = flashlightLight;
            labCamera = mainCam;
        }

        public void ConfigureCarryReferences(
            RemanenciaFemaleRemnantCarryBehavior carryBehavior,
            GameObject remnantObject)
        {
            femaleCarryBehavior = carryBehavior;
            labRemnant = remnantObject;
            CaptureInitialRemnantPose();
        }

        public void ConfigureScavengingReference(
            RemanenciaFemaleScavengingBehavior scavengingBehavior,
            bool enableAutonomous = false,
            Transform cachePoint = null)
        {
            femaleScavengingBehavior = scavengingBehavior;
            autonomousScavengingEnabled = enableAutonomous;
            if (cachePoint != null)
            {
                femaleDenCachePoint = cachePoint;
            }
        }

        public void ConfigureCachePoint(Transform cachePoint)
        {
            femaleDenCachePoint = cachePoint;
        }

        public void ConfigureForagingPoints(Transform[] foragingPoints)
        {
            femaleForagingPoints = foragingPoints;
        }

        public void SetAutonomousScavenging(bool enabled)
        {
            autonomousScavengingEnabled = enabled;
            femaleScavengingBehavior?.SetAutonomousEnabled(enabled);
        }

        public bool InitializeLab()
        {
            CaptureInitialRemnantPose();
            if (anchorsRoot == null)
            {
                GameObject rootObj = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
                if (rootObj != null) anchorsRoot = rootObj.transform;
            }

            bool bound = _anchors.BindFromRoot(anchorsRoot);
            if (!bound)
            {
                Debug.LogError($"[{nameof(RemanenciaCreatureBehaviorLabHarness)}] Anchor binding failed: {string.Join("; ", _anchors.ValidationErrors)}", this);
                return false;
            }

            ResetScenario();
            return true;
        }

        public void ResetScenario()
        {
            autonomousScavengingEnabled = false;

            if (!_anchors.IsValid && anchorsRoot != null)
            {
                _anchors.BindFromRoot(anchorsRoot);
            }

            SetSimulatedIllumination(false);

            Transform obsTarget = observerEye != null ? observerEye : dummyObserver;
            if (dummyObserver != null)
            {
                dummyObserver.SetPositionAndRotation(new Vector3(0f, 0f, -20.0f), Quaternion.identity);
            }

            if (maleBehavior != null)
            {
                maleBehavior.Deactivate();
                if (_anchors.MaleDenUnfinishedBay != null)
                {
                    maleBehavior.transform.SetPositionAndRotation(_anchors.MaleDenUnfinishedBay.position, Quaternion.identity);
                }

                var maleSensor = maleBehavior.GetComponent<RemanenciaCreaturePerceptionSensor>();
                if (maleSensor != null)
                {
                    maleSensor.ResetPerceptionMemory();
                    maleSensor.ClearExternalIllumination();
                    maleSensor.SetObserverTarget(obsTarget, dummyObserver);
                    maleSensor.SetFlashlightOverride(simulatedFlashlight);
                }

                _maleRouteGraph = RemanenciaFaunaRouteGraph.CreateBehaviorLabMaleGraph(_anchors);
                maleBehavior.ConfigureRouteGraph(_maleRouteGraph);
                maleBehavior.SetTerritorialMode(false);
                maleBehavior.Initialize(_anchors, maleSensor);
            }

            if (femaleBehavior != null)
            {
                if (femaleCarryBehavior == null)
                {
                    femaleCarryBehavior = femaleBehavior.GetComponent<RemanenciaFemaleRemnantCarryBehavior>();
                }
                if (femaleScavengingBehavior == null)
                {
                    femaleScavengingBehavior = femaleBehavior.GetComponent<RemanenciaFemaleScavengingBehavior>();
                }
                femaleScavengingBehavior?.ResetScavengingState();
                femaleCarryBehavior?.ResetCarryState();

                femaleBehavior.Deactivate();
                if (_anchors.FemaleDenSupplyStorage != null)
                {
                    femaleBehavior.transform.SetPositionAndRotation(_anchors.FemaleDenSupplyStorage.position, Quaternion.identity);
                }

                var femaleSensor = femaleBehavior.GetComponent<RemanenciaCreaturePerceptionSensor>();
                if (femaleSensor != null)
                {
                    femaleSensor.ResetPerceptionMemory();
                    femaleSensor.ClearExternalIllumination();
                    femaleSensor.SetObserverTarget(obsTarget, dummyObserver);
                    femaleSensor.SetFlashlightOverride(simulatedFlashlight);
                }

                RestoreInitialRemnantPose();
                _femaleRouteGraph = RemanenciaFaunaRouteGraph.CreateBehaviorLabFemaleGraph(_anchors);
                femaleBehavior.ConfigureRouteGraph(_femaleRouteGraph);
                femaleScavengingBehavior?.ConfigureRouteGraph(_femaleRouteGraph);
                femaleBehavior.Initialize(_anchors, femaleSensor);
                femaleCarryBehavior?.Initialize();
                femaleScavengingBehavior?.Initialize(_anchors, femaleDenCachePoint, autonomousScavengingEnabled, femaleForagingPoints);
            }
            else
            {
                RestoreInitialRemnantPose();
            }
        }

        public bool TryPickupLabRemnant(out string rejectReason)
        {
            if (femaleCarryBehavior == null)
            {
                rejectReason = "FemaleCarryBehavior missing from BehaviorLab harness.";
                return false;
            }
            return femaleCarryBehavior.TryBeginPickup(labRemnant, out rejectReason);
        }

        public bool TryReleaseLabRemnant(out string rejectReason)
        {
            if (femaleCarryBehavior == null)
            {
                rejectReason = "FemaleCarryBehavior missing from BehaviorLab harness.";
                return false;
            }
            return femaleCarryBehavior.ReleaseRemnant(out rejectReason);
        }

        private void CaptureInitialRemnantPose()
        {
            if (_initialRemnantPoseCaptured || labRemnant == null) return;
            _initialRemnantParent = labRemnant.transform.parent;
            _initialRemnantPosition = labRemnant.transform.position;
            _initialRemnantRotation = labRemnant.transform.rotation;
            _initialRemnantPoseCaptured = true;
        }

        private void RestoreInitialRemnantPose()
        {
            if (labRemnant == null || !_initialRemnantPoseCaptured) return;
            labRemnant.transform.SetParent(_initialRemnantParent, worldPositionStays: false);
            labRemnant.transform.SetPositionAndRotation(_initialRemnantPosition, _initialRemnantRotation);
            foreach (Collider c in labRemnant.GetComponentsInChildren<Collider>(true))
            {
                if (c != null) c.enabled = true;
            }
            var rb = labRemnant.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = false;
                rb.useGravity = true;
            }
            var targetMarker = labRemnant.GetComponent<RemanenciaScavengingTarget>();
            if (targetMarker != null)
            {
                targetMarker.ResetAvailability();
            }
        }

        public void SetObserverPose(Vector3 rootPosition, Vector3 lookAtWorldPoint)
        {
            if (dummyObserver == null) return;
            dummyObserver.position = rootPosition;
            Vector3 eyePos = observerEye != null ? observerEye.position : rootPosition + Vector3.up * 1.55f;
            Vector3 lookDelta = lookAtWorldPoint - eyePos;
            if (lookDelta.sqrMagnitude > 1e-4f)
            {
                Quaternion rot = Quaternion.LookRotation(lookDelta.normalized, Vector3.up);
                dummyObserver.rotation = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);
                if (observerEye != null)
                {
                    observerEye.rotation = rot;
                }
            }

            EvaluateSensorsNow();
        }

        public void SetSimulatedIllumination(bool enabled)
        {
            _illuminationOn = enabled;
            if (simulatedFlashlight != null)
            {
                simulatedFlashlight.enabled = enabled;
            }
            EvaluateSensorsNow();
        }

        public void SetMaleTerritorialMode(bool enabled)
        {
            maleBehavior?.SetTerritorialMode(enabled);
        }

        public void EvaluateSensorsNow()
        {
            maleBehavior?.GetComponent<RemanenciaCreaturePerceptionSensor>()?.EvaluateNow();
            femaleBehavior?.GetComponent<RemanenciaCreaturePerceptionSensor>()?.EvaluateNow();
        }

        private void Update()
        {
            if (Application.isBatchMode) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.tKey.wasPressedThisFrame && maleBehavior != null)
            {
                SetMaleTerritorialMode(!maleBehavior.IsTerritorialModeEnabled);
            }
            else if (kb.fKey.wasPressedThisFrame)
            {
                SetSimulatedIllumination(!_illuminationOn);
            }
            else if (kb.pKey.wasPressedThisFrame)
            {
                if (!TryPickupLabRemnant(out string reason))
                {
                    Debug.Log($"[BehaviorLab_Harness] Pickup rejected: {reason}");
                }
            }
            else if (kb.oKey.wasPressedThisFrame)
            {
                if (!TryReleaseLabRemnant(out string reason))
                {
                    Debug.Log($"[BehaviorLab_Harness] Release rejected: {reason}");
                }
            }
            else if (kb.rKey.wasPressedThisFrame)
            {
                ResetScenario();
            }
        }
    }
}
