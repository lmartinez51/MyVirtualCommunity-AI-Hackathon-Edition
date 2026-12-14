using System;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Serializable locomotion parameters for a Remanencia creature variant.
    /// Allows male and female variants to share one locomotion motor with distinct speeds.
    /// </summary>
    [Serializable]
    public sealed class RemanenciaCreatureMovementProfile
    {
        [Min(0.01f)] public float walkSpeed = 0.42f;
        [Min(0.01f)] public float creepSpeed = 0.20f;
        [Min(0.01f)] public float runSpeed = 1.25f;
        [Min(0.01f)] public float carrySpeed = 0.34f;
        [Min(0.01f)] public float climbSpeed = 0.34f;
        [Min(0.01f)] public float carryClimbSpeed = 0.28f;
        [Min(10f)] public float rotationSpeedDeg = 220f;
        [Min(0.01f)] public float arrivalTolerance = 0.06f;

        public static RemanenciaCreatureMovementProfile CreateMaleDefault() => new RemanenciaCreatureMovementProfile
        {
            walkSpeed = 0.42f,
            creepSpeed = 0.20f,
            runSpeed = 1.25f,
            carrySpeed = 0.30f,
            climbSpeed = 0.34f,
            carryClimbSpeed = 0.24f,
            rotationSpeedDeg = 220f,
            arrivalTolerance = 0.06f,
        };

        public static RemanenciaCreatureMovementProfile CreateFemaleDefault() => new RemanenciaCreatureMovementProfile
        {
            walkSpeed = 0.48f,
            creepSpeed = 0.24f,
            runSpeed = 1.42f,
            carrySpeed = 0.36f,
            climbSpeed = 0.40f,
            carryClimbSpeed = 0.28f,
            rotationSpeedDeg = 270f,
            arrivalTolerance = 0.06f,
        };

        public RemanenciaCreatureMovementProfile Clone() => new RemanenciaCreatureMovementProfile
        {
            walkSpeed = walkSpeed,
            creepSpeed = creepSpeed,
            runSpeed = runSpeed,
            carrySpeed = carrySpeed,
            climbSpeed = climbSpeed,
            carryClimbSpeed = carryClimbSpeed,
            rotationSpeedDeg = rotationSpeedDeg,
            arrivalTolerance = arrivalTolerance,
        };
    }
}
