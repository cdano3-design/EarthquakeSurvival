using UnityEngine;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Interactive Emergency Go-Bag Quick Wheel / Command Overlay toggled via [Tab].
    /// Gently slows time to 0.25x tactical slow-motion and unlocks the cursor so players can inspect
    /// live Flashlight Battery %, CO2 Extinguisher Pressure %, N95 Dust Mask status, Bandages, Water,
    /// Food, Crowbar, Whistle, Walkie-Talkie, and trigger any tool or emergency recharge with one click!
    /// </summary>
    public class GoBagInventoryUI : MonoBehaviour
    {
        public static GoBagInventoryUI Instance { get; private set; }

        private GameObject overlayPanel;
        private Text statusHeaderText;
        private Text[] slotLabels = new Text[8];
        private bool isOpen;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            BuildOverlayUI();
            if (overlayPanel != null) overlayPanel.SetActive(false);
        }

        private void Update()
        {
            if (GameManager.Instance == null) return;

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (isOpen)
                {
                    CloseOverlay();
                }
                else if (GameManager.Instance.IsGameplayActive)
                {
                    OpenOverlay();
                }
            }

            if (isOpen)
            {
                if (GameManager.Instance.CurrentState != GameState.Playing)
                {
                    CloseOverlay();
                    return;
                }
                RefreshSlotLabels();
            }
        }

        public void OpenOverlay()
        {
            if (isOpen || overlayPanel == null) return;
            isOpen = true;
            overlayPanel.SetActive(true);
            RefreshSlotLabels();
            Time.timeScale = 0.25f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
        }

        public void CloseOverlay()
        {
            if (!isOpen) return;
            isOpen = false;
            if (overlayPanel != null) overlayPanel.SetActive(false);
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                Time.timeScale = 1f;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnSlotClicked(int idx)
        {
            CloseOverlay();
            switch (idx)
            {
                case 0: // Flashlight [F]
                    if (PlayerFlashlight.Instance != null) PlayerFlashlight.Instance.ToggleFlashlight();
                    break;
                case 1: // Bandage [H]
                    if (PlayerTools.Instance != null) PlayerTools.Instance.UseBandageFirstAid();
                    break;
                case 2: // Bottled Water [1]
                    if (PlayerTools.Instance != null) PlayerTools.Instance.UseBottledWater();
                    break;
                case 3: // Food Rations [2]
                    if (PlayerTools.Instance != null) PlayerTools.Instance.UseFoodRation();
                    break;
                case 4: // Fire Extinguisher [3]
                    if (EmergencyRadioSystem.Instance != null) EmergencyRadioSystem.Instance.TriggerExtinguisherFromUI();
                    break;
                case 5: // Rescue Crowbar [4]
                    if (EmergencyRadioSystem.Instance != null) EmergencyRadioSystem.Instance.TriggerCrowbarFromUI();
                    break;
                case 6: // N95 Dust Mask [M]
                    if (PlayerVitalsAndTriageSystem.Instance != null) PlayerVitalsAndTriageSystem.Instance.ToggleDustMask();
                    break;
                case 7: // Spare Cells & CO2 Reload
                    if (FirstPersonToolViewmodel.Instance != null) FirstPersonToolViewmodel.Instance.RechargeBackupTools();
                    break;
            }
        }

        private void RefreshSlotLabels()
        {
            int batt = FirstPersonToolViewmodel.Instance != null ? Mathf.RoundToInt(FirstPersonToolViewmodel.Instance.BatteryPercent * 100f) : 100;
            int co2 = FirstPersonToolViewmodel.Instance != null ? Mathf.RoundToInt(FirstPersonToolViewmodel.Instance.ExtinguisherPercent * 100f) : 100;
            bool maskOn = PlayerVitalsAndTriageSystem.Instance != null && PlayerVitalsAndTriageSystem.Instance.IsMaskEquipped;
            int air = PlayerVitalsAndTriageSystem.Instance != null ? Mathf.RoundToInt(PlayerVitalsAndTriageSystem.Instance.CleanAirPercent * 100f) : 100;
            int bandages = PlayerTools.Instance != null ? PlayerTools.Instance.bandageCharges : 0;
            int water = PlayerTools.Instance != null ? PlayerTools.Instance.waterBottles : 0;
            int food = PlayerTools.Instance != null ? PlayerTools.Instance.foodRations : 0;
            bool flashOn = PlayerFlashlight.Instance != null && PlayerFlashlight.Instance.isOn;

            if (statusHeaderText != null)
            {
                statusHeaderText.text = $"EMERGENCY GO-BAG  |  BATTERY: {batt}%  |  CO2: {co2}%  |  CLEAN AIR: {air}%  |  [TAB] CLOSE";
            }

            string[] labels =
            {
                $"[F] LED FLASHLIGHT\n{(flashOn ? "ON" : "OFF")} • Battery {batt}%",
                $"[H] STERILE BANDAGE\n{bandages} Charges Left",
                $"[1] BOTTLED WATER\n{water} Bottles Left",
                $"[2] FOOD RATIONS\n{food} Packs Left",
                $"[3] CO2 EXTINGUISHER\nPressure {co2}%",
                $"[4] RESCUE CROWBAR\nPry Doors & Rubble",
                $"[M] N95 DUST MASK\n{(maskOn ? "EQUIPPED (90% Filter)" : "OFF — Click to Wear")}",
                "SPARE CELLS & CO2\nInstant Field Reload!"
            };

            for (int i = 0; i < slotLabels.Length && i < labels.Length; i++)
            {
                if (slotLabels[i] != null) slotLabels[i].text = labels[i];
            }
        }

        private void BuildOverlayUI()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            Font boldFont = Resources.Load<Font>("Fonts/UI_SegoeBold");
            Font font = boldFont != null ? boldFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            FontStyle crispStyle = boldFont != null ? FontStyle.Normal : FontStyle.Bold;

            overlayPanel = new GameObject("GoBag_Wheel_Overlay");
            overlayPanel.transform.SetParent(canvas.transform, false);
            RectTransform rt = overlayPanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image dim = overlayPanel.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.06f, 0.11f, 0.72f);

            // Center card
            GameObject card = new GameObject("GoBag_Card");
            card.transform.SetParent(overlayPanel.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(780f, 410f);
            Image cardBg = card.AddComponent<Image>();
            cardBg.color = new Color(0.07f, 0.11f, 0.19f, 0.96f);

            // Header bar
            GameObject header = new GameObject("Header");
            header.transform.SetParent(card.transform, false);
            RectTransform hRt = header.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.sizeDelta = new Vector2(0f, 52f);
            Image hBg = header.AddComponent<Image>();
            hBg.color = new Color(0.10f, 0.24f, 0.44f, 1f);

            GameObject hTextObj = new GameObject("HeaderText");
            hTextObj.transform.SetParent(header.transform, false);
            RectTransform htRt = hTextObj.AddComponent<RectTransform>();
            htRt.anchorMin = Vector2.zero;
            htRt.anchorMax = Vector2.one;
            htRt.offsetMin = new Vector2(14f, 4f);
            htRt.offsetMax = new Vector2(-14f, -4f);
            statusHeaderText = hTextObj.AddComponent<Text>();
            statusHeaderText.font = font;
            statusHeaderText.fontSize = 19;
            statusHeaderText.fontStyle = crispStyle;
            statusHeaderText.alignment = TextAnchor.MiddleCenter;
            statusHeaderText.color = new Color(0.98f, 0.99f, 1f);
            statusHeaderText.resizeTextForBestFit = true;
            statusHeaderText.resizeTextMinSize = 13;
            statusHeaderText.resizeTextMaxSize = 19;
            Shadow hSh = hTextObj.AddComponent<Shadow>();
            hSh.effectColor = new Color(0f, 0f, 0f, 0.90f);
            hSh.effectDistance = new Vector2(1.4f, -1.4f);

            // 2x4 Grid of clickable Go-Bag items
            Color[] tileColors =
            {
                new Color(0.76f, 0.58f, 0.10f, 0.95f),
                new Color(0.78f, 0.18f, 0.22f, 0.95f),
                new Color(0.14f, 0.52f, 0.78f, 0.95f),
                new Color(0.20f, 0.62f, 0.34f, 0.95f),
                new Color(0.82f, 0.24f, 0.14f, 0.95f),
                new Color(0.32f, 0.38f, 0.48f, 0.95f),
                new Color(0.12f, 0.56f, 0.54f, 0.95f),
                new Color(0.46f, 0.28f, 0.68f, 0.95f)
            };

            for (int i = 0; i < 8; i++)
            {
                int col = i % 4;
                int row = i / 4;
                float x = -278f + col * 186f;
                float y = 55f - row * 126f;

                GameObject btnObj = new GameObject($"GoBagSlot_{i}");
                btnObj.transform.SetParent(card.transform, false);
                RectTransform bRt = btnObj.AddComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.5f, 0.5f);
                bRt.anchorMax = new Vector2(0.5f, 0.5f);
                bRt.anchoredPosition = new Vector2(x, y);
                bRt.sizeDelta = new Vector2(172f, 108f);

                Image bg = btnObj.AddComponent<Image>();
                bg.color = tileColors[i];

                Button btn = btnObj.AddComponent<Button>();
                int captured = i;
                btn.onClick.AddListener(() => OnSlotClicked(captured));

                GameObject txtObj = new GameObject("Label");
                txtObj.transform.SetParent(btnObj.transform, false);
                RectTransform tRt = txtObj.AddComponent<RectTransform>();
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = new Vector2(8f, 6f);
                tRt.offsetMax = new Vector2(-8f, -6f);
                Text txt = txtObj.AddComponent<Text>();
                txt.font = font;
                txt.fontSize = 17;
                txt.fontStyle = crispStyle;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = Color.white;
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = 12;
                txt.resizeTextMaxSize = 17;
                Shadow tSh = txtObj.AddComponent<Shadow>();
                tSh.effectColor = new Color(0f, 0f, 0f, 0.90f);
                tSh.effectDistance = new Vector2(1.4f, -1.4f);
                slotLabels[i] = txt;
            }

            // Footer hint
            GameObject footer = new GameObject("FooterHint");
            footer.transform.SetParent(card.transform, false);
            RectTransform fRt = footer.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.pivot = new Vector2(0.5f, 0f);
            fRt.sizeDelta = new Vector2(0f, 44f);
            Text fTxt = footer.AddComponent<Text>();
            fTxt.font = font;
            fTxt.fontSize = 15;
            fTxt.fontStyle = crispStyle;
            fTxt.alignment = TextAnchor.MiddleCenter;
            fTxt.color = new Color(0.90f, 0.95f, 1f);
            fTxt.resizeTextForBestFit = true;
            fTxt.resizeTextMinSize = 11;
            fTxt.resizeTextMaxSize = 15;
            Shadow fSh = footer.AddComponent<Shadow>();
            fSh.effectColor = new Color(0f, 0f, 0f, 0.90f);
            fSh.effectDistance = new Vector2(1.4f, -1.4f);
            fTxt.text = "HOTKEYS: [G] Squad Command (Follow/Duck/Hold)  •  [N] Toggle 3D Evacuation Path  •  [M] N95 Mask  •  [Tab] Close Go-Bag";
        }
    }
}
