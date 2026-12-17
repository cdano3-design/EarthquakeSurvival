using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Orchestrates the full 6-Mission Expanded Barangay DRRM Campaign:
    /// M1 Preparedness -> M2 Earthquake Alert -> M3 Safe Evacuation (+ Aftershock #1)
    /// -> M4 Community Rescue (10 Residents) -> M5 Relief Logistics (3 Crates + Strong Aftershock #2)
    /// -> M6 Barangay Hazard Inspection (3 Sites) -> 5-Question DRRM Certification Quiz & Victory!
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        [Header("Location / Level Configuration")]
        public string locationDisplayName = "LEVEL 1: HOUSE & BARANGAY";
        public string startAreaLabel = "your home";
        public string coverSpotLabel = "sturdy dining table";
        public string evacuationHint = "Shut off Kitchen Gas/Breaker (bonus), exit via the Emergency Exit Door (NO elevator!), survive the aftershock, and reach the Evacuation Center.";
        public string rescueDistrictHint = "School, Market, Basketball Court, Clinic & Barangay Hall";
        public string reliefSitesHint = "Health Clinic, Barangay Hall & Fire Station";
        public string hazardSitesHint = "Damaged Apartment Block, Cracked Market Arch & Sparking Utility Pole";
        public bool hasIndoorStart = true;
        public Bounds indoorBounds = new Bounds(new Vector3(0f, 2f, 0f), new Vector3(15f, 8f, 13f));
        public Vector3 aftershockTriggerPoint = new Vector3(14f, 0f, -14f);
        public float aftershockTriggerRadius = 16f;
        public bool triggerTsunamiOnQuakeEnd = false;

        [Header("Scene References")]
        public Transform playerTransform;
        public CoverTable coverTable;
        public ExitDoor exitDoor;
        public SafeZoneTrigger safeZone;
        public ObjectiveBeacon skyBeacon;
        public List<EmergencySupplyItem> supplyItems = new List<EmergencySupplyItem>();
        public List<RescueNPC> rescueNPCs = new List<RescueNPC>();
        public List<ReliefSupplyCrate> reliefCrates = new List<ReliefSupplyCrate>();
        public List<HazardWarningPoint> hazardPoints = new List<HazardWarningPoint>();

        private MissionPhase currentMission = MissionPhase.Mission1_Preparedness;
        private int collectedSupplies;
        private int rescuedNPCs;
        private int collectedReliefCrates;
        private int markedHazards;
        private int completedMissionCount;
        private bool transitioningMission;
        private bool aftershock1Triggered;
        private bool aftershock2Triggered;

        public MissionPhase CurrentMission => currentMission;
        public int CompletedMissionCount => completedMissionCount;
        public bool AreAllNPCsRescued => rescueNPCs.Count > 0 && rescuedNPCs >= rescueNPCs.Count;
        public int RemainingNPCCount => Mathf.Max(0, rescueNPCs.Count - rescuedNPCs);
        public bool ReadyForFinalQuiz => currentMission == MissionPhase.Mission6_HazardInspection && markedHazards >= hazardPoints.Count;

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
            if (playerTransform == null)
            {
                PlayerController pc = FindFirstObjectByType<PlayerController>();
                if (pc != null) playerTransform = pc.transform;
            }

            if (coverTable == null) coverTable = FindFirstObjectByType<CoverTable>();
            if (exitDoor == null) exitDoor = FindFirstObjectByType<ExitDoor>();
            if (safeZone == null) safeZone = FindFirstObjectByType<SafeZoneTrigger>();
            if (skyBeacon == null) skyBeacon = FindFirstObjectByType<ObjectiveBeacon>();

            if (supplyItems.Count == 0) supplyItems.AddRange(FindObjectsByType<EmergencySupplyItem>(FindObjectsSortMode.None));
            if (rescueNPCs.Count == 0) rescueNPCs.AddRange(FindObjectsByType<RescueNPC>(FindObjectsSortMode.None));
            if (reliefCrates.Count == 0) reliefCrates.AddRange(FindObjectsByType<ReliefSupplyCrate>(FindObjectsSortMode.None));
            if (hazardPoints.Count == 0) hazardPoints.AddRange(FindObjectsByType<HazardWarningPoint>(FindObjectsSortMode.None));

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.totalSupplies = Mathf.Max(1, supplyItems.Count);
                ScoreManager.Instance.totalNPCs = Mathf.Max(1, rescueNPCs.Count);
                ScoreManager.Instance.totalReliefCrates = Mathf.Max(1, reliefCrates.Count);
                ScoreManager.Instance.totalHazards = Mathf.Max(1, hazardPoints.Count);
            }

            StartMission1();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            CheckOutdoorAftershockTrigger();
            UpdateObjectiveWaypoint();
        }

        private void CheckOutdoorAftershockTrigger()
        {
            if (aftershock1Triggered) return;
            if (currentMission != MissionPhase.Mission3_Evacuation) return;
            if (playerTransform == null) return;

            Vector2 pFlat = new Vector2(playerTransform.position.x, playerTransform.position.z);
            Vector2 tFlat = new Vector2(aftershockTriggerPoint.x, aftershockTriggerPoint.z);
            if (Vector2.Distance(pFlat, tFlat) <= aftershockTriggerRadius)
            {
                aftershock1Triggered = true;
                if (EarthquakeSimulator.Instance != null)
                {
                    EarthquakeSimulator.Instance.TriggerAftershock(false);
                }
            }
        }

        private void StartMission1()
        {
            currentMission = MissionPhase.Mission1_Preparedness;
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.SetLocationBadge($"{locationDisplayName}  [{DifficultyManager.ShortTag}]");
            }
            RefreshMissionHUD();

            if (HUDManager.Instance != null)
            {
                LocationInfo loc = LevelManager.GetBySceneName(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                HUDManager.Instance.ShowMissionBanner($"MISSION 1 OF 6: {locationDisplayName}", $"Gather all {supplyItems.Count} Emergency Go-Bag supplies in {startAreaLabel}!");
                HUDManager.Instance.ShowSafetyTip(
                    $"{locationDisplayName} — HAZARDS & SAFE SPOTS",
                    $"{loc.safeSpotsSummary}\n{loc.hazardsSummary}",
                    false
                );
            }
        }

        public void OnSupplyCollected(EmergencySupplyItem item)
        {
            collectedSupplies++;
            RefreshMissionHUD();

            if (currentMission == MissionPhase.Mission1_Preparedness &&
                collectedSupplies >= supplyItems.Count && !transitioningMission)
            {
                completedMissionCount = 1;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayMissionComplete();
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.AddScore(150, "Mission 1 Complete: Emergency Kit Ready!");
                }
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowMissionBanner("MISSION 1 COMPLETE!", "Emergency Go-Bag ready — stay alert for seismic activity!");
                }
                StartCoroutine(TransitionToMission2());
            }
        }

        private IEnumerator TransitionToMission2()
        {
            transitioningMission = true;
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.UpdateMissionDisplay(
                    "MISSION 1 COMPLETE!",
                    "Emergency kit assembled! Stay calm and watch for seismic activity...",
                    "Mission Progress: 1 / 6 Complete",
                    1f / 6f
                );
            }

            yield return new WaitForSeconds(2.6f);

            transitioningMission = false;
            currentMission = MissionPhase.Mission2_EarthquakeAlert;
            RefreshMissionHUD();

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowMissionBanner("MISSION 2 OF 6: EARTHQUAKE ALERT!", "DROP, COVER, AND HOLD ON under the sturdy dining table!");
            }

            if (EarthquakeSimulator.Instance != null)
            {
                EarthquakeSimulator.Instance.StartEarthquake();
            }
        }

        public void OnPlayerTookCover()
        {
            if (currentMission == MissionPhase.Mission2_EarthquakeAlert) RefreshMissionHUD();
        }

        public void OnEarthquakeEnded(bool succeededCover)
        {
            if (currentMission != MissionPhase.Mission2_EarthquakeAlert) return;

            completedMissionCount = 2;

            if (succeededCover)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayMissionComplete();
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.AddScore(250, "Mission 2 Complete: DROP, COVER, AND HOLD ON!");
                    ScoreManager.Instance.RecordDropCoverHoldSuccess();
                }
                if (HUDManager.Instance != null)
                {
                    string m2Banner = triggerTsunamiOnQuakeEnd
                        ? "TSUNAMI WARNING! Sprint UPHILL to the Highland Safe Zone!"
                        : "Mission 3: Evacuate safely to the designated Safe Zone!";
                    HUDManager.Instance.ShowMissionBanner("MISSION 2 COMPLETE!", m2Banner);
                    HUDManager.Instance.ShowSafetyTip(
                        triggerTsunamiOnQuakeEnd ? "TSUNAMI ALERT — RUN TO HIGH GROUND!" : "AFTER SHAKING STOPS: EVACUATE SAFELY",
                        evacuationHint,
                        triggerTsunamiOnQuakeEnd
                    );
                }
            }
            else if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowMissionBanner(
                    triggerTsunamiOnQuakeEnd ? "TSUNAMI EVACUATION — MOVE UPHILL!" : "MISSION 3 OF 6: SAFE EVACUATION",
                    evacuationHint
                );
            }

            if (triggerTsunamiOnQuakeEnd && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayVoiceTsunamiWarning();
            }

            currentMission = MissionPhase.Mission3_Evacuation;
            RefreshMissionHUD();
        }

        public void OnPlayerInsideSafeZone()
        {
            if (currentMission == MissionPhase.Mission3_Evacuation)
            {
                completedMissionCount = 3;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayMissionComplete();
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.AddScore(250, "Mission 3 Complete: Safe Evacuation!");
                    ScoreManager.Instance.RecordSafeEvacuation();
                    ScoreManager.Instance.AwardEvacuationDecisionBonuses();
                }

                currentMission = MissionPhase.Mission4_RescueCommunity;
                RefreshMissionHUD();

                if (rescuedNPCs >= rescueNPCs.Count)
                {
                    AdvanceToMission5();
                    return;
                }

                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowMissionBanner($"MISSION 4 OF 6: {locationDisplayName} RESCUE!", $"Rescue all {rescueNPCs.Count} people! Press [M] to zoom Minimap!");
                    HUDManager.Instance.ShowSafetyTip(
                        "MISSION 4: COMMUNITY RESCUE",
                        $"Explore ({rescueDistrictHint}) to guide & carry all {rescueNPCs.Count} people safely here! Use [Q] Whistle & [M] Minimap Zoom!",
                        false
                    );
                }
            }
            else if (currentMission == MissionPhase.Mission4_RescueCommunity && rescuedNPCs >= rescueNPCs.Count)
            {
                AdvanceToMission5();
            }
            else if (currentMission == MissionPhase.Mission5_ReliefLogistics && collectedReliefCrates >= reliefCrates.Count)
            {
                AdvanceToMission6();
            }
            else if (currentMission == MissionPhase.Mission6_HazardInspection && markedHazards >= hazardPoints.Count)
            {
                CompleteAllMissions();
            }
        }

        public void OnNPCFollowing(RescueNPC npc) => RefreshMissionHUD();

        public void OnNPCRescued(RescueNPC npc)
        {
            rescuedNPCs++;
            RefreshMissionHUD();

            if (currentMission == MissionPhase.Mission4_RescueCommunity && rescuedNPCs >= rescueNPCs.Count)
            {
                if (safeZone != null && safeZone.IsPlayerInside)
                {
                    AdvanceToMission5();
                }
                else if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "ALL 10 RESIDENTS RESCUED!",
                        "Step inside the Evacuation Safe Zone to begin Mission 5: Emergency Relief Logistics!",
                        false
                    );
                }
            }
        }

        private void AdvanceToMission5()
        {
            if (currentMission >= MissionPhase.Mission5_ReliefLogistics) return;
            completedMissionCount = 4;
            currentMission = MissionPhase.Mission5_ReliefLogistics;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMissionComplete();
                AudioManager.Instance.PlayVoiceMission5Relief();
            }
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(300, "Mission 4 Complete: All Community Residents Safe!");
            }

            RefreshMissionHUD();
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowMissionBanner("MISSION 5 OF 6: EMERGENCY RELIEF LOGISTICS!", $"Collect {reliefCrates.Count} Relief Supply Crates ({reliefSitesHint}) & deliver here!");
                HUDManager.Instance.ShowSafetyTip(
                    "MISSION 5: RELIEF SUPPLY DELIVERY",
                    $"Evacuees need medicine, food & blankets! Collect all {reliefCrates.Count} glowing Relief Crates from {reliefSitesHint}, then bring them back to the Safe Zone!",
                    false
                );
            }
        }

        public void OnReliefCrateCollected(ReliefSupplyCrate crate)
        {
            collectedReliefCrates++;
            if (ScoreManager.Instance != null) ScoreManager.Instance.RecordReliefCrateCollected();
            RefreshMissionHUD();

            // Trigger Strong Aftershock #2 (M 6.0!) right after collecting the 2nd Relief Crate!
            if (collectedReliefCrates == 2 && !aftershock2Triggered)
            {
                aftershock2Triggered = true;
                StartCoroutine(TriggerSecondAftershockDelayed());
            }

            if (collectedReliefCrates >= reliefCrates.Count && HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "ALL 3 RELIEF CRATES COLLECTED!",
                    "Return to the Evacuation Center Safe Zone now to deliver the emergency supplies!",
                    false
                );
            }
        }

        private IEnumerator TriggerSecondAftershockDelayed()
        {
            yield return new WaitForSeconds(1.6f);
            if (EarthquakeSimulator.Instance != null && GameManager.Instance != null && GameManager.Instance.IsGameplayActive)
            {
                EarthquakeSimulator.Instance.TriggerAftershock(true);
            }
        }

        private void AdvanceToMission6()
        {
            if (currentMission >= MissionPhase.Mission6_HazardInspection) return;
            completedMissionCount = 5;
            currentMission = MissionPhase.Mission6_HazardInspection;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMissionComplete();
                AudioManager.Instance.PlayVoiceMission6Hazards();
            }
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(300, "Mission 5 Complete: Relief Supplies Delivered!");
            }

            RefreshMissionHUD();
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowMissionBanner("MISSION 6 OF 6: POST-QUAKE HAZARD INSPECTION!", $"Mark {hazardPoints.Count} major damaged hazard sites with DRRM Warning Cones!");
                HUDManager.Instance.ShowSafetyTip(
                    "FINAL MISSION: POST-QUAKE HAZARD PATROL",
                    $"Inspect {hazardSitesHint} — press [E] at each perimeter ring to place a DRRM Warning Cone, then report back to the Safe Zone!",
                    false
                );
            }
        }

        public void OnHazardMarked(HazardWarningPoint point)
        {
            markedHazards++;
            if (ScoreManager.Instance != null) ScoreManager.Instance.RecordHazardMarked();
            RefreshMissionHUD();

            if (markedHazards >= hazardPoints.Count && HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "ALL 3 BARANGAY HAZARDS SECURED!",
                    "Outstanding patrol! Return to the Evacuation Center Safe Zone to complete the DRRM Officer's 5-Question Certification Exam!",
                    false
                );
            }
        }

        private void CompleteAllMissions()
        {
            if (currentMission == MissionPhase.AllCompleted) return;
            currentMission = MissionPhase.AllCompleted;
            completedMissionCount = 6;

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(350, "Mission 6 Complete: Barangay Fully Secured!");
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayVoiceAllClear();
            }
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowMissionBanner("ALL 6 MISSIONS COMPLETE!", "Final Step: Complete the DRRM Officer's 5-Question Certification Exam!");
            }

            RefreshMissionHUD();
            StartCoroutine(LaunchQuizDelayed());
        }

        private IEnumerator LaunchQuizDelayed()
        {
            yield return new WaitForSeconds(1.5f);
            if (GameManager.Instance != null) GameManager.Instance.StartDRRMQuiz();
        }

        private void RefreshMissionHUD()
        {
            if (HUDManager.Instance == null) return;

            switch (currentMission)
            {
                case MissionPhase.Mission1_Preparedness:
                    HUDManager.Instance.UpdateMissionDisplay(
                        "MISSION 1: EARTHQUAKE PREPAREDNESS",
                        $"Explore {startAreaLabel} and gather emergency supplies ({collectedSupplies}/{supplyItems.Count}).\nCollect First-Aid [H], Flashlight [F], Water [1], and Emergency Go-Bag [Q].",
                        $"Supplies: {collectedSupplies}/{supplyItems.Count}  |  Mission 1 of 6",
                        (collectedSupplies / (float)Mathf.Max(1, supplyItems.Count)) * (1f / 6f)
                    );
                    break;

                case MissionPhase.Mission2_EarthquakeAlert:
                    bool covered = (coverTable != null && coverTable.IsPlayerUnderCover) ||
                                   (EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsPlayerUnderAnyCoverSpot());
                    HUDManager.Instance.UpdateMissionDisplay(
                        "MISSION 2: EARTHQUAKE ALERT",
                        covered
                            ? $"PROTECTED! Hold on under the {coverSpotLabel} until shaking stops. Press [F] for Flashlight during blackout!"
                            : $"EARTHQUAKE! Move to the {coverSpotLabel} and press [E] (or [C]) to DROP, COVER, AND HOLD ON!",
                        covered ? "Status: TAKING COVER  |  Mission 2 of 6" : "Status: SEEK COVER NOW!  |  Mission 2 of 6",
                        (1f / 6f) + (covered ? 0.14f : 0.06f)
                    );
                    break;

                case MissionPhase.Mission3_Evacuation:
                    HUDManager.Instance.UpdateMissionDisplay(
                        triggerTsunamiOnQuakeEnd ? "MISSION 3: TSUNAMI HIGH-GROUND EVACUATION" : "MISSION 3: SAFE EVACUATION",
                        evacuationHint,
                        triggerTsunamiOnQuakeEnd ? "Destination: Highland Safe Zone  |  Mission 3 of 6" : "Destination: Evacuation Safe Zone  |  Mission 3 of 6",
                        2.6f / 6f
                    );
                    break;

                case MissionPhase.Mission4_RescueCommunity:
                    int following = CountFollowingNPCs();
                    string m4Desc = rescuedNPCs >= rescueNPCs.Count
                        ? "Everyone is safe! Step inside the Safe Zone for Mission 5!"
                        : following > 0
                            ? $"Escort/Carry {following} person(s) back to the Evacuation Safe Zone! ({rescuedNPCs}/{rescueNPCs.Count} rescued)"
                            : $"Explore ({rescueDistrictHint}) — press [M] Minimap, [Q] Whistle — and rescue all people ({rescuedNPCs}/{rescueNPCs.Count}).";
                    HUDManager.Instance.UpdateMissionDisplay(
                        "MISSION 4: COMMUNITY RESCUE",
                        m4Desc,
                        $"People Rescued: {rescuedNPCs}/{rescueNPCs.Count}  |  Mission 4 of 6",
                        (3f + (rescuedNPCs / (float)Mathf.Max(1, rescueNPCs.Count))) / 6f
                    );
                    break;

                case MissionPhase.Mission5_ReliefLogistics:
                    string m5Desc = collectedReliefCrates >= reliefCrates.Count
                        ? $"All {reliefCrates.Count} Relief Crates collected! Deliver them to the Safe Zone!"
                        : $"Collect Relief Crates ({reliefSitesHint}) ({collectedReliefCrates}/{reliefCrates.Count}). Watch for strong aftershocks!";
                    HUDManager.Instance.UpdateMissionDisplay(
                        "MISSION 5: EMERGENCY RELIEF LOGISTICS",
                        m5Desc,
                        $"Relief Crates: {collectedReliefCrates}/{reliefCrates.Count}  |  Mission 5 of 6",
                        (4f + (collectedReliefCrates / (float)Mathf.Max(1, reliefCrates.Count)) * 0.85f) / 6f
                    );
                    break;

                case MissionPhase.Mission6_HazardInspection:
                    string m6Desc = markedHazards >= hazardPoints.Count
                        ? $"All {hazardPoints.Count} hazards secured! Return to the Safe Zone for your Final DRRM Exam!"
                        : $"Inspect major damaged sites ({hazardSitesHint}) and place Warning Cones with [E] ({markedHazards}/{hazardPoints.Count} marked).";
                    HUDManager.Instance.UpdateMissionDisplay(
                        "MISSION 6: HAZARD INSPECTION",
                        m6Desc,
                        $"Hazards Marked: {markedHazards}/{hazardPoints.Count}  |  Mission 6 of 6",
                        (5f + (markedHazards / (float)Mathf.Max(1, hazardPoints.Count)) * 0.85f) / 6f
                    );
                    break;

                case MissionPhase.AllCompleted:
                    HUDManager.Instance.UpdateMissionDisplay(
                        "ALL 6 MISSIONS COMPLETED!",
                        "Complete the DRRM Officer's 5-Question Certification Exam!",
                        "6 / 6 Missions Completed",
                        1.0f
                    );
                    break;
            }
        }

        private int CountFollowingNPCs()
        {
            int count = 0;
            for (int i = 0; i < rescueNPCs.Count; i++)
                if (rescueNPCs[i] != null && (rescueNPCs[i].State == NPCState.Following || rescueNPCs[i].State == NPCState.Carried)) count++;
            return count;
        }

        private void UpdateObjectiveWaypoint()
        {
            if (HUDManager.Instance == null || playerTransform == null) return;

            Transform target = null;
            string label = "";
            Color beaconColor = new Color(0.18f, 0.92f, 0.45f);
            bool showSkyBeacon = false;

            switch (currentMission)
            {
                case MissionPhase.Mission1_Preparedness:
                    target = FindClosest(supplyItems, s => !s.IsCollected, out EmergencySupplyItem bestS);
                    if (bestS != null) label = bestS.itemName;
                    break;

                case MissionPhase.Mission2_EarthquakeAlert:
                    if (coverTable != null)
                    {
                        target = coverTable.transform;
                        label = coverTable.IsPlayerUnderCover ? "HOLD ON UNDER COVER" : "STURDY COVER TABLE";
                    }
                    break;

                case MissionPhase.Mission3_Evacuation:
                    bool insideStart = hasIndoorStart && indoorBounds.Contains(playerTransform.position);
                    if (insideStart && exitDoor != null)
                    {
                        target = exitDoor.transform;
                        label = "EMERGENCY EXIT DOOR";
                    }
                    else if (safeZone != null)
                    {
                        target = safeZone.transform;
                        label = triggerTsunamiOnQuakeEnd ? "HIGHLAND TSUNAMI SAFE ZONE" : "EVACUATION SAFE ZONE";
                        beaconColor = new Color(0.14f, 0.95f, 0.48f);
                        showSkyBeacon = true;
                    }
                    break;

                case MissionPhase.Mission4_RescueCommunity:
                    if (CountFollowingNPCs() > 0 || rescuedNPCs >= rescueNPCs.Count)
                    {
                        if (safeZone != null)
                        {
                            target = safeZone.transform;
                            label = "EVACUATION SAFE ZONE";
                            beaconColor = new Color(0.14f, 0.95f, 0.48f);
                            showSkyBeacon = true;
                        }
                    }
                    else
                    {
                        target = FindClosest(rescueNPCs, n => n.State == NPCState.Waiting, out RescueNPC bestNpc);
                        if (bestNpc != null)
                        {
                            label = $"HELP {bestNpc.npcName.ToUpper()}";
                            beaconColor = new Color(1f, 0.78f, 0.16f);
                            showSkyBeacon = true;
                        }
                    }
                    break;

                case MissionPhase.Mission5_ReliefLogistics:
                    if (collectedReliefCrates >= reliefCrates.Count)
                    {
                        if (safeZone != null)
                        {
                            target = safeZone.transform;
                            label = "DELIVER CRATES TO SAFE ZONE";
                            beaconColor = new Color(0.14f, 0.95f, 0.48f);
                            showSkyBeacon = true;
                        }
                    }
                    else
                    {
                        target = FindClosest(reliefCrates, c => !c.IsCollected, out ReliefSupplyCrate bestC);
                        if (bestC != null)
                        {
                            label = bestC.crateName.ToUpper();
                            beaconColor = new Color(0.16f, 0.82f, 1f);
                            showSkyBeacon = true;
                        }
                    }
                    break;

                case MissionPhase.Mission6_HazardInspection:
                    if (markedHazards >= hazardPoints.Count)
                    {
                        if (safeZone != null)
                        {
                            target = safeZone.transform;
                            label = "REPORT TO DRRM OFFICER (SAFE ZONE)";
                            beaconColor = new Color(0.14f, 0.95f, 0.48f);
                            showSkyBeacon = true;
                        }
                    }
                    else
                    {
                        target = FindClosest(hazardPoints, h => !h.IsMarked, out HazardWarningPoint bestH);
                        if (bestH != null)
                        {
                            label = $"MARK: {bestH.siteName.ToUpper()}";
                            beaconColor = new Color(1f, 0.46f, 0.14f);
                            showSkyBeacon = true;
                        }
                    }
                    break;
            }

            if (skyBeacon != null)
            {
                if (showSkyBeacon && target != null) skyBeacon.SetTarget(target.position, beaconColor, true);
                else skyBeacon.SetTarget(Vector3.zero, beaconColor, false);
            }

            if (target != null)
            {
                Vector3 toTarget = target.position - playerTransform.position;
                toTarget.y = 0f;
                float distance = toTarget.magnitude;
                Vector3 forward = playerTransform.forward;
                forward.y = 0f;
                float signedAngle = Vector3.SignedAngle(forward.normalized, toTarget.normalized, Vector3.up);
                HUDManager.Instance.UpdateWaypoint($"{GetDirectionIndicator(signedAngle)}  {label} ({distance:0}m)");
            }
            else
            {
                HUDManager.Instance.UpdateWaypoint("");
            }
        }

        private Transform FindClosest<T>(List<T> items, System.Predicate<T> predicate, out T bestItem) where T : Component
        {
            bestItem = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && predicate(items[i]))
                {
                    float d = Vector3.Distance(playerTransform.position, items[i].transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestItem = items[i];
                    }
                }
            }
            return bestItem != null ? bestItem.transform : null;
        }

        private string GetDirectionIndicator(float angle)
        {
            if (Mathf.Abs(angle) <= 25f) return "[AHEAD]";
            if (angle > 25f && angle <= 75f) return "[FRONT-RIGHT]";
            if (angle > 75f && angle <= 135f) return "[RIGHT ->]";
            if (angle < -25f && angle >= -75f) return "[FRONT-LEFT]";
            if (angle < -75f && angle >= -135f) return "[<- LEFT]";
            return "[BEHIND]";
        }
    }
}
