using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Interactive Community Relief / Supply Refill Station placed at the Evacuation Center Tent,
    /// 24/7 Safe-Mart Grocery, and Barangay Health Clinic so players can restock Water, Food Rations,
    /// and Sterile Bandages during long Barangay missions!
    /// </summary>
    public class ReliefRefillStation : Interactable
    {
        public string stationName = "Evacuation Relief Station";
        public bool refillsWater = true;
        public bool refillsFood = true;
        public bool refillsBandages = true;
        public bool healsWounds = false;

        public override string GetPromptText()
        {
            if (refillsWater && refillsFood && refillsBandages)
                return $"[E] {stationName} — Restock Water, Food Rations & Bandages";
            if (refillsBandages)
                return $"[E] {stationName} — Restock Sterile Bandages & Treat Wounds";
            return $"[E] {stationName} — Grab Bottled Water & Emergency Snacks";
        }

        public override void Interact(GameObject interactor)
        {
            if (PlayerTools.Instance != null)
            {
                PlayerTools.Instance.RestockSupplies(refillsWater, refillsFood, refillsBandages);
            }

            PlayerHealth health = interactor.GetComponent<PlayerHealth>();
            if (health != null)
            {
                if (refillsWater) health.DrinkWater(35f);
                if (refillsFood) health.EatFood(35f);
                if (healsWounds) health.StopBleedingAndHeal(50f);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayPickup();
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    $"RESTOCKED AT {stationName.ToUpper()}",
                    "Supplies replenished! Press [1] Water, [2] Food Rations, and [H] Bandage whenever needed during your barangay patrol.",
                    false
                );
            }
        }
    }
}
