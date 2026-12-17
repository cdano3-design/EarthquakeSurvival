using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Comprehensive DRRM survival health system tracking:
    /// - Safety Health (0-100%)
    /// - Hydration / Water (0-100%, drains during long outdoor missions; restore with [1] Bottled Water)
    /// - Food / Energy (0-100%, drains during long outdoor missions; restore with [2] Food Rations)
    /// - Wounds / Bleeding state (triggered by debris/hazard impacts; bandage with [H] First-Aid Kit or Paramedic!)
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health, Water & Food")]
        public float maxHealth = 100f;
        public float currentHealth = 100f;
        public float maxWater = 100f;
        public float currentWater = 100f;
        public float maxFood = 100f;
        public float currentFood = 100f;

        [Header("Survival Drain & Bleeding Settings")]
        public float waterDrainWalk = 0.52f;
        public float waterDrainSprint = 1.05f;
        public float foodDrainWalk = 0.38f;
        public float foodDrainSprint = 0.80f;
        public float bleedingDamagePerSecond = 1.8f;
        public float starvationDamagePerSecond = 1.4f;
        public float damageCooldown = 1.4f;

        private PlayerController playerController;
        private float lastDamageTime = -10f;
        private float lastLowWaterWarnTime = -30f;
        private float lastLowFoodWarnTime = -30f;
        private bool isProtected;
        private bool isBleeding;

        public bool IsProtected => isProtected;
        public bool IsBleeding => isBleeding;
        public float HealthPercent => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
        public float WaterPercent => maxWater > 0f ? Mathf.Clamp01(currentWater / maxWater) : 0f;
        public float FoodPercent => maxFood > 0f ? Mathf.Clamp01(currentFood / maxFood) : 0f;
        public float EnergySpeedMultiplier => (currentWater < 15f || currentFood < 15f) ? 0.82f : 1.0f;

        private void Awake()
        {
            playerController = GetComponent<PlayerController>();
        }

        private void Start()
        {
            currentHealth = maxHealth;
            currentWater = maxWater;
            currentFood = maxFood;
            isBleeding = false;
            UpdateHUD();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            UpdateSurvivalNeeds();
            UpdateBleeding();
            UpdateHUD();
        }

        private void UpdateSurvivalNeeds()
        {
            // Keep drain super gentle during Mission 1 & 2 indoors; full survival drain during outdoor Barangay missions (M3-M6)
            bool outdoorPhase = MissionManager.Instance != null &&
                                MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation;
            float phaseScale = outdoorPhase ? 1.0f : 0.22f;
            bool sprinting = playerController != null && playerController.CurrentHorizontalSpeed > 6.5f;

            float drainMult = DifficultyManager.SurvivalDrainMultiplier;
            float wDrain = (sprinting ? waterDrainSprint : waterDrainWalk) * phaseScale * drainMult;
            float fDrain = (sprinting ? foodDrainSprint : foodDrainWalk) * phaseScale * drainMult;

            currentWater = Mathf.Max(0f, currentWater - wDrain * Time.deltaTime);
            currentFood = Mathf.Max(0f, currentFood - fDrain * Time.deltaTime);

            // Low Hydration reminder
            if (currentWater <= 25f && Time.time - lastLowWaterWarnTime > 22f)
            {
                lastLowWaterWarnTime = Time.time;
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "LOW HYDRATION — DRINK WATER!",
                        "You are getting dehydrated during this long rescue operation! Press [1] to drink Bottled Water, or restock at the Evacuation Center / Safe-Mart!",
                        true
                    );
                }
            }

            // Low Food / Energy reminder
            if (currentFood <= 25f && Time.time - lastLowFoodWarnTime > 24f)
            {
                lastLowFoodWarnTime = Time.time;
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "LOW ENERGY — EAT EMERGENCY RATIONS!",
                        "Your energy is running low! Press [2] to eat Emergency Food Rations from your Go-Bag, or restock at the Evacuation Center / Safe-Mart!",
                        true
                    );
                }
            }

            // Dehydration / Exhaustion gradual health loss if completely empty
            if (currentWater <= 0.1f || currentFood <= 0.1f)
            {
                currentHealth = Mathf.Max(0f, currentHealth - starvationDamagePerSecond * Time.deltaTime);
                if (currentHealth <= 0f && GameManager.Instance != null)
                {
                    string cause = currentWater <= 0.1f
                        ? "You collapsed from severe dehydration during the disaster response."
                        : "You collapsed from exhaustion and lack of food during the disaster response.";
                    GameManager.Instance.TriggerGameOver(
                        cause,
                        "Always keep hydrated with [1] Bottled Water and energized with [2] Food Rations — restock anytime at the Evacuation Center or Safe-Mart!"
                    );
                }
            }
        }

        private void UpdateBleeding()
        {
            if (!isBleeding) return;

            currentHealth = Mathf.Max(0f, currentHealth - bleedingDamagePerSecond * Time.deltaTime);
            if (currentHealth <= 0f && GameManager.Instance != null)
            {
                GameManager.Instance.TriggerGameOver(
                    "An untreated wound caused too much blood loss during evacuation.",
                    "Whenever you sustain a wound/bleeding injury, immediately press [H] to apply a sterile bandage from your First-Aid Kit or visit Paramedic Nurse Joy!"
                );
            }
        }

        public void SetProtected(bool protectedState)
        {
            isProtected = protectedState;
            UpdateHUD();
        }

        public void TakeDamage(float amount, string failureReason, string safetyTip)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;
            if (Time.time - lastDamageTime < damageCooldown) return;

            lastDamageTime = Time.time;
            float outfitResist = ProgressionRewardManager.EquippedOutfit.damageReductionMult;
            float scaled = amount * DifficultyManager.DamageMultiplier * outfitResist;
            currentHealth = Mathf.Max(0f, currentHealth - scaled);

            // Physical hazard impacts cause a treatable wound/bleeding that requires bandaging!
            bool causedWound = false;
            if (scaled >= 10f && !isBleeding)
            {
                isBleeding = true;
                causedWound = true;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayHazardWarning();
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.FlashDamageWarning();
                string tipMsg = causedWound
                    ? $"{safetyTip}  [WOUNDED / BLEEDING! Press [H] to bandage your wound!]"
                    : safetyTip;
                if (!string.IsNullOrEmpty(tipMsg))
                {
                    HUDManager.Instance.ShowSafetyTip(causedWound ? "WOUND SUSTAINED — BANDAGE WITH [H]!" : "HAZARD ALERT", tipMsg, true);
                }
            }

            UpdateHUD();

            if (currentHealth <= 0f)
            {
                if (GameFeelPostProcessController.Instance != null)
                {
                    GameFeelPostProcessController.Instance.TriggerFatalSlowMoAndGameOver(failureReason, safetyTip);
                }
                else if (GameManager.Instance != null)
                {
                    GameManager.Instance.TriggerGameOver(failureReason, safetyTip);
                }
            }
            else if (HealthPercent <= 0.35f && GameFeelPostProcessController.Instance != null)
            {
                // Brief dramatic slow-mo when close to death!
                GameFeelPostProcessController.Instance.TriggerNearDeathSlowMo(1.05f, 0.28f);
            }
        }

        public void Heal(float amount)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            UpdateHUD();
        }

        public bool StopBleedingAndHeal(float healAmount)
        {
            bool wasBleeding = isBleeding;
            isBleeding = false;
            currentHealth = Mathf.Min(maxHealth, currentHealth + healAmount);
            UpdateHUD();
            return wasBleeding;
        }

        public void DrinkWater(float amount)
        {
            currentWater = Mathf.Min(maxWater, currentWater + amount);
            UpdateHUD();
        }

        public void EatFood(float amount)
        {
            currentFood = Mathf.Min(maxFood, currentFood + amount);
            currentHealth = Mathf.Min(maxHealth, currentHealth + 8f);
            UpdateHUD();
        }

        private void UpdateHUD()
        {
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.UpdatePlayerHealth(currentHealth, maxHealth, isProtected, isBleeding);
                HUDManager.Instance.UpdateWaterAndFood(currentWater, maxWater, currentFood, maxFood);
            }
        }
    }
}
