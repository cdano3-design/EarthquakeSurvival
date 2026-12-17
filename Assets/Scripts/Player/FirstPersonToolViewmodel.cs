using UnityEngine;

namespace EarthquakeSurvival
{
    public enum HeldToolType
    {
        None,
        Flashlight,
        FireExtinguisher,
        Crowbar,
        FirstAidKit,
        WalkieTalkie,
        Whistle
    }

    /// <summary>
    /// Renders detailed 3D first-person held rescue tools in the player's right hand
    /// (LED Flashlight, CO2 Fire Extinguisher, Steel Crowbar, First-Aid Kit, NDRRMC Walkie-Talkie,
    /// and Rescue Whistle) with realistic walk bobbing, equip raise/lower transitions, and tool action
    /// animations. Also manages rechargeable Flashlight Battery & CO2 Extinguisher Pressure!
    /// Automatically hides when in 3rd-Person ([V]) or while Drop-Cover-Hold arms are active.
    /// </summary>
    public class FirstPersonToolViewmodel : MonoBehaviour
    {
        public static FirstPersonToolViewmodel Instance { get; private set; }

        [Header("Rechargeable Tool Resources")]
        public float flashlightBattery = 100f;
        public float batteryDrainPerSec = 1.6f;
        public float batteryRechargePerSec = 18f;
        public float extinguisherPressure = 100f;
        public float extinguisherCostPerSpray = 18f;
        public float extinguisherRechargePerSec = 24f;

        private PlayerController playerController;
        private PlayerFlashlight playerFlashlight;
        private Transform cameraTransform;
        private Transform viewmodelRoot;

        private GameObject flashlightModel;
        private GameObject extinguisherModel;
        private GameObject crowbarModel;
        private GameObject firstAidModel;
        private GameObject walkieModel;
        private GameObject whistleModel;
        private Renderer flashlightLensRenderer;
        private Renderer walkieLedRenderer;

        private HeldToolType currentTool = HeldToolType.None;
        private float equipBlend = 1f;
        private float actionAnimTimer;
        private float actionAnimDuration = 0.45f;
        private float autoReturnToFlashlightTimer;
        private float bobPhase;
        private bool lowBatteryWarned;
        private Material[] runtimeMats;

        public HeldToolType CurrentTool => currentTool;
        public float BatteryPercent => Mathf.Clamp01(flashlightBattery / 100f);
        public float ExtinguisherPercent => Mathf.Clamp01(extinguisherPressure / 100f);

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            playerController = GetComponent<PlayerController>();
            playerFlashlight = GetComponent<PlayerFlashlight>();
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;

            if (cameraTransform != null)
            {
                BuildToolModels();
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            UpdateResources();
            UpdateToolSelection();
            UpdateAnimationAndVisibility();
        }

        private void UpdateResources()
        {
            // Flashlight Battery drain & safe-zone auto-recharge
            if (playerFlashlight != null && playerFlashlight.isUnlocked && playerFlashlight.isOn)
            {
                flashlightBattery = Mathf.Max(0f, flashlightBattery - batteryDrainPerSec * Time.deltaTime);
                if (flashlightBattery <= 20f && !lowBatteryWarned)
                {
                    lowBatteryWarned = true;
                    if (HUDManager.Instance != null)
                    {
                        HUDManager.Instance.ShowSafetyTip(
                            "FLASHLIGHT BATTERY LOW!",
                            "Your flashlight battery is below 20%! Conserve battery with [F], recharge at the Evacuation Center / Relief Station, or use [Tab] Go-Bag Spare Cell.",
                            true
                        );
                    }
                }
                if (flashlightBattery <= 0.1f)
                {
                    playerFlashlight.ToggleFlashlight();
                    if (HUDManager.Instance != null)
                    {
                        HUDManager.Instance.ShowSafetyTip(
                            "FLASHLIGHT BATTERY DEPLETED",
                            "Battery reached 0%! Open [Tab] Go-Bag for an emergency backup recharge or visit any Relief Refill Station.",
                            true
                        );
                    }
                }
            }

            // Recharge gently inside Safe Zone or near any ReliefRefillStation
            bool nearRecharge = false;
            SafeZoneTrigger safeZone = FindFirstObjectByType<SafeZoneTrigger>();
            if (safeZone != null && safeZone.IsPlayerInside) nearRecharge = true;

            if (!nearRecharge)
            {
                ReliefRefillStation[] stations = FindObjectsByType<ReliefRefillStation>(FindObjectsSortMode.None);
                for (int i = 0; i < stations.Length; i++)
                {
                    if (stations[i] != null && Vector3.Distance(transform.position, stations[i].transform.position) < 6.0f)
                    {
                        nearRecharge = true;
                        break;
                    }
                }
            }

            if (nearRecharge)
            {
                if (flashlightBattery < 100f)
                {
                    flashlightBattery = Mathf.Min(100f, flashlightBattery + batteryRechargePerSec * Time.deltaTime);
                    if (flashlightBattery > 35f) lowBatteryWarned = false;
                }
                if (extinguisherPressure < 100f)
                {
                    extinguisherPressure = Mathf.Min(100f, extinguisherPressure + extinguisherRechargePerSec * Time.deltaTime);
                }
            }
        }

