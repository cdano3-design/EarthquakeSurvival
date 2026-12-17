using System.Collections.Generic;
using UnityEngine;

namespace EarthquakeSurvival
{
    public struct CharacterOutfitInfo
    {
        public int id;
        public string displayName;
        public string roleTitle;
        public string unlockRequirementText;
        public string perkSummary;
        public Color shirtColor;
        public Color pantsColor;
        public Color helmetColor;
        public Color vestStripeColor;
        public Color bagColor;
        public bool wearsSafetyHelmet;
        public bool wearsReflectiveVest;

        // Gameplay Perks
        public float sprintBonusMult;
        public float carrySpeedBonus;
        public int extraBandages;
        public float damageReductionMult; // e.g., 0.82f = -18% damage taken
        public float scoreBonusMult;
    }

    /// <summary>
    /// Persistent Career Progression & Unlockable Characters / Outfits Manager!
    /// Tracks Career Points, Levels Cleared (bitmask across all 6 locations), Career Rescues,
    /// and Best Rank — automatically unlocking 6 distinct playable DRRM responder characters/outfits!
    /// </summary>
    public static class ProgressionRewardManager
    {
        private const string PrefEquippedId = "DRRM_EquippedOutfitId";
        private const string PrefCareerPoints = "DRRM_CareerPoints";
        private const string PrefCareerRescues = "DRRM_CareerRescues";
        private const string PrefClearedMask = "DRRM_ClearedLocationsMask";
        private const string PrefRankSUnlocked = "DRRM_RankSUnlocked";

