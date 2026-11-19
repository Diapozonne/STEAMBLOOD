using UnityEngine;

namespace Steamblood
{
    [CreateAssetMenu(fileName = "MovementSettings", menuName = "STEAMBLOOD/Movement Settings")]
    public class MovementSettings : ScriptableObject
    {
        [Header("Move")]
        public float moveSpeed = 13f;
        public float acceleration = 60f;
        public float deceleration = 70f;
        public float friction = 20f;
        public float airControl = 0.7f;
        public float gravity = 26f;

        [Header("Jump")]
        public float jumpForce = 10f;
        public int maxJumps = 2;
        public int maxWallJumps = 2;
        public float coyoteTime = 0.1f;
        public float jumpBuffer = 0.1f;
        public float jumpElectricityCost = 3f;
        public float weakJumpMultiplier = 0.5f;

        [Header("Charged jump")]
        public float chargeDelay = 0.12f;
        public float chargeTimeMax = 1f;
        public float jumpForceMaxBonus = 9f;
        public float chargeWaterBaseCost = 3f;
        public float waterCostMaxBonus = 7f;

        [Header("Dash")]
        public float dashForce = 30f;
        public float dashUpImpulse = 8f;
        public int maxDashCharges = 2;
        public float dashCooldown = 1.2f;
        public float dashWaterCost = 5f;
        public float dashFov = 95f;
        public float dashFovDuration = 0.2f;

        [Header("Slide")]
        public float slideBoost = 10f;
        public float slideDuration = 0.3f;
        public float slideCooldown = 0.4f;
        public float slideElectricityCost = 5f;
        public float slideFrictionTime = 0.5f;
        public float standingHeight = 2f;
        public float slideHeight = 1.2f;
        public float heightRestoreTime = 0.1f;
        public float cameraSlideDrop = 0.6f;

        [Header("Wall run")]
        public float wallRunSpeedMultiplier = 1.2f;
        public float wallRunDurationMax = 1.5f;
        public float wallRunCooldown = 0.5f;
        public float wallRunGravityMultiplier = 0.2f;
        public float wallRunElectricityDrain = 3f;
        public float wallRunCameraRoll = 10f;
        public float wallRunFovBoost = 5f;

        [Header("Feel")]
        public float normalFov = 75f;
        public float speedFovBoost = 5f;
        public float speedFovBlendTime = 0.3f;
        public float landShakeStrength = 0.3f;
        public float trailDuration = 0.3f;

        [Header("Resources")]
        public float maxHealth = 100f;
        public float maxWater = 100f;
        public float maxElectricity = 100f;
        public float waterRegen = 2f;
        public float electricityRegen = 1.5f;

        [Header("Finisher")]
        public float finisherThreshold = 0.25f;
        public float finisherHealthGain = 20f;
        public float finisherResourceGain = 15f;
        public int finisherAmmoGain = 3;
        public float finisherDuration = 2.5f;
        public float finisherRange = 2.4f;

        [Header("Pistol stub")]
        public float pistolDamage = 10f;
        public int pistolMagazine = 12;
        public int pistolReserve = 24;
    }
}
