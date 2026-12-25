using System;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaCreatureLocomotionState
    {
        IdleRest = 0,
        IdleAlert = 1,
        Walk = 2,
        Creep = 3,
        Run = 4,
        ClimbUp = 5,
        CarryMove = 6,
        CarryClimb = 7,
    }

    public enum RemanenciaCreatureOneShotAction
    {
        None = 0,
        TurnLeft90 = 1,
        TurnRight90 = 2,
        StartleRecoil = 3,
        PickupRemnant = 4,
        DropRemnant = 5,
    }

    /// <summary>
    /// Controls the 9 authored Remanencia creature clips through a shared AnimatorController
    /// without embedding creature AI, perception, or path-decision logic.
    /// Enforces single-authority rotation: animator.applyRootMotion stays false, while turn clips'
    /// baked Root yaw is extracted at completion and committed cleanly to transform.rotation once.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RemanenciaCreatureAnimationDriver : MonoBehaviour
    {
        public const string BaseLayerName = "Base Layer";
        public const int BaseLayerIndex = 0;

        // Short-name hashes preserved for AnimatorStateInfo.shortNameHash comparisons
        public static readonly int IdleRestHash = Animator.StringToHash("RC_Idle_Rest_Loop");
        public static readonly int IdleAlertHash = Animator.StringToHash("RC_Idle_Alert_Loop");
        public static readonly int WalkHash = Animator.StringToHash("RC_Walk_Loop");
        public static readonly int CreepHash = Animator.StringToHash("RC_Creep_Loop");
        public static readonly int RunHash = Animator.StringToHash("RC_Run_Loop");
        public static readonly int ClimbUpHash = Animator.StringToHash("RC_Climb_Up_Loop");
        public static readonly int TurnLeft90Hash = Animator.StringToHash("RC_Turn_Left_90");
        public static readonly int TurnRight90Hash = Animator.StringToHash("RC_Turn_Right_90");
        public static readonly int StartleRecoilHash = Animator.StringToHash("RC_Startle_Recoil");
        public static readonly int PickupRemnantHash = Animator.StringToHash("RC_Pickup_Remnant");
        public static readonly int CarryLoopHash = Animator.StringToHash("RC_Carry_Loop");
        public static readonly int DropRemnantHash = Animator.StringToHash("RC_Drop_Remnant");
        public static readonly int CarryClimbLoopHash = Animator.StringToHash("RC_Carry_Climb_Loop");

        // Full-path hashes used for Animator.Play / Animator.CrossFadeInFixedTime / Animator.HasState
        public static readonly int IdleRestFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Idle_Rest_Loop");
        public static readonly int IdleAlertFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Idle_Alert_Loop");
        public static readonly int WalkFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Walk_Loop");
        public static readonly int CreepFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Creep_Loop");
        public static readonly int RunFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Run_Loop");
        public static readonly int ClimbUpFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Climb_Up_Loop");
        public static readonly int TurnLeft90FullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Turn_Left_90");
        public static readonly int TurnRight90FullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Turn_Right_90");
        public static readonly int StartleRecoilFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Startle_Recoil");
        public static readonly int PickupRemnantFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Pickup_Remnant");
        public static readonly int CarryLoopFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Carry_Loop");
        public static readonly int DropRemnantFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Drop_Remnant");
        public static readonly int CarryClimbLoopFullPathHash = Animator.StringToHash(BaseLayerName + ".RC_Carry_Climb_Loop");

        [SerializeField] private Animator targetAnimator;
        [SerializeField, Min(0.05f)] private float playbackSpeed = 1.0f;
        [SerializeField, Range(0f, 0.25f)] private float defaultCrossFadeSeconds = 0.08f;

        private Transform _rootBone;
        private Vector3 _rootLocalSnoutAxis = Vector3.forward;
        private bool _rootAxisInitialized;

        private RemanenciaCreatureLocomotionState _currentLocomotion = RemanenciaCreatureLocomotionState.IdleRest;
        private RemanenciaCreatureLocomotionState _returnLocomotion = RemanenciaCreatureLocomotionState.IdleRest;
        private RemanenciaCreatureOneShotAction _activeOneShot = RemanenciaCreatureOneShotAction.None;
        private RemanenciaCreatureLocomotionMotor _locomotionMotor;
        private bool _carryPosePaused;
        private float _locomotionSpeedScale = 1.0f;
        private int _activeOneShotHash;
        private bool _oneShotStateEntered;
        private float _oneShotSpeedMultiplier = 1f;
        private float _oneShotClipDuration = 1f;
        private float _oneShotEffectivePlayTime;
        private float _oneShotElapsed;
        private Action _oneShotContactCallback;
        private float _oneShotContactNormalizedTime = -1f;
        private bool _oneShotContactFired;
        private bool _missingAnimatorWarned;

        public event Action<RemanenciaCreatureOneShotAction> OnOneShotCompleted;
        public event Action<RemanenciaCreatureOneShotAction, bool> OnOneShotCancelled;

        public static bool IsProtectedTransaction(RemanenciaCreatureOneShotAction action) =>
            action == RemanenciaCreatureOneShotAction.PickupRemnant ||
            action == RemanenciaCreatureOneShotAction.DropRemnant;

        public RemanenciaCreatureLocomotionState CurrentLocomotionState => _currentLocomotion;
        public RemanenciaCreatureOneShotAction ActiveOneShot => _activeOneShot;
        public bool IsPlayingOneShot => _activeOneShot != RemanenciaCreatureOneShotAction.None;
        public bool IsInProtectedTransaction => IsProtectedTransaction(_activeOneShot);
        public bool IsTurning => _activeOneShot == RemanenciaCreatureOneShotAction.TurnLeft90 ||
                                 _activeOneShot == RemanenciaCreatureOneShotAction.TurnRight90;
        public static bool IsCyclicLocomotionState(RemanenciaCreatureLocomotionState state) =>
            state == RemanenciaCreatureLocomotionState.Walk ||
            state == RemanenciaCreatureLocomotionState.Creep ||
            state == RemanenciaCreatureLocomotionState.Run ||
            state == RemanenciaCreatureLocomotionState.ClimbUp ||
            state == RemanenciaCreatureLocomotionState.CarryMove ||
            state == RemanenciaCreatureLocomotionState.CarryClimb;

        public float PlaybackSpeed => playbackSpeed;
        public float LocomotionSpeedScale => _locomotionSpeedScale;
        public float EffectivePlaybackSpeed
        {
            get
            {
                if (_activeOneShot != RemanenciaCreatureOneShotAction.None)
                {
                    return playbackSpeed * _oneShotSpeedMultiplier;
                }
                if (_carryPosePaused)
                {
                    return 0f;
                }
                if (IsCyclicLocomotionState(_currentLocomotion))
                {
                    return playbackSpeed * _locomotionSpeedScale;
                }
                return playbackSpeed;
            }
        }

        public bool HasValidAnimator
        {
            get
            {
                EnsureAnimatorReference();
                return targetAnimator != null && targetAnimator.runtimeAnimatorController != null;
            }
        }

        private void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            EnsureAnimatorReference();
            if (_locomotionMotor == null) _locomotionMotor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            if (targetAnimator != null)
            {
                // Single-authority root policy: locomotion & root rotation are committed explicitly
                targetAnimator.applyRootMotion = false;
                targetAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                targetAnimator.speed = playbackSpeed;
            }
            _carryPosePaused = false;
            CacheRootBoneAxis();
        }

        public static int GetStateHash(RemanenciaCreatureLocomotionState state)
        {
            return state switch
            {
                RemanenciaCreatureLocomotionState.IdleRest => IdleRestHash,
                RemanenciaCreatureLocomotionState.IdleAlert => IdleAlertHash,
                RemanenciaCreatureLocomotionState.Walk => WalkHash,
                RemanenciaCreatureLocomotionState.Creep => CreepHash,
                RemanenciaCreatureLocomotionState.Run => RunHash,
                RemanenciaCreatureLocomotionState.ClimbUp => ClimbUpHash,
                RemanenciaCreatureLocomotionState.CarryMove => CarryLoopHash,
                RemanenciaCreatureLocomotionState.CarryClimb => CarryClimbLoopHash,
                _ => IdleRestHash,
            };
        }

        public static int GetOneShotHash(RemanenciaCreatureOneShotAction action)
        {
            return action switch
            {
                RemanenciaCreatureOneShotAction.TurnLeft90 => TurnLeft90Hash,
                RemanenciaCreatureOneShotAction.TurnRight90 => TurnRight90Hash,
                RemanenciaCreatureOneShotAction.StartleRecoil => StartleRecoilHash,
                RemanenciaCreatureOneShotAction.PickupRemnant => PickupRemnantHash,
                RemanenciaCreatureOneShotAction.DropRemnant => DropRemnantHash,
                _ => 0,
            };
        }

        public static int GetStateFullPathHash(RemanenciaCreatureLocomotionState state)
        {
            return state switch
            {
                RemanenciaCreatureLocomotionState.IdleRest => IdleRestFullPathHash,
                RemanenciaCreatureLocomotionState.IdleAlert => IdleAlertFullPathHash,
                RemanenciaCreatureLocomotionState.Walk => WalkFullPathHash,
                RemanenciaCreatureLocomotionState.Creep => CreepFullPathHash,
                RemanenciaCreatureLocomotionState.Run => RunFullPathHash,
                RemanenciaCreatureLocomotionState.ClimbUp => ClimbUpFullPathHash,
                RemanenciaCreatureLocomotionState.CarryMove => CarryLoopFullPathHash,
                RemanenciaCreatureLocomotionState.CarryClimb => CarryClimbLoopFullPathHash,
                _ => IdleRestFullPathHash,
            };
        }

        public static int GetOneShotFullPathHash(RemanenciaCreatureOneShotAction action)
        {
            return action switch
            {
                RemanenciaCreatureOneShotAction.TurnLeft90 => TurnLeft90FullPathHash,
                RemanenciaCreatureOneShotAction.TurnRight90 => TurnRight90FullPathHash,
                RemanenciaCreatureOneShotAction.StartleRecoil => StartleRecoilFullPathHash,
                RemanenciaCreatureOneShotAction.PickupRemnant => PickupRemnantFullPathHash,
                RemanenciaCreatureOneShotAction.DropRemnant => DropRemnantFullPathHash,
                _ => 0,
            };
        }

        public static string GetStateFullPathName(RemanenciaCreatureLocomotionState state)
        {
            return state switch
            {
                RemanenciaCreatureLocomotionState.IdleRest => BaseLayerName + ".RC_Idle_Rest_Loop",
                RemanenciaCreatureLocomotionState.IdleAlert => BaseLayerName + ".RC_Idle_Alert_Loop",
                RemanenciaCreatureLocomotionState.Walk => BaseLayerName + ".RC_Walk_Loop",
                RemanenciaCreatureLocomotionState.Creep => BaseLayerName + ".RC_Creep_Loop",
                RemanenciaCreatureLocomotionState.Run => BaseLayerName + ".RC_Run_Loop",
                RemanenciaCreatureLocomotionState.ClimbUp => BaseLayerName + ".RC_Climb_Up_Loop",
                RemanenciaCreatureLocomotionState.CarryMove => BaseLayerName + ".RC_Carry_Loop",
                RemanenciaCreatureLocomotionState.CarryClimb => BaseLayerName + ".RC_Carry_Climb_Loop",
                _ => BaseLayerName + ".RC_Idle_Rest_Loop",
            };
        }

        public static string GetOneShotFullPathName(RemanenciaCreatureOneShotAction action)
        {
            return action switch
            {
                RemanenciaCreatureOneShotAction.TurnLeft90 => BaseLayerName + ".RC_Turn_Left_90",
                RemanenciaCreatureOneShotAction.TurnRight90 => BaseLayerName + ".RC_Turn_Right_90",
                RemanenciaCreatureOneShotAction.StartleRecoil => BaseLayerName + ".RC_Startle_Recoil",
                RemanenciaCreatureOneShotAction.PickupRemnant => BaseLayerName + ".RC_Pickup_Remnant",
                RemanenciaCreatureOneShotAction.DropRemnant => BaseLayerName + ".RC_Drop_Remnant",
                _ => string.Empty,
            };
        }

        public void SetPlaybackSpeed(float speed)
        {
            playbackSpeed = Mathf.Clamp(speed, 0.05f, 4.0f);
            if (targetAnimator != null)
            {
                targetAnimator.speed = EffectivePlaybackSpeed;
            }
        }

        /// <summary>
        /// Dynamically scales playback speed of cyclic locomotion clips (Walk, Creep, Run,
        /// ClimbUp, CarryMove, CarryClimb) to match actual motor displacement speed.
        /// Never alters protected one-shots, paused carry poses, or idle loops.
        /// </summary>
        public void SetLocomotionSpeedScale(float scale)
        {
            _locomotionSpeedScale = Mathf.Clamp(scale, 0.25f, 3.0f);
            if (_activeOneShot != RemanenciaCreatureOneShotAction.None || _carryPosePaused)
            {
                return;
            }
            if (targetAnimator != null)
            {
                targetAnimator.speed = EffectivePlaybackSpeed;
            }
        }

        public void SetLocomotionState(RemanenciaCreatureLocomotionState state, float crossFadeSeconds = -1f)
        {
            EnsureAnimatorReference();
            _returnLocomotion = state;

            if (_activeOneShot != RemanenciaCreatureOneShotAction.None)
            {
                _currentLocomotion = state;
                return;
            }

            if (!CheckUsableAnimator()) return;

            int desiredShortHash = GetStateHash(state);
            int desiredFullPathHash = GetStateFullPathHash(state);
            AnimatorStateInfo info = targetAnimator.GetCurrentAnimatorStateInfo(BaseLayerIndex);
            bool alreadyPlaying = _currentLocomotion == state &&
                                  (info.shortNameHash == desiredShortHash ||
                                   (targetAnimator.IsInTransition(BaseLayerIndex) &&
                                    targetAnimator.GetNextAnimatorStateInfo(BaseLayerIndex).shortNameHash == desiredShortHash));

            _currentLocomotion = state;
            _carryPosePaused = false;
            if (!IsCyclicLocomotionState(state))
            {
                _locomotionSpeedScale = 1.0f;
            }
            targetAnimator.speed = EffectivePlaybackSpeed;
            if (alreadyPlaying) return;

            float fade = crossFadeSeconds >= 0f ? crossFadeSeconds : defaultCrossFadeSeconds;
            targetAnimator.CrossFadeInFixedTime(desiredFullPathHash, fade, BaseLayerIndex);
        }

        /// <summary>
        /// Holds a physically safe stationary pose while the Female keeps a remnant attached.
        /// Ground carry uses RC_Carry_Loop at its first authored frame (four-paw support and
        /// stabilized jaw grip). If a carry climb was interrupted, preserve and pause the current
        /// CarryClimb pose instead of switching to the ground-carry pose.
        /// </summary>
        public void SetCarrySafeIdlePose(bool preserveCurrentClimbPose = false)
        {
            EnsureAnimatorReference();
            if (_activeOneShot != RemanenciaCreatureOneShotAction.None) return;
            if (!CheckUsableAnimator()) return;

            AnimatorStateInfo current = targetAnimator.GetCurrentAnimatorStateInfo(BaseLayerIndex);
            if (preserveCurrentClimbPose)
            {
                float climbNormalizedTime = 0f;
                bool hasSelectedClimbPose = false;
                if (current.shortNameHash == CarryClimbLoopHash)
                {
                    climbNormalizedTime = current.normalizedTime;
                    hasSelectedClimbPose = true;
                }
                else if (targetAnimator.IsInTransition(BaseLayerIndex))
                {
                    AnimatorStateInfo next = targetAnimator.GetNextAnimatorStateInfo(BaseLayerIndex);
                    if (next.shortNameHash == CarryClimbLoopHash)
                    {
                        climbNormalizedTime = next.normalizedTime;
                        hasSelectedClimbPose = true;
                    }
                    else if (_currentLocomotion == RemanenciaCreatureLocomotionState.CarryClimb)
                    {
                        hasSelectedClimbPose = true;
                    }
                }
                else if (_currentLocomotion == RemanenciaCreatureLocomotionState.CarryClimb)
                {
                    hasSelectedClimbPose = true;
                }

                if (hasSelectedClimbPose)
                {
                    // Resolve any in-flight entry/exit crossfade to the selected CarryClimb pose
                    // before freezing; otherwise the paused Animator could retain a blended pose
                    // halfway between ground carry and vertical climbing.
                    targetAnimator.speed = playbackSpeed;
                    targetAnimator.Play(CarryClimbLoopFullPathHash, BaseLayerIndex, climbNormalizedTime);
                    targetAnimator.Update(0f);
                    _currentLocomotion = RemanenciaCreatureLocomotionState.CarryClimb;
                    _returnLocomotion = RemanenciaCreatureLocomotionState.CarryClimb;
                    targetAnimator.speed = 0f;
                    _carryPosePaused = true;
                    return;
                }
            }

            bool alreadyHoldingGroundCarryPose =
                _carryPosePaused &&
                Mathf.Approximately(targetAnimator.speed, 0f) &&
                !targetAnimator.IsInTransition(BaseLayerIndex) &&
                current.shortNameHash == CarryLoopHash;

            _currentLocomotion = RemanenciaCreatureLocomotionState.CarryMove;
            _returnLocomotion = RemanenciaCreatureLocomotionState.CarryMove;

            if (!alreadyHoldingGroundCarryPose)
            {
                targetAnimator.speed = playbackSpeed;
                targetAnimator.Play(CarryLoopFullPathHash, BaseLayerIndex, 0f);
                targetAnimator.Update(0f);
            }

            targetAnimator.speed = 0f;
            _carryPosePaused = true;
        }

        public bool PlayTurnLeft90(float speedMultiplier = 1f) => PlayOneShot(RemanenciaCreatureOneShotAction.TurnLeft90, speedMultiplier);
        public bool PlayTurnRight90(float speedMultiplier = 1f) => PlayOneShot(RemanenciaCreatureOneShotAction.TurnRight90, speedMultiplier);
        public bool PlayStartle(float speedMultiplier = 1f) => PlayOneShot(RemanenciaCreatureOneShotAction.StartleRecoil, speedMultiplier);

        public bool PlayPickupRemnant(float speedMultiplier = 1f, Action onContact = null, float contactNormalizedTime = 0.48f) =>
            PlayOneShot(RemanenciaCreatureOneShotAction.PickupRemnant, speedMultiplier, onContact, contactNormalizedTime);

        public bool PlayDropRemnant(float speedMultiplier = 1f, Action onContact = null, float contactNormalizedTime = 0.50f)
        {
            if (!PlayOneShot(RemanenciaCreatureOneShotAction.DropRemnant, speedMultiplier, onContact, contactNormalizedTime))
            {
                return false;
            }

            // Drop completes with the fragment detached. Preserve the pre-carry neutral return state,
            // rather than resuming the CarryLoop that was used as the stationary held pose.
            _returnLocomotion = RemanenciaCreatureLocomotionState.IdleAlert;
            return true;
        }

        public bool PlayOneShot(
            RemanenciaCreatureOneShotAction action,
            float speedMultiplier = 1f,
            Action onContact = null,
            float contactNormalizedTime = -1f)
        {
            if (action == RemanenciaCreatureOneShotAction.None) return false;
            EnsureAnimatorReference();
            if (!CheckUsableAnimator()) return false;

            if (_locomotionMotor == null) _locomotionMotor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            if (_locomotionMotor != null && _locomotionMotor.IsCarryGaitEnforced &&
                (action == RemanenciaCreatureOneShotAction.StartleRecoil ||
                 action == RemanenciaCreatureOneShotAction.TurnLeft90 ||
                 action == RemanenciaCreatureOneShotAction.TurnRight90))
            {
                // Carry turns are handled by the locomotion motor rotating the root while the
                // stabilized CarryLoop continues. Head-leading turn clips and startle recoil would
                // move the mouth socket independently of the root-local cargo collision sphere.
                return false;
            }

            if (_activeOneShot != RemanenciaCreatureOneShotAction.None)
            {
                if (IsProtectedTransaction(_activeOneShot))
                {
                    // Protected pickup/drop transactions cannot be silently replaced by competing one-shots
                    return false;
                }
                // Commit any in-progress turn yaw before starting a new one-shot
                CommitTurnYawIfNeeded(snapToQuarterTurn: false);
            }
            else
            {
                _returnLocomotion = _currentLocomotion;
            }

            CacheRootBoneAxis();
            _carryPosePaused = false;
            _activeOneShot = action;
            _activeOneShotHash = GetOneShotHash(action);
            int oneShotFullPathHash = GetOneShotFullPathHash(action);
            _oneShotStateEntered = false;
            _oneShotSpeedMultiplier = Mathf.Clamp(speedMultiplier, 0.1f, 4.0f);
            _oneShotClipDuration = ResolveOneShotClipDuration(action);
            _oneShotEffectivePlayTime = 0f;
            _oneShotElapsed = 0f;
            _oneShotContactCallback = onContact;
            _oneShotContactNormalizedTime = contactNormalizedTime;
            _oneShotContactFired = false;

            targetAnimator.speed = EffectivePlaybackSpeed;
            targetAnimator.Play(oneShotFullPathHash, BaseLayerIndex, 0f);
            targetAnimator.Update(0f);
            return true;
        }

        public void CancelOneShotAndReturn(bool commitPartialTurnYaw = true)
        {
            if (_activeOneShot == RemanenciaCreatureOneShotAction.None) return;

            if (commitPartialTurnYaw)
            {
                CommitTurnYawIfNeeded(snapToQuarterTurn: false);
            }

            RemanenciaCreatureOneShotAction cancelled = _activeOneShot;
            bool contactCommitted = _oneShotContactFired;
            RemanenciaCreatureLocomotionState targetReturn = _returnLocomotion;
            _activeOneShot = RemanenciaCreatureOneShotAction.None;
            _activeOneShotHash = 0;
            _oneShotStateEntered = false;
            _oneShotSpeedMultiplier = 1f;
            _oneShotClipDuration = 1f;
            _oneShotEffectivePlayTime = 0f;
            _oneShotContactCallback = null;
            _oneShotContactNormalizedTime = -1f;
            _oneShotContactFired = false;
            _currentLocomotion = targetReturn;
            _carryPosePaused = false;

            if (targetAnimator != null)
            {
                targetAnimator.speed = playbackSpeed;
            }

            if (CheckUsableAnimator())
            {
                targetAnimator.Play(GetStateFullPathHash(targetReturn), BaseLayerIndex, 0f);
                targetAnimator.Update(0f);
            }

            OnOneShotCancelled?.Invoke(cancelled, contactCommitted);
        }

        private void Update()
        {
            if (_activeOneShot == RemanenciaCreatureOneShotAction.None) return;
            if (!CheckUsableAnimator())
            {
                RemanenciaCreatureOneShotAction cancelled = _activeOneShot;
                bool contactCommitted = _oneShotContactFired;
                _activeOneShot = RemanenciaCreatureOneShotAction.None;
                _activeOneShotHash = 0;
                _oneShotStateEntered = false;
                _oneShotSpeedMultiplier = 1f;
                _oneShotClipDuration = 1f;
                _oneShotEffectivePlayTime = 0f;
                _oneShotElapsed = 0f;
                _oneShotContactCallback = null;
                _oneShotContactNormalizedTime = -1f;
                _oneShotContactFired = false;
                _currentLocomotion = _returnLocomotion;
                _carryPosePaused = false;
                if (targetAnimator != null)
                {
                    targetAnimator.speed = playbackSpeed;
                }
                OnOneShotCancelled?.Invoke(cancelled, contactCommitted);
                return;
            }

            targetAnimator.applyRootMotion = false;
            float effectiveSpeed = Mathf.Max(0.005f, EffectivePlaybackSpeed);
            targetAnimator.speed = EffectivePlaybackSpeed;
            _oneShotElapsed += Time.deltaTime;
            _oneShotEffectivePlayTime += Time.deltaTime * effectiveSpeed;

            AnimatorStateInfo info = targetAnimator.GetCurrentAnimatorStateInfo(BaseLayerIndex);
            if (info.shortNameHash == _activeOneShotHash)
            {
                _oneShotStateEntered = true;
                if (info.length > 0.05f && !float.IsInfinity(info.length))
                {
                    _oneShotClipDuration = info.length;
                }

                // Fire exact contact callback once at calibrated normalized animation time
                if (!_oneShotContactFired &&
                    _oneShotContactCallback != null &&
                    _oneShotContactNormalizedTime >= 0f &&
                    info.normalizedTime >= _oneShotContactNormalizedTime)
                {
                    _oneShotContactFired = true;
                    Action cb = _oneShotContactCallback;
                    _oneShotContactCallback = null;
                    cb.Invoke();
                }
            }

            // Duration-aware watchdog measured in clip-playback time so slow multipliers never abort valid clips
            float watchdogClipSeconds = Mathf.Max(_oneShotClipDuration * 2.5f + 0.5f, 1.5f);
            bool finishedByClip = _oneShotStateEntered && info.shortNameHash == _activeOneShotHash && info.normalizedTime >= 0.99f;
            bool finishedByExit = _oneShotStateEntered && info.shortNameHash != _activeOneShotHash && !targetAnimator.IsInTransition(BaseLayerIndex);
            bool finishedByTimeout = !finishedByClip && !finishedByExit && _oneShotEffectivePlayTime > watchdogClipSeconds;

            if (finishedByClip || finishedByExit || finishedByTimeout)
            {
                RemanenciaCreatureOneShotAction completed = _activeOneShot;
                if (finishedByTimeout)
                {
                    Debug.LogWarning($"[{nameof(RemanenciaCreatureAnimationDriver)}] Emergency watchdog ended stuck one-shot '{completed}' after {_oneShotElapsed:F2}s (effective={_oneShotEffectivePlayTime:F2}s / clip={_oneShotClipDuration:F2}s).", this);
                }

                // Only snap to full 90 deg on normal clip completion, never on emergency timeout
                CommitTurnYawIfNeeded(snapToQuarterTurn: finishedByClip);

                _activeOneShot = RemanenciaCreatureOneShotAction.None;
                _activeOneShotHash = 0;
                _oneShotStateEntered = false;
                _oneShotSpeedMultiplier = 1f;
                _oneShotClipDuration = 1f;
                _oneShotEffectivePlayTime = 0f;
                _oneShotElapsed = 0f;
                _oneShotContactCallback = null;
                _oneShotContactNormalizedTime = -1f;
                _oneShotContactFired = false;
                _currentLocomotion = _returnLocomotion;
                _carryPosePaused = false;

                targetAnimator.speed = EffectivePlaybackSpeed;
                targetAnimator.Play(GetStateFullPathHash(_returnLocomotion), BaseLayerIndex, 0f);
                targetAnimator.Update(0f);

                OnOneShotCompleted?.Invoke(completed);
            }
        }

        private float ResolveOneShotClipDuration(RemanenciaCreatureOneShotAction action)
        {
            string clipName = action switch
            {
                RemanenciaCreatureOneShotAction.TurnLeft90 => "RC_Turn_Left_90",
                RemanenciaCreatureOneShotAction.TurnRight90 => "RC_Turn_Right_90",
                RemanenciaCreatureOneShotAction.StartleRecoil => "RC_Startle_Recoil",
                RemanenciaCreatureOneShotAction.PickupRemnant => "RC_Pickup_Remnant",
                RemanenciaCreatureOneShotAction.DropRemnant => "RC_Drop_Remnant",
                _ => null,
            };

            if (!string.IsNullOrEmpty(clipName) && targetAnimator != null && targetAnimator.runtimeAnimatorController != null)
            {
                foreach (AnimationClip clip in targetAnimator.runtimeAnimatorController.animationClips)
                {
                    if (clip != null && string.Equals(clip.name, clipName, StringComparison.Ordinal))
                    {
                        return Mathf.Max(0.1f, clip.length);
                    }
                }
            }
            return 1.0f;
        }

        private void CommitTurnYawIfNeeded(bool snapToQuarterTurn)
        {
            if (!IsTurning || !_rootAxisInitialized || _rootBone == null) return;

            Vector3 curSnout = Vector3.ProjectOnPlane(-transform.forward, Vector3.up);
            Vector3 visualSnout = Vector3.ProjectOnPlane(_rootBone.TransformDirection(_rootLocalSnoutAxis), Vector3.up);
            if (curSnout.sqrMagnitude < 1e-6f || visualSnout.sqrMagnitude < 1e-6f) return;

            float deltaYaw = Vector3.SignedAngle(curSnout.normalized, visualSnout.normalized, Vector3.up);
            if (snapToQuarterTurn && Mathf.Abs(deltaYaw) > 45f)
            {
                deltaYaw = Mathf.Sign(deltaYaw) * 90f;
            }

            if (Mathf.Abs(deltaYaw) > 0.01f)
            {
                transform.rotation = Quaternion.AngleAxis(deltaYaw, Vector3.up) * transform.rotation;
            }
        }

        private void CacheRootBoneAxis()
        {
            if (_rootAxisInitialized && _rootBone != null) return;

            _rootBone = FindChildRecursive(transform, "Root");
            if (_rootBone == null) return;

            // Evaluate resting snout direction (-transform.forward) inside Root bone's local frame
            Quaternion savedRot = _rootBone.localRotation;
            if (targetAnimator != null && targetAnimator.isInitialized)
            {
                // When already in neutral IdleRest t=0 this matches rest; store relative to creature transform
                _rootLocalSnoutAxis = _rootBone.InverseTransformDirection(-transform.forward).normalized;
            }
            else
            {
                _rootLocalSnoutAxis = _rootBone.InverseTransformDirection(-transform.forward).normalized;
            }
            _rootBone.localRotation = savedRot;
            _rootAxisInitialized = _rootLocalSnoutAxis.sqrMagnitude > 0.5f;
        }

        private void EnsureAnimatorReference()
        {
            if (targetAnimator == null)
            {
                targetAnimator = GetComponent<Animator>();
                if (targetAnimator == null)
                {
                    targetAnimator = GetComponentInChildren<Animator>(true);
                }
            }
        }

        private bool CheckUsableAnimator()
        {
            if (targetAnimator != null && targetAnimator.runtimeAnimatorController != null)
            {
                return true;
            }
            if (!_missingAnimatorWarned)
            {
                _missingAnimatorWarned = true;
                Debug.LogWarning($"[{nameof(RemanenciaCreatureAnimationDriver)}] Animator or RuntimeAnimatorController missing on '{name}'.", this);
            }
            return false;
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (string.Equals(root.name, targetName, StringComparison.Ordinal)) return root;
            foreach (Transform ch in root)
            {
                Transform hit = FindChildRecursive(ch, targetName);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
