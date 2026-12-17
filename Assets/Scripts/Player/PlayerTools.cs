using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Interactive DRRM survival tools & consumables unlocked from your emergency supplies:
    /// [H] Apply Sterile Bandage (stops Wounds/Bleeding & heals +35% Safety Health!)
    /// [1] Drink Bottled Water (+45% Hydration!)
    /// [2] Eat Emergency Food Rations (+45% Energy/Food & +8% Health!)
    /// [Q] Blow Rescue Whistle (pings nearest unrescued community resident!)
    /// </summary>
    public class PlayerTools : MonoBehaviour
    {
        public static PlayerTools Instance { get; private set; }

        public bool hasFirstAidKit;
        public int bandageCharges = 3;
        public int maxBandages = 3;

        public bool hasWaterSupply;
        public int waterBottles = 3;
        public int maxWaterBottles = 3;

        public bool hasFoodSupply;
        public int foodRations = 3;
        public int maxFoodRations = 3;

        public bool hasRescueWhistle;
        public float whistleCooldown = 3.0f;

        private float lastWhistleTime = -10f;
        private PlayerHealth playerHealth;

        private void Awake()
        {
            Instance = this;
            playerHealth = GetComponent<PlayerHealth>();
        }

        private void Start()
        {
            RefreshToolHUD();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (Input.GetKeyDown(KeyCode.Q)) UseRescueWhistle();
            else if (Input.GetKeyDown(KeyCode.H)) UseBandageFirstAid();
            else if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) UseBottledWater();
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) UseFoodRation();
        }

        public void UnlockFirstAidKit()
        {
            hasFirstAidKit = true;
            bandageCharges = maxBandages;
            RefreshToolHUD();
        }

        public void UnlockWaterSupply()
        {
            hasWaterSupply = true;
            waterBottles = maxWaterBottles;
            RefreshToolHUD();
        }

        public void UnlockWhistleAndFood()
        {
            hasRescueWhistle = true;
            hasFoodSupply = true;
            foodRations = maxFoodRations;
            RefreshToolHUD();
        }

        public void RestockSupplies(bool restockWater, bool restockFood, bool restockBandages)
        {
            if (restockWater)
            {
                hasWaterSupply = true;
                waterBottles = maxWaterBottles;
            }
            if (restockFood)
            {
                hasFoodSupply = true;
                foodRations = maxFoodRations;
            }
            if (restockBandages)
            {
                hasFirstAidKit = true;
                bandageCharges = maxBandages;
            }
            RefreshToolHUD();
        }

        public void UseBandageFirstAid()
        {
            if (!hasFirstAidKit)
            {
                if (HUDManager.Instance != null)
                    HUDManager.Instance.ShowSafetyTip("FIRST-AID LOCKED", "Collect the First-Aid Kit inside your house to unlock [H] Sterile Bandages!", false);
                return;
            }

            if (playerHealth == null) return;
            if (bandageCharges <= 0)
            {
                if (HUDManager.Instance != null)
                    HUDManager.Instance.ShowSafetyTip("OUT OF BANDAGES!", "Visit the Evacuation Center Relief Tent, Paramedic Nurse Joy, or Barangay Health Clinic to restock sterile bandages!", true);
                return;
            }

            if (!playerHealth.IsBleeding && playerHealth.currentHealth >= playerHealth.maxHealth - 1f)
            {
                if (HUDManager.Instance != null)
                    HUDManager.Instance.ShowSafetyTip("NO WOUNDS TO BANDAGE", "You have no active wounds and 100% Safety Health — save your sterile bandages!", false);
                return;
            }

            bandageCharges--;
            bool stoppedBleeding = playerHealth.StopBleedingAndHeal(35f);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayBandageWrap();
            if (FirstPersonToolViewmodel.Instance != null)
            {
                FirstPersonToolViewmodel.Instance.TriggerToolAction(HeldToolType.FirstAidKit, 0.75f, 2.0f);
            }
            if (PlayerVitalsAndTriageSystem.Instance != null)
            {
                PlayerVitalsAndTriageSystem.Instance.ShowRadialProgress("APPLYING STERILE BANDAGE...", 0.85f);
            }

            if (stoppedBleeding && ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(40, "Bandaged Wound & Stopped Bleeding!");
            }

            if (HUDManager.Instance != null)
            {
                string title = stoppedBleeding ? "WOUND BANDAGED — BLEEDING STOPPED!" : "FIRST-AID APPLIED (+35% SAFETY)";
                string body = stoppedBleeding
                    ? $"You applied clean pressure and wrapped a sterile bandage around your wound! Bleeding stopped and Safety Health restored. ({bandageCharges} bandage(s) left)"
                    : $"Applied first-aid care from your kit! ({bandageCharges} bandage(s) left)";
                HUDManager.Instance.ShowSafetyTip(title, body, false);
            }
            RefreshToolHUD();
        }

        public void UseBottledWater()
        {
            if (!hasWaterSupply)
            {
                if (HUDManager.Instance != null)
                    HUDManager.Instance.ShowSafetyTip("NO BOTTLED WATER", "Collect Bottled Water inside your house (or restock at the Evacuation Center / Safe-Mart) to use [1]!", false);
                return;
            }

            if (playerHealth == null) return;
            if (waterBottles <= 0)
            {
                if (HUDManager.Instance != null)
                    HUDManager.Instance.ShowSafetyTip("OUT OF WATER!", "Restock clean drinking water at the Evacuation Center Relief Tent or 24/7 Safe-Mart!", true);
                return;
            }

            if (playerHealth.currentWater >= playerHealth.maxWater - 3f)
            {
                if (HUDManager.Instance != null)
                    HUDManager.Instance.ShowSafetyTip("WELL HYDRATED", "Your hydration is already full! Save your bottled water for the barangay patrol.", false);
                return;
            }

            waterBottles--;
            playerHealth.DrinkWater(45f);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayDrinkWater();

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "DRANK CLEAN BOTTLED WATER (+45% HYDRATION)",
                    $"Staying hydrated keeps your stamina and focus sharp during disaster response! ({waterBottles} bottle(s) remaining)",
                    false
                );
            }
            RefreshToolHUD();
        }

        public void UseFoodRation()
        {
            if (!hasFoodSupply)
            {
                if (HUDManager.Instance != null)
                    HUDManager.Instance.ShowSafetyTip("NO FOOD RATIONS", "Collect the Emergency Go-Bag (or restock at the Evacuation Center / Safe-Mart) to eat rations with [2]!", false);
                return;
            }

            if (playerHealth == null) return;
            if (foodRations <= 0)
            {
                if (HUDManager.Instance != null)
                    HUDManager.Instance.ShowSafetyTip("OUT OF FOOD RATIONS!", "Restock emergency food packs at the Evacuation Center Relief Tent or 24/7 Safe-Mart!", true);
                return;
            }

            if (playerHealth.currentFood >= playerHealth.maxFood - 3f)
            {
                if (HUDManager.Instance != null)
                    HUDManager.Instance.ShowSafetyTip("ENERGY FULL", "Your energy is already full! Save your emergency food packs for later.", false);
                return;
            }

            foodRations--;
            playerHealth.EatFood(45f);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayEatFood();

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "ATE EMERGENCY FOOD RATION (+45% ENERGY)",
                    $"High-energy non-perishable rations maintain your strength during long evacuation & rescue missions! ({foodRations} pack(s) left)",
                    false
                );
            }
            RefreshToolHUD();
        }

        public void UseRescueWhistle()
        {
            if (!hasRescueWhistle)
            {
                if (HUDManager.Instance != null)
                    HUDManager.Instance.ShowSafetyTip("WHISTLE LOCKED", "Collect the Emergency Go-Bag first to unlock your [Q] Rescue Whistle!", false);
                return;
            }

            if (Time.time - lastWhistleTime < whistleCooldown) return;
            lastWhistleTime = Time.time;

            if (AudioManager.Instance != null) AudioManager.Instance.PlayWhistle();
            if (FirstPersonToolViewmodel.Instance != null)
            {
                FirstPersonToolViewmodel.Instance.TriggerToolAction(HeldToolType.Whistle, 1.45f, 1.5f);
            }

            // Alert any people trapped under rubble to call back out!
            RubbleTrappedNPC[] trappedList = FindObjectsByType<RubbleTrappedNPC>(FindObjectsSortMode.None);
            RubbleTrappedNPC nearestRubble = null;
            float bestRubbleDist = 48f;
            for (int i = 0; i < trappedList.Length; i++)
            {
                if (trappedList[i] != null && !trappedList[i].IsFreed)
                {
                    float rd = Vector3.Distance(transform.position, trappedList[i].transform.position);
                    if (rd < bestRubbleDist)
                    {
                        bestRubbleDist = rd;
                        nearestRubble = trappedList[i];
                    }
                }
            }
            if (nearestRubble != null) nearestRubble.RespondToWhistle();

            RescueNPC nearest = null;
            float bestDist = float.MaxValue;
            if (MissionManager.Instance != null)
            {
                var list = MissionManager.Instance.rescueNPCs;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null && list[i].State == NPCState.Waiting)
                    {
                        float d = Vector3.Distance(transform.position, list[i].transform.position);
                        if (d < bestDist)
                        {
                            bestDist = d;
                            nearest = list[i];
                        }
                    }
                }
            }

            if (HUDManager.Instance != null)
            {
                if (nearest != null)
                {
                    Vector3 toNpc = nearest.transform.position - transform.position;
                    toNpc.y = 0f;
                    Vector3 fwd = transform.forward; fwd.y = 0f;
                    float ang = Vector3.SignedAngle(fwd.normalized, toNpc.normalized, Vector3.up);
                    string dir = Mathf.Abs(ang) < 35f ? "STRAIGHT AHEAD" : (ang > 0f ? "TO YOUR RIGHT" : "TO YOUR LEFT");
                    HUDManager.Instance.ShowSafetyTip(
                        "RESCUE WHISTLE RESPONSE!",
                        $"{nearest.npcName} heard your 3-blast emergency whistle! Calling back from {bestDist:0}m {dir}!",
                        false
                    );
                }
                else
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "EMERGENCY WHISTLE SIGNAL",
                        "3 sharp whistle blasts are the universal distress & rescue signal — it carries farther than shouting and saves breath!",
                        false
                    );
                }
            }
        }

        private void RefreshToolHUD()
        {
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.UpdateToolsStatus(
                    hasFirstAidKit, bandageCharges,
                    hasWaterSupply, waterBottles,
                    hasFoodSupply, foodRations,
                    hasRescueWhistle
                );
            }
        }
    }
}
