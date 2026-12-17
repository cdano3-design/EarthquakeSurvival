using UnityEngine;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Survival Vitals, Smoke/Dust Inhalation, N95 Dust Mask ([M]), and First-Aid Stabilization Ring!
    /// - Proximity to active PostQuakeFireHazards reduces Clean Air (smoke inhalation).
    /// - Countered authentically by crouching low ([C]) below rising smoke (65% reduction)
    ///   OR wearing your N95 Protective Dust Mask ([M]) for 90% filtration (+75 pts PHIVOLCS bonus)!
    /// - Displays a compact live Resource & Vitals Strip (Stamina, Clean Air, Battery, CO2, Mask)
    ///   plus a crisp circular Radial Progress Ring whenever performing quick First-Aid / Triage actions!
    /// </summary>
    public class PlayerVitalsAndTriageSystem : MonoBehaviour
    {
        public static PlayerVitalsAndTriageSystem Instance { get; private set; }

        public float cleanAir = 100f;
        public bool isMaskEquipped;

        private PlayerController playerController;
        private PlayerHealth playerHealth;
        private bool rewardedMaskInSmoke;
        private float lastSmokeWarnTime = -25f;
        private float smokeDamageTimer;

        // Compact HUD Strip & Mask Rim
        private GameObject vitalsStripRoot;
        private Text vitalsStripText;
        private Image airBarFill;
        private Image staminaBarFill;
        private Image maskRimTop;
        private Image maskRimBottom;

        // Radial Triage Action Ring
        private GameObject radialRoot;
        private Image radialFill;
        private Text radialLabel;
        private float radialTimer;
        private float radialDuration;

        public float CleanAirPercent => Mathf.Clamp01(cleanAir / 100f);
        public bool IsMaskEquipped => isMaskEquipped;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            playerController = GetComponent<PlayerController>();
            playerHealth = GetComponent<PlayerHealth>();
            BuildVitalsHUD();
        }

        private void Update()
        {
            // Automatically hide Vitals Strip, Radial Ring & Mask Rim during Quiz, Victory, Game Over, Pause, and Intro!
            bool modalOpen =
                (EndScreenUI.Instance != null &&
                 ((EndScreenUI.Instance.victoryPanel != null && EndScreenUI.Instance.victoryPanel.activeInHierarchy) ||
                  (EndScreenUI.Instance.gameOverPanel != null && EndScreenUI.Instance.gameOverPanel.activeInHierarchy))) ||
                (DRRMQuizUI.Instance != null && DRRMQuizUI.Instance.quizPanel != null && DRRMQuizUI.Instance.quizPanel.activeInHierarchy) ||
                (PauseMenuUI.Instance != null && PauseMenuUI.Instance.pausePanel != null && PauseMenuUI.Instance.pausePanel.activeInHierarchy);

            bool showGameplayHud = !modalOpen && (GameManager.Instance == null || GameManager.Instance.IsGameplayActive);
            if (vitalsStripRoot != null && vitalsStripRoot.activeSelf != showGameplayHud)
            {
                vitalsStripRoot.SetActive(showGameplayHud);
            }
            if (maskRimTop != null) maskRimTop.enabled = showGameplayHud && isMaskEquipped;
            if (maskRimBottom != null) maskRimBottom.enabled = showGameplayHud && isMaskEquipped;
            if (!showGameplayHud)
            {
                if (radialRoot != null && radialRoot.activeSelf) radialRoot.SetActive(false);
                return;
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                ToggleDustMask();
            }

            UpdateSmokeInhalation();
            UpdateRadialRing();
            RefreshVitalsStrip();
        }

        public void ToggleDustMask()
        {
            isMaskEquipped = !isMaskEquipped;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();

            if (maskRimTop != null) maskRimTop.enabled = isMaskEquipped;
            if (maskRimBottom != null) maskRimBottom.enabled = isMaskEquipped;

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    isMaskEquipped ? "N95 DUST MASK EQUIPPED [M]" : "N95 DUST MASK REMOVED [M]",
                    isMaskEquipped
                        ? "Filtering 90% of post-quake fire smoke and concrete dust! Tip: Also stay low with [C] near heavy smoke."
                        : "Mask removed — press [M] anytime near fires or collapsing dust clouds to protect your lungs.",
                    false
                );
            }
        }

        public void ShowRadialProgress(string label, float durationSeconds)
        {
            if (radialRoot == null) return;
            radialDuration = Mathf.Max(0.2f, durationSeconds);
            radialTimer = radialDuration;
            if (radialLabel != null) radialLabel.text = label;
            radialRoot.SetActive(true);
        }

        private void UpdateSmokeInhalation()
        {
            bool inSmoke = false;
            PostQuakeFireHazard[] fires = FindObjectsByType<PostQuakeFireHazard>(FindObjectsSortMode.None);
            for (int i = 0; i < fires.Length; i++)
            {
                if (fires[i] != null && fires[i].IsActiveFire &&
                    Vector3.Distance(transform.position, fires[i].transform.position) < 6.8f)
                {
                    inSmoke = true;
                    break;
                }
            }

            if (inSmoke)
            {
                float protection = 1.0f;
                if (isMaskEquipped)
                {
                    protection *= 0.10f; // 90% filtered!
                    if (!rewardedMaskInSmoke)
                    {
                        rewardedMaskInSmoke = true;
                        if (ScoreManager.Instance != null)
                        {
                            ScoreManager.Instance.AddScore(75, "PHIVOLCS Air Safety: Wore N95 Mask Near Smoke!");
                        }
                    }
                }
                if (playerController != null && playerController.IsTakingCover)
                {
                    protection *= 0.35f; // Staying low below rising smoke!
                }

                cleanAir = Mathf.Max(0f, cleanAir - 16f * protection * Time.deltaTime);

                if (cleanAir < 60f && !isMaskEquipped && Time.time - lastSmokeWarnTime > 16f)
                {
                    lastSmokeWarnTime = Time.time;
                    if (HUDManager.Instance != null)
                    {
                        HUDManager.Instance.ShowSafetyTip(
                            "HEAVY SMOKE HAZARD — PROTECT YOUR LUNGS!",
                            "Smoke rises! Press [M] to wear your N95 Dust Mask, crouch low with [C], or extinguish the fire with [3]!",
                            true
                        );
                    }
                }

                if (cleanAir <= 5f && playerHealth != null)
                {
                    smokeDamageTimer += Time.deltaTime;
                    if (smokeDamageTimer >= 2.2f)
                    {
                        smokeDamageTimer = 0f;
                        playerHealth.TakeDamage(
                            8f,
                            "You inhaled too much toxic smoke near an unextinguished post-quake fire.",
                            "Always wear your [M] N95 Dust Mask, crouch low below rising smoke, and extinguish post-quake flames using [3] CO2 Fire Extinguisher!"
                        );
                    }
                }
            }
            else
            {
                cleanAir = Mathf.Min(100f, cleanAir + 20f * Time.deltaTime);
                smokeDamageTimer = 0f;
            }
        }

        private void UpdateRadialRing()
        {
            if (radialRoot == null || !radialRoot.activeSelf) return;
            radialTimer -= Time.deltaTime;
            float progress = 1f - Mathf.Clamp01(radialTimer / radialDuration);
            if (radialFill != null) radialFill.fillAmount = progress;
            if (radialTimer <= 0f)
            {
                radialRoot.SetActive(false);
            }
        }

        private void RefreshVitalsStrip()
        {
            if (staminaBarFill != null && playerController != null)
            {
                staminaBarFill.fillAmount = playerController.StaminaNormalized;
            }
            if (airBarFill != null)
            {
                airBarFill.fillAmount = CleanAirPercent;
                airBarFill.color = cleanAir < 35f ? new Color(0.95f, 0.35f, 0.18f) : new Color(0.28f, 0.88f, 0.96f);
            }
            if (vitalsStripText != null)
            {
                int batt = FirstPersonToolViewmodel.Instance != null ? Mathf.RoundToInt(FirstPersonToolViewmodel.Instance.BatteryPercent * 100f) : 100;
                int co2 = FirstPersonToolViewmodel.Instance != null ? Mathf.RoundToInt(FirstPersonToolViewmodel.Instance.ExtinguisherPercent * 100f) : 100;
                string maskTag = isMaskEquipped ? "N95: ON" : "N95 [M]: OFF";
                vitalsStripText.text = $"AIR {Mathf.RoundToInt(cleanAir)}%  •  BATT {batt}%  •  CO2 {co2}%  •  {maskTag}";
            }
        }

        private void BuildVitalsHUD()
        {
            GameObject canvasObj = GameObject.Find("Gameplay_UI_Canvas");
            Canvas canvas = canvasObj != null ? canvasObj.GetComponent<Canvas>() : FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            Font boldFont = Resources.Load<Font>("Fonts/UI_SegoeBold");
            Font font = boldFont != null ? boldFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            FontStyle crispStyle = boldFont != null ? FontStyle.Normal : FontStyle.Bold;

            // Subtle N95 Mask Visor Rim (top & bottom translucent blue-teal border when worn — rendered behind all modals!)
            maskRimTop = CreateRim(canvas.transform, "N95_MaskRim_Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), 10f);
            maskRimTop.transform.SetSiblingIndex(1);
            maskRimBottom = CreateRim(canvas.transform, "N95_MaskRim_Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), 10f);
            maskRimBottom.transform.SetSiblingIndex(1);

            // Compact Bottom-Center Gear & Air Vitals Strip cleanly ABOVE the Inventory Hotbar (ZERO overlap!)
            GameObject strip = new GameObject("Enhanced_Vitals_Gear_Strip");
            strip.transform.SetParent(canvas.transform, false);
            strip.transform.SetSiblingIndex(2); // Always render behind Quiz, Victory, Game Over & Pause modals!
            vitalsStripRoot = strip;
            RectTransform rt = strip.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.285f, 0.094f);
            rt.anchorMax = new Vector2(0.765f, 0.150f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image bg = strip.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.08f, 0.15f, 0.95f);

            // Stamina slim bar (left half) & Clean Air slim bar (right half) using responsive anchors
            staminaBarFill = CreateSlimBarAnchored(strip.transform, "StaminaBar", new Vector2(0.02f, 0.62f), new Vector2(0.49f, 0.86f), new Color(0.96f, 0.78f, 0.18f));
            airBarFill = CreateSlimBarAnchored(strip.transform, "AirBar", new Vector2(0.51f, 0.62f), new Vector2(0.98f, 0.86f), new Color(0.28f, 0.88f, 0.96f));

            GameObject txtObj = new GameObject("VitalsStripText");
            txtObj.transform.SetParent(strip.transform, false);
            RectTransform tRt = txtObj.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.01f, 0.04f);
            tRt.anchorMax = new Vector2(0.99f, 0.58f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            vitalsStripText = txtObj.AddComponent<Text>();
            vitalsStripText.font = font;
            vitalsStripText.fontSize = 17;
            vitalsStripText.fontStyle = crispStyle;
            vitalsStripText.alignment = TextAnchor.MiddleCenter;
            vitalsStripText.color = Color.white;
            vitalsStripText.resizeTextForBestFit = true;
            vitalsStripText.resizeTextMinSize = 12;
            vitalsStripText.resizeTextMaxSize = 17;
            Shadow vSh = txtObj.AddComponent<Shadow>();
            vSh.effectColor = new Color(0f, 0f, 0f, 0.78f);
            vSh.effectDistance = new Vector2(1.0f, -1.0f);

            // Center-screen Radial First-Aid / Triage Progress Bar
            radialRoot = new GameObject("Radial_Triage_Action");
            radialRoot.transform.SetParent(canvas.transform, false);
            RectTransform rRt = radialRoot.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 0.5f);
            rRt.anchorMax = new Vector2(0.5f, 0.5f);
            rRt.anchoredPosition = new Vector2(0f, -92f);
            rRt.sizeDelta = new Vector2(240f, 36f);
            Image rBg = radialRoot.AddComponent<Image>();
            rBg.color = new Color(0.05f, 0.12f, 0.22f, 0.90f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(radialRoot.transform, false);
            RectTransform fRt = fillObj.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(3f, 3f);
            fRt.offsetMax = new Vector2(-3f, -3f);
            radialFill = fillObj.AddComponent<Image>();
            radialFill.color = new Color(0.18f, 0.84f, 0.46f, 0.85f);
            radialFill.type = Image.Type.Filled;
            radialFill.fillMethod = Image.FillMethod.Horizontal;

            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(radialRoot.transform, false);
            RectTransform lRt = lblObj.AddComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            radialLabel = lblObj.AddComponent<Text>();
            radialLabel.font = font;
            radialLabel.fontSize = 16;
            radialLabel.fontStyle = crispStyle;
            radialLabel.alignment = TextAnchor.MiddleCenter;
            radialLabel.color = Color.white;
            radialLabel.resizeTextForBestFit = true;
            radialLabel.resizeTextMinSize = 12;
            radialLabel.resizeTextMaxSize = 16;
            Shadow rSh = lblObj.AddComponent<Shadow>();
            rSh.effectColor = new Color(0f, 0f, 0f, 0.90f);
            rSh.effectDistance = new Vector2(1.4f, -1.4f);
            radialRoot.SetActive(false);
        }

        private Image CreateRim(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, float height)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            RectTransform rt = g.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.sizeDelta = new Vector2(0f, height);
            Image img = g.AddComponent<Image>();
            img.color = new Color(0.22f, 0.82f, 0.88f, 0.42f);
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        private Image CreateSlimBarAnchored(Transform parent, string name, Vector2 minAnchor, Vector2 maxAnchor, Color fillColor)
        {
            GameObject track = new GameObject(name + "_Track");
            track.transform.SetParent(parent, false);
            RectTransform trt = track.AddComponent<RectTransform>();
            trt.anchorMin = minAnchor;
            trt.anchorMax = maxAnchor;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            Image tImg = track.AddComponent<Image>();
            tImg.color = new Color(0.14f, 0.18f, 0.26f, 0.95f);

            GameObject fill = new GameObject(name + "_Fill");
            fill.transform.SetParent(track.transform, false);
            RectTransform frt = fill.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            Image fImg = fill.AddComponent<Image>();
            fImg.color = fillColor;
            fImg.type = Image.Type.Filled;
            fImg.fillMethod = Image.FillMethod.Horizontal;
            fImg.fillAmount = 1f;
            return fImg;
        }
    }
}
