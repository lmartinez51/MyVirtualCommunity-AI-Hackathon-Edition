#if UNITY_INCLUDE_TESTS
using System.Collections;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using MyVirtualCommunity.Client;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Tests.PlayMode
{
    /// <summary>
    /// Implementation 07.30 + 07.30B Real Unity PlayMode Integration &amp; Physics Tests:
    ///   - 10.1 &amp; 10.2: Round-trip passenger ride with simultaneous horizontal movement and signed slippage check.
    ///   - 10.3: Empty hall dispatch (Upper->Lower, Lower->Upper, and same-floor no-op).
    ///   - 10.4: Safety, anti-pinch obstruction rejection, mid-travel rejection, simulated mid-travel fault,
    ///           Bay 2 spatial non-leakage, and Bay 2 permanently open vertical fall invariant.
    ///   - 07.30B (Actual FirstPersonPlayer): Exercises the REAL FirstPersonPlayer MonoBehaviour + real
    ///           CharacterController + real Update()/HandleMovement() locomotion path (zero StepPlayerFrame mirror,
    ///           zero manual Move during rides, zero reparenting) with baseline-referenced signed slippage
    ///           (|signedSlippage| &lt;= 0.005 m), 7-phase structured telemetry, and 3 cabin positions
    ///           (center, rear wall, side wall) in both directions.
    /// </summary>
    public class RemanenciaPassengerElevatorPlayModeTests
    {
        private const string SceneName = "BackroomsLevel1Scene";
        private const float MaxAllowedSignedSlippageMeters = 0.005f; // 5 mm bidirectional target

        private GameObject testPlayerGo;
        private CharacterController testCC;
        private GameObject realPlayerGo;
        private FirstPersonPlayer realPlayer;
        private CharacterController realPlayerCC;
        private GameObject transitionHelperGo;

        private RemanenciaPassengerElevatorController elevator;
        private RemanenciaElevatorDoorController doorCtrl;
        private RemanenciaElevatorDoorInteractable lowerHall;
        private RemanenciaElevatorDoorInteractable upperHall;
        private RemanenciaElevatorDoorInteractable cabinDoor;
        private RemanenciaElevatorDoorInteractable cabinDest;

        private struct PhaseTelemetrySample
        {
            public string PhaseName;
            public string Direction;
            public float ElapsedSeconds;
            public float CabinRootY;
            public float DeckTopY;
            public float PlayerTransformY;
            public float FootY;
            public float InitialContactOffset;
            public float CurrentContactOffset;
            public float SignedSlippage;
            public bool IsGrounded;
            public bool CcEnabled;
            public ElevatorTravelState TravelState;
            public Vector3 RelativeToCabin;

            public string FormatLine()
            {
                return $"[07.30B Telemetry] Phase={PhaseName} | Dir={Direction} | t={ElapsedSeconds:F3}s | " +
                       $"CabinRootY={CabinRootY:F4} | DeckTopY={DeckTopY:F4} | PlayerY={PlayerTransformY:F4} | FootY={FootY:F4} | " +
                       $"InitOffset={InitialContactOffset:F5}m | CurOffset={CurrentContactOffset:F5}m | SignedSlip={SignedSlippage:+0.00000;-0.00000;0.00000}m | " +
                       $"Grounded={IsGrounded} | CCEnabled={CcEnabled} | State={TravelState} | " +
                       $"RelPos=({RelativeToCabin.x:F3}, {RelativeToCabin.y:F4}, {RelativeToCabin.z:F3})";
            }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, $"Failed to load {SceneName}.");
            while (!loadOp.isDone)
            {
                yield return null;
            }
            yield return null;

            elevator = Object.FindFirstObjectByType<RemanenciaPassengerElevatorController>();
            Assert.IsNotNull(elevator, "RemanenciaPassengerElevatorController missing in BackroomsLevel1Scene.");
            doorCtrl = elevator.doorController;
            Assert.IsNotNull(doorCtrl, "RemanenciaElevatorDoorController missing.");

            var allInts = Object.FindObjectsByType<RemanenciaElevatorDoorInteractable>(FindObjectsSortMode.None);
            foreach (var it in allInts)
            {
                if (it.zone == ElevatorDoorInteractZone.LowerHallPanel) lowerHall = it;
                if (it.zone == ElevatorDoorInteractZone.UpperHallPanel) upperHall = it;
                if (it.zone == ElevatorDoorInteractZone.CabinInterior) cabinDoor = it;
                if (it.zone == ElevatorDoorInteractZone.CabinDestinationPanel) cabinDest = it;
            }
            Assert.IsNotNull(lowerHall);
            Assert.IsNotNull(upperHall);
            Assert.IsNotNull(cabinDoor);
            Assert.IsNotNull(cabinDest);

            // Synthetic CC matching BorderCorridorScene.unity for existing 07.30 tests (10.1-10.4)
            testPlayerGo = new GameObject("__Test0730_Player__");
            testCC = ConfigureCanonicalPlayerCC(testPlayerGo);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (realPlayerGo != null)
            {
                Object.Destroy(realPlayerGo);
                realPlayerGo = null;
                realPlayer = null;
                realPlayerCC = null;
            }
            if (transitionHelperGo != null)
            {
                Object.Destroy(transitionHelperGo);
                transitionHelperGo = null;
            }
            if (testPlayerGo != null)
            {
                Object.Destroy(testPlayerGo);
                testPlayerGo = null;
                testCC = null;
            }
            var envCtrl = Object.FindFirstObjectByType<TimeOfDayEnvironmentController>();
            if (envCtrl != null) Object.Destroy(envCtrl.gameObject);
            var movCtrl = Object.FindFirstObjectByType<NpcWaypointMovementController>();
            if (movCtrl != null) Object.Destroy(movCtrl.gameObject);
            yield return null;
        }

        private static CharacterController ConfigureCanonicalPlayerCC(GameObject go)
        {
            CharacterController cc = go.AddComponent<CharacterController>();
            cc.height = 1.80f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.90f, 0f);
            cc.skinWidth = 0.04f;
            cc.stepOffset = 0.30f;
            cc.slopeLimit = 45f;
            cc.minMoveDistance = 0.001f;
            return cc;
        }

        private IEnumerator SpawnActualFirstPersonPlayerInRemanencia(Vector3 initialPos)
        {
            // Remove bare test CC so only the real FirstPersonPlayer exists in the scene
            if (testPlayerGo != null)
            {
                Object.Destroy(testPlayerGo);
                testPlayerGo = null;
                testCC = null;
            }
            yield return null;

            // Mirror the real additive Remanencia world state via the existing SecretBackroomsTransitionController API
            transitionHelperGo = new GameObject("__Test0730B_RemanenciaContext__");
            var transitionCtrl = transitionHelperGo.AddComponent<SecretBackroomsTransitionController>();
            transitionCtrl.SetWorldTransitionStateForTest(inBackrooms: true, transitioning: false);

            // Instantiate the ACTUAL FirstPersonPlayer component + canonical CharacterController + child Main Camera
            realPlayerGo = new GameObject("Player");
            realPlayerGo.transform.position = initialPos;
            realPlayerCC = ConfigureCanonicalPlayerCC(realPlayerGo);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(realPlayerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.60f, 0f);
            camGo.AddComponent<Camera>();

            // FirstPersonPlayer.Awake() automatically discovers its child Camera via GetComponentInChildren<Camera>()
            realPlayer = realPlayerGo.AddComponent<FirstPersonPlayer>();

            yield return null; // Allow Awake() & Start() to execute cleanly

            // Enter normal Exploration locomotion mode via the real FirstPersonPlayer UI state API
            realPlayer.ShowControlsOverlay = false;
            yield return null;

            Assert.AreEqual(PrimaryUIState.Exploration, realPlayer.CurrentUIState,
                "Actual FirstPersonPlayer must be in Exploration state.");
            Assert.IsTrue(realPlayer.CanPlayerMove, "Actual FirstPersonPlayer.CanPlayerMove must be true.");
            Assert.IsNull(realPlayerGo.transform.parent, "FirstPersonPlayer must never be reparented.");
        }

        private void PlaceCC(CharacterController cc, Vector3 worldPos)
        {
            cc.enabled = false;
            cc.transform.position = worldPos;
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        private void PlacePlayer(Vector3 worldPos) => PlaceCC(testCC, worldPos);

        private static float GetFootY(CharacterController cc) =>
            cc.transform.position.y + cc.center.y - cc.height * 0.5f;

        private float GetFootY() => GetFootY(testCC);
        private float GetDeckTopY() => elevator.cabinRoot.position.y + RemanenciaPassengerElevatorController.CabinDeckThicknessY;

        private PhaseTelemetrySample CaptureTelemetrySample(
            string phaseName,
            string direction,
            float elapsedSeconds,
            CharacterController cc,
            float initialContactOffset)
        {
            float deckTopY = GetDeckTopY();
            float footY = GetFootY(cc);
            float curOffset = footY - deckTopY;
            return new PhaseTelemetrySample
            {
                PhaseName = phaseName,
                Direction = direction,
                ElapsedSeconds = elapsedSeconds,
                CabinRootY = elevator.cabinRoot.position.y,
                DeckTopY = deckTopY,
                PlayerTransformY = cc.transform.position.y,
                FootY = footY,
                InitialContactOffset = initialContactOffset,
                CurrentContactOffset = curOffset,
                SignedSlippage = curOffset - initialContactOffset,
                IsGrounded = cc.isGrounded,
                CcEnabled = cc.enabled,
                TravelState = elevator.CurrentState,
                RelativeToCabin = cc.transform.position - elevator.cabinRoot.position
            };
        }

        private IEnumerator SettleRealPlayerOnDeck(float durationSeconds = 0.25f)
        {
            float start = Time.time;
            while (Time.time - start < durationSeconds)
            {
                // Zero test movement — strictly real FirstPersonPlayer.Update() -> HandleMovement()!
                yield return null;
            }
        }

        /// <summary>
        /// Steps one synchronized frame for legacy 07.30 synthetic CC tests (10.1-10.4).
        /// NOT used by 07.30B actual FirstPersonPlayer tests.
        /// </summary>
        private void StepPlayerFrame(Vector3 horizontalVelocity, float dt)
        {
            if (elevator.TryConsumePassengerTransportForPlayer(
                testCC, out float elevDeltaY, out bool suppressGravity, out bool needsCommit) && suppressGravity)
            {
                float appliedY = elevDeltaY < 0f ? elevDeltaY - 0.005f : elevDeltaY;
                Vector3 disp = (horizontalVelocity * dt) + (Vector3.up * appliedY);
                testCC.Move(disp);
                if (needsCommit)
                {
                    elevator.CommitAfterPlayerMove();
                }
            }
            else
            {
                Vector3 disp = (horizontalVelocity * dt) + (Vector3.up * (-9.81f * dt));
                testCC.Move(disp);
            }
        }

        private IEnumerator WalkPlayerHorizontallyTo(float targetX, float targetZ, float speed = 3.0f, float timeoutSeconds = 5.0f)
        {
            float startTime = Time.time;
            while (Time.time - startTime < timeoutSeconds)
            {
                Vector3 p = testPlayerGo.transform.position;
                Vector2 toTarget = new Vector2(targetX - p.x, targetZ - p.z);
                if (toTarget.magnitude <= 0.06f) break;
                Vector2 dir = toTarget.normalized;
                StepPlayerFrame(new Vector3(dir.x * speed, 0f, dir.y * speed), Time.deltaTime);
                yield return null;
            }
        }

        private IEnumerator WaitForDoorsState(ElevatorLandingId landing, ElevatorDoorState targetState, bool driveSyntheticPlayer = true, float timeoutSeconds = 6.0f)
        {
            float startTime = Time.time;
            while (Time.time - startTime < timeoutSeconds && doorCtrl.Interlock.GetLandingState(landing) != targetState)
            {
                if (driveSyntheticPlayer && testCC != null)
                {
                    StepPlayerFrame(Vector3.zero, Time.deltaTime);
                }
                yield return null;
            }
            Assert.AreEqual(targetState, doorCtrl.Interlock.GetLandingState(landing),
                $"Timed out waiting for {landing} doors to reach {targetState} (actual={doorCtrl.Interlock.GetLandingState(landing)}).");
        }

        // =====================================================================
        // 07.30B MANDATORY ACTUAL FIRSTPERSONPLAYER VERIFICATION TESTS
        // =====================================================================

        [UnityTest]
        public IEnumerator Section0730B_ActualFirstPersonPlayer_SevenPhaseTelemetry_BidirectionalSignedSlippageWithin5mm()
        {
            // Spawn ACTUAL FirstPersonPlayer in Bay 1 cabin center at Lower (-50.000)
            yield return SpawnActualFirstPersonPlayerInRemanencia(new Vector3(2.15f, -49.90f, 5.60f));
            yield return SettleRealPlayerOnDeck(0.30f);

            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f);
            Assert.IsTrue(elevator.IsCharacterInsideCabin(realPlayerCC),
                "Actual FirstPersonPlayer must be recognized as stably boarded inside Bay 1 cabin.");
            Assert.IsTrue(realPlayerCC.isGrounded,
                "Actual FirstPersonPlayer must be grounded on cabin deck before departure.");

            // Measure ACTUAL baseline initial contact offset (NOT hardcoded skinWidth!)
            float initialContactOffsetUp = GetFootY(realPlayerCC) - GetDeckTopY();

            // --- PHASE 1: Before upward departure ---
            PhaseTelemetrySample phase1BeforeUp = CaptureTelemetrySample(
                "1_BeforeUpwardDeparture", "Up", 0f, realPlayerCC, initialContactOffsetUp);

            // Dispatch upward ride via actual CabinDestinationPanel API — transport runs 100% through FirstPersonPlayer.Update()!
            Assert.IsTrue(cabinDest.Interact(realPlayerCC), "Cabin destination panel must accept upward ride for actual FirstPersonPlayer.");

            float closeWaitStart = Time.time;
            while (elevator.CurrentState == ElevatorTravelState.DoorsClosing && Time.time - closeWaitStart < 5.0f)
            {
                Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f);
                yield return null;
            }
            Assert.AreEqual(ElevatorTravelState.MovingUp, elevator.CurrentState, "Elevator must enter MovingUp.");
            Assert.AreSame(realPlayerCC, elevator.RegisteredPassenger, "Elevator must latch the actual FirstPersonPlayer CharacterController.");

            float minSlipUp = float.MaxValue;
            float maxSlipUp = float.MinValue;
            float maxAbsSlipUp = 0f;
            int framesConsumedBeforeLateUpdateUp = 0;
            int totalMovingFramesUp = 0;

            bool capturedAccelUp = false;
            bool capturedMidUp = false;
            PhaseTelemetrySample phase2AccelUp = default;
            PhaseTelemetrySample phase3MidUp = default;

            float rideUpStart = Time.time;
            while (elevator.IsMoving && Time.time - rideUpStart < 10.0f)
            {
                // Resumes AFTER RemanenciaPassengerElevatorController.Update(-50) AND FirstPersonPlayer.Update(0),
                // and STRICTLY BEFORE LateUpdate()!
                float elapsed = Time.time - rideUpStart;
                totalMovingFramesUp++;

                Assert.IsNull(realPlayerGo.transform.parent, "FirstPersonPlayer must never be reparented during ascent.");
                Assert.IsTrue(realPlayerCC.enabled, "FirstPersonPlayer CharacterController must stay enabled during ascent.");

                // Prove FirstPersonPlayer.HandleMovement() already committed cabin ascent BEFORE LateUpdate()!
                if (Mathf.Abs(elevator.cabinRoot.position.y - elevator.TravelMachine.CurrentCabinY) <= 0.0005f)
                {
                    framesConsumedBeforeLateUpdateUp++;
                }

                float curOffset = GetFootY(realPlayerCC) - GetDeckTopY();
                float signedSlip = curOffset - initialContactOffsetUp;
                if (signedSlip < minSlipUp) minSlipUp = signedSlip;
                if (signedSlip > maxSlipUp) maxSlipUp = signedSlip;
                float absSlip = Mathf.Abs(signedSlip);
                if (absSlip > maxAbsSlipUp) maxAbsSlipUp = absSlip;

                if (!capturedAccelUp && elapsed >= 1.0f)
                {
                    phase2AccelUp = CaptureTelemetrySample("2_UpwardAcceleration", "Up", elapsed, realPlayerCC, initialContactOffsetUp);
                    capturedAccelUp = true;
                }
                if (!capturedMidUp && elapsed >= 2.5f)
                {
                    phase3MidUp = CaptureTelemetrySample("3_AscentMidpoint", "Up", elapsed, realPlayerCC, initialContactOffsetUp);
                    capturedMidUp = true;
                }

                yield return null;
            }

            // --- PHASE 4: Upper arrival ---
            float upArrivalElapsed = Time.time - rideUpStart;
            Assert.IsFalse(elevator.IsMoving, "Ascent did not complete within timeout.");
            Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.001f, "Cabin must arrive at exact -46.440.");
            PhaseTelemetrySample phase4UpperArrival = CaptureTelemetrySample(
                "4_UpperArrival", "Up", upArrivalElapsed, realPlayerCC, initialContactOffsetUp);
            if (phase4UpperArrival.SignedSlippage < minSlipUp) minSlipUp = phase4UpperArrival.SignedSlippage;
            if (phase4UpperArrival.SignedSlippage > maxSlipUp) maxSlipUp = phase4UpperArrival.SignedSlippage;
            if (Mathf.Abs(phase4UpperArrival.SignedSlippage) > maxAbsSlipUp) maxAbsSlipUp = Mathf.Abs(phase4UpperArrival.SignedSlippage);

            // Wait for Upper doors to open and settle stably before downward leg
            yield return WaitForDoorsState(ElevatorLandingId.Upper, ElevatorDoorState.Open, driveSyntheticPlayer: false);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.LowerState);
            yield return SettleRealPlayerOnDeck(0.25f);

            // Measure ACTUAL baseline initial contact offset at Upper before descent
            float initialContactOffsetDown = GetFootY(realPlayerCC) - GetDeckTopY();

            // Dispatch downward ride via actual CabinDestinationPanel API
            Assert.IsTrue(cabinDest.Interact(realPlayerCC), "Cabin destination panel must accept downward ride for actual FirstPersonPlayer.");
            float downCloseWaitStart = Time.time;
            while (elevator.CurrentState == ElevatorTravelState.DoorsClosing && Time.time - downCloseWaitStart < 5.0f)
            {
                Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.001f);
                yield return null;
            }
            Assert.AreEqual(ElevatorTravelState.MovingDown, elevator.CurrentState, "Elevator must enter MovingDown.");
            Assert.AreSame(realPlayerCC, elevator.RegisteredPassenger);

            float minSlipDown = float.MaxValue;
            float maxSlipDown = float.MinValue;
            float maxAbsSlipDown = 0f;
            int totalMovingFramesDown = 0;

            bool capturedAccelDown = false;
            bool capturedMidDown = false;
            PhaseTelemetrySample phase5AccelDown = default;
            PhaseTelemetrySample phase6MidDown = default;

            float rideDownStart = Time.time;
            while (elevator.IsMoving && Time.time - rideDownStart < 10.0f)
            {
                float elapsed = Time.time - rideDownStart;
                totalMovingFramesDown++;

                Assert.IsNull(realPlayerGo.transform.parent, "FirstPersonPlayer must never be reparented during descent.");
                Assert.IsTrue(realPlayerCC.enabled, "FirstPersonPlayer CharacterController must stay enabled during descent.");

                float curOffset = GetFootY(realPlayerCC) - GetDeckTopY();
                float signedSlip = curOffset - initialContactOffsetDown;
                if (signedSlip < minSlipDown) minSlipDown = signedSlip;
                if (signedSlip > maxSlipDown) maxSlipDown = signedSlip;
                float absSlip = Mathf.Abs(signedSlip);
                if (absSlip > maxAbsSlipDown) maxAbsSlipDown = absSlip;

                if (!capturedAccelDown && elapsed >= 1.0f)
                {
                    phase5AccelDown = CaptureTelemetrySample("5_DownwardAcceleration", "Down", elapsed, realPlayerCC, initialContactOffsetDown);
                    capturedAccelDown = true;
                }
                if (!capturedMidDown && elapsed >= 2.5f)
                {
                    phase6MidDown = CaptureTelemetrySample("6_DescentMidpoint", "Down", elapsed, realPlayerCC, initialContactOffsetDown);
                    capturedMidDown = true;
                }

                yield return null;
            }

            // --- PHASE 7: Lower arrival ---
            float downArrivalElapsed = Time.time - rideDownStart;
            Assert.IsFalse(elevator.IsMoving, "Descent did not complete within timeout.");
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f, "Cabin must arrive at exact -50.000.");
            PhaseTelemetrySample phase7LowerArrival = CaptureTelemetrySample(
                "7_LowerArrival", "Down", downArrivalElapsed, realPlayerCC, initialContactOffsetDown);
            if (phase7LowerArrival.SignedSlippage < minSlipDown) minSlipDown = phase7LowerArrival.SignedSlippage;
            if (phase7LowerArrival.SignedSlippage > maxSlipDown) maxSlipDown = phase7LowerArrival.SignedSlippage;
            if (Mathf.Abs(phase7LowerArrival.SignedSlippage) > maxAbsSlipDown) maxAbsSlipDown = Mathf.Abs(phase7LowerArrival.SignedSlippage);

            yield return WaitForDoorsState(ElevatorLandingId.Lower, ElevatorDoorState.Open, driveSyntheticPlayer: false);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState);

            // Emit structured 7-phase telemetry log BEFORE assertions so exact values are always recorded!
            var sb = new StringBuilder();
            sb.AppendLine("[07.30B Telemetry] ===== ACTUAL FIRSTPERSONPLAYER 7-PHASE REPORT =====");
            sb.AppendLine(phase1BeforeUp.FormatLine());
            sb.AppendLine(phase2AccelUp.FormatLine());
            sb.AppendLine(phase3MidUp.FormatLine());
            sb.AppendLine(phase4UpperArrival.FormatLine());
            sb.AppendLine(phase5AccelDown.FormatLine());
            sb.AppendLine(phase6MidDown.FormatLine());
            sb.AppendLine(phase7LowerArrival.FormatLine());
            sb.AppendLine($"[07.30B Summary] Ascent: frames={totalMovingFramesUp}, consumedBeforeLateUpdate={framesConsumedBeforeLateUpdateUp}, " +
                          $"initOffset={initialContactOffsetUp:F5}m, minSlip={minSlipUp:+0.00000;-0.00000;0.00000}m, " +
                          $"maxSlip={maxSlipUp:+0.00000;-0.00000;0.00000}m, maxAbsSlip={maxAbsSlipUp:F5}m");
            sb.AppendLine($"[07.30B Summary] Descent: frames={totalMovingFramesDown}, " +
                          $"initOffset={initialContactOffsetDown:F5}m, minSlip={minSlipDown:+0.00000;-0.00000;0.00000}m, " +
                          $"maxSlip={maxSlipDown:+0.00000;-0.00000;0.00000}m, maxAbsSlip={maxAbsSlipDown:F5}m");
            Debug.Log(sb.ToString());

            // Strict 07.30B Assertions
            Assert.IsTrue(capturedAccelUp && capturedMidUp && capturedAccelDown && capturedMidDown,
                "All 7 real-time travel phases must be captured.");
            Assert.AreEqual(totalMovingFramesUp, framesConsumedBeforeLateUpdateUp,
                "FirstPersonPlayer.HandleMovement() must consume and commit cabin ascent on EVERY frame before LateUpdate().");
            Assert.LessOrEqual(maxAbsSlipUp, MaxAllowedSignedSlippageMeters,
                $"Ascent bidirectional signed slippage exceeded 5mm target (min={minSlipUp:F5}m, max={maxSlipUp:F5}m, maxAbs={maxAbsSlipUp:F5}m).");
            Assert.LessOrEqual(maxAbsSlipDown, MaxAllowedSignedSlippageMeters,
                $"Descent bidirectional signed slippage exceeded 5mm target (min={minSlipDown:F5}m, max={maxSlipDown:F5}m, maxAbs={maxAbsSlipDown:F5}m).");
        }

        [UnityTest]
        public IEnumerator Section0730B_ActualFirstPersonPlayer_ThreeCabinPositions_CenterRearSide_BothDirections()
        {
            yield return SpawnActualFirstPersonPlayerInRemanencia(new Vector3(2.15f, -49.90f, 5.60f));

            (string Label, float X, float Z)[] positions =
            {
                ("Center", 2.15f, 5.60f),
                ("NearRearWall", 1.72f, 5.60f),
                ("NearSideWall", 2.15f, 6.14f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                var pos = positions[i];

                // Place actual FirstPersonPlayer at test standing spot inside cabin at Lower (-50.000) & settle via real Update()
                PlaceCC(realPlayerCC, new Vector3(pos.X, -49.90f, pos.Z));
                yield return SettleRealPlayerOnDeck(0.25f);

                Assert.IsTrue(elevator.IsCharacterInsideCabin(realPlayerCC),
                    $"Position '{pos.Label}' must be recognized as inside cabin at Lower.");
                float initUp = GetFootY(realPlayerCC) - GetDeckTopY();

                // Ride UP via real FirstPersonPlayer.Update()
                Assert.IsTrue(cabinDest.Interact(realPlayerCC), $"Position '{pos.Label}' upward dispatch failed.");
                float waitUpClose = Time.time;
                while (elevator.CurrentState == ElevatorTravelState.DoorsClosing && Time.time - waitUpClose < 5.0f) yield return null;
                Assert.AreEqual(ElevatorTravelState.MovingUp, elevator.CurrentState);

                float minUp = float.MaxValue, maxUp = float.MinValue, maxAbsUp = 0f;
                float tUpStart = Time.time;
                while (elevator.IsMoving && Time.time - tUpStart < 10.0f)
                {
                    float slip = (GetFootY(realPlayerCC) - GetDeckTopY()) - initUp;
                    if (slip < minUp) minUp = slip;
                    if (slip > maxUp) maxUp = slip;
                    if (Mathf.Abs(slip) > maxAbsUp) maxAbsUp = Mathf.Abs(slip);

                    Vector3 p = realPlayerGo.transform.position;
                    Assert.GreaterOrEqual(p.x, 1.35f, $"{pos.Label} clipped West wall on ascent.");
                    Assert.LessOrEqual(p.x, 3.00f, $"{pos.Label} clipped East door on ascent.");
                    Assert.GreaterOrEqual(p.z, 4.65f, $"{pos.Label} clipped South wall on ascent.");
                    Assert.LessOrEqual(p.z, 6.53f, $"{pos.Label} clipped North wall on ascent.");
                    yield return null;
                }

                Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.001f);
                Assert.IsTrue(elevator.IsCharacterInsideCabin(realPlayerCC),
                    $"Position '{pos.Label}' must remain inside cabin upon Upper arrival.");
                yield return WaitForDoorsState(ElevatorLandingId.Upper, ElevatorDoorState.Open, driveSyntheticPlayer: false);
                yield return SettleRealPlayerOnDeck(0.20f);

                // Ride DOWN from same standing spot via real FirstPersonPlayer.Update()
                float initDown = GetFootY(realPlayerCC) - GetDeckTopY();
                Assert.IsTrue(cabinDest.Interact(realPlayerCC), $"Position '{pos.Label}' downward dispatch failed.");
                float waitDownClose = Time.time;
                while (elevator.CurrentState == ElevatorTravelState.DoorsClosing && Time.time - waitDownClose < 5.0f) yield return null;
                Assert.AreEqual(ElevatorTravelState.MovingDown, elevator.CurrentState);

                float minDown = float.MaxValue, maxDown = float.MinValue, maxAbsDown = 0f;
                float tDownStart = Time.time;
                while (elevator.IsMoving && Time.time - tDownStart < 10.0f)
                {
                    float slip = (GetFootY(realPlayerCC) - GetDeckTopY()) - initDown;
                    if (slip < minDown) minDown = slip;
                    if (slip > maxDown) maxDown = slip;
                    if (Mathf.Abs(slip) > maxAbsDown) maxAbsDown = Mathf.Abs(slip);

                    Vector3 p = realPlayerGo.transform.position;
                    Assert.GreaterOrEqual(p.x, 1.35f, $"{pos.Label} clipped West wall on descent.");
                    Assert.LessOrEqual(p.x, 3.00f, $"{pos.Label} clipped East door on descent.");
                    Assert.GreaterOrEqual(p.z, 4.65f, $"{pos.Label} clipped South wall on descent.");
                    Assert.LessOrEqual(p.z, 6.53f, $"{pos.Label} clipped North wall on descent.");
                    yield return null;
                }

                Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f);
                Assert.IsTrue(elevator.IsCharacterInsideCabin(realPlayerCC),
                    $"Position '{pos.Label}' must remain inside cabin upon Lower arrival.");
                yield return WaitForDoorsState(ElevatorLandingId.Lower, ElevatorDoorState.Open, driveSyntheticPlayer: false);

                Debug.Log($"[07.30B Position] {pos.Label} | Up(min={minUp:+0.00000;-0.00000;0.00000}m, max={maxUp:+0.00000;-0.00000;0.00000}m, maxAbs={maxAbsUp:F5}m) | " +
                          $"Down(min={minDown:+0.00000;-0.00000;0.00000}m, max={maxDown:+0.00000;-0.00000;0.00000}m, maxAbs={maxAbsDown:F5}m)");

                Assert.LessOrEqual(maxAbsUp, MaxAllowedSignedSlippageMeters,
                    $"Position '{pos.Label}' ascent signed slippage exceeded 5mm ({maxAbsUp:F5}m).");
                Assert.LessOrEqual(maxAbsDown, MaxAllowedSignedSlippageMeters,
                    $"Position '{pos.Label}' descent signed slippage exceeded 5mm ({maxAbsDown:F5}m).");
            }
        }

        // =====================================================================
        // EXISTING 07.30 PLAYMODE TESTS (PRESERVED + UPGRADED SIGNED SLIPPAGE)
        // =====================================================================

        [UnityTest]
        public IEnumerator Section10_1_And_10_2_FullRoundTripPassengerRide_CenterRearSidePositions_WithLateralMovement()
        {
            // ===== 10.1 LOWER -> UPPER PASSENGER RIDE WITH LATERAL WALKING =====
            PlacePlayer(new Vector3(4.10f, -49.96f, 5.85f));
            yield return null;
            StepPlayerFrame(Vector3.zero, 0.02f);
            yield return null;

            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f);
            Assert.AreEqual(ElevatorDoorState.Closed, doorCtrl.Interlock.LowerState);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState);

            Assert.IsTrue(lowerHall.IsAvailableForPlayer(testPlayerGo.transform.position, Vector3.left));
            Assert.IsTrue(lowerHall.Interact(testCC));
            yield return WaitForDoorsState(ElevatorLandingId.Lower, ElevatorDoorState.Open);

            yield return WalkPlayerHorizontallyTo(2.15f, 5.60f);
            Assert.IsTrue(elevator.IsCharacterInsideCabin(testCC), "Player should be physically inside Bay 1 cabin.");

            Vector3 toPanelDir = new Vector3(2.90f - testPlayerGo.transform.position.x, 0f, 4.99f - testPlayerGo.transform.position.z).normalized;
            Assert.IsTrue(cabinDest.IsAvailableForPlayer(testPlayerGo.transform.position, toPanelDir));

            float initOffsetUp = GetFootY() - GetDeckTopY();
            Assert.IsTrue(cabinDest.Interact(testCC));
            Assert.AreEqual(ElevatorTravelState.DoorsClosing, elevator.CurrentState);

            float closeStart = Time.time;
            while (elevator.CurrentState == ElevatorTravelState.DoorsClosing && Time.time - closeStart < 5.0f)
            {
                Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f,
                    "Cabin MUST NOT depart while doors are still closing!");
                StepPlayerFrame(Vector3.zero, Time.deltaTime);
                yield return null;
            }

            Assert.AreEqual(ElevatorTravelState.MovingUp, elevator.CurrentState, "Elevator must enter MovingUp after doors lock.");
            Assert.AreEqual(0f, doorCtrl.lowerLandingDoors.OpenFraction, 0.0001f);
            Assert.AreEqual(0f, doorCtrl.cabinDoors.OpenFraction, 0.0001f);
            Assert.AreEqual(0f, doorCtrl.upperLandingDoors.OpenFraction, 0.0001f);
            Assert.IsTrue(doorCtrl.cabinDoors.AreCollidersEnabled());

            float prevCabinY = elevator.cabinRoot.position.y;
            float maxAbsSlipUp = 0f;
            float rideStart = Time.time;
            while (elevator.IsMoving && Time.time - rideStart < 10.0f)
            {
                float rideElapsed = Time.time - rideStart;
                Vector3 latVel = (rideElapsed >= 0.5f && rideElapsed < 2.0f)
                    ? new Vector3(-0.35f, 0f, 0f)
                    : ((rideElapsed >= 2.0f && rideElapsed < 3.5f) ? new Vector3(0f, 0f, 0.35f) : Vector3.zero);

                StepPlayerFrame(latVel, Time.deltaTime);

                float curCabinY = elevator.cabinRoot.position.y;
                Assert.GreaterOrEqual(curCabinY, prevCabinY - 0.0001f, "Ascent cabin Y must be monotonic.");
                Assert.LessOrEqual(curCabinY, -46.440f + 0.0005f, "Ascent must never overshoot -46.440.");
                prevCabinY = curCabinY;

                Assert.AreEqual(0f, doorCtrl.lowerLandingDoors.OpenFraction, 0.0001f);
                Assert.AreEqual(0f, doorCtrl.upperLandingDoors.OpenFraction, 0.0001f);
                Assert.AreEqual(0f, doorCtrl.cabinDoors.OpenFraction, 0.0001f);
                Assert.IsTrue(doorCtrl.cabinDoors.AreCollidersEnabled());

                float signedSlip = (GetFootY() - GetDeckTopY()) - initOffsetUp;
                if (Mathf.Abs(signedSlip) > maxAbsSlipUp) maxAbsSlipUp = Mathf.Abs(signedSlip);
                Assert.LessOrEqual(Mathf.Abs(signedSlip), MaxAllowedSignedSlippageMeters,
                    $"Ascent lateral-walk signed slippage exceeded 5mm: {signedSlip:F5}m at t={rideElapsed:F2}s.");

                Vector3 pp = testPlayerGo.transform.position;
                Assert.GreaterOrEqual(pp.x, 1.35f, "Player clipped West rear cabin wall during ascent!");
                Assert.LessOrEqual(pp.x, 3.00f, "Player clipped East cabin doors during ascent!");
                Assert.GreaterOrEqual(pp.z, 4.65f, "Player clipped South cabin wall during ascent!");
                Assert.LessOrEqual(pp.z, 6.53f, "Player clipped North cabin wall during ascent!");

                yield return null;
            }

            Assert.IsFalse(elevator.IsMoving, "Elevator ascent did not finish within timeout.");
            Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.001f, "Upper stop cabin Y must snap to -46.440.");
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.LowerState, "Lower doors MUST stay Locked at Upper stop.");
            Assert.AreEqual(0f, doorCtrl.lowerLandingDoors.OpenFraction, 0.0001f, "Lower doors must remain physically closed.");

            yield return WaitForDoorsState(ElevatorLandingId.Upper, ElevatorDoorState.Open);
            Assert.AreEqual(1f, doorCtrl.upperLandingDoors.OpenFraction, 0.001f);
            Assert.AreEqual(1f, doorCtrl.cabinDoors.OpenFraction, 0.001f);
            Assert.AreEqual(0f, doorCtrl.lowerLandingDoors.OpenFraction, 0.0001f);

            yield return WalkPlayerHorizontallyTo(4.20f, 5.85f);
            Assert.Greater(testPlayerGo.transform.position.x, 4.00f, "Player must cleanly exit into Upper Waiting Area.");
            Assert.AreEqual(-46.400f, GetFootY(), 0.08f, "Player must stand solidly on Upper Waiting Area floor (-46.400).");

            // ===== 10.2 UPPER -> LOWER PASSENGER RIDE WITH LATERAL WALKING =====
            yield return WalkPlayerHorizontallyTo(2.05f, 5.15f);
            Assert.IsTrue(elevator.IsCharacterInsideCabin(testCC), "Player must re-enter cabin cleanly at Upper stop.");

            float initOffsetDown = GetFootY() - GetDeckTopY();
            Assert.IsTrue(cabinDest.Interact(testCC), "Cabin destination panel must dispatch descent to Lower.");
            float downCloseStart = Time.time;
            while (elevator.CurrentState == ElevatorTravelState.DoorsClosing && Time.time - downCloseStart < 5.0f)
            {
                Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.001f, "Cabin must not descend while upper doors are closing.");
                StepPlayerFrame(Vector3.zero, Time.deltaTime);
                yield return null;
            }

            Assert.AreEqual(ElevatorTravelState.MovingDown, elevator.CurrentState);

            prevCabinY = elevator.cabinRoot.position.y;
            float maxAbsSlipDown = 0f;
            float downStart = Time.time;
            while (elevator.IsMoving && Time.time - downStart < 10.0f)
            {
                float downElapsed = Time.time - downStart;
                Vector3 latVel = (downElapsed >= 0.5f && downElapsed < 2.0f) ? new Vector3(0.25f, 0f, 0.25f) : Vector3.zero;
                StepPlayerFrame(latVel, Time.deltaTime);

                float curCabinY = elevator.cabinRoot.position.y;
                Assert.LessOrEqual(curCabinY, prevCabinY + 0.0001f, "Descent cabin Y must be monotonic.");
                Assert.GreaterOrEqual(curCabinY, -50.000f - 0.0005f, "Descent must never overshoot -50.000.");
                prevCabinY = curCabinY;

                Assert.AreEqual(0f, doorCtrl.lowerLandingDoors.OpenFraction, 0.0001f);
                Assert.AreEqual(0f, doorCtrl.upperLandingDoors.OpenFraction, 0.0001f);
                Assert.AreEqual(0f, doorCtrl.cabinDoors.OpenFraction, 0.0001f);

                float signedSlip = (GetFootY() - GetDeckTopY()) - initOffsetDown;
                if (Mathf.Abs(signedSlip) > maxAbsSlipDown) maxAbsSlipDown = Mathf.Abs(signedSlip);
                Assert.LessOrEqual(Mathf.Abs(signedSlip), MaxAllowedSignedSlippageMeters,
                    $"Descent lateral-walk signed slippage exceeded 5mm: {signedSlip:F5}m at t={downElapsed:F2}s.");

                yield return null;
            }

            Assert.IsFalse(elevator.IsMoving);
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f, "Lower stop cabin Y must snap to -50.000.");
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState, "Upper doors MUST lock again at Lower stop.");
            Assert.AreEqual(0f, doorCtrl.upperLandingDoors.OpenFraction, 0.0001f);

            yield return WaitForDoorsState(ElevatorLandingId.Lower, ElevatorDoorState.Open);

            yield return WalkPlayerHorizontallyTo(4.20f, 5.85f);
            Assert.Greater(testPlayerGo.transform.position.x, 4.00f, "Player must cleanly exit into Nivel 0 lobby.");
            Assert.AreEqual(-50.000f, GetFootY(), 0.08f, "Player must stand solidly on Nivel 0 floor (-50.000).");

            Debug.Log($"[07.30 PlayMode Lateral] Round-trip PASS | maxAbsSlipUp={maxAbsSlipUp:F5}m | maxAbsSlipDown={maxAbsSlipDown:F5}m");
        }

        [UnityTest]
        public IEnumerator Section10_3_EmptyHallDispatch_BothDirections_AndSameFloorNoOp()
        {
            PlacePlayer(new Vector3(4.10f, -46.36f, 6.20f));
            yield return null;
            StepPlayerFrame(Vector3.zero, 0.02f);
            yield return null;
            Vector3 playerStartUpper = testPlayerGo.transform.position;

            Assert.IsTrue(upperHall.IsAvailableForPlayer(testPlayerGo.transform.position, Vector3.left));
            Assert.IsTrue(upperHall.Interact(testCC), "Upper hall call must dispatch empty cabin from Lower.");

            float upStart = Time.time;
            while ((elevator.CurrentState == ElevatorTravelState.DoorsClosing || elevator.IsMoving) && Time.time - upStart < 12.0f)
            {
                Assert.IsNull(elevator.RegisteredPassenger, "Empty hall dispatch MUST NOT latch an outside player!");
                StepPlayerFrame(Vector3.zero, Time.deltaTime);
                yield return null;
            }

            Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.001f);
            Assert.AreEqual(playerStartUpper.y, testPlayerGo.transform.position.y, 0.05f, "Waiting player must not shift vertically during empty dispatch.");
            yield return WaitForDoorsState(ElevatorLandingId.Upper, ElevatorDoorState.Open);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.LowerState);

            PlacePlayer(new Vector3(4.10f, -49.96f, 6.20f));
            yield return null;
            StepPlayerFrame(Vector3.zero, 0.02f);
            yield return null;

            Assert.IsTrue(lowerHall.IsAvailableForPlayer(testPlayerGo.transform.position, Vector3.left));
            Assert.IsTrue(lowerHall.Interact(testCC), "Lower hall call must close Upper doors and dispatch empty cabin from Upper.");

            float downStart = Time.time;
            while ((elevator.CurrentState == ElevatorTravelState.DoorsClosing || elevator.IsMoving) && Time.time - downStart < 14.0f)
            {
                Assert.IsNull(elevator.RegisteredPassenger, "Empty downward dispatch MUST NOT latch outside player!");
                StepPlayerFrame(Vector3.zero, Time.deltaTime);
                yield return null;
            }

            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f);
            yield return WaitForDoorsState(ElevatorLandingId.Lower, ElevatorDoorState.Open);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState);

            Assert.IsTrue(lowerHall.Interact(testCC));
            Assert.IsFalse(elevator.IsMoving);
            Assert.IsFalse(elevator.TravelMachine.PendingDestination.HasValue,
                "Calling elevator at its current floor must NOT schedule vertical travel.");
        }

        [UnityTest]
        public IEnumerator Section10_4_Safety_Obstruction_MidTravelReject_FaultHalt_And_Bay2OpenFall()
        {
            PlacePlayer(new Vector3(4.10f, -49.96f, 5.85f));
            yield return null;
            Assert.IsTrue(lowerHall.Interact(testCC));
            yield return WaitForDoorsState(ElevatorLandingId.Lower, ElevatorDoorState.Open);

            PlacePlayer(new Vector3(3.08f, -49.96f, 5.85f));
            yield return null;
            Assert.IsTrue(doorCtrl.IsThresholdObstructed(ElevatorLandingId.Lower),
                "Player standing in doorway must trigger threshold anti-pinch obstruction.");

            upperHall.Interact(testCC);
            float obsStart = Time.time;
            while (Time.time - obsStart < 0.6f) yield return null;
            Assert.IsFalse(elevator.IsMoving, "Elevator MUST NOT depart while threshold is obstructed!");
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f);

            PlacePlayer(new Vector3(4.10f, -49.96f, 5.85f));
            yield return null;
            Assert.IsTrue(upperHall.Interact(testCC));

            float waitMoveStart = Time.time;
            while (!elevator.IsMoving && Time.time - waitMoveStart < 6.0f) yield return null;
            Assert.IsTrue(elevator.IsMoving, "Elevator should depart once threshold is clear.");

            float midStart = Time.time;
            while (Time.time - midStart < 1.5f) yield return null;
            float midY = elevator.cabinRoot.position.y;
            Assert.Greater(midY, -49.95f);
            Assert.Less(midY, -46.50f);

            Assert.IsFalse(lowerHall.Interact(testCC), "Lower hall call must be rejected mid-travel.");
            Assert.IsFalse(upperHall.Interact(testCC), "Upper hall call must be rejected mid-travel.");
            Assert.IsFalse(doorCtrl.RequestOpenLanding(ElevatorLandingId.Lower), "Lower doors cannot open mid-travel.");
            Assert.IsFalse(doorCtrl.RequestOpenLanding(ElevatorLandingId.Upper), "Upper doors cannot open mid-travel.");

            elevator.TriggerFault("Automated PlayMode safety fault test");
            float faultY = elevator.cabinRoot.position.y;
            float faultWait = Time.time;
            while (Time.time - faultWait < 0.4f) yield return null;

            Assert.IsTrue(elevator.IsFaulted);
            Assert.IsFalse(elevator.IsMoving);
            Assert.AreEqual(faultY, elevator.cabinRoot.position.y, 0.001f, "Faulted cabin must remain halted in place.");
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.LowerState);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.CabinState);
            Assert.IsFalse(doorCtrl.RequestOpenLanding(ElevatorLandingId.Lower));
            Assert.IsFalse(doorCtrl.RequestOpenLanding(ElevatorLandingId.Upper));

            Assert.IsFalse(lowerHall.IsAvailableForPlayer(new Vector3(4.10f, -49.96f, 7.85f), Vector3.left));
            Assert.IsFalse(upperHall.IsAvailableForPlayer(new Vector3(4.10f, -46.36f, 7.85f), Vector3.left));

            PlacePlayer(new Vector3(4.00f, -46.36f, 7.85f));
            yield return null;
            float fallStart = Time.time;
            float vy = 0f;
            while (Time.time - fallStart < 2.2f)
            {
                float dt = Time.deltaTime;
                vy -= 9.81f * dt;
                float vx = testPlayerGo.transform.position.x > 2.20f ? -2.8f : 0f;
                testCC.Move(new Vector3(vx * dt, vy * dt, 0f));
                if (testCC.isGrounded && testPlayerGo.transform.position.y < -49.5f) break;
                yield return null;
            }

            Assert.Less(testPlayerGo.transform.position.x, 3.00f, "Player must walk unimpeded into open Upper Bay 2 shaft.");
            Assert.AreEqual(-50.000f, GetFootY(), 0.12f,
                "Player entering open Bay 2 upper shaft must fall unobstructed to Backrooms_Floor (-50.000).");
        }
    }
}
#endif
