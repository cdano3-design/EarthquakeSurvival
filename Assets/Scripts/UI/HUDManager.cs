using UnityEngine;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Enhanced HUD managing Mission Objective, Progress, Timer, Score, Health & Stamina bars,
    /// Emergency Inventory Hotbar (4 slots), Flashlight [F] badge, Animated Mission Banner,
    /// Interaction Prompt, Safety Tip Toast, Waypoint Compass, and Earthquake/Aftershock Warning Overlay.
    /// </summary>
    public class HUDManager : MonoBehaviour
    {
        public static HUDManager Instance { get; private set; }

        [Header("Mission Panel")]
        public Text locationBadgeText;
        public Text missionTitleText;
        public Text missionDescriptionText;
        public Text missionProgressText;
        public Image missionProgressFill;
        public Text waypointText;

        [Header("Animated Mission Banner")]
        public GameObject missionBannerPanel;
        public CanvasGroup missionBannerGroup;
        public Text missionBannerTitleText;
        public Text missionBannerSubText;

        [Header("Timer & Score")]
        public Text timerText;
        public Text scoreText;
        public Text scoreDeltaText;

        [Header("Player Status, Water, Food & Wounds")]
        public Image healthBarFill;
        public Text healthText;
        public Image waterBarFill;
        public Text waterText;
        public Image foodBarFill;
        public Text foodText;
        public Image staminaBarFill;
        public GameObject bleedingAlertBadge;
        public Text statusBadgeText;
        public Image statusBadgeBackground;
        public Text flashlightStatusText;
        public Image flashlightStatusBg;
        public Text toolsStatusText;
        public Text cameraModeText;

        [Header("Emergency Inventory Hotbar (4 Slots)")]
        public Image[] inventorySlotBgs;
        public Text[] inventorySlotLabels;

        [Header("Interaction Prompt")]
        public GameObject interactionPromptPanel;
        public Text interactionPromptText;

        [Header("Safety Tip Banner & Dialogue Portrait")]
        public GameObject safetyTipPanel;
        public Image safetyTipBackground;
        public Image speakerPortraitBg;
        public Text speakerPortraitText;
        public Text safetyTipTitleText;
        public Text safetyTipBodyText;

        [Header("Achievement Toast & Weather")]
        public GameObject achievementToastPanel;
        public Text achievementToastTitleText;
        public Text achievementToastDescText;
        public Text weatherBadgeText;

        [Header("Drop, Cover, and Hold On Posture Panel")]
        public GameObject dropCoverPanel;
        public Image stepDropBg;
        public Image stepCoverBg;
        public Image stepHoldBg;
        public Image holdOnFillBar;
        public Text dropCoverStatusText;

        [Header("Carry & Side Objectives")]
        public GameObject carryBannerPanel;
        public Text carryBannerText;
        public Text sideObjectivesText;

        [Header("VR Immersion Overlay")]
        public GameObject vrVisorOverlay;
        public GameObject vrStereoDivider;
        public Text vrModeStatusText;

        [Header("Earthquake Warning & Damage Flash")]
        public GameObject earthquakeWarningBanner;
        public Text earthquakeWarningText;
        public Image screenWarningOverlay;

        private float tipTimer;
        private float achievementToastTimer;
        private float scoreDeltaTimer;
        private float damageFlashAlpha;
        private float bannerTimer;
        private float bannerDuration = 3.2f;
        private bool quakeWarningActive;
        private bool bleedingActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            HideInteractionPrompt();
            if (earthquakeWarningBanner != null) earthquakeWarningBanner.SetActive(false);
            if (missionBannerPanel != null) missionBannerPanel.SetActive(false);
            if (dropCoverPanel != null) dropCoverPanel.SetActive(false);
            if (carryBannerPanel != null) carryBannerPanel.SetActive(false);
            if (achievementToastPanel != null) achievementToastPanel.SetActive(false);
            if (scoreDeltaText != null) scoreDeltaText.text = "";
            if (screenWarningOverlay != null)
            {
                Color c = screenWarningOverlay.color;
                c.a = 0f;
                screenWarningOverlay.color = c;
            }
        }

        private void Update()
        {
            if (tipTimer > 0f)
            {
                tipTimer -= Time.unscaledDeltaTime;
                if (tipTimer <= 0f && safetyTipPanel != null)
                {
                    safetyTipPanel.SetActive(false);
                }
            }

            if (achievementToastTimer > 0f)
            {
                achievementToastTimer -= Time.unscaledDeltaTime;
                if (achievementToastTimer <= 0f && achievementToastPanel != null)
                {
                    achievementToastPanel.SetActive(false);
                }
            }

            if (scoreDeltaTimer > 0f)
            {
                scoreDeltaTimer -= Time.unscaledDeltaTime;
                if (scoreDeltaTimer <= 0f && scoreDeltaText != null)
                {
                    scoreDeltaText.text = "";
                }
            }

            if (bannerTimer > 0f && missionBannerPanel != null)
            {
                bannerTimer -= Time.unscaledDeltaTime;
                if (missionBannerGroup != null)
                {
                    float elapsed = bannerDuration - bannerTimer;
                    float alpha = elapsed < 0.35f
                        ? elapsed / 0.35f
                        : bannerTimer < 0.55f
                            ? Mathf.Clamp01(bannerTimer / 0.55f)
                            : 1f;
                    missionBannerGroup.alpha = alpha;
                }
                if (bannerTimer <= 0f)
                {
                    missionBannerPanel.SetActive(false);
                }
            }

            if (screenWarningOverlay != null)
            {
                float targetAlpha = damageFlashAlpha;
                if (quakeWarningActive)
                {
                    float pulse = 0.09f + 0.13f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f));
                    targetAlpha = Mathf.Max(targetAlpha, pulse);
                }
                if (bleedingActive)
                {
                    float bleedPulse = 0.06f + 0.10f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f));
                    targetAlpha = Mathf.Max(targetAlpha, bleedPulse);
                }

                Color c = screenWarningOverlay.color;
                c.a = targetAlpha;
                screenWarningOverlay.color = c;

                if (damageFlashAlpha > 0f)
                {
                    damageFlashAlpha = Mathf.Max(0f, damageFlashAlpha - Time.unscaledDeltaTime * 1.4f);
                }
            }
        }

        public void ShowMissionBanner(string title, string subtitle)
        {
            if (missionBannerPanel == null) return;
            missionBannerPanel.SetActive(true);
            if (missionBannerTitleText != null) missionBannerTitleText.text = title;
            if (missionBannerSubText != null) missionBannerSubText.text = subtitle;
            if (missionBannerGroup != null) missionBannerGroup.alpha = 0f;
            bannerTimer = bannerDuration;
        }

        public void SetLocationBadge(string locationName)
        {
            if (locationBadgeText != null) locationBadgeText.text = locationName;
        }

        public void UpdateVRModeOverlay(VRDisplayMode mode)
        {
            bool vrOn = mode != VRDisplayMode.Standard;
            if (vrVisorOverlay != null) vrVisorOverlay.SetActive(vrOn);
            if (vrStereoDivider != null) vrStereoDivider.SetActive(mode == VRDisplayMode.VRStereoSBS);
            if (vrModeStatusText != null)
            {
                vrModeStatusText.text = VRModeManager.ShortHUDLabel;
                vrModeStatusText.color = vrOn ? new Color(0.45f, 0.96f, 1f) : new Color(0.75f, 0.84f, 0.92f);
            }
        }

        public void UpdateMissionDisplay(string title, string description, string progressLabel, float progressNormalized)
        {
            if (missionTitleText != null) missionTitleText.text = title;
            if (missionDescriptionText != null) missionDescriptionText.text = description;
            if (missionProgressText != null) missionProgressText.text = progressLabel;
            if (missionProgressFill != null) missionProgressFill.fillAmount = Mathf.Clamp01(progressNormalized);
        }

        public void UpdateWaypoint(string text)
        {
            if (waypointText != null) waypointText.text = text;
        }

        public void UpdateTimer(float elapsedSeconds)
        {
            if (timerText == null) return;
            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
            timerText.text = $"TIME  {mins:00}:{secs:00}";
        }

        public void UpdateScore(int score)
        {
            if (scoreText != null) scoreText.text = $"SCORE  {score}";
        }

        public void ShowScoreDelta(string message, bool positive)
        {
            if (scoreDeltaText == null) return;
            scoreDeltaText.text = message;
            scoreDeltaText.color = positive
                ? new Color(0.32f, 0.96f, 0.55f)
                : new Color(1f, 0.36f, 0.36f);
            scoreDeltaTimer = 3.2f;
        }

        public void UpdateStamina(float normalized)
        {
            if (staminaBarFill != null)
            {
                staminaBarFill.fillAmount = Mathf.Clamp01(normalized);
            }
        }

        public void MarkInventorySlotCollected(int slotIndex)
        {
            if (inventorySlotBgs != null && slotIndex >= 0 && slotIndex < inventorySlotBgs.Length && inventorySlotBgs[slotIndex] != null)
            {
                inventorySlotBgs[slotIndex].color = new Color(0.10f, 0.56f, 0.32f, 0.94f);
            }

            if (inventorySlotLabels != null && slotIndex >= 0 && slotIndex < inventorySlotLabels.Length && inventorySlotLabels[slotIndex] != null)
            {
                string current = inventorySlotLabels[slotIndex].text;
                if (!current.Contains("[OK]"))
                {
                    inventorySlotLabels[slotIndex].text = current + "\n[OK]";
                }
                inventorySlotLabels[slotIndex].color = Color.white;
            }
        }

        public void UpdateFlashlightStatus(bool unlocked, bool isOn)
        {
            if (flashlightStatusText == null || flashlightStatusBg == null) return;
            if (!unlocked)
            {
                flashlightStatusText.text = "[F] FLASHLIGHT: NOT FOUND";
                flashlightStatusBg.color = new Color(0.18f, 0.22f, 0.28f, 0.86f);
            }
            else if (isOn)
            {
                flashlightStatusText.text = "[F] FLASHLIGHT: ON";
                flashlightStatusBg.color = new Color(0.84f, 0.62f, 0.12f, 0.95f);
            }
            else
            {
                flashlightStatusText.text = "[F] FLASHLIGHT: READY (OFF)";
                flashlightStatusBg.color = new Color(0.12f, 0.42f, 0.66f, 0.90f);
            }
        }

        public void UpdateToolsStatus(bool hasFirstAid, int bandages, bool hasWater, int waterCount, bool hasFood, int foodCount, bool hasWhistle)
        {
            if (toolsStatusText == null) return;
            string b = hasFirstAid ? $"[H]Bandage:{bandages}" : "[H]Bandage:--";
            string w = hasWater ? $"[1]Water:{waterCount}" : "[1]Water:--";
            string f = hasFood ? $"[2]Food:{foodCount}" : "[2]Food:--";
            string q = hasWhistle ? "[Q]Whistle" : "";
            toolsStatusText.text = $"{b} | {w} | {f}" + (string.IsNullOrEmpty(q) ? "" : $" | {q}");
        }

        public void UpdateWaterAndFood(float water, float maxWater, float food, float maxFood)
        {
            float wPct = maxWater > 0f ? Mathf.Clamp01(water / maxWater) : 0f;
            float fPct = maxFood > 0f ? Mathf.Clamp01(food / maxFood) : 0f;

            if (waterBarFill != null)
            {
                waterBarFill.fillAmount = wPct;
                waterBarFill.color = wPct < 0.25f ? new Color(0.96f, 0.34f, 0.24f) : new Color(0.18f, 0.72f, 0.98f);
            }
            if (waterText != null) waterText.text = $"WATER {Mathf.CeilToInt(water)}%";

            if (foodBarFill != null)
            {
                foodBarFill.fillAmount = fPct;
                foodBarFill.color = fPct < 0.25f ? new Color(0.96f, 0.34f, 0.24f) : new Color(0.96f, 0.68f, 0.18f);
            }
            if (foodText != null) foodText.text = $"FOOD {Mathf.CeilToInt(food)}%";
        }

        public void UpdateCameraModeBadge(bool isThirdPerson)
        {
            if (cameraModeText == null) return;
            cameraModeText.text = isThirdPerson ? "[V] VIEW: 3RD PERSON" : "[V] VIEW: 1ST PERSON";
        }

        public void UpdateCarryStatus(bool carrying, string npcName)
        {
            if (carryBannerPanel != null) carryBannerPanel.SetActive(carrying);
            if (carrying && carryBannerText != null)
            {
                carryBannerText.text = $"CARRYING: {npcName.ToUpper()}  —  BRING TO EVACUATION SAFE ZONE!   ([G] Set Down)";
            }
        }

        public void UpdateSideObjectives(int rubbleFreed, int rubbleTotal, int calmed, int calmTotal)
        {
            if (sideObjectivesText == null) return;
            sideObjectivesText.text = $"SIDE OPS:  Rubble Rescues {rubbleFreed}/{rubbleTotal}  |  Panickers Calmed {calmed}/{calmTotal}";
        }

        public void UpdatePlayerHealth(float current, float max, bool isProtected, bool isBleeding = false)
        {
            bleedingActive = isBleeding;
            if (bleedingAlertBadge != null) bleedingAlertBadge.SetActive(isBleeding);

            float pct = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (healthBarFill != null)
            {
                healthBarFill.fillAmount = pct;
                healthBarFill.color = pct > 0.5f
                    ? new Color(0.18f, 0.82f, 0.45f)
                    : pct > 0.25f
                        ? new Color(0.96f, 0.72f, 0.16f)
                        : new Color(0.92f, 0.24f, 0.24f);
            }

            if (healthText != null)
            {
                healthText.text = isBleeding
                    ? $"SAFETY {Mathf.CeilToInt(current)}% [BLEEDING!]"
                    : $"SAFETY {Mathf.CeilToInt(current)}%";
            }

            if (statusBadgeText != null && statusBadgeBackground != null)
            {
                if (isBleeding)
                {
                    statusBadgeText.text = "WOUNDED / BLEEDING — PRESS [H] TO BANDAGE!";
                    statusBadgeBackground.color = new Color(0.86f, 0.14f, 0.14f, 0.96f);
                }
                else if (isProtected)
                {
                    statusBadgeText.text = "STATUS: PROTECTED (DROP-COVER-HOLD)";
                    statusBadgeBackground.color = new Color(0.12f, 0.52f, 0.85f, 0.92f);
                }
                else if (quakeWarningActive)
                {
                    statusBadgeText.text = "STATUS: EXPOSED — TAKE COVER!";
                    statusBadgeBackground.color = new Color(0.84f, 0.20f, 0.18f, 0.92f);
                }
                else if (pct <= 0.4f)
                {
                    statusBadgeText.text = "STATUS: INJURED — USE [H] BANDAGE";
                    statusBadgeBackground.color = new Color(0.85f, 0.48f, 0.12f, 0.92f);
                }
                else
                {
                    statusBadgeText.text = "STATUS: SAFE & ALERT";
                    statusBadgeBackground.color = new Color(0.10f, 0.56f, 0.34f, 0.92f);
                }
            }
        }

        public void ShowInteractionPrompt(string text)
        {
            if (interactionPromptPanel != null) interactionPromptPanel.SetActive(true);
            if (interactionPromptText != null) interactionPromptText.text = text;
        }

        public void HideInteractionPrompt()
        {
            if (interactionPromptPanel != null) interactionPromptPanel.SetActive(false);
        }

        public void UpdateWeatherBadge(string weatherText)
        {
            if (weatherBadgeText != null) weatherBadgeText.text = weatherText;
        }

        public void ShowAchievementToast(string badgeTitle, string badgeDesc)
        {
            if (achievementToastPanel == null) return;
            achievementToastPanel.SetActive(true);
            if (achievementToastTitleText != null) achievementToastTitleText.text = $"★ ACHIEVEMENT UNLOCKED: {badgeTitle} ★";
            if (achievementToastDescText != null) achievementToastDescText.text = badgeDesc;
            achievementToastTimer = 4.8f;
        }

        public void ShowSafetyTip(string title, string body, bool isWarning)
        {
            if (safetyTipPanel != null) safetyTipPanel.SetActive(true);
            if (safetyTipTitleText != null) safetyTipTitleText.text = title;
            if (safetyTipBodyText != null) safetyTipBodyText.text = body;
            if (safetyTipBackground != null)
            {
                safetyTipBackground.color = isWarning
                    ? new Color(0.55f, 0.10f, 0.10f, 0.93f)
                    : new Color(0.07f, 0.22f, 0.32f, 0.93f);
            }

            // Dynamic Character Dialogue Portrait Tag & Accent Color!
            if (speakerPortraitBg != null && speakerPortraitText != null)
            {
                string upper = (title ?? "").ToUpper();
                if (upper.Contains("RADIO") || upper.Contains("DISPATCH"))
                {
                    speakerPortraitBg.color = new Color(0.12f, 0.56f, 0.78f);
                    speakerPortraitText.text = "RADIO\nNDRRMC";
                }
                else if (upper.Contains("FIRE") || upper.Contains("CROWBAR") || upper.Contains("BFP"))
                {
                    speakerPortraitBg.color = new Color(0.84f, 0.24f, 0.14f);
                    speakerPortraitText.text = "BFP\nRESCUE";
                }
                else if (upper.Contains("WOUND") || upper.Contains("BANDAGE") || upper.Contains("MEDIC") || upper.Contains("PARAMEDIC"))
                {
                    speakerPortraitBg.color = new Color(0.84f, 0.18f, 0.22f);
                    speakerPortraitText.text = "MEDIC\nFIRST-AID";
                }
                else if (upper.Contains("RESCU") || upper.Contains("CARRY") || upper.Contains("GUIDING"))
                {
                    speakerPortraitBg.color = new Color(0.18f, 0.66f, 0.42f);
                    speakerPortraitText.text = "SURVIVOR\nNPC";
                }
                else if (isWarning)
                {
                    speakerPortraitBg.color = new Color(0.92f, 0.22f, 0.16f);
                    speakerPortraitText.text = "ALERT\nPHIVOLCS";
                }
                else
                {
                    speakerPortraitBg.color = new Color(0.92f, 0.54f, 0.10f);
                    speakerPortraitText.text = "DRRM\nOFFICER";
                }
            }

            tipTimer = isWarning ? 6.5f : 7.5f;
        }

        public void SetEarthquakeWarningActive(bool active, float remainingSeconds, bool isAftershock = false)
        {
            quakeWarningActive = active;
            if (earthquakeWarningBanner != null) earthquakeWarningBanner.SetActive(active);

            if (active && earthquakeWarningText != null)
            {
                earthquakeWarningText.text = isAftershock
                    ? $"!! AFTERSHOCK — STAY CLEAR OF BUILDINGS & POLES !!   ({remainingSeconds:0.0}s)"
                    : $"!! EARTHQUAKE ALERT — DROP, COVER, AND HOLD ON !!   ({remainingSeconds:0.0}s)";
            }
        }

        public void UpdateDropCoverHoldPanel(bool isCovering, bool underTable, float holdProgress)
        {
            if (dropCoverPanel == null) return;
            dropCoverPanel.SetActive(isCovering);
            if (!isCovering) return;

            Color activeGreen = new Color(0.14f, 0.72f, 0.38f, 0.96f);
            Color chargingGold = new Color(0.88f, 0.64f, 0.12f, 0.96f);

            if (stepDropBg != null) stepDropBg.color = activeGreen;
            if (stepCoverBg != null) stepCoverBg.color = activeGreen;
            if (stepHoldBg != null) stepHoldBg.color = holdProgress >= 0.95f ? activeGreen : chargingGold;
            if (holdOnFillBar != null) holdOnFillBar.fillAmount = Mathf.Clamp01(holdProgress);

            if (dropCoverStatusText != null)
            {
                dropCoverStatusText.text = underTable
                    ? "PROTECTED UNDER STURDY TABLE — HOLDING ON STEADY!  (Press [E] or [C] to Stand Up)"
                    : "DROPPED LOW & SHIELDING HEAD/NECK — HOLD ON!  (Press [C] to Stand Up)";
            }
        }

        public void FlashDamageWarning()
        {
            damageFlashAlpha = 0.42f;
        }
    }
}
