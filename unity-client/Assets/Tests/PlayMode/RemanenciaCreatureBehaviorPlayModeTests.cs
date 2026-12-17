#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MyVirtualCommunity.PlayModeTests
{
    public sealed class RemanenciaCreatureBehaviorPlayModeTests
    {
        private const string BehaviorLabScenePath = "Assets/Scenes/Dev/RemanenciaCreatureBehaviorLab.unity";
        private const string MalePrefabPath = "Assets/Prefabs/Remanencia/Fauna/Remanencia_MaleCreature.prefab";
        private const string FemalePrefabPath = "Assets/Prefabs/Remanencia/Fauna/Remanencia_FemaleCreature.prefab";

        private static string GetCaptureDir()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "scratch", "creature_0746c_verify", "playmode_captures"));
        }

        private IEnumerator LoadBehaviorLabHarness(Action<RemanenciaCreatureBehaviorLabHarness> onReady)
        {
            AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(
                BehaviorLabScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!load.isDone) yield return null;
            yield return null;

            var harness = Object.FindFirstObjectByType<RemanenciaCreatureBehaviorLabHarness>();
            Assert.IsNotNull(harness, "BehaviorLab_Harness missing after loading BehaviorLab.");
            Assert.IsTrue(harness.InitializeLab(), "Harness.InitializeLab failed.");
            yield return null;
            onReady?.Invoke(harness);
        }

        [UnityTest]
        public IEnumerator Perception_Radius_FOV_Occlusion_Proximity_Illumination_LastKnown_AndMissingTarget()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);

            RemanenciaCreaturePerceptionSensor sensor = harness.MaleBehavior.GetComponent<RemanenciaCreaturePerceptionSensor>();
            Assert.IsNotNull(sensor);
            // Freeze male motor during isolated perception tests by deactivating behavior
            harness.MaleBehavior.Deactivate();

            Transform maleTr = harness.MaleBehavior.transform;
            maleTr.SetPositionAndRotation(new Vector3(-2.0f, 0f, -2.5f), Quaternion.identity);
            sensor.VisualDetectionRadius = 10.0f;
            sensor.HorizontalFovDegrees = 100.0f;
            sensor.CloseProximityRadius = 2.4f;
            sensor.ResetPerceptionMemory();

            // Creature mesh faces -transform.forward (-Z at identity)
            // 1. Out of visual range (dist > 10m directly ahead in -Z)
            harness.SetObserverPose(new Vector3(-2.0f, 0f, -15.5f), maleTr.position + Vector3.up * 0.25f);
            yield return null;
            Assert.IsFalse(sensor.CanSeePlayer, "Target beyond VisualDetectionRadius must not be seen.");
            Assert.IsFalse(sensor.IsPlayerNear);
            Assert.IsFalse(sensor.IsIlluminated);
            Assert.IsTrue(float.IsPositiveInfinity(sensor.TimeSinceLastSeen));

            // 2. Inside radius & FOV (6.0 m straight in front along -Z)
            Vector3 frontObsPos = new Vector3(-2.0f, 0f, -8.5f);
            harness.SetObserverPose(frontObsPos, maleTr.position + Vector3.up * 0.25f);
            yield return null;
            Assert.IsTrue(sensor.CanSeePlayer, "Target inside radius and FOV in front (-Z) must be seen.");
            Assert.IsFalse(sensor.IsPlayerNear, "6m must be outside closeProximityRadius 2.4m.");
            Assert.IsTrue(sensor.HasLastKnownPlayerPosition);
            Assert.Less(Vector3.Distance(sensor.LastKnownPlayerPosition, harness.ObserverEye.position), 0.1f);
            Assert.Less(sensor.TimeSinceLastSeen, 0.25f);

            // 3. Behind creature (+Z direction, 5.0 m away -> outside FOV & outside proximity)
            harness.SetObserverPose(new Vector3(-2.0f, 0f, +0.2f), maleTr.position + Vector3.up * 0.25f);
            yield return null;
            Assert.IsFalse(sensor.CanSeePlayer, "Target behind creature (+Z) outside close proximity must not be seen visually.");

            // Wait 0.25s and verify TimeSinceLastSeen advances cleanly
            yield return new WaitForSeconds(0.25f);
            Assert.Greater(sensor.TimeSinceLastSeen, 0.20f, "TimeSinceLastSeen must advance after losing visual contact.");

            // 4. Obstacle occlusion between creature head and observer in front (-Z)
            GameObject blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.name = "TempPerceptionBlocker";
            blocker.transform.position = new Vector3(-2.0f, 1.0f, -5.2f);
            blocker.transform.localScale = new Vector3(2.5f, 2.5f, 0.4f);
            yield return new WaitForFixedUpdate();
            try
            {
                harness.SetObserverPose(frontObsPos, maleTr.position + Vector3.up * 0.25f);
                yield return null;
                Assert.IsFalse(sensor.CanSeePlayer, "Solid collider between head and observer must block LOS.");

                // 5. Close-range proximity awareness even through obstacle / outside FOV
                harness.SetObserverPose(new Vector3(-2.0f, 0f, -1.0f), maleTr.position + Vector3.up * 0.25f);
                yield return null;
                Assert.IsTrue(sensor.IsPlayerNear, "Target within CloseProximityRadius must set IsPlayerNear=true even without FOV.");
            }
            finally
            {
                Object.DestroyImmediate(blocker);
            }

            // 6. Flashlight beam illumination (front unoccluded -> illuminated; off -> false; explicit Notify -> true)
            harness.SetObserverPose(frontObsPos, sensor.EyeWorldPosition);
            harness.SetSimulatedIllumination(true);
            yield return null;
            Assert.IsTrue(sensor.IsIlluminated, "Aimed SpotLight inside range and unoccluded must set IsIlluminated=true.");

            harness.SetSimulatedIllumination(false);
            yield return null;
            Assert.IsFalse(sensor.IsIlluminated, "Disabling spotlight must clear IsIlluminated.");

            sensor.NotifyIlluminated(true, frontObsPos);
            Assert.IsTrue(sensor.IsIlluminated, "NotifyIlluminated(true) must report illuminated.");
            sensor.ClearExternalIllumination();

            // 7. Destroyed / missing observer target safety (must never throw)
            GameObject tempTarget = new GameObject("TempDestroyedObserver");
            sensor.SetObserverTarget(tempTarget.transform);
            sensor.EvaluateNow();
            Object.DestroyImmediate(tempTarget);
            yield return null;
            Assert.DoesNotThrow(() => sensor.EvaluateNow());
            Assert.IsFalse(sensor.CanSeePlayer);
            Assert.IsFalse(sensor.IsPlayerNear);
        }

        [UnityTest]
        public IEnumerator Male_CautiousDefault_Patrols_StartlesAndWithdraws_NeverAttacks()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);

            RemanenciaMaleTerritorialBehavior male = harness.MaleBehavior;
            Assert.IsFalse(male.IsTerritorialModeEnabled, "Male must default to cautious initial phase.");
            Assert.AreNotEqual(RemanenciaMaleBehaviorState.Inactive, male.CurrentState);

            // Speed up slightly while keeping real animation/movement updates intact
            male.GetComponent<RemanenciaCreatureAnimationDriver>().SetPlaybackSpeed(1.5f);

            // Wait until Male leaves DenResting -> Patrol
            float t = 3.0f;
            while (male.CurrentState != RemanenciaMaleBehaviorState.Patrol && t > 0f)
            {
                t -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, male.CurrentState, "Male did not enter Patrol state.");

            // Illuminate Male inside cautious zone -> Alert -> Startle + CautiousRetreat to Den
            harness.SetObserverPose(
                new Vector3(male.transform.position.x, 0f, male.transform.position.z - 3.2f),
                male.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            bool sawWithdrawal = false;
            bool everConfronted = false;
            float retreatWait = 6.0f;
            while (retreatWait > 0f)
            {
                if (male.CurrentState == RemanenciaMaleBehaviorState.CautiousRetreat) sawWithdrawal = true;
                if (male.CurrentState == RemanenciaMaleBehaviorState.TerritorialConfront) everConfronted = true;
                if (sawWithdrawal && Vector3.Distance(male.transform.position, harness.Anchors.MaleDenUnfinishedBay.position) < 0.35f)
                {
                    break;
                }
                retreatWait -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(sawWithdrawal, "Male must enter CautiousRetreat when approached/illuminated in cautious mode.");
            Assert.IsFalse(everConfronted, "Male must NEVER enter TerritorialConfront while territorialModeEnabled=false.");
            Assert.GreaterOrEqual(male.StartleCount, 1, "Male should play Startle recoil on cautious retreat.");

            // Threat leaves -> returns to Patrol / DenResting smoothly
            harness.SetSimulatedIllumination(false);
            harness.SetObserverPose(new Vector3(-2.0f, 0f, -18.0f), male.transform.position);
            float recoverWait = 4.0f;
            while (male.CurrentState != RemanenciaMaleBehaviorState.Patrol && recoverWait > 0f)
            {
                recoverWait -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, male.CurrentState, "Male should resume Patrol once threat clears.");
        }

        [UnityTest]
        public IEnumerator Male_TerritorialMode_ConfrontsWithinBounds_DisengagesAndReturns()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);

            RemanenciaMaleTerritorialBehavior male = harness.MaleBehavior;
            var driver = male.GetComponent<RemanenciaCreatureAnimationDriver>();
            driver.SetPlaybackSpeed(1.8f);
            var motor = male.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var fastMale = RemanenciaCreatureMovementProfile.CreateMaleDefault();
            fastMale.walkSpeed = 1.4f;
            fastMale.creepSpeed = 0.9f;
            fastMale.runSpeed = 2.2f;
            motor.ConfigureProfile(fastMale);

            // Explicitly enable territorial mode
            harness.SetMaleTerritorialMode(true);
            Assert.IsTrue(male.IsTerritorialModeEnabled);

            // Intrude inside territory near ServiceSpine (-0.50, 0, -1.50), in view of male
            Vector3 intruderPos = new Vector3(-2.60f, 0f, -1.90f);
            Assert.IsTrue(male.IsPositionInsideTerritory(intruderPos));
            harness.SetObserverPose(intruderPos, male.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            bool confronted = false;
            float wait = 6.0f;
            float minObservedDistance = float.MaxValue;
            while (wait > 0f)
            {
                float dXZ = Vector2.Distance(
                    new Vector2(male.transform.position.x, male.transform.position.z),
                    new Vector2(intruderPos.x, intruderPos.z));
                minObservedDistance = Mathf.Min(minObservedDistance, dXZ);

                if (male.CurrentState == RemanenciaMaleBehaviorState.TerritorialConfront)
                {
                    confronted = true;
                    if (!male.GetComponent<RemanenciaCreatureLocomotionMotor>().IsMoving && dXZ <= male.ConfrontMinStopDistance + 0.35f)
                    {
                        break;
                    }
                }
                Assert.IsTrue(male.IsPositionInsideTerritory(male.transform.position),
                    $"Male left territory bounds during confrontation at {male.transform.position}.");
                wait -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(confronted, "Territorial Male must enter TerritorialConfront when intruder enters territory.");
            Assert.GreaterOrEqual(male.ConfrontCount, 1);
            Assert.GreaterOrEqual(minObservedDistance, male.ConfrontMinStopDistance - 0.25f,
                "Male confrontation must respect minimum standoff distance and never overlap player.");

            // Intruder flees OUTSIDE territory behind the NorthDivider wall (+Z > 2.0)
            harness.SetSimulatedIllumination(false);
            harness.SetObserverPose(new Vector3(-1.50f, 0f, +3.60f), male.transform.position);
            bool sawDisengage = false;
            bool sawReturnToDen = false;
            bool reachedDenBeforePatrol = false;
            float minDenDistanceDuringReturn = float.MaxValue;
            float disWait = 12.0f;
            while (disWait > 0f)
            {
                if (male.CurrentState == RemanenciaMaleBehaviorState.Disengage)
                {
                    sawDisengage = true;
                }
                if (male.CurrentState == RemanenciaMaleBehaviorState.ReturnToDen)
                {
                    sawReturnToDen = true;
                    float denDist = Vector3.Distance(male.transform.position, harness.Anchors.MaleDenUnfinishedBay.position);
                    minDenDistanceDuringReturn = Mathf.Min(minDenDistanceDuringReturn, denDist);
                    if (denDist <= 0.35f)
                    {
                        reachedDenBeforePatrol = true;
                    }
                }
                if (sawReturnToDen && male.CurrentState == RemanenciaMaleBehaviorState.Patrol)
                {
                    break;
                }
                Assert.IsTrue(male.IsPositionInsideTerritory(male.transform.position),
                    "Male must NEVER chase outside its strict territory bounds.");
                disWait -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(sawDisengage, "Male must enter Disengage when intruder leaves territory.");
            Assert.IsTrue(sawReturnToDen, "Male must enter ReturnToDen after Disengage.");
            Assert.IsTrue(reachedDenBeforePatrol,
                $"Male must physically reach MaleDenUnfinishedBay (minDist={minDenDistanceDuringReturn:F2}m) before resuming Patrol.");
            Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, male.CurrentState, "Male must resume Patrol after returning to den.");
        }

        [UnityTest]
        public IEnumerator Male_CautiousObservationAtDistance_DoesNotRetreatUntilApproachedOrIlluminated()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);

            RemanenciaMaleTerritorialBehavior male = harness.MaleBehavior;
            Assert.IsFalse(male.IsTerritorialModeEnabled, "Male must default to cautious mode.");

            // Place observer 8.0m straight ahead (-Z) of male at (-5.20, 0, -4.80):
            // inside visualDetectionRadius (11m) and FOV, but > cautiousStartleDistance (4.5m) & > closeProximityRadius (2.6m).
            Vector3 distantObsPos = new Vector3(-5.20f, 0f, -12.80f);
            harness.SetSimulatedIllumination(false);
            harness.SetObserverPose(distantObsPos, male.transform.position + Vector3.up * 0.25f);

            float alertWait = 2.0f;
            while (male.CurrentState != RemanenciaMaleBehaviorState.Alert && alertWait > 0f)
            {
                alertWait -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaMaleBehaviorState.Alert, male.CurrentState, "Male should enter Alert on distant visual detection.");

            // Remain visible for > alertHoldDuration (0.45s): must stay Alert, never retreat or startle
            float observeDuration = 1.15f;
            while (observeDuration > 0f)
            {
                Assert.AreEqual(RemanenciaMaleBehaviorState.Alert, male.CurrentState,
                    "Cautious male must remain in Alert when observer stays at a distance without illuminating.");
                Assert.AreEqual(0, male.StartleCount, "Startle must not fire during distant observation.");
                Assert.AreNotEqual(RemanenciaMaleBehaviorState.TerritorialConfront, male.CurrentState);
                observeDuration -= Time.deltaTime;
                yield return null;
            }

            // Now illuminate the male -> must trigger Startle and CautiousRetreat
            harness.SetSimulatedIllumination(true);
            float retreatWait = 3.0f;
            while (male.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && retreatWait > 0f)
            {
                Assert.AreNotEqual(RemanenciaMaleBehaviorState.TerritorialConfront, male.CurrentState);
                retreatWait -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, male.CurrentState,
                "Cautious male must enter CautiousRetreat when illuminated.");
            Assert.GreaterOrEqual(male.StartleCount, 1, "Cautious male must trigger Startle on retreat.");
        }

        [UnityTest]
        public IEnumerator Male_CautiousPatrol_VisitsApprovedHabitatRoute()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);

            RemanenciaMaleTerritorialBehavior male = harness.MaleBehavior;
            Assert.IsFalse(male.IsTerritorialModeEnabled, "Male must default to cautious mode.");

            var motor = male.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var fastCautious = RemanenciaCreatureMovementProfile.CreateMaleDefault();
            fastCautious.creepSpeed = 2.8f;
            fastCautious.walkSpeed = 2.8f;
            fastCautious.runSpeed = 3.2f;
            motor.ConfigureProfile(fastCautious);

            bool visitedTerritory = false;
            bool visitedServiceSpine = false;
            bool visitedWorkshop = false;

            float patrolWait = 12.0f;
            while (patrolWait > 0f)
            {
                if (Vector3.Distance(male.transform.position, harness.Anchors.MaleTerritoryUnfinishedBay.position) <= 0.35f)
                    visitedTerritory = true;
                if (Vector3.Distance(male.transform.position, harness.Anchors.MalePatrolServiceSpine.position) <= 0.35f)
                    visitedServiceSpine = true;
                if (Vector3.Distance(male.transform.position, harness.Anchors.MalePatrolMaintenanceWorkshop.position) <= 0.35f)
                    visitedWorkshop = true;

                if (visitedTerritory && visitedServiceSpine && visitedWorkshop)
                    break;

                patrolWait -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(visitedTerritory, "Cautious patrol must visit MaleTerritoryUnfinishedBay.");
            Assert.IsTrue(visitedServiceSpine, "Cautious patrol must visit MalePatrolServiceSpine.");
            Assert.IsTrue(visitedWorkshop, "Cautious patrol must visit MalePatrolMaintenanceWorkshop.");
        }

        [UnityTest]
        public IEnumerator Female_RefugeProgression_FP1_UpwardFR1Climb_FP2FP3_Concealed_NoTeleportOrDownwardClimb()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);

            RemanenciaFemaleEvasiveBehavior female = harness.FemaleBehavior;
            var driver = female.GetComponent<RemanenciaCreatureAnimationDriver>();
            driver.SetPlaybackSpeed(2.2f);
            // Increase Female profile speed cleanly for PlayMode timing stability within test budget
            var motor = female.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var fastFemale = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastFemale.runSpeed = 2.6f;
            fastFemale.walkSpeed = 1.6f;
            fastFemale.climbSpeed = 1.8f;
            motor.ConfigureProfile(fastFemale);

            Assert.AreEqual(RemanenciaFemaleRefugeStage.SupplyStorageDen, female.CurrentRefugeStage);
            Assert.IsFalse(female.HasAscendedVerticalChase);

            float maxFrameJump = 0f;
            Vector3 prevPos = female.transform.position;

            void CheckNoTeleport()
            {
                float step = Vector3.Distance(prevPos, female.transform.position);
                maxFrameJump = Mathf.Max(maxFrameJump, step);
                prevPos = female.transform.position;
                Assert.Less(step, 0.55f, $"Female must move continuously without teleporting (frame delta={step:F2}m).");
            }

            // Stage 0 -> 1: Threaten in Supply Storage -> flees via F-P1 -> LinenHideout
            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), female.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float t1 = 8.0f;
            while (female.CurrentRefugeStage < RemanenciaFemaleRefugeStage.LinenHideout && t1 > 0f)
            {
                CheckNoTeleport();
                t1 -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleRefugeStage.LinenHideout, female.CurrentRefugeStage,
                "Female should flee via F-P1 to LinenHideout.");

            // Wait until Concealed in Linen
            float c1 = 2.0f;
            while (female.CurrentState != RemanenciaFemaleBehaviorState.Concealed && c1 > 0f)
            {
                CheckNoTeleport();
                c1 -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleBehaviorState.Concealed, female.CurrentState);

            // Stage 1 -> 2: Approach Linen hideout closely -> AscendingChase climbs F-R1 upward 3.60m -> Room 201
            harness.SetObserverPose(new Vector3(4.90f, 0f, 6.10f), female.transform.position + Vector3.up * 0.25f);
            bool observedClimbing = false;
            float prevY = female.transform.position.y;
            float t2 = 10.0f;
            while (female.CurrentRefugeStage < RemanenciaFemaleRefugeStage.Room201Upper && t2 > 0f)
            {
                CheckNoTeleport();
                if (motor.IsClimbing || female.CurrentState == RemanenciaFemaleBehaviorState.AscendingChase)
                {
                    if (motor.IsClimbing) observedClimbing = true;
                }
                Assert.GreaterOrEqual(female.transform.position.y, prevY - 0.05f,
                    "Female must NEVER descend during upward F-R1 vertical chase.");
                prevY = Mathf.Max(prevY, female.transform.position.y);
                t2 -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(observedClimbing, "Female must execute real Climbing state through F-R1.");
            Assert.IsTrue(female.HasAscendedVerticalChase);
            Assert.AreEqual(RemanenciaFemaleRefugeStage.Room201Upper, female.CurrentRefugeStage);
            Assert.GreaterOrEqual(female.transform.position.y, 3.45f, "Female must arrive at Room 201 upper floor (Y=3.60m).");

            // Stage 2 -> 3: Threaten upper Room 201 from the NORTH side (observer capsule body must not overlap the female
            // nor sit on the southbound F-P2 -> F-P3 -> Room 203 refuge route) -> flees through F-P2 -> F-P3 -> Room 203
            harness.SetObserverPose(new Vector3(5.50f, 3.60f, 7.30f), female.transform.position + Vector3.up * 0.25f);
            var femaleSensor = female.GetComponent<RemanenciaCreaturePerceptionSensor>();
            femaleSensor.EvaluateNow();
            Assert.IsTrue(femaleSensor.IsPlayerNear || femaleSensor.CanSeePlayer,
                "Repositioned observer must still be perceived as a threat by the Female sensor.");
            bool sawEvasiveFlee = false;
            float t3 = 12.0f;
            while ((female.CurrentRefugeStage < RemanenciaFemaleRefugeStage.Room203Upper ||
                    female.CurrentState != RemanenciaFemaleBehaviorState.Concealed) && t3 > 0f)
            {
                CheckNoTeleport();
                if (female.CurrentState == RemanenciaFemaleBehaviorState.FleeingToRefuge) sawEvasiveFlee = true;
                Assert.GreaterOrEqual(female.transform.position.y, 3.45f, "Female must remain on upper floor.");
                t3 -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(sawEvasiveFlee, "Female must exercise FleeingToRefuge toward Room 203.");
            Assert.AreEqual(RemanenciaFemaleRefugeStage.Room203Upper, female.CurrentRefugeStage);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.Concealed, female.CurrentState);
            Assert.Less(Vector3.Distance(female.transform.position, harness.Anchors.FemaleHideoutRoom203.position), 0.35f);

            // Persistent threat keeps her concealed; never descends back down F-R1
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.Concealed, female.CurrentState,
                "Female must remain Concealed in Room 203 while threat/memory persists.");
            Assert.GreaterOrEqual(female.transform.position.y, 3.45f, "Female must never climb downward or teleport down.");

            // Direct downward ClimbTo safety invariant on locomotion motor
            Assert.IsFalse(motor.ClimbTo(new Vector3(4.70f, 0.0f, 5.10f), Vector3.left),
                "Downward climbing must remain explicitly rejected.");
        }

        [UnityTest]
        public IEnumerator Integration_SharedSystems_Isolation_Determinism_AndCapture8VisualMoments()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);

            RemanenciaMaleTerritorialBehavior male = harness.MaleBehavior;
            RemanenciaFemaleEvasiveBehavior female = harness.FemaleBehavior;

            // 1. Verify shared systems & independent state isolation
            Assert.AreEqual(
                male.GetComponent<Animator>().runtimeAnimatorController,
                female.GetComponent<Animator>().runtimeAnimatorController,
                "Both variants must share AC_Remanencia_Creature AnimatorController.");
            var femaleInitialState = female.CurrentState;
            var femaleInitialStage = female.CurrentRefugeStage;
            harness.SetMaleTerritorialMode(true);
            yield return null;
            Assert.AreEqual(femaleInitialState, female.CurrentState, "Male territorial toggle must not alter Female state.");
            Assert.AreEqual(femaleInitialStage, female.CurrentRefugeStage);

            // 2. Verify determinism across ResetScenario()
            harness.ResetScenario();
            yield return null;
            RemanenciaMaleBehaviorState s1 = male.CurrentState;
            yield return new WaitForSeconds(0.95f);
            RemanenciaMaleBehaviorState s2 = male.CurrentState;

            harness.ResetScenario();
            yield return null;
            Assert.AreEqual(s1, male.CurrentState, "Initial state after ResetScenario must be deterministic.");
            yield return new WaitForSeconds(0.95f);
            Assert.AreEqual(s2, male.CurrentState, "Timed state transition after ResetScenario must be deterministic.");

            // 3. Visual captures of all 8 required PlayMode moments
            string captureDir = GetCaptureDir();
            Directory.CreateDirectory(captureDir);

            Camera cam = harness.LabCamera;
            Assert.IsNotNull(cam, "LabCamera missing.");
            male.GetComponent<RemanenciaCreatureAnimationDriver>().SetPlaybackSpeed(1.5f);
            female.GetComponent<RemanenciaCreatureAnimationDriver>().SetPlaybackSpeed(2.0f);
            var fMotor = female.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var fFast = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fFast.runSpeed = 2.5f;
            fFast.walkSpeed = 1.6f;
            fFast.climbSpeed = 1.7f;
            fMotor.ConfigureProfile(fFast);

            var capturePaths = new List<string>();

            string CaptureShot(string fileName, Vector3 camPos, Vector3 camLookAt)
            {
                cam.transform.position = camPos;
                cam.transform.rotation = Quaternion.LookRotation((camLookAt - camPos).normalized, Vector3.up);
                var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                cam.Render();
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                cam.targetTexture = null;
                RenderTexture.active = prev;
                rt.Release();
                Object.DestroyImmediate(rt);
                string full = Path.Combine(captureDir, fileName);
                File.WriteAllBytes(full, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Assert.IsTrue(File.Exists(full));
                capturePaths.Add(full);
                return full;
            }

            // Moment 1: Female observing distant observer (can see at ~8.8m straight ahead -Z, stays DenObserving without fleeing)
            harness.ResetScenario();
            harness.SetObserverPose(new Vector3(2.50f, 0f, -2.00f), female.transform.position + Vector3.up * 0.25f);
            yield return new WaitForSeconds(0.45f);
            CaptureShot("01_observing_at_distance.png",
                female.transform.position + new Vector3(-1.9f, 1.30f, -2.2f),
                female.transform.position + new Vector3(0f, 0.25f, 0.1f));

            // Moment 2: Male cautious withdrawal
            harness.SetObserverPose(new Vector3(male.transform.position.x + 1.5f, 0f, male.transform.position.z - 2.6f), male.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);
            float w2 = 3.0f;
            while (male.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && w2 > 0f)
            {
                w2 -= Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.30f);
            CaptureShot("02_male_cautious_withdrawal.png",
                male.transform.position + new Vector3(2.2f, 1.40f, -2.1f),
                male.transform.position + Vector3.up * 0.22f);

            // Moment 3: Male patrol (Territorial or regular patrol)
            harness.ResetScenario();
            harness.SetMaleTerritorialMode(true);
            float w3 = 2.5f;
            while (male.CurrentState != RemanenciaMaleBehaviorState.Patrol && w3 > 0f)
            {
                w3 -= Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.55f);
            CaptureShot("03_male_patrol.png",
                male.transform.position + new Vector3(2.3f, 1.50f, -2.3f),
                male.transform.position + Vector3.up * 0.22f);

            // Moment 4: Male territorial confrontation (safe standoff against DummyObserver inside territory)
            Vector3 confrontObs = new Vector3(-2.40f, 0f, -2.10f);
            harness.SetObserverPose(confrontObs, male.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);
            float w4 = 5.0f;
            while (male.CurrentState != RemanenciaMaleBehaviorState.TerritorialConfront && w4 > 0f)
            {
                w4 -= Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.95f);
            Vector3 midConfront = (male.transform.position + confrontObs) * 0.5f + Vector3.up * 0.55f;
            CaptureShot("04_male_territorial_confrontation.png",
                midConfront + new Vector3(0.4f, 1.45f, -3.5f),
                midConfront);

            // Moment 5: Female fleeing through F-P1 breach (Supply Storage -> Linen)
            harness.ResetScenario();
            fMotor.ConfigureProfile(fFast);
            harness.SetObserverPose(new Vector3(0.50f, 0f, 6.80f), female.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);
            yield return new WaitForSeconds(0.70f);
            CaptureShot("05_female_fleeing_fp1.png",
                new Vector3(3.15f, 1.35f, 5.20f),
                new Vector3(4.00f, 0.25f, 6.75f));

            // Wait until Concealed in Linen
            float wLinen = 5.0f;
            while ((female.CurrentRefugeStage < RemanenciaFemaleRefugeStage.LinenHideout ||
                    female.CurrentState != RemanenciaFemaleBehaviorState.Concealed) && wLinen > 0f)
            {
                wLinen -= Time.deltaTime;
                yield return null;
            }

            // Moment 6: Female climbing vertically through F-R1 (mid-climb around Y ~ 1.6..2.0 m)
            harness.SetObserverPose(new Vector3(5.00f, 0f, 6.10f), female.transform.position + Vector3.up * 0.25f);
            float wClimb = 5.0f;
            while ((!fMotor.IsClimbing || female.transform.position.y < 1.35f) && wClimb > 0f)
            {
                wClimb -= Time.deltaTime;
                yield return null;
            }
            yield return null;
            CaptureShot("06_female_ascending_fr1.png",
                new Vector3(6.60f, Mathf.Max(1.6f, female.transform.position.y + 0.35f), 4.00f),
                female.transform.position + Vector3.up * 0.15f);

            // Wait until Room 201 Concealed
            float w201 = 6.0f;
            while ((female.CurrentRefugeStage < RemanenciaFemaleRefugeStage.Room201Upper ||
                    female.CurrentState != RemanenciaFemaleBehaviorState.Concealed) && w201 > 0f)
            {
                w201 -= Time.deltaTime;
                yield return null;
            }

            // Moment 7: Female concealed in upper refuge (Room 201)
            CaptureShot("07_female_concealed_upper_refuge.png",
                female.transform.position + new Vector3(1.50f, 1.15f, -1.65f),
                female.transform.position + Vector3.up * 0.20f);

            // Moment 8: Female avoiding player approaching upper hiding spot (fleeing through F-P2/F-P3 toward Room 203)
            harness.SetObserverPose(new Vector3(5.20f, 3.60f, 6.00f), female.transform.position + Vector3.up * 0.25f);
            yield return new WaitForSeconds(0.55f);
            CaptureShot("08_female_avoiding_approaching_observer.png",
                new Vector3(7.90f, 6.15f, 3.40f),
                new Vector3(5.30f, 3.85f, 4.30f));

            Assert.AreEqual(8, capturePaths.Count, "Expected 8 PlayMode visual captures.");
            Assemble4x2ContactSheet(capturePaths.ToArray(), Path.Combine(captureDir, "contact_sheet_0746c_behavior.png"));
        }

        [UnityTest]
        public IEnumerator BehaviorLab_UsesDedicatedLabRouteGraphs_DistinctFromProduction_AndCompletesCollisionAwareMovement()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);
            Assert.IsNotNull(harness);

            Assert.IsNotNull(harness.MaleRouteGraph, "BehaviorLab harness must inject MaleRouteGraph on ResetScenario.");
            Assert.IsNotNull(harness.FemaleRouteGraph, "BehaviorLab harness must inject FemaleRouteGraph on ResetScenario.");
            Assert.AreEqual("BehaviorLab_Male", harness.MaleRouteGraph.GraphName);
            Assert.AreEqual("BehaviorLab_Female", harness.FemaleRouteGraph.GraphName);
            Assert.AreSame(harness.MaleRouteGraph, harness.MaleBehavior.RouteGraph);
            Assert.AreSame(harness.FemaleRouteGraph, harness.FemaleBehavior.RouteGraph);
            Assert.AreSame(harness.FemaleRouteGraph, harness.FemaleScavengingBehavior.RouteGraph);

            // Verify Male patrols cleanly in BehaviorLab without Production detours or static blockage.
            harness.SetObserverPose(new Vector3(-18f, 0f, -18f), Vector3.zero);
            harness.SetSimulatedIllumination(false);
            harness.EvaluateSensorsNow();

            RemanenciaCreatureLocomotionMotor maleMotor = harness.MaleBehavior.GetComponent<RemanenciaCreatureLocomotionMotor>();
            Assert.IsNotNull(maleMotor);
            float waitMove = 4.0f;
            while (harness.MaleBehavior.CurrentState == RemanenciaMaleBehaviorState.DenResting && waitMove > 0f)
            {
                waitMove -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, harness.MaleBehavior.CurrentState);
            Assert.IsFalse(maleMotor.IsBlocked, "BehaviorLab Male patrol must not block on lab geometry.");
        }

        [UnityTest]
        public IEnumerator LocomotionMotor_InitialOverlapWithinArrivalTolerance_StaticBlocker_DoesNotReachDestination_AndReportsBlockedStatic()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);
            Assert.IsNotNull(harness);

            RemanenciaCreatureLocomotionMotor motor = harness.MaleBehavior.GetComponent<RemanenciaCreatureLocomotionMotor>();
            Assert.IsNotNull(motor);

            // Isolate motor from autonomous behavior state machine.
            harness.MaleBehavior.enabled = false;
            motor.Stop();
            yield return null;

            Vector3 startPos = motor.transform.position;
            Vector3 snoutDir = -motor.transform.forward;
            snoutDir.y = 0f;
            if (snoutDir.sqrMagnitude < 1e-6f) snoutDir = Vector3.back;
            snoutDir.Normalize();

            Assert.IsFalse(motor.HasBlockingOverlapAtPose(startPos, snoutDir, out _, out _),
                "Test precondition failed: start pose must be clear before placing static blocker.");

            float tol = Mathf.Max(0.01f, motor.Profile.arrivalTolerance);
            Vector3 requestedFinalDest = startPos + new Vector3(tol * 0.5f, 0f, 0f);
            Assert.LessOrEqual(Vector3.Distance(startPos, requestedFinalDest), tol,
                "Test precondition failed: requested destination must lie strictly within arrivalTolerance.");

            GameObject staticBlocker = null;
            try
            {
                staticBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                staticBlocker.name = "Test_ArrivalOverlap_StaticBlocker";
                staticBlocker.layer = 0;
                staticBlocker.transform.position = new Vector3(startPos.x, startPos.y + motor.Profile.capsuleCenterY, startPos.z);
                staticBlocker.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
                Collider blockerCol = staticBlocker.GetComponent<Collider>();
                Assert.IsNotNull(blockerCol);
                Assert.IsFalse(RemanenciaCreatureLocomotionMotor.IsDynamicBlocker(blockerCol));
                Physics.SyncTransforms();

                Assert.IsTrue(motor.HasBlockingOverlapAtPose(startPos, snoutDir, out Collider initialHit, out _),
                    "Test precondition failed: body collision envelope must overlap the static blocker.");
                Assert.AreSame(blockerCol, initialHit);

                motor.MoveTo(requestedFinalDest, RemanenciaCreatureGait.Walk);
                yield return null;
                yield return null;
                yield return null;

                Assert.AreNotEqual(RemanenciaLocomotionOutcome.ReachedDestination, motor.MovementOutcome,
                    "Motor must NOT report ReachedDestination when overlapping a static blocker within arrivalTolerance.");
                Assert.IsFalse(motor.HasReachedDestination);
                Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedStatic, motor.MovementOutcome,
                    "Overlapping a static blocker within arrivalTolerance must report BlockedStatic.");
                Assert.IsTrue(motor.IsBlocked);
                Assert.IsFalse(motor.IsMoving);
                Assert.AreSame(blockerCol, motor.LastBlockingCollider,
                    "Blocker diagnostics must identify the overlapping static collider.");
                Assert.LessOrEqual(Vector3.Distance(requestedFinalDest, motor.CurrentDestination), 0.001f,
                    "Final requested CurrentDestination must remain preserved on BlockedStatic.");
            }
            finally
            {
                if (staticBlocker != null)
                {
                    Object.Destroy(staticBlocker);
                }
            }
        }

        [UnityTest]
        public IEnumerator LocomotionMotor_InitialOverlapWithinArrivalTolerance_DynamicBlocker_WaitsThenResumesOrTimesOut_WithoutPrematureArrival()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);
            Assert.IsNotNull(harness);

            RemanenciaCreatureLocomotionMotor motor = harness.MaleBehavior.GetComponent<RemanenciaCreatureLocomotionMotor>();
            Assert.IsNotNull(motor);

            harness.MaleBehavior.enabled = false;
            motor.Stop();

            RemanenciaCreatureMovementProfile testProfile = RemanenciaCreatureMovementProfile.CreateMaleDefault();
            testProfile.dynamicBlockGraceSeconds = 0.55f;
            motor.ConfigureProfile(testProfile);
            yield return null;

            Vector3 startPos = motor.transform.position;
            Vector3 snoutDir = -motor.transform.forward;
            snoutDir.y = 0f;
            if (snoutDir.sqrMagnitude < 1e-6f) snoutDir = Vector3.back;
            snoutDir.Normalize();

            Assert.IsFalse(motor.HasBlockingOverlapAtPose(startPos, snoutDir, out _, out _),
                "Test precondition failed: start pose must be clear before placing dynamic blocker.");

            float tol = Mathf.Max(0.01f, motor.Profile.arrivalTolerance);
            Vector3 requestedFinalDest = startPos + new Vector3(tol * 0.45f, 0f, 0f);

            GameObject dynamicBlocker = null;
            try
            {
                dynamicBlocker = new GameObject("ObserverBody");
                dynamicBlocker.layer = 0;
                dynamicBlocker.transform.position = new Vector3(startPos.x, startPos.y + motor.Profile.capsuleCenterY, startPos.z);
                BoxCollider dynCol = dynamicBlocker.AddComponent<BoxCollider>();
                dynCol.size = new Vector3(0.45f, 0.45f, 0.45f);
                Assert.IsTrue(RemanenciaCreatureLocomotionMotor.IsDynamicBlocker(dynCol));
                Physics.SyncTransforms();

                Assert.IsTrue(motor.HasBlockingOverlapAtPose(startPos, snoutDir, out Collider initialHit, out _),
                    "Test precondition failed: body collision envelope must overlap the dynamic blocker.");
                Assert.AreSame(dynCol, initialHit);

                // Phase A: Dynamic overlap within arrivalTolerance holds in WaitingForDynamicBlocker, then arrives once clear.
                motor.MoveTo(requestedFinalDest, RemanenciaCreatureGait.Walk);
                yield return null;
                yield return null;

                Assert.AreEqual(RemanenciaLocomotionOutcome.WaitingForDynamicBlocker, motor.MovementOutcome,
                    "Dynamic overlap within arrivalTolerance must wait rather than declare premature ReachedDestination.");
                Assert.IsFalse(motor.HasReachedDestination);
                Assert.IsTrue(motor.IsWaitingForDynamicBlocker);
                Assert.IsTrue(motor.IsMoving);
                Assert.AreSame(dynCol, motor.LastBlockingCollider);
                Assert.LessOrEqual(Vector3.Distance(requestedFinalDest, motor.CurrentDestination), 0.001f);

                // Clear dynamic blocker -> creature should now arrive cleanly.
                dynamicBlocker.transform.position = startPos + new Vector3(12f, 0f, 12f);
                Physics.SyncTransforms();
                yield return null;
                yield return null;

                Assert.AreEqual(RemanenciaLocomotionOutcome.ReachedDestination, motor.MovementOutcome,
                    "After dynamic blocker clears, creature within arrivalTolerance must complete arrival.");
                Assert.IsTrue(motor.HasReachedDestination);
                Assert.IsFalse(motor.IsMoving);
                Assert.LessOrEqual(Vector3.Distance(requestedFinalDest, motor.CurrentDestination), 0.001f);

                // Phase B: Persistent dynamic overlap within arrivalTolerance must time out with BlockedDynamicTimeout.
                motor.transform.position = startPos;
                dynamicBlocker.transform.position = new Vector3(startPos.x, startPos.y + motor.Profile.capsuleCenterY, startPos.z);
                Physics.SyncTransforms();

                motor.MoveTo(requestedFinalDest, RemanenciaCreatureGait.Walk);
                float wait = 1.6f;
                while (motor.IsMoving && wait > 0f)
                {
                    wait -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedDynamicTimeout, motor.MovementOutcome,
                    "Persistent dynamic overlap within arrivalTolerance must transition to BlockedDynamicTimeout.");
                Assert.IsFalse(motor.HasReachedDestination);
                Assert.IsTrue(motor.IsBlocked);
                Assert.AreSame(dynCol, motor.LastBlockingCollider);
                Assert.LessOrEqual(Vector3.Distance(requestedFinalDest, motor.CurrentDestination), 0.001f);
            }
            finally
            {
                if (dynamicBlocker != null)
                {
                    Object.Destroy(dynamicBlocker);
                }
            }
        }

        [UnityTest]
        public IEnumerator LocomotionMotor_RequestId_IsStableAcrossIdempotentReissues_IncrementsOnDistinctRequests_AndEmitsReachedDestinationExactlyOnce()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadBehaviorLabHarness(h => harness = h);
            Assert.IsNotNull(harness);

            RemanenciaCreatureLocomotionMotor motor = harness.MaleBehavior.GetComponent<RemanenciaCreatureLocomotionMotor>();
            Assert.IsNotNull(motor);

            harness.MaleBehavior.enabled = false;
            motor.Stop();

            RemanenciaCreatureMovementProfile fastProfile = RemanenciaCreatureMovementProfile.CreateMaleDefault();
            fastProfile.walkSpeed = 3.0f;
            fastProfile.runSpeed = 3.5f;
            fastProfile.climbSpeed = 2.0f;
            fastProfile.rotationSpeedDeg = 720f;
            motor.ConfigureProfile(fastProfile);
            yield return null;

            var records = new System.Collections.Generic.List<RemanenciaMovementTerminationRecord>();
            System.Action<RemanenciaMovementTerminationRecord> onTerminated = r => records.Add(r);
            motor.OnMovementTerminated += onTerminated;

            try
            {
                Vector3 startPos = motor.transform.position;
                Vector3 destA = startPos + new Vector3(0.45f, 0f, 0f);
                Vector3 destB = startPos + new Vector3(0f, 0f, 0.45f);

                // 1. MoveTo increments once, then stays stable across idempotent reissues.
                int initialId = motor.MovementRequestId;
                motor.MoveTo(destA, RemanenciaCreatureGait.Walk);
                int id1 = motor.MovementRequestId;
                Assert.AreEqual(initialId + 1, id1, "Distinct MoveTo request must increment MovementRequestId.");

                motor.MoveTo(destA, RemanenciaCreatureGait.Run);
                Assert.AreEqual(id1, motor.MovementRequestId,
                    "Idempotent MoveTo reissue for the same destination must keep MovementRequestId unchanged.");

                // 2. FollowWaypoints to a distinct destination increments once, then stays stable across idempotent reissues.
                var routeB = new System.Collections.Generic.List<RemanenciaCreatureWaypoint>
                {
                    RemanenciaCreatureWaypoint.Ground(destB, RemanenciaCreatureGait.Walk),
                };
                motor.FollowWaypoints(routeB, RemanenciaCreatureLocomotionState.IdleAlert);
                int id2 = motor.MovementRequestId;
                Assert.AreEqual(id1 + 1, id2, "Distinct FollowWaypoints request must increment MovementRequestId.");

                motor.FollowWaypoints(routeB, RemanenciaCreatureLocomotionState.IdleRest);
                Assert.AreEqual(id2, motor.MovementRequestId,
                    "Idempotent FollowWaypoints reissue for the same final destination must keep MovementRequestId unchanged.");

                float waitArrive = 4.0f;
                while (motor.IsMoving && waitArrive > 0f)
                {
                    waitArrive -= Time.deltaTime;
                    yield return null;
                }
                yield return null;
                yield return null;

                Assert.IsFalse(motor.IsMoving);
                Assert.AreEqual(RemanenciaLocomotionOutcome.ReachedDestination, motor.MovementOutcome);
                Assert.AreEqual(1, records.Count, "ReachedDestination must emit OnMovementTerminated exactly once.");
                Assert.AreEqual(id2, records[0].RequestId);
                Assert.AreEqual(RemanenciaLocomotionOutcome.ReachedDestination, records[0].Outcome);
                Assert.IsNull(records[0].Blocker);
                Assert.LessOrEqual(Vector3.Distance(destB, records[0].RequestedFinalDestination), 0.01f);
                Assert.AreEqual(id2, motor.LastTerminationRecord.RequestId);
                Assert.AreEqual(RemanenciaLocomotionOutcome.ReachedDestination, motor.LastTerminationRecord.Outcome);

                // 3. ClearOutcome and Stop preserve LastTerminationRecord and never emit synthetic terminations.
                motor.ClearOutcome();
                motor.Stop();
                yield return null;
                Assert.AreEqual(1, records.Count, "ClearOutcome/Stop must not fire OnMovementTerminated.");
                Assert.AreEqual(id2, motor.LastTerminationRecord.RequestId);
                Assert.AreEqual(RemanenciaLocomotionOutcome.ReachedDestination, motor.LastTerminationRecord.Outcome);

                // 4. Stopping an active request cancels it without emitting ReachedDestination.
                motor.MoveTo(startPos, RemanenciaCreatureGait.Walk);
                int id3 = motor.MovementRequestId;
                Assert.AreEqual(id2 + 1, id3);
                motor.Stop();
                yield return null;
                Assert.AreEqual(1, records.Count, "Manual Stop on an active request must not emit OnMovementTerminated.");

                // 5. ClimbTo increments on a distinct climb, stays stable on identical reissue, and emits ReachedDestination once.
                Vector3 climbTop = motor.transform.position + new Vector3(0f, 0.30f, 0f);
                Assert.IsTrue(motor.ClimbTo(climbTop, Vector3.forward));
                int id4 = motor.MovementRequestId;
                Assert.AreEqual(id3 + 1, id4, "Distinct ClimbTo request must increment MovementRequestId.");
                Assert.IsTrue(motor.ClimbTo(climbTop, Vector3.forward));
                Assert.AreEqual(id4, motor.MovementRequestId,
                    "Idempotent ClimbTo reissue for the same climb target must keep MovementRequestId unchanged.");

                float waitClimb = 3.0f;
                while (motor.IsMoving && waitClimb > 0f)
                {
                    waitClimb -= Time.deltaTime;
                    yield return null;
                }
                yield return null;

                Assert.IsFalse(motor.IsMoving);
                Assert.AreEqual(2, records.Count, "Completed ClimbTo must emit ReachedDestination exactly once.");
                Assert.AreEqual(id4, records[1].RequestId);
                Assert.AreEqual(RemanenciaLocomotionOutcome.ReachedDestination, records[1].Outcome);
                Assert.IsNull(records[1].Blocker);
                Assert.LessOrEqual(Vector3.Distance(climbTop, records[1].RequestedFinalDestination), 0.01f);
            }
            finally
            {
                motor.OnMovementTerminated -= onTerminated;
            }
        }

        private static void Assemble4x2ContactSheet(string[] pngPaths, string outPath)
        {
            const int tileW = 640, tileH = 360, cols = 4, rows = 2;
            int w = cols * tileW, h = rows * tileH;
            var sheet = new Texture2D(w, h, TextureFormat.RGB24, false);
            var bg = new Color32[w * h];
            for (int i = 0; i < bg.Length; i++) bg[i] = new Color32(18, 19, 22, 255);
            sheet.SetPixels32(bg);

            for (int idx = 0; idx < Mathf.Min(8, pngPaths.Length); idx++)
            {
                if (!File.Exists(pngPaths[idx])) continue;
                var src = new Texture2D(2, 2, TextureFormat.RGB24, false);
                src.LoadImage(File.ReadAllBytes(pngPaths[idx]));
                RenderTexture rt = RenderTexture.GetTemporary(tileW, tileH, 0, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var scaled = new Texture2D(tileW, tileH, TextureFormat.RGB24, false);
                scaled.ReadPixels(new Rect(0, 0, tileW, tileH), 0, 0);
                scaled.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);

                int r = idx / cols, c = idx % cols;
                sheet.SetPixels(c * tileW, (rows - 1 - r) * tileH, tileW, tileH, scaled.GetPixels());
                Object.DestroyImmediate(src);
                Object.DestroyImmediate(scaled);
            }

            sheet.Apply();
            File.WriteAllBytes(outPath, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }
    }
}
#endif
