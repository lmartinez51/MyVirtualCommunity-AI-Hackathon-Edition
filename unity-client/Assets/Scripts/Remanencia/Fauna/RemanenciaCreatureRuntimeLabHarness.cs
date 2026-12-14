using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Isolated development-only test harness for RemanenciaCreatureRuntimeLab.unity.
    /// Runs a deterministic showcase of all 9 animation states, ground waypoints, breach clearances,
    /// and the F-R1 3.60m vertical climb, with minimal keyboard hotkeys (no AI or debug UI).
    /// </summary>
    public sealed class RemanenciaCreatureRuntimeLabHarness : MonoBehaviour
    {
        [SerializeField] private RemanenciaCreatureLocomotionMotor maleMotor;
        [SerializeField] private RemanenciaCreatureLocomotionMotor femaleMotor;
        [SerializeField] private bool autoRunShowcaseOnStart = true;

        private float _phaseTimer;
        private int _phaseIndex;
        private bool _sequenceRunning;

        private static readonly Vector3 MaleStart = new Vector3(-2.20f, 0f, 1.40f);
        private static readonly Vector3 FemaleStart = new Vector3(2.20f, 0f, 1.40f);

        private void Start()
        {
            if (autoRunShowcaseOnStart)
            {
                StartDeterministicShowcase();
            }
        }

        public void AssignMotors(RemanenciaCreatureLocomotionMotor male, RemanenciaCreatureLocomotionMotor female)
        {
            maleMotor = male;
            femaleMotor = female;
        }

        public void StartDeterministicShowcase()
        {
            _sequenceRunning = true;
            _phaseIndex = 0;
            _phaseTimer = 0f;

            if (maleMotor != null)
            {
                maleMotor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                maleMotor.transform.SetPositionAndRotation(MaleStart, Quaternion.identity);
            }
            if (femaleMotor != null)
            {
                femaleMotor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                femaleMotor.transform.SetPositionAndRotation(FemaleStart, Quaternion.identity);
            }
        }

        private void Update()
        {
            HandleKeyboardShortcuts();
            if (!_sequenceRunning) return;

            _phaseTimer += Time.deltaTime;
            switch (_phaseIndex)
            {
                case 0 when _phaseTimer >= 1.5f:
                    // Alert idle phase
                    maleMotor?.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    femaleMotor?.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    _phaseIndex++;
                    _phaseTimer = 0f;
                    break;

                case 1 when _phaseTimer >= 1.5f:
                    // Walk through M-P1 / F-P1..F-P3 breach lanes -> F-R1 vertical 3.60m climb
                    if (maleMotor != null)
                    {
                        maleMotor.FollowWaypoints(new List<RemanenciaCreatureWaypoint>
                        {
                            RemanenciaCreatureWaypoint.Ground(new Vector3(-2.20f, 0f, 0.00f), RemanenciaCreatureGait.Walk),
                            RemanenciaCreatureWaypoint.Ground(new Vector3(-2.20f, 0f, -1.60f), RemanenciaCreatureGait.Creep),
                            RemanenciaCreatureWaypoint.Ground(new Vector3(-2.20f, 0f, -3.20f), RemanenciaCreatureGait.Run),
                        }, RemanenciaCreatureLocomotionState.IdleAlert);
                    }
                    if (femaleMotor != null)
                    {
                        femaleMotor.FollowWaypoints(new List<RemanenciaCreatureWaypoint>
                        {
                            RemanenciaCreatureWaypoint.Ground(new Vector3(2.20f, 0f, 0.20f), RemanenciaCreatureGait.Walk),
                            RemanenciaCreatureWaypoint.Ground(new Vector3(2.20f, 0f, -1.50f), RemanenciaCreatureGait.Creep),
                            RemanenciaCreatureWaypoint.Ground(new Vector3(2.20f, 0f, -3.10f), RemanenciaCreatureGait.Run),
                            RemanenciaCreatureWaypoint.Ground(new Vector3(2.20f, 0f, -3.65f), RemanenciaCreatureGait.Walk),
                            RemanenciaCreatureWaypoint.Climb(new Vector3(2.20f, 3.60f, -3.65f), Vector3.back),
                        }, RemanenciaCreatureLocomotionState.IdleAlert);
                    }
                    _phaseIndex++;
                    _phaseTimer = 0f;
                    break;

                case 2 when _phaseTimer >= 2.2f:
                    // Exercise one-shot startle mid-route without breaking queued waypoints
                    maleMotor?.TriggerStartle();
                    femaleMotor?.TriggerStartle();
                    _phaseIndex++;
                    _phaseTimer = 0f;
                    break;

                case 3:
                    bool bothIdle = (maleMotor == null || !maleMotor.IsMoving) && (femaleMotor == null || !femaleMotor.IsMoving);
                    if (bothIdle && _phaseTimer >= 1.0f)
                    {
                        maleMotor?.TriggerTurnLeft90();
                        femaleMotor?.TriggerTurnRight90();
                        _phaseIndex++;
                        _phaseTimer = 0f;
                    }
                    break;

                case 4 when _phaseTimer >= 2.0f:
                    _sequenceRunning = false;
                    break;
            }
        }

        private void HandleKeyboardShortcuts()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame) { _sequenceRunning = false; SetBothState(RemanenciaCreatureLocomotionState.IdleRest); }
            else if (kb.digit2Key.wasPressedThisFrame) { _sequenceRunning = false; SetBothState(RemanenciaCreatureLocomotionState.IdleAlert); }
            else if (kb.digit3Key.wasPressedThisFrame) { _sequenceRunning = false; SetBothState(RemanenciaCreatureLocomotionState.Walk); }
            else if (kb.digit4Key.wasPressedThisFrame) { _sequenceRunning = false; SetBothState(RemanenciaCreatureLocomotionState.Creep); }
            else if (kb.digit5Key.wasPressedThisFrame) { _sequenceRunning = false; SetBothState(RemanenciaCreatureLocomotionState.Run); }
            else if (kb.digit6Key.wasPressedThisFrame) { _sequenceRunning = false; SetBothState(RemanenciaCreatureLocomotionState.ClimbUp); }
            else if (kb.digit7Key.wasPressedThisFrame) { maleMotor?.TriggerTurnLeft90(); femaleMotor?.TriggerTurnLeft90(); }
            else if (kb.digit8Key.wasPressedThisFrame) { maleMotor?.TriggerTurnRight90(); femaleMotor?.TriggerTurnRight90(); }
            else if (kb.digit9Key.wasPressedThisFrame) { maleMotor?.TriggerStartle(); femaleMotor?.TriggerStartle(); }
            else if (kb.rKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) { StartDeterministicShowcase(); }
        }

        private void SetBothState(RemanenciaCreatureLocomotionState state)
        {
            maleMotor?.Stop(RemanenciaCreatureLocomotionState.IdleRest);
            femaleMotor?.Stop(RemanenciaCreatureLocomotionState.IdleRest);
            maleMotor?.AnimationDriver?.SetLocomotionState(state);
            femaleMotor?.AnimationDriver?.SetLocomotionState(state);
        }
    }
}
