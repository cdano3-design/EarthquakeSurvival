using UnityEngine;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Interactive Main Menu "CHARACTERS & OUTFITS" Wardrobe Modal allowing players to view
    /// their persistent Career Progression (Points, Cleared Locations, Rescues) and equip
    /// any of the 6 unlockable DRRM responder characters/outfits with their unique perks!
    /// </summary>
    public class OutfitWardrobeUI : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject wardrobePanel;
        public Text careerStatsText;
        public Text selectedOutfitTitleText;
        public Text selectedOutfitPerkText;
        public Text selectedOutfitStatusText;
        public Button equipButton;
        public Text equipButtonLabel;
        public Button closeButton;

        [Header("6 Outfit Cards")]
        public Button[] outfitCardButtons;
        public Image[] outfitCardBackgrounds;
        public Text[] outfitCardLabels;

        private int previewIndex;
        private MainMenuUI ownerMenu;

        private void Start()
        {
            ownerMenu = GetComponent<MainMenuUI>();
            previewIndex = ProgressionRewardManager.EquippedOutfitId;

            if (outfitCardButtons != null)
            {
                for (int i = 0; i < outfitCardButtons.Length; i++)
                {
                    int idx = i;
                    if (outfitCardButtons[i] != null)
                    {
                        outfitCardButtons[i].onClick.AddListener(() => SelectOutfitCard(idx));
                    }
                }
            }

            if (equipButton != null) equipButton.onClick.AddListener(OnEquipClicked);
            if (closeButton != null) closeButton.onClick.AddListener(CloseWardrobe);

            if (wardrobePanel != null) wardrobePanel.SetActive(false);
        }

        public void OpenWardrobe()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            previewIndex = ProgressionRewardManager.EquippedOutfitId;
            if (wardrobePanel != null) wardrobePanel.SetActive(true);
            RefreshUI();
        }

        public void CloseWardrobe()
        {
            if (wardrobePanel != null) wardrobePanel.SetActive(false);
            if (ownerMenu != null) ownerMenu.ShowMainPanel();
        }

        public void SelectOutfitCard(int index)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            previewIndex = Mathf.Clamp(index, 0, ProgressionRewardManager.Outfits.Length - 1);

            // Auto-equip immediately if unlocked for snappy UX!
            if (ProgressionRewardManager.IsOutfitUnlocked(previewIndex))
            {
                ProgressionRewardManager.EquippedOutfitId = previewIndex;
            }
            RefreshUI();
        }

        private void OnEquipClicked()
        {
            if (ProgressionRewardManager.IsOutfitUnlocked(previewIndex))
            {
                ProgressionRewardManager.EquippedOutfitId = previewIndex;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayQuizCorrect();
                RefreshUI();
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayHazardWarning();
            }
        }

        public void RefreshUI()
        {
            if (careerStatsText != null)
            {
                careerStatsText.text = $"{ProgressionRewardManager.BuildCareerSummaryLine()}\n{AchievementManager.BuildBadgeSummaryLine()}";
            }

            int equipped = ProgressionRewardManager.EquippedOutfitId;

            for (int i = 0; i < ProgressionRewardManager.Outfits.Length; i++)
            {
                CharacterOutfitInfo o = ProgressionRewardManager.Outfits[i];
                bool unlocked = ProgressionRewardManager.IsOutfitUnlocked(i);
                bool isEq = (i == equipped);
                bool isSel = (i == previewIndex);

                if (outfitCardLabels != null && i < outfitCardLabels.Length && outfitCardLabels[i] != null)
                {
                    string tag = isEq ? "[EQUIPPED]" : (unlocked ? "[UNLOCKED]" : "[LOCKED]");
                    outfitCardLabels[i].text = $"{o.displayName}\n{o.roleTitle}\n{tag}";
                    outfitCardLabels[i].color = unlocked ? Color.white : new Color(0.75f, 0.78f, 0.84f);
                }

                if (outfitCardBackgrounds != null && i < outfitCardBackgrounds.Length && outfitCardBackgrounds[i] != null)
                {
                    if (!unlocked)
                    {
                        outfitCardBackgrounds[i].color = isSel
                            ? new Color(0.24f, 0.26f, 0.34f, 0.96f)
                            : new Color(0.14f, 0.16f, 0.22f, 0.92f);
                    }
                    else
                    {
                        Color c = o.shirtColor;
                        float brightness = isEq ? 0.85f : (isSel ? 0.72f : 0.52f);
                        outfitCardBackgrounds[i].color = new Color(
                            Mathf.Clamp(c.r * brightness, 0.12f, 0.75f),
                            Mathf.Clamp(c.g * brightness, 0.14f, 0.72f),
                            Mathf.Clamp(c.b * brightness, 0.18f, 0.78f),
                            0.98f
                        );
                    }
                }
            }

            CharacterOutfitInfo cur = ProgressionRewardManager.Outfits[previewIndex];
            bool curUnlocked = ProgressionRewardManager.IsOutfitUnlocked(previewIndex);
            bool curEquipped = (previewIndex == equipped);

            if (selectedOutfitTitleText != null)
            {
                selectedOutfitTitleText.text = $"{cur.displayName}  —  {cur.roleTitle}  (Press [V] in-game to view 3rd-Person!)";
            }
            if (selectedOutfitPerkText != null)
            {
                selectedOutfitPerkText.text = cur.perkSummary;
            }
            if (selectedOutfitStatusText != null)
            {
                selectedOutfitStatusText.text = curUnlocked
                    ? (curEquipped ? "STATUS: CURRENTLY EQUIPPED FOR YOUR NEXT RUN!" : "STATUS: UNLOCKED — READY TO EQUIP!")
                    : $"UNLOCK REQUIREMENT: {cur.unlockRequirementText}";
                selectedOutfitStatusText.color = curUnlocked
                    ? new Color(0.40f, 0.98f, 0.62f)
                    : new Color(1f, 0.78f, 0.34f);
            }

            if (equipButton != null)
            {
                equipButton.interactable = curUnlocked && !curEquipped;
                if (equipButtonLabel != null)
                {
                    equipButtonLabel.text = curEquipped ? "EQUIPPED" : (curUnlocked ? "EQUIP CHARACTER" : "LOCKED");
                }
            }
        }
    }
}
