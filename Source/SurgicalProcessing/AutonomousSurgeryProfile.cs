using System;

namespace Firemogle.SurgicalProcessing
{
    /// <summary>
    /// Fixed autonomous operator and facility settings for the biosculpter.
    /// These values model the normal RimWorld surgery-success calculation;
    /// medicine potency and the recipe's own success multiplier are supplied
    /// at runtime for each operation.
    /// </summary>
    public static class AutonomousSurgeryProfile
    {
        // Medical skill 15 gives a base Medical Surgery Success Chance of 1.00.
        public const int MedicalSkill = 15;
        public const double BaseMedicalSurgerySuccessChance = 1.00;

        // Manipulation is a direct multiplier; sight is capped at 100%.
        // An autonomous pod has no injured body parts, so both are baseline.
        public const double ManipulationFactor = 1.00;
        public const double SightFactor = 1.00;

        // The pod's configured surgery bed/facility/environment profile.
        public const double BedBaseFactor = 1.20;
        public const double VitalsMonitorOffset = 0.05;
        public const double RoomCleanlinessFactor = 1.06;
        public const double LightFactor = 1.00;
        public const double OutdoorsFactor = 1.00;
        public const double BedQualityFactor = 1.05; // Good quality
        public const double InspiredSurgeryFactor = 1.00; // No autonomous inspiration

        // RimWorld caps ordinary surgery success at 98%.
        public const double MaximumSuccessChance = 0.98;

        public static double EffectiveBedFactor =>
            (BedBaseFactor + VitalsMonitorOffset) *
            RoomCleanlinessFactor *
            LightFactor *
            OutdoorsFactor *
            BedQualityFactor;

        /// <summary>
        /// Computes the normal multiplicative surgery chance. The caller must
        /// pass the Medical Potency stat of the medicine actually committed to
        /// this operation and the surgery-success multiplier from its RecipeDef.
        /// A medicine-free operation should pass the game's medicine-free
        /// Medical Potency value rather than assuming a potency of 1.
        /// </summary>
        public static double CalculateSuccessChance(
            double medicalPotency,
            double operationSuccessMultiplier)
        {
            if (medicalPotency < 0)
                medicalPotency = 0;
            if (operationSuccessMultiplier < 0)
                operationSuccessMultiplier = 0;

            double chance =
                BaseMedicalSurgerySuccessChance *
                ManipulationFactor *
                SightFactor *
                EffectiveBedFactor *
                medicalPotency *
                operationSuccessMultiplier *
                InspiredSurgeryFactor;

            return Math.Min(MaximumSuccessChance, Math.Max(0, chance));
        }
    }
}
