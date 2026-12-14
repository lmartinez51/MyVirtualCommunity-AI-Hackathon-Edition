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
        [SerializeField] private Transform anchorsRoot;
        [SerializeField] private Transform dummyObserver;
        [SerializeField] private Transform observerEye;
        [SerializeField] private Light simulatedFlashlight;
        [SerializeField] private Camera labCamera;
        [SerializeField] private bool initializeOnStart = true;

        private readonly RemanenciaCreatureHabitatAnchors _anchors = new RemanenciaCreatureHabitatAnchors();
        private bool _illuminationOn;

        public RemanenciaMaleTerritorialBehavior MaleBehavior => maleBehavior;
        public RemanenciaFemaleEvasiveBehavior FemaleBehavior => femaleBehavior;
        public RemanenciaCreatureHabitatAnchors Anchors => _anchors;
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

        public bool InitializeLab()
        {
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

                maleBehavior.SetTerritorialMode(false);
                maleBehavior.Initialize(_anchors, maleSensor);
            }

            if (femaleBehavior != null)
            {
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

                femaleBehavior.Initialize(_anchors, femaleSensor);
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
            else if (kb.rKey.wasPressedThisFrame)
            {
                ResetScenario();
            }
        }
    }
}
