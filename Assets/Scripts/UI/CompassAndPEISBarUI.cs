using UnityEngine;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Top-Center Tactical HUD Bar featuring:
    /// 1. Live 3D Heading Compass (N/NE/E/SE/S/SW/W/NW) with directional target distance callouts
    ///    for SAFE ZONE, NEAREST SURVIVOR [SOS], ACTIVE FIRE, or COVER TABLE!
    /// 2. Live PHIVOLCS Earthquake Intensity Scale (PEIS I - X) Banner during shaking & aftershocks!
    /// 3. Hero Decision Streak Multiplier Badge & Active Squad Command [G] indicator!
    /// </summary>
    public class CompassAndPEISBarUI : MonoBehaviour
    {
        public static CompassAndPEISBarUI Instance { get; private set; }

        private GameObject hudRoot;
        private Text compassHeadingText;
        private Text targetReadoutText;
        private Image peisBg;
        private Text peisBannerText;
        private GameObject streakPill;
        private Text streakText;
        private Text squadBadgeText;

        private Transform playerTransform;
        private float refreshTimer;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
            BuildUI();
        }

        private void Update()
        {
            // Hide cleanly during Quiz, Victory, Game Over, Pause, and News Broadcast Intro!
            bool modalOpen =
                (EndScreenUI.Instance != null &&
                 ((EndScreenUI.Instance.victoryPanel != null && EndScreenUI.Instance.victoryPanel.activeInHierarchy) ||
                  (EndScreenUI.Instance.gameOverPanel != null && EndScreenUI.Instance.gameOverPanel.activeInHierarchy))) ||
                (DRRMQuizUI.Instance != null && DRRMQuizUI.Instance.quizPanel != null && DRRMQuizUI.Instance.quizPanel.activeInHierarchy) ||
                (PauseMenuUI.Instance != null && PauseMenuUI.Instance.pausePanel != null && PauseMenuUI.Instance.pausePanel.activeInHierarchy);

            bool showGameplayHud = !modalOpen && (GameManager.Instance == null || GameManager.Instance.IsGameplayActive);
            if (hudRoot != null && hudRoot.activeSelf != showGameplayHud)
            {
                hudRoot.SetActive(showGameplayHud);
            }
            if (!showGameplayHud) return;

            if (playerTransform == null)
            {
                PlayerController pc = FindFirstObjectByType<PlayerController>();
                if (pc != null) playerTransform = pc.transform;
                return;
            }

            UpdateCompass();
            UpdatePEISAndStreak();
        }

        private void UpdateCompass()
        {
            if (compassHeadingText == null) return;

            float yaw = playerTransform.eulerAngles.y;
            string cardinal = YawToCardinal(yaw);
            int deg = Mathf.RoundToInt(yaw) % 360;
            compassHeadingText.text = $"◄   {cardinal}  {deg:000}°   ►";

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = 0.20f;

            if (targetReadoutText == null) return;

            Vector3 p = playerTransform.position;
            string safeStr = "SAFE: --";
            SafeZoneTrigger safe = FindFirstObjectByType<SafeZoneTrigger>();
            if (safe != null)
            {
                float d = Vector3.Distance(p, safe.transform.position);
                string dir = DirectionArrow(playerTransform, safe.transform.position);
                safeStr = safe.IsPlayerInside ? "SAFE ZONE: INSIDE" : $"SAFE {dir} {Mathf.RoundToInt(d)}m";
            }

            string sosStr = "";
            RescueNPC[] npcs = FindObjectsByType<RescueNPC>(FindObjectsSortMode.None);
            float bestNpc = float.MaxValue;
            RescueNPC nearestNpc = null;
            for (int i = 0; i < npcs.Length; i++)
            {
                if (npcs[i] != null && npcs[i].State == NPCState.Waiting)
                {
                    float d = Vector3.Distance(p, npcs[i].transform.position);
                    if (d < bestNpc) { bestNpc = d; nearestNpc = npcs[i]; }
                }
            }
            if (nearestNpc != null)
            {
                string dir = DirectionArrow(playerTransform, nearestNpc.transform.position);
                sosStr = $"  |  SOS {dir} {Mathf.RoundToInt(bestNpc)}m";
            }

            string fireStr = "";
            PostQuakeFireHazard[] fires = FindObjectsByType<PostQuakeFireHazard>(FindObjectsSortMode.None);
            float bestFire = float.MaxValue;
            PostQuakeFireHazard nearestFire = null;
            for (int i = 0; i < fires.Length; i++)
            {
                if (fires[i] != null && fires[i].IsActiveFire)
                {
                    float d = Vector3.Distance(p, fires[i].transform.position);
                    if (d < bestFire) { bestFire = d; nearestFire = fires[i]; }
                }
            }
            if (nearestFire != null)
            {
                string dir = DirectionArrow(playerTransform, nearestFire.transform.position);
                fireStr = $"  |  FIRE {dir} {Mathf.RoundToInt(bestFire)}m";
            }

            targetReadoutText.text = safeStr + sosStr + fireStr;
        }

        private void UpdatePEISAndStreak()
        {
            if (peisBannerText != null && peisBg != null)
            {
                bool quake = EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsEarthquakeActive;
                bool aftershock = EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsAftershockActive;

                if (quake || aftershock)
                {
                    float intensity = EarthquakeSimulator.Instance.CurrentIntensity;
                    float mag = EarthquakeSimulator.Instance.CurrentPeakMagnitude;
                    string peis = GetPEISLabel(mag, intensity);
                    float flash = 0.65f + 0.35f * Mathf.Sin(Time.time * 10f);
                    peisBg.color = quake
                        ? new Color(0.76f * flash, 0.12f, 0.12f, 0.92f)
                        : new Color(0.84f * flash, 0.42f, 0.08f, 0.92f);
                    peisBannerText.text = $"PHIVOLCS {peis}  (M {mag:0.0}) — DROP, COVER & HOLD!";
                    peisBannerText.color = Color.white;
                }
                else
                {
                    peisBg.color = new Color(0.06f, 0.14f, 0.24f, 0.78f);
                    peisBannerText.text = "PHIVOLCS PEIS I — MONITORING  •  [TAB] GO-BAG  •  [N] PATH GUIDE";
                    peisBannerText.color = new Color(0.76f, 0.92f, 1f);
                }
            }

            if (streakPill != null && streakText != null && ScoreManager.Instance != null)
            {
                int streak = ScoreManager.Instance.CurrentHeroStreak;
                bool showStreak = streak >= 2;
                streakPill.SetActive(showStreak);
                if (showStreak)
                {
                    float mult = ScoreManager.Instance.StreakMultiplier;
                    streakText.text = $"HERO STREAK x{streak}  ({mult:0.00}x PTS!)";
                }
            }

            if (squadBadgeText != null && SquadCommandSystem.Instance != null)
            {
                squadBadgeText.text = SquadCommandSystem.Instance.ShortLabel;
            }
        }

        private string GetPEISLabel(float mag, float liveIntensity)
        {
            float effective = mag * Mathf.Lerp(0.72f, 1.0f, Mathf.Clamp01(liveIntensity));
            if (effective >= 7.0f) return "PEIS VIII — VERY DESTRUCTIVE";
            if (effective >= 6.2f) return "PEIS VII — DESTRUCTIVE";
            if (effective >= 5.5f) return "PEIS VI — VERY STRONG";
            if (effective >= 4.8f) return "PEIS V — STRONG";
            return "PEIS IV — MODERATELY STRONG";
        }

        private string YawToCardinal(float yaw)
        {
            string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            int idx = Mathf.RoundToInt(yaw / 45f) % 8;
            return dirs[(idx + 8) % 8];
        }

        private string DirectionArrow(Transform from, Vector3 target)
        {
            Vector3 to = target - from.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return "•";
            float angle = Vector3.SignedAngle(from.forward, to.normalized, Vector3.up);
            if (Mathf.Abs(angle) <= 28f) return "▲";
            if (Mathf.Abs(angle) >= 152f) return "▼";
            return angle > 0f ? "►" : "◄";
        }

        private void BuildUI()
        {
            GameObject canvasObj = GameObject.Find("Gameplay_UI_Canvas");
            Canvas canvas = canvasObj != null ? canvasObj.GetComponent<Canvas>() : FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            Font boldFont = Resources.Load<Font>("Fonts/UI_SegoeBold");
            Font font = boldFont != null ? boldFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            FontStyle crispStyle = boldFont != null ? FontStyle.Normal : FontStyle.Bold;

            // Top-center container neatly tucked directly BELOW SideObjectivesPanel (generous width 0.372..0.822 & height for razor-sharp letters!)
            GameObject root = new GameObject("Tactical_Compass_PEIS_Bar");
            root.transform.SetParent(canvas.transform, false);
            root.transform.SetSiblingIndex(2); // Always render behind Quiz, Victory, Game Over & Pause modals!
            hudRoot = root;
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.372f, 0.724f);
            rt.anchorMax = new Vector2(0.822f, 0.846f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Row 1: Compass + Bearing targets strip (top 32%)
            GameObject compPanel = new GameObject("CompassStrip");
            compPanel.transform.SetParent(root.transform, false);
            RectTransform cRt = compPanel.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 0.68f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;
            Image cBg = compPanel.AddComponent<Image>();
            cBg.color = new Color(0.04f, 0.08f, 0.15f, 0.95f);

            GameObject headObj = new GameObject("HeadingText");
            headObj.transform.SetParent(compPanel.transform, false);
            RectTransform hRt = headObj.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.01f, 0.04f);
            hRt.anchorMax = new Vector2(0.30f, 0.96f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;
            compassHeadingText = headObj.AddComponent<Text>();
            compassHeadingText.font = font;
            compassHeadingText.fontSize = 18;
            compassHeadingText.fontStyle = crispStyle;
            compassHeadingText.alignment = TextAnchor.MiddleCenter;
            compassHeadingText.color = Color.white;
            compassHeadingText.resizeTextForBestFit = true;
            compassHeadingText.resizeTextMinSize = 13;
            compassHeadingText.resizeTextMaxSize = 18;
            AddCrispShadow(headObj);

            GameObject tgtObj = new GameObject("TargetReadout");
            tgtObj.transform.SetParent(compPanel.transform, false);
            RectTransform tRt = tgtObj.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.30f, 0.04f);
            tRt.anchorMax = new Vector2(0.99f, 0.96f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            targetReadoutText = tgtObj.AddComponent<Text>();
            targetReadoutText.font = font;
            targetReadoutText.fontSize = 18;
            targetReadoutText.fontStyle = crispStyle;
            targetReadoutText.alignment = TextAnchor.MiddleCenter;
            targetReadoutText.color = new Color(0.45f, 1f, 0.72f);
            targetReadoutText.resizeTextForBestFit = true;
            targetReadoutText.resizeTextMinSize = 13;
            targetReadoutText.resizeTextMaxSize = 18;
            AddCrispShadow(tgtObj);

            // Row 2: Live PHIVOLCS PEIS Intensity strip (middle 31%)
            GameObject peisObj = new GameObject("PEISStrip");
            peisObj.transform.SetParent(root.transform, false);
            RectTransform pRt = peisObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 0.34f);
            pRt.anchorMax = new Vector2(1f, 0.65f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            peisBg = peisObj.AddComponent<Image>();
            peisBg.color = new Color(0.05f, 0.12f, 0.22f, 0.95f);

            GameObject peisTxtObj = new GameObject("PEISText");
            peisTxtObj.transform.SetParent(peisObj.transform, false);
            RectTransform ptRt = peisTxtObj.AddComponent<RectTransform>();
            ptRt.anchorMin = new Vector2(0.01f, 0.04f);
            ptRt.anchorMax = new Vector2(0.99f, 0.96f);
            ptRt.offsetMin = Vector2.zero;
            ptRt.offsetMax = Vector2.zero;
            peisBannerText = peisTxtObj.AddComponent<Text>();
            peisBannerText.font = font;
            peisBannerText.fontSize = 17;
            peisBannerText.fontStyle = crispStyle;
            peisBannerText.alignment = TextAnchor.MiddleCenter;
            peisBannerText.color = Color.white;
            peisBannerText.resizeTextForBestFit = true;
            peisBannerText.resizeTextMinSize = 13;
            peisBannerText.resizeTextMaxSize = 17;
            AddCrispShadow(peisTxtObj);

            // Row 3: Squad Command + Hero Streak row (bottom 31%)
            GameObject squadObj = new GameObject("SquadBadge");
            squadObj.transform.SetParent(root.transform, false);
            RectTransform sRt = squadObj.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(0.56f, 0.31f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            Image sBg = squadObj.AddComponent<Image>();
            sBg.color = new Color(0.06f, 0.15f, 0.27f, 0.95f);

            GameObject sTxtObj = new GameObject("SquadText");
            sTxtObj.transform.SetParent(squadObj.transform, false);
            RectTransform stRt = sTxtObj.AddComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.02f, 0.04f);
            stRt.anchorMax = new Vector2(0.98f, 0.96f);
            stRt.offsetMin = Vector2.zero;
            stRt.offsetMax = Vector2.zero;
            squadBadgeText = sTxtObj.AddComponent<Text>();
            squadBadgeText.font = font;
            squadBadgeText.fontSize = 17;
            squadBadgeText.fontStyle = crispStyle;
            squadBadgeText.alignment = TextAnchor.MiddleCenter;
            squadBadgeText.color = new Color(1f, 0.92f, 0.42f);
            squadBadgeText.text = "SQUAD [G]: FOLLOW ME";
            squadBadgeText.resizeTextForBestFit = true;
            squadBadgeText.resizeTextMinSize = 13;
            squadBadgeText.resizeTextMaxSize = 17;
            AddCrispShadow(sTxtObj);

            streakPill = new GameObject("HeroStreakPill");
            streakPill.transform.SetParent(root.transform, false);
            RectTransform kRt = streakPill.AddComponent<RectTransform>();
            kRt.anchorMin = new Vector2(0.58f, 0f);
            kRt.anchorMax = new Vector2(1f, 0.31f);
            kRt.offsetMin = Vector2.zero;
            kRt.offsetMax = Vector2.zero;
            Image kBg = streakPill.AddComponent<Image>();
            kBg.color = new Color(0.86f, 0.44f, 0.08f, 0.97f);

            GameObject kTxtObj = new GameObject("StreakText");
            kTxtObj.transform.SetParent(streakPill.transform, false);
            RectTransform ktRt = kTxtObj.AddComponent<RectTransform>();
            ktRt.anchorMin = new Vector2(0.02f, 0.04f);
            ktRt.anchorMax = new Vector2(0.98f, 0.96f);
            ktRt.offsetMin = Vector2.zero;
            ktRt.offsetMax = Vector2.zero;
            streakText = kTxtObj.AddComponent<Text>();
            streakText.font = font;
            streakText.fontSize = 17;
            streakText.fontStyle = crispStyle;
            streakText.alignment = TextAnchor.MiddleCenter;
            streakText.color = Color.white;
            streakText.resizeTextForBestFit = true;
            streakText.resizeTextMinSize = 13;
            streakText.resizeTextMaxSize = 17;
            AddCrispShadow(kTxtObj);
            streakPill.SetActive(false);
        }

        private static void AddCrispShadow(GameObject obj)
        {
            Shadow sh = obj.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.78f);
            sh.effectDistance = new Vector2(1.0f, -1.0f);
        }
    }
}