        public static readonly CharacterOutfitInfo[] Outfits =
        {
            new CharacterOutfitInfo
            {
                id = 0,
                displayName = "CIVILIAN SURVIVOR",
                roleTitle = "Prepared Resident",
                unlockRequirementText = "Unlocked from start",
                perkSummary = "PERK: Balanced DRRM survival stats (Starter Character)",
                shirtColor = new Color(0.22f, 0.48f, 0.84f),
                pantsColor = new Color(0.20f, 0.24f, 0.32f),
                helmetColor = new Color(0.16f, 0.13f, 0.11f),
                vestStripeColor = new Color(0.92f, 1f, 0.28f),
                bagColor = new Color(0.95f, 0.44f, 0.10f),
                wearsSafetyHelmet = false,
                wearsReflectiveVest = false,
                sprintBonusMult = 1.00f,
                carrySpeedBonus = 0.00f,
                extraBandages = 0,
                damageReductionMult = 1.00f,
                scoreBonusMult = 1.00f
            },
            new CharacterOutfitInfo
            {
                id = 1,
                displayName = "SCHOOL SAFETY MARSHAL",
                roleTitle = "Campus Drill Captain",
                unlockRequirementText = "Clear 1 Location OR earn 1,500 Career Pts",
                perkSummary = "PERK: +8% Sprint Speed for rapid evacuation drills!",
                shirtColor = new Color(0.94f, 0.96f, 0.98f),
                pantsColor = new Color(0.14f, 0.24f, 0.44f),
                helmetColor = new Color(0.96f, 0.80f, 0.14f),
                vestStripeColor = new Color(0.20f, 0.78f, 0.96f),
                bagColor = new Color(0.18f, 0.50f, 0.86f),
                wearsSafetyHelmet = true,
                wearsReflectiveVest = false,
                sprintBonusMult = 1.08f,
                carrySpeedBonus = 0.04f,
                extraBandages = 0,
                damageReductionMult = 1.00f,
                scoreBonusMult = 1.00f
            },
            new CharacterOutfitInfo
            {
                id = 2,
                displayName = "BARANGAY DRRM RESPONDER",
                roleTitle = "Community Rescue Specialist",
                unlockRequirementText = "Clear 2 Locations OR earn 3,500 Career Pts",
                perkSummary = "PERK: +15% Carry Speed when carrying injured elderly & children!",
                shirtColor = new Color(0.95f, 0.50f, 0.08f),
                pantsColor = new Color(0.15f, 0.22f, 0.34f),
                helmetColor = new Color(0.16f, 0.34f, 0.64f),
                vestStripeColor = new Color(0.92f, 1f, 0.24f),
                bagColor = new Color(0.92f, 0.34f, 0.10f),
                wearsSafetyHelmet = true,
                wearsReflectiveVest = true,
                sprintBonusMult = 1.04f,
                carrySpeedBonus = 0.15f,
                extraBandages = 0,
                damageReductionMult = 0.95f,
                scoreBonusMult = 1.05f
            },
            new CharacterOutfitInfo
            {
                id = 3,
                displayName = "EMERGENCY PARAMEDIC",
                roleTitle = "Medical Trauma Responder",
                unlockRequirementText = "Rescue 8+ Career People OR earn 5,500 Career Pts",
                perkSummary = "PERK: +2 Extra Sterile Bandages [H] (Max 5) for long missions!",
                shirtColor = new Color(0.96f, 0.97f, 0.98f),
                pantsColor = new Color(0.18f, 0.32f, 0.42f),
                helmetColor = new Color(0.90f, 0.18f, 0.18f),
                vestStripeColor = new Color(0.94f, 0.20f, 0.20f),
                bagColor = new Color(0.88f, 0.16f, 0.16f),
                wearsSafetyHelmet = true,
                wearsReflectiveVest = true,
                sprintBonusMult = 1.03f,
                carrySpeedBonus = 0.08f,
                extraBandages = 2,
                damageReductionMult = 0.94f,
                scoreBonusMult = 1.05f
            },
            new CharacterOutfitInfo
            {
                id = 4,
                displayName = "BFP RESCUE FIREFIGHTER",
                roleTitle = "Heavy Debris & Hazard Specialist",
                unlockRequirementText = "Clear 4 Locations OR earn 8,500 Career Pts",
                perkSummary = "PERK: -18% Hazard & Debris Damage Taken (Heavy Turnout Gear)!",
                shirtColor = new Color(0.76f, 0.12f, 0.12f),
                pantsColor = new Color(0.24f, 0.14f, 0.14f),
                helmetColor = new Color(0.98f, 0.80f, 0.16f),
                vestStripeColor = new Color(0.98f, 0.92f, 0.22f),
                bagColor = new Color(0.28f, 0.28f, 0.30f),
                wearsSafetyHelmet = true,
                wearsReflectiveVest = true,
                sprintBonusMult = 1.04f,
                carrySpeedBonus = 0.10f,
                extraBandages = 1,
                damageReductionMult = 0.82f,
                scoreBonusMult = 1.08f
            },
            new CharacterOutfitInfo
            {
                id = 5,
                displayName = "NDRRMC ELITE COMMANDER",
                roleTitle = "PHIVOLCS / NDRRMC Master Hero",
                unlockRequirementText = "Earn Rank S OR Clear All 6 Locations OR 12,000 Pts",
                perkSummary = "PERK: +10% Sprint, +2 Bandages, -15% Damage & +10% Score Bonus!",
                shirtColor = new Color(0.10f, 0.20f, 0.44f),
                pantsColor = new Color(0.10f, 0.14f, 0.22f),
                helmetColor = new Color(0.97f, 0.98f, 1.00f),
                vestStripeColor = new Color(1.00f, 0.82f, 0.22f),
                bagColor = new Color(0.14f, 0.62f, 0.38f),
                wearsSafetyHelmet = true,
                wearsReflectiveVest = true,
                sprintBonusMult = 1.10f,
                carrySpeedBonus = 0.14f,
                extraBandages = 2,
                damageReductionMult = 0.85f,
                scoreBonusMult = 1.10f
            }
        };

        public static int CareerPoints
        {
            get => PlayerPrefs.GetInt(PrefCareerPoints, 0);
            private set { PlayerPrefs.SetInt(PrefCareerPoints, value); PlayerPrefs.Save(); }
        }

