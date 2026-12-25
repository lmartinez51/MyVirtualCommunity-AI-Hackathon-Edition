using System;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Serializable locomotion and collision-envelope parameters for a Remanencia creature variant.
    /// Allows male and female variants to share one locomotion motor with distinct speeds and
    /// FBX-validated three-dimensional collision hulls.
    /// </summary>
    [Serializable]
    public sealed class RemanenciaCreatureMovementProfile
    {
        public const int LegacyCollisionProfileVersion = 0;
        public const int CurrentCollisionProfileVersion = 1;
        public const float DefaultCollisionSkinWidth = 0.015f;
        public const float DefaultRotationSweepStepDeg = 2.0f;
        public const float DefaultNarrowOrCarryRotationSweepStepDeg = 1.5f;
        public const float DefaultDynamicBlockGraceSeconds = 3.0f;

        /// <summary>
        /// Excludes Unity's Ignore Raycast layer (layer 2), matching Physics.DefaultRaycastLayers
        /// and RemanenciaCreaturePerceptionSensor while preserving Default (layer 0) and all
        /// architectural and player collision layers.
        /// </summary>
        public const int DefaultCollisionMask = Physics.DefaultRaycastLayers;

        [Header("Schema Migration")]
        public int collisionProfileVersion = LegacyCollisionProfileVersion;

        [Header("Locomotion Speeds")]
        [Min(0.01f)] public float walkSpeed = 0.42f;
        [Min(0.01f)] public float creepSpeed = 0.20f;
        [Min(0.01f)] public float runSpeed = 1.25f;
        [Min(0.01f)] public float carrySpeed = 0.34f;
        [Min(0.01f)] public float climbSpeed = 0.34f;
        [Min(0.01f)] public float carryClimbSpeed = 0.28f;
        [Min(10f)] public float rotationSpeedDeg = 220f;
        [Min(0.01f)] public float arrivalTolerance = 0.06f;

        [Header("Animator Clip Reference Speeds (m/s)")]
        [Min(0.05f)] public float walkClipReferenceSpeed = 0.42f;
        [Min(0.05f)] public float creepClipReferenceSpeed = 0.20f;
        [Min(0.05f)] public float runClipReferenceSpeed = 1.25f;
        [Min(0.05f)] public float climbClipReferenceSpeed = 0.34f;
        [Min(0.05f)] public float carryClipReferenceSpeed = 0.32f;
        [Min(0.05f)] public float carryClimbClipReferenceSpeed = 0.26f;
        [Range(0.25f, 1.0f)] public float minAnimatorSpeedScale = 0.45f;
        [Range(1.0f, 3.0f)] public float maxAnimatorSpeedScale = 2.0f;

        /// <summary>
        /// Reference physical translation speed (m/s) at which a cyclic locomotion clip
        /// plays at speed scale 1.0 without foot sliding.
        /// </summary>
        public float GetClipReferenceSpeed(RemanenciaCreatureLocomotionState state)
        {
            return state switch
            {
                RemanenciaCreatureLocomotionState.Walk => Mathf.Max(0.05f, walkClipReferenceSpeed),
                RemanenciaCreatureLocomotionState.Creep => Mathf.Max(0.05f, creepClipReferenceSpeed),
                RemanenciaCreatureLocomotionState.Run => Mathf.Max(0.05f, runClipReferenceSpeed),
                RemanenciaCreatureLocomotionState.ClimbUp => Mathf.Max(0.05f, climbClipReferenceSpeed),
                RemanenciaCreatureLocomotionState.CarryMove => Mathf.Max(0.05f, carryClipReferenceSpeed),
                RemanenciaCreatureLocomotionState.CarryClimb => Mathf.Max(0.05f, carryClimbClipReferenceSpeed),
                _ => Mathf.Max(0.05f, walkClipReferenceSpeed),
            };
        }

        [Header("3D Collision Envelope (07.49G.1)")]
        public bool enableCollisionAvoidance = true;
        [Min(0.02f)] public float capsuleRadius = 0.165f;
        [Min(0.02f)] public float capsuleCenterY = 0.180f;
        [Min(0.0f)] public float capsuleFrontPoleOffset = 0.200f;
        [Min(0.0f)] public float capsuleRearPoleOffset = 0.210f;
        [Min(0.002f)] public float collisionSkinWidth = DefaultCollisionSkinWidth;

        [Header("Carried-Fragment Geometry (Female Carry)")]
        [Tooltip("Legacy serialized migration flag retained for prefab compatibility. It does not enable cargo collision during ground navigation; cargo offset/radius are retained for carried-mesh envelope validation.")]
        public bool useCargoCollisionSphereWhenCarrying = false;
        public Vector3 carryCargoLocalOffset = new Vector3(0f, 0.210f, -0.362f);
        [Min(0.02f)] public float carryCargoRadius = 0.100f;

        [Header("Heading Alignment & Dynamic Blockers")]
        [Range(3f, 90f)] public float defaultTranslationHeadingToleranceDeg = 25f;
        [Range(0.5f, 15f)] public float rotationSweepStepDeg = DefaultRotationSweepStepDeg;
        [Min(0.25f)] public float dynamicBlockGraceSeconds = DefaultDynamicBlockGraceSeconds;
        public LayerMask collisionMask = DefaultCollisionMask;

        /// <summary>
        /// Total longitudinal capsule length (frontPole + rearPole + 2 * radius).
        /// </summary>
        public float TotalCapsuleLength => capsuleFrontPoleOffset + capsuleRearPoleOffset + (2f * capsuleRadius);

        /// <summary>
        /// Migrates legacy pre-07.49G.1 serialized prefab profiles (collisionProfileVersion == 0)
        /// to the detected creature variant's 3D collision envelope while preserving all existing
        /// serialized movement speeds and arrival parameters. Current-version custom collision
        /// configurations are preserved unless core envelope dimensions are invalid.
        /// </summary>
        public void EnsureValidCollisionDefaults(bool isFemaleVariant)
        {
            if (collisionProfileVersion >= CurrentCollisionProfileVersion &&
                capsuleRadius > 0.01f &&
                capsuleCenterY > 0.01f &&
                collisionSkinWidth > 0.0005f)
            {
                if (walkClipReferenceSpeed < 0.05f) walkClipReferenceSpeed = 0.42f;
                if (creepClipReferenceSpeed < 0.05f) creepClipReferenceSpeed = 0.20f;
                if (runClipReferenceSpeed < 0.05f) runClipReferenceSpeed = 1.25f;
                if (climbClipReferenceSpeed < 0.05f) climbClipReferenceSpeed = 0.34f;
                if (carryClipReferenceSpeed < 0.05f) carryClipReferenceSpeed = 0.32f;
                if (carryClimbClipReferenceSpeed < 0.05f) carryClimbClipReferenceSpeed = 0.26f;
                if (minAnimatorSpeedScale < 0.25f || minAnimatorSpeedScale > 1.0f) minAnimatorSpeedScale = 0.45f;
                if (maxAnimatorSpeedScale < 1.0f || maxAnimatorSpeedScale > 3.0f) maxAnimatorSpeedScale = 2.0f;
                if (rotationSweepStepDeg < 0.5f) rotationSweepStepDeg = DefaultRotationSweepStepDeg;
                if (dynamicBlockGraceSeconds <= 0.1f) dynamicBlockGraceSeconds = DefaultDynamicBlockGraceSeconds;
                if (defaultTranslationHeadingToleranceDeg <= 1f)
                {
                    defaultTranslationHeadingToleranceDeg = isFemaleVariant ? 20f : 25f;
                }
                if (collisionMask.value == 0) collisionMask = DefaultCollisionMask;
                if (useCargoCollisionSphereWhenCarrying && carryCargoRadius <= 0.01f)
                {
                    RemanenciaCreatureMovementProfile cargoDefaults = isFemaleVariant
                        ? CreateFemaleDefault()
                        : CreateMaleDefault();
                    carryCargoLocalOffset = cargoDefaults.carryCargoLocalOffset;
                    carryCargoRadius = cargoDefaults.carryCargoRadius;
                }
                return;
            }

            RemanenciaCreatureMovementProfile defaults = isFemaleVariant
                ? CreateFemaleDefault()
                : CreateMaleDefault();

            collisionProfileVersion = CurrentCollisionProfileVersion;
            enableCollisionAvoidance = defaults.enableCollisionAvoidance;
            capsuleRadius = defaults.capsuleRadius;
            capsuleCenterY = defaults.capsuleCenterY;
            capsuleFrontPoleOffset = defaults.capsuleFrontPoleOffset;
            capsuleRearPoleOffset = defaults.capsuleRearPoleOffset;
            collisionSkinWidth = defaults.collisionSkinWidth;
            useCargoCollisionSphereWhenCarrying = defaults.useCargoCollisionSphereWhenCarrying;
            carryCargoLocalOffset = defaults.carryCargoLocalOffset;
            carryCargoRadius = defaults.carryCargoRadius;
            defaultTranslationHeadingToleranceDeg = defaults.defaultTranslationHeadingToleranceDeg;
            rotationSweepStepDeg = defaults.rotationSweepStepDeg;
            dynamicBlockGraceSeconds = defaults.dynamicBlockGraceSeconds;
            collisionMask = defaults.collisionMask;
        }

        public static RemanenciaCreatureMovementProfile CreateMaleDefault() => new RemanenciaCreatureMovementProfile
        {
            collisionProfileVersion = CurrentCollisionProfileVersion,
            walkSpeed = 0.42f,
            creepSpeed = 0.20f,
            runSpeed = 1.25f,
            carrySpeed = 0.30f,
            climbSpeed = 0.34f,
            carryClimbSpeed = 0.24f,
            rotationSpeedDeg = 220f,
            arrivalTolerance = 0.06f,
            enableCollisionAvoidance = true,
            capsuleRadius = 0.165f,
            capsuleCenterY = 0.180f,
            capsuleFrontPoleOffset = 0.200f,
            capsuleRearPoleOffset = 0.210f,
            collisionSkinWidth = DefaultCollisionSkinWidth,
            useCargoCollisionSphereWhenCarrying = false,
            carryCargoLocalOffset = new Vector3(0f, 0.210f, -0.362f),
            carryCargoRadius = 0.100f,
            defaultTranslationHeadingToleranceDeg = 25f,
            rotationSweepStepDeg = DefaultRotationSweepStepDeg,
            dynamicBlockGraceSeconds = DefaultDynamicBlockGraceSeconds,
            collisionMask = DefaultCollisionMask,
        };

        public static RemanenciaCreatureMovementProfile CreateFemaleDefault() => new RemanenciaCreatureMovementProfile
        {
            collisionProfileVersion = CurrentCollisionProfileVersion,
            walkSpeed = 0.48f,
            creepSpeed = 0.24f,
            runSpeed = 1.42f,
            carrySpeed = 0.36f,
            climbSpeed = 0.40f,
            carryClimbSpeed = 0.28f,
            rotationSpeedDeg = 270f,
            arrivalTolerance = 0.06f,
            enableCollisionAvoidance = true,
            capsuleRadius = 0.150f,
            capsuleCenterY = 0.165f,
            capsuleFrontPoleOffset = 0.215f,
            capsuleRearPoleOffset = 0.220f,
            collisionSkinWidth = DefaultCollisionSkinWidth,
            useCargoCollisionSphereWhenCarrying = true,
            carryCargoLocalOffset = new Vector3(-0.090f, 0.261f, -0.309f),
            carryCargoRadius = 0.180f,
            defaultTranslationHeadingToleranceDeg = 20f,
            rotationSweepStepDeg = DefaultRotationSweepStepDeg,
            dynamicBlockGraceSeconds = DefaultDynamicBlockGraceSeconds,
            collisionMask = DefaultCollisionMask,
        };

        public RemanenciaCreatureMovementProfile Clone() => new RemanenciaCreatureMovementProfile
        {
            collisionProfileVersion = collisionProfileVersion,
            walkSpeed = walkSpeed,
            creepSpeed = creepSpeed,
            runSpeed = runSpeed,
            carrySpeed = carrySpeed,
            climbSpeed = climbSpeed,
            carryClimbSpeed = carryClimbSpeed,
            rotationSpeedDeg = rotationSpeedDeg,
            arrivalTolerance = arrivalTolerance,
            walkClipReferenceSpeed = walkClipReferenceSpeed,
            creepClipReferenceSpeed = creepClipReferenceSpeed,
            runClipReferenceSpeed = runClipReferenceSpeed,
            climbClipReferenceSpeed = climbClipReferenceSpeed,
            carryClipReferenceSpeed = carryClipReferenceSpeed,
            carryClimbClipReferenceSpeed = carryClimbClipReferenceSpeed,
            minAnimatorSpeedScale = minAnimatorSpeedScale,
            maxAnimatorSpeedScale = maxAnimatorSpeedScale,
            enableCollisionAvoidance = enableCollisionAvoidance,
            capsuleRadius = capsuleRadius,
            capsuleCenterY = capsuleCenterY,
            capsuleFrontPoleOffset = capsuleFrontPoleOffset,
            capsuleRearPoleOffset = capsuleRearPoleOffset,
            collisionSkinWidth = collisionSkinWidth,
            useCargoCollisionSphereWhenCarrying = useCargoCollisionSphereWhenCarrying,
            carryCargoLocalOffset = carryCargoLocalOffset,
            carryCargoRadius = carryCargoRadius,
            defaultTranslationHeadingToleranceDeg = defaultTranslationHeadingToleranceDeg,
            rotationSweepStepDeg = rotationSweepStepDeg,
            dynamicBlockGraceSeconds = dynamicBlockGraceSeconds,
            collisionMask = collisionMask,
        };
    }
}