        public bool ConsumeExtinguisherSpray()
        {
            if (extinguisherPressure < 5f)
            {
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "CO2 EXTINGUISHER EMPTY!",
                        "Refill your CO2 Fire Extinguisher at the Evacuation Center Relief Tent or press [Tab] Go-Bag for a quick canister swap!",
                        true
                    );
                }
                return false;
            }

            extinguisherPressure = Mathf.Max(0f, extinguisherPressure - extinguisherCostPerSpray);
            TriggerToolAction(HeldToolType.FireExtinguisher, 0.9f, 2.6f);
            return true;
        }

        public void RechargeBackupTools()
        {
            flashlightBattery = 100f;
            extinguisherPressure = 100f;
            lowBatteryWarned = false;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayPickup();
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "GO-BAG SPARE CELLS & CO2 LOADED",
                    "Swapped fresh AA batteries into your LED Flashlight (100%) and reloaded your CO2 Fire Extinguisher (100%)!",
                    false
                );
            }
        }

        public void TriggerToolAction(HeldToolType tool, float animDuration = 0.55f, float holdSeconds = 2.0f)
        {
            if (currentTool != tool)
            {
                currentTool = tool;
                equipBlend = 0f;
                ApplyActiveToolModel();
            }
            actionAnimDuration = Mathf.Max(0.15f, animDuration);
            actionAnimTimer = actionAnimDuration;
            autoReturnToFlashlightTimer = holdSeconds;
        }

        private void UpdateToolSelection()
        {
            if (autoReturnToFlashlightTimer > 0f)
            {
                autoReturnToFlashlightTimer -= Time.deltaTime;
                if (autoReturnToFlashlightTimer <= 0f)
                {
                    if (playerFlashlight != null && playerFlashlight.isOn)
                    {
                        SetTool(HeldToolType.Flashlight);
                    }
                    else
                    {
                        SetTool(HeldToolType.None);
                    }
                }
                return;
            }

            if (playerFlashlight != null && playerFlashlight.isOn && currentTool == HeldToolType.None)
            {
                SetTool(HeldToolType.Flashlight);
            }
            else if ((playerFlashlight == null || !playerFlashlight.isOn) && currentTool == HeldToolType.Flashlight)
            {
                SetTool(HeldToolType.None);
            }
        }

        private void SetTool(HeldToolType tool)
        {
            if (currentTool == tool) return;
            currentTool = tool;
            equipBlend = 0f;
            ApplyActiveToolModel();
        }

        private void ApplyActiveToolModel()
        {
            if (flashlightModel != null) flashlightModel.SetActive(currentTool == HeldToolType.Flashlight);
            if (extinguisherModel != null) extinguisherModel.SetActive(currentTool == HeldToolType.FireExtinguisher);
            if (crowbarModel != null) crowbarModel.SetActive(currentTool == HeldToolType.Crowbar);
            if (firstAidModel != null) firstAidModel.SetActive(currentTool == HeldToolType.FirstAidKit);
            if (walkieModel != null) walkieModel.SetActive(currentTool == HeldToolType.WalkieTalkie);
            if (whistleModel != null) whistleModel.SetActive(currentTool == HeldToolType.Whistle);
        }

        private void UpdateAnimationAndVisibility()
        {
            if (viewmodelRoot == null) return;

            bool shouldShow = currentTool != HeldToolType.None &&
                              (playerController == null || (!playerController.IsThirdPerson && !playerController.IsTakingCover));

            if (viewmodelRoot.gameObject.activeSelf != shouldShow)
            {
                viewmodelRoot.gameObject.SetActive(shouldShow);
            }
            if (!shouldShow) return;

            equipBlend = Mathf.MoveTowards(equipBlend, 1f, Time.deltaTime * 6.5f);
            float speed = playerController != null ? playerController.CurrentHorizontalSpeed : 0f;
            if (speed > 0.2f && (playerController == null || playerController.IsGrounded))
            {
                bobPhase += Time.deltaTime * (speed > 6.5f ? 11.5f : 7.2f);
            }
            else
            {
                bobPhase += Time.deltaTime * 1.4f;
            }

            float bobAmp = speed > 0.2f ? 0.012f : 0.0025f;
            Vector3 basePos = new Vector3(0.28f, -0.25f, 0.46f);
            Vector3 bobOffset = new Vector3(Mathf.Cos(bobPhase * 0.5f) * bobAmp, Mathf.Sin(bobPhase) * bobAmp, 0f);
            Vector3 raiseOffset = new Vector3(0f, (1f - equipBlend) * -0.22f, (1f - equipBlend) * -0.10f);

            Vector3 actionPos = Vector3.zero;
            Vector3 actionRot = Vector3.zero;

            if (actionAnimTimer > 0f)
            {
                actionAnimTimer = Mathf.Max(0f, actionAnimTimer - Time.deltaTime);
                float t = 1f - (actionAnimTimer / actionAnimDuration);
                float pulse = Mathf.Sin(t * Mathf.PI);

                switch (currentTool)
                {
                    case HeldToolType.Crowbar:
                        actionPos = new Vector3(-0.08f * pulse, 0.05f * pulse, 0.16f * pulse);
                        actionRot = new Vector3(48f * pulse, -22f * pulse, -18f * pulse);
                        break;
                    case HeldToolType.FireExtinguisher:
                        float jitter = Mathf.Sin(Time.time * 48f) * 0.008f;
                        actionPos = new Vector3(-0.04f, 0.04f + jitter, 0.06f * pulse);
                        actionRot = new Vector3(-8f * pulse, -10f, jitter * 180f);
                        break;
                    case HeldToolType.WalkieTalkie:
                        actionPos = new Vector3(-0.09f * pulse, 0.08f * pulse, -0.05f * pulse);
                        actionRot = new Vector3(-16f * pulse, -28f * pulse, 12f * pulse);
                        break;
                    case HeldToolType.FirstAidKit:
                        actionPos = new Vector3(-0.12f * pulse, 0.06f * pulse, 0.04f * pulse);
                        actionRot = new Vector3(14f * pulse, -18f * pulse, 0f);
                        break;
                    case HeldToolType.Whistle:
                        actionPos = new Vector3(-0.18f * pulse, 0.14f * pulse, -0.14f * pulse);
                        actionRot = new Vector3(-25f * pulse, -35f * pulse, 0f);
                        break;
                }
            }

            viewmodelRoot.localPosition = basePos + bobOffset + raiseOffset + actionPos;
            viewmodelRoot.localRotation = Quaternion.Euler(actionRot);

            // Live LED glow on Flashlight lens & Walkie-Talkie TX indicator
            if (flashlightLensRenderer != null && currentTool == HeldToolType.Flashlight)
            {
                bool lit = playerFlashlight != null && playerFlashlight.isOn;
                Color c = lit ? new Color(1f, 0.96f, 0.72f) : new Color(0.28f, 0.30f, 0.34f);
                flashlightLensRenderer.material.color = c;
                if (flashlightLensRenderer.material.HasProperty("_BaseColor"))
                    flashlightLensRenderer.material.SetColor("_BaseColor", c);
            }

            if (walkieLedRenderer != null && currentTool == HeldToolType.WalkieTalkie)
            {
                bool txBlink = Mathf.Sin(Time.time * 14f) > 0f;
                Color led = txBlink ? new Color(0.18f, 1f, 0.42f) : new Color(0.08f, 0.35f, 0.16f);
                walkieLedRenderer.material.color = led;
                if (walkieLedRenderer.material.HasProperty("_BaseColor"))
                    walkieLedRenderer.material.SetColor("_BaseColor", led);
            }
        }

        private void BuildToolModels()
        {
            GameObject rootObj = new GameObject("FP_HeldTools_Root");
            rootObj.transform.SetParent(cameraTransform, false);
            viewmodelRoot = rootObj.transform;

            Material matDarkMetal = MakeMat(new Color(0.14f, 0.16f, 0.20f), 0.75f, 0.55f);
            Material matSteel = MakeMat(new Color(0.46f, 0.50f, 0.55f), 0.85f, 0.65f);
            Material matSafetyYellow = MakeMat(new Color(0.96f, 0.78f, 0.12f), 0.15f, 0.45f);
            Material matFireRed = MakeMat(new Color(0.84f, 0.13f, 0.12f), 0.30f, 0.70f);
            Material matWhite = MakeMat(new Color(0.94f, 0.96f, 0.98f), 0.08f, 0.40f);
            Material matOrange = MakeMat(new Color(0.96f, 0.44f, 0.10f), 0.15f, 0.50f);
            Material matBlackRubber = MakeMat(new Color(0.09f, 0.10f, 0.12f), 0.05f, 0.25f);
            Material matLens = MakeMat(new Color(1f, 0.96f, 0.74f), 0.0f, 0.85f, true);
            Material matGreenLed = MakeMat(new Color(0.20f, 1f, 0.45f), 0.0f, 0.80f, true);
            runtimeMats = new[] { matDarkMetal, matSteel, matSafetyYellow, matFireRed, matWhite, matOrange, matBlackRubber, matLens, matGreenLed };

            // 1. Tactical Emergency LED Flashlight
            flashlightModel = new GameObject("Tool_Flashlight");
            flashlightModel.transform.SetParent(viewmodelRoot, false);
            MakePart(PrimitiveType.Cylinder, flashlightModel.transform, new Vector3(0f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.055f, 0.14f, 0.055f), matDarkMetal);
            MakePart(PrimitiveType.Cylinder, flashlightModel.transform, new Vector3(0f, 0f, 0.13f), new Vector3(90f, 0f, 0f), new Vector3(0.075f, 0.04f, 0.075f), matSafetyYellow);
            GameObject lens = MakePart(PrimitiveType.Cylinder, flashlightModel.transform, new Vector3(0f, 0f, 0.172f), new Vector3(90f, 0f, 0f), new Vector3(0.062f, 0.006f, 0.062f), matLens);
            flashlightLensRenderer = lens.GetComponent<Renderer>();
            MakePart(PrimitiveType.Cube, flashlightModel.transform, new Vector3(0f, 0.032f, 0.04f), Vector3.zero, new Vector3(0.018f, 0.012f, 0.032f), matOrange);

            // 2. Red CO2 Fire Extinguisher
            extinguisherModel = new GameObject("Tool_FireExtinguisher");
            extinguisherModel.transform.SetParent(viewmodelRoot, false);
            MakePart(PrimitiveType.Cylinder, extinguisherModel.transform, new Vector3(0f, -0.08f, 0.06f), new Vector3(8f, 0f, 0f), new Vector3(0.13f, 0.18f, 0.13f), matFireRed);
            MakePart(PrimitiveType.Cylinder, extinguisherModel.transform, new Vector3(0f, 0.10f, 0.08f), Vector3.zero, new Vector3(0.04f, 0.035f, 0.04f), matDarkMetal);
            MakePart(PrimitiveType.Cube, extinguisherModel.transform, new Vector3(0f, 0.13f, 0.03f), new Vector3(-14f, 0f, 0f), new Vector3(0.025f, 0.018f, 0.11f), matBlackRubber);
            MakePart(PrimitiveType.Cylinder, extinguisherModel.transform, new Vector3(-0.04f, 0.09f, 0.21f), new Vector3(86f, -12f, 0f), new Vector3(0.055f, 0.09f, 0.055f), matBlackRubber);
            MakePart(PrimitiveType.Cube, extinguisherModel.transform, new Vector3(0f, -0.05f, 0.125f), Vector3.zero, new Vector3(0.085f, 0.09f, 0.008f), matWhite);

            // 3. Forged Steel Rescue Crowbar
            crowbarModel = new GameObject("Tool_Crowbar");
            crowbarModel.transform.SetParent(viewmodelRoot, false);
            MakePart(PrimitiveType.Cube, crowbarModel.transform, new Vector3(0f, 0.04f, 0.08f), new Vector3(58f, 0f, 8f), new Vector3(0.026f, 0.42f, 0.018f), matSteel);
            MakePart(PrimitiveType.Cube, crowbarModel.transform, new Vector3(0f, -0.06f, -0.05f), new Vector3(58f, 0f, 8f), new Vector3(0.034f, 0.14f, 0.026f), matOrange);
            MakePart(PrimitiveType.Cube, crowbarModel.transform, new Vector3(-0.02f, 0.16f, 0.25f), new Vector3(115f, 0f, 8f), new Vector3(0.038f, 0.09f, 0.016f), matFireRed);

            // 4. First-Aid Medical Kit
            firstAidModel = new GameObject("Tool_FirstAidKit");
            firstAidModel.transform.SetParent(viewmodelRoot, false);
            MakePart(PrimitiveType.Cube, firstAidModel.transform, new Vector3(-0.04f, -0.02f, 0.06f), new Vector3(12f, -24f, 0f), new Vector3(0.22f, 0.16f, 0.08f), matWhite);
            MakePart(PrimitiveType.Cube, firstAidModel.transform, new Vector3(-0.04f, -0.02f, 0.018f), new Vector3(12f, -24f, 0f), new Vector3(0.085f, 0.028f, 0.01f), matFireRed);
            MakePart(PrimitiveType.Cube, firstAidModel.transform, new Vector3(-0.04f, -0.02f, 0.018f), new Vector3(12f, -24f, 0f), new Vector3(0.028f, 0.085f, 0.01f), matFireRed);
            MakePart(PrimitiveType.Cube, firstAidModel.transform, new Vector3(-0.04f, 0.075f, 0.06f), new Vector3(12f, -24f, 0f), new Vector3(0.09f, 0.022f, 0.022f), matFireRed);

            // 5. NDRRMC Tactical Walkie-Talkie Radio
            walkieModel = new GameObject("Tool_WalkieTalkie");
            walkieModel.transform.SetParent(viewmodelRoot, false);
            MakePart(PrimitiveType.Cube, walkieModel.transform, new Vector3(0f, 0f, 0.02f), new Vector3(6f, -18f, 0f), new Vector3(0.075f, 0.17f, 0.042f), matBlackRubber);
            MakePart(PrimitiveType.Cube, walkieModel.transform, new Vector3(-0.005f, 0.032f, -0.002f), new Vector3(6f, -18f, 0f), new Vector3(0.056f, 0.042f, 0.006f), matSafetyYellow);
            MakePart(PrimitiveType.Cylinder, walkieModel.transform, new Vector3(0.022f, 0.145f, 0.022f), Vector3.zero, new Vector3(0.011f, 0.09f, 0.011f), matDarkMetal);
            GameObject led = MakePart(PrimitiveType.Sphere, walkieModel.transform, new Vector3(-0.022f, 0.072f, -0.002f), Vector3.zero, Vector3.one * 0.014f, matGreenLed);
            walkieLedRenderer = led.GetComponent<Renderer>();

            // 6. Safety Rescue Whistle
            whistleModel = new GameObject("Tool_Whistle");
            whistleModel.transform.SetParent(viewmodelRoot, false);
            MakePart(PrimitiveType.Cylinder, whistleModel.transform, new Vector3(0f, 0f, 0.02f), new Vector3(0f, 0f, 90f), new Vector3(0.042f, 0.026f, 0.042f), matOrange);
            MakePart(PrimitiveType.Cube, whistleModel.transform, new Vector3(0f, 0.005f, -0.025f), Vector3.zero, new Vector3(0.028f, 0.018f, 0.055f), matSafetyYellow);

            ApplyActiveToolModel();
            viewmodelRoot.gameObject.SetActive(false);
        }

        private GameObject MakePart(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            Collider col = g.GetComponent<Collider>();
            if (col != null) Destroy(col);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localEulerAngles = localEuler;
            g.transform.localScale = localScale;
            Renderer r = g.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return g;
        }

        private Material MakeMat(Color color, float metallic, float smoothness, bool unlit = false)
        {
            Shader s = unlit
                ? Shader.Find("Universal Render Pipeline/Unlit")
                : Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            Material m = new Material(s);
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (!unlit)
            {
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            }
            return m;
        }
    }
}