        public static int CareerRescues
        {
            get => PlayerPrefs.GetInt(PrefCareerRescues, 0);
            private set { PlayerPrefs.SetInt(PrefCareerRescues, value); PlayerPrefs.Save(); }
        }

        public static int ClearedLocationsMask
        {
            get => PlayerPrefs.GetInt(PrefClearedMask, 0);
            private set { PlayerPrefs.SetInt(PrefClearedMask, value); PlayerPrefs.Save(); }
        }

        public static bool HasEarnedRankS
        {
            get => PlayerPrefs.GetInt(PrefRankSUnlocked, 0) == 1;
            private set { PlayerPrefs.SetInt(PrefRankSUnlocked, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static int ClearedLocationsCount
        {
            get
            {
                int mask = ClearedLocationsMask;
                int count = 0;
                for (int i = 0; i < 6; i++)
                {
                    if ((mask & (1 << i)) != 0) count++;
                }
                return count;
            }
        }

        public static int EquippedOutfitId
        {
            get
            {
                int id = Mathf.Clamp(PlayerPrefs.GetInt(PrefEquippedId, 0), 0, Outfits.Length - 1);
                return IsOutfitUnlocked(id) ? id : 0;
            }
            set
            {
                int id = Mathf.Clamp(value, 0, Outfits.Length - 1);
                if (IsOutfitUnlocked(id))
                {
                    PlayerPrefs.SetInt(PrefEquippedId, id);
                    PlayerPrefs.Save();
                }
            }
        }

        public static CharacterOutfitInfo EquippedOutfit => Outfits[EquippedOutfitId];

        public static bool IsOutfitUnlocked(int id)
        {
            switch (id)
            {
                case 0: return true;
                case 1: return ClearedLocationsCount >= 1 || CareerPoints >= 1500;
                case 2: return ClearedLocationsCount >= 2 || CareerPoints >= 3500;
                case 3: return CareerRescues >= 8 || CareerPoints >= 5500;
                case 4: return ClearedLocationsCount >= 4 || CareerPoints >= 8500;
                case 5: return HasEarnedRankS || ClearedLocationsCount >= 6 || CareerPoints >= 12000;
                default: return false;
            }
        }

        public static int CountUnlockedOutfits()
        {
            int c = 0;
            for (int i = 0; i < Outfits.Length; i++)
            {
                if (IsOutfitUnlocked(i)) c++;
            }
            return c;
        }

        /// <summary>
        /// Records a completed or failed run's career progress and returns a list of any
        /// NEWLY unlocked character outfits earned from this run!
        /// </summary>
        public static List<string> RecordRunProgress(string sceneName, int runScore, int runRescues, bool victory, bool earnedRankS)
        {
            bool[] before = new bool[Outfits.Length];
            for (int i = 0; i < Outfits.Length; i++) before[i] = IsOutfitUnlocked(i);

            if (runScore > 0) CareerPoints += runScore;
            if (runRescues > 0) CareerRescues += runRescues;

            if (victory)
            {
                int locIdx = LevelManager.GetIndexBySceneName(sceneName);
                ClearedLocationsMask |= (1 << locIdx);
                if (earnedRankS) HasEarnedRankS = true;
            }

            List<string> newlyUnlocked = new List<string>();
            for (int i = 0; i < Outfits.Length; i++)
            {
                if (!before[i] && IsOutfitUnlocked(i))
                {
                    newlyUnlocked.Add(Outfits[i].displayName);
                }
            }
            return newlyUnlocked;
        }

        public static string BuildCareerSummaryLine()
        {
            return $"CAREER PTS: {CareerPoints:N0}   |   LOCATIONS CLEARED: {ClearedLocationsCount}/6   |   RESCUED: {CareerRescues}   |   OUTFITS: {CountUnlockedOutfits()}/{Outfits.Length}";
        }
    }
}
