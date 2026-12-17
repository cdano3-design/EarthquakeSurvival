using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using EarthquakeSurvival;

namespace EarthquakeSurvival.EditorTools
{
    /// <summary>
    /// Partial extension of EarthquakeSurvivalProjectBuilder that constructs the 5 additional
    /// distinct Disaster Locations / Levels:
    /// - Level 2: School Campus (Level_School.unity)
    /// - Level 3: Shopping Mall (Level_Mall.unity)
    /// - Level 4: Office / Tall Building (Level_Office.unity)
    /// - Level 5: Road / Bridge (Level_RoadBridge.unity)
    /// - Level 6: Seaside (Tsunami) (Level_Seaside.unity)
    /// </summary>
    public static partial class EarthquakeSurvivalProjectBuilder
    {
        private static void BuildAllAdditionalLocations()
        {
            BuildLevel_School();
            BuildLevel_Mall();
            BuildLevel_Office();
            BuildLevel_RoadBridge();
            BuildLevel_Seaside();
        }

        // =========================================================================
        // SHARED LEVEL SCAFFOLDING HELPERS
        // =========================================================================

        private static void FinalizeLocationScene(
            Scene scene,
            string sceneFileName,
            string locationDisplayName,
            string startAreaLabel,
            string coverSpotLabel,
            string evacHint,
            string rescueDistrictHint,
            string reliefSitesHint,
            string hazardSitesHint,
            bool hasIndoorStart,
            Bounds indoorBounds,
            Vector3 aftershockPoint,
            float aftershockRadius,
            bool triggerTsunamiOnQuakeEnd,
            PlayerController player,
            CoverTable coverTable,
            ExitDoor exitDoor,
            SafeZoneTrigger safeZone,
            Light interiorLight,
            Light secondaryLight,
            ParticleSystem ceilingDust,
            List<EmergencySupplyItem> supplies,
            List<RescueNPC> npcs,
            List<ReliefSupplyCrate> crates,
            List<HazardWarningPoint> hazards,
            Vector3 flyStart, Vector3 flyEnd, Vector3 flyLookStart, Vector3 flyLookEnd)
        {
            ObjectiveBeacon skyBeacon = BuildObjectiveSkyBeacon();
            BuildMinimapRig(player.transform);

            GameObject managers = new GameObject("Game_Managers");
            GameManager gm = managers.AddComponent<GameManager>();
            gm.gameplaySceneName = sceneFileName;
            managers.AddComponent<ScoreManager>();
            managers.AddComponent<GameFeelPostProcessController>();
            managers.AddComponent<DynamicWeatherController>();

            PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
            EarthquakeSimulator quakeSim = managers.AddComponent<EarthquakeSimulator>();
            quakeSim.playerController = player;
            quakeSim.playerHealth = playerHealth;
            quakeSim.coverTable = coverTable;
            quakeSim.interiorLight = interiorLight;
            quakeSim.secondaryInteriorLight = secondaryLight;
            quakeSim.ceilingDustParticles = ceilingDust;

            MissionManager mm = managers.AddComponent<MissionManager>();
            mm.locationDisplayName = locationDisplayName;
            mm.startAreaLabel = startAreaLabel;
            mm.coverSpotLabel = coverSpotLabel;
            mm.evacuationHint = evacHint;
            mm.rescueDistrictHint = rescueDistrictHint;
            mm.reliefSitesHint = reliefSitesHint;
            mm.hazardSitesHint = hazardSitesHint;
            mm.hasIndoorStart = hasIndoorStart;
            mm.indoorBounds = indoorBounds;
            mm.aftershockTriggerPoint = aftershockPoint;
            mm.aftershockTriggerRadius = aftershockRadius;
            mm.triggerTsunamiOnQuakeEnd = triggerTsunamiOnQuakeEnd;

            mm.playerTransform = player.transform;
            mm.coverTable = coverTable;
            mm.exitDoor = exitDoor;
            mm.safeZone = safeZone;
            mm.skyBeacon = skyBeacon;
            mm.supplyItems = supplies;
            mm.rescueNPCs = npcs;
            mm.reliefCrates = crates;
            mm.hazardPoints = hazards;

            BuildAudioManager();
            GameObject introOverlay = BuildGameplayUICanvas();

            GameObject introCamObj = new GameObject("Intro_Flyover_Camera");
            Camera introCam = introCamObj.AddComponent<Camera>();
            introCam.fieldOfView = 58f;
            introCam.clearFlags = CameraClearFlags.Skybox;
            introCam.cullingMask = ~(1 << MinimapLayer);
            introCamObj.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            IntroFlyoverController introCtrl = managers.AddComponent<IntroFlyoverController>();
            introCtrl.flyoverCamera = introCam;
            introCtrl.playerCamera = player.GetComponentInChildren<Camera>();
            introCtrl.introBannerOverlay = introOverlay;
            introCtrl.startPos = flyStart;
            introCtrl.endPos = flyEnd;
            introCtrl.lookStart = flyLookStart;
            introCtrl.lookEnd = flyLookEnd;

            CreateEventSystem();

            string scenePath = $"{ScenesRoot}/{sceneFileName}.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[EarthquakeSurvival] Saved location scene: {scenePath}");
        }

        private static CoverTable BuildReusableCoverTable(Transform parent, Vector3 pos, string tableLabel, Material topMat, Vector3 tableSize,
            string customReason = null)
        {
            GameObject root = new GameObject("Sturdy_Cover_Table");
            root.transform.SetParent(parent);
            root.transform.position = pos;

            float topY = tableSize.y;
            CreateBox("TableTop", root.transform, new Vector3(0f, topY, 0f), new Vector3(tableSize.x, 0.14f, tableSize.z), topMat);
            float lx = tableSize.x * 0.44f;
            float lz = tableSize.z * 0.40f;
            CreateBox("Leg1", root.transform, new Vector3(-lx, topY * 0.5f, -lz), new Vector3(0.14f, topY, 0.14f), mats["DarkWood"]);
            CreateBox("Leg2", root.transform, new Vector3(lx, topY * 0.5f, -lz), new Vector3(0.14f, topY, 0.14f), mats["DarkWood"]);
            CreateBox("Leg3", root.transform, new Vector3(-lx, topY * 0.5f, lz), new Vector3(0.14f, topY, 0.14f), mats["DarkWood"]);
            CreateBox("Leg4", root.transform, new Vector3(lx, topY * 0.5f, lz), new Vector3(0.14f, topY, 0.14f), mats["DarkWood"]);

            GameObject under = new GameObject("UnderTableAnchor");
            under.transform.SetParent(root.transform, false);
            under.transform.localPosition = new Vector3(0f, 0.02f, 0f);

            GameObject exit = new GameObject("ExitStandAnchor");
            exit.transform.SetParent(root.transform, false);
            exit.transform.localPosition = new Vector3(0f, 0.05f, -(tableSize.z * 0.85f + 0.6f));

            GameObject ring = CreateMeshObject("CoverSafeRing", root.transform, ringMesh, mats["SafeGreen"],
                new Vector3(0f, 0.05f, 0f), new Vector3(tableSize.x * 0.8f, 1f, tableSize.z * 0.9f), Vector3.zero, false);
            ring.SetActive(false);

            CreateWorldLabel(root.transform, $"SAFE SPOT: {tableLabel.ToUpper()}\n[DROP, COVER & HOLD]",
                new Vector3(0f, topY + 0.55f, 0f), Vector3.zero, new Color(0.42f, 1f, 0.62f), 20, true);

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.7f, 0f);
            col.size = new Vector3(tableSize.x + 1.4f, 1.8f, tableSize.z + 1.4f);

            CoverTable ct = root.AddComponent<CoverTable>();
            ct.coverSpotName = tableLabel;
            ct.coverActionPrompt = $"DROP, COVER & HOLD ON ({tableLabel})";
            ct.safeSpotReason = string.IsNullOrEmpty(customReason)
                ? $"Great choice! Taking cover under the {tableLabel} shields your head and neck from falling ceilings and fixtures!"
                : customReason;
            ct.underTableAnchor = under.transform;
            ct.exitStandAnchor = exit.transform;
            ct.safeIndicatorRing = ring;
            return ct;
        }

        private static CoverTable BuildCustomSafeSpot(Transform parent, Vector3 pos, string spotName, string actionPrompt,
            string reason, float ringRadius, Vector3 exitOffset)
        {
            GameObject root = new GameObject($"SafeSpot_{spotName.Replace(" ", "_")}");
            root.transform.SetParent(parent);
            root.transform.position = pos;

            // Permanent subtle green Safe Spot pad + pulsing Mission 2 ring
            CreateMeshObject("SafeSpot_PadRing", root.transform, ringMesh, mats["SafeGreen"],
                new Vector3(0f, 0.04f, 0f), new Vector3(ringRadius, 1f, ringRadius), Vector3.zero, false);
            GameObject activeRing = CreateMeshObject("SafeSpot_ActiveRing", root.transform, ringMesh, mats["White"],
                new Vector3(0f, 0.07f, 0f), new Vector3(ringRadius * 1.15f, 1f, ringRadius * 1.15f), Vector3.zero, false);
            activeRing.SetActive(false);

            CreateWorldLabel(root.transform, $"SAFE SPOT:\n{spotName.ToUpper()}",
                new Vector3(0f, 1.65f, 0f), Vector3.zero, new Color(0.38f, 1f, 0.65f), 20, true);

            GameObject under = new GameObject("CoverAnchor");
            under.transform.SetParent(root.transform, false);
            under.transform.localPosition = new Vector3(0f, 0.02f, 0f);

            GameObject exit = new GameObject("ExitAnchor");
            exit.transform.SetParent(root.transform, false);
            exit.transform.localPosition = exitOffset;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.0f, 0f);
            col.size = new Vector3(ringRadius * 2.1f, 2.2f, ringRadius * 2.1f);

            CoverTable ct = root.AddComponent<CoverTable>();
            ct.coverSpotName = spotName;
            ct.coverActionPrompt = actionPrompt;
            ct.safeSpotReason = reason;
            ct.underTableAnchor = under.transform;
            ct.exitStandAnchor = exit.transform;
            ct.safeIndicatorRing = activeRing;
            return ct;
        }

        private static void BuildUniqueHazardZone(string name, Transform parent, Vector3 pos, Vector3 triggerSize,
            string title, string safetyMsg, float damage, int penalty, bool spawnDebris, Material debrisMat,
            float spawnHeight, bool addSparks, bool addFumes, Color fumeColor)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = pos;
            // Earthquake hazard rings, fumes, sparks & debris zones stay hidden until the earthquake actually begins!
            root.AddComponent<EarthquakeDamageReveal>();

            float ringX = Mathf.Max(1.6f, triggerSize.x * 0.52f);
            float ringZ = Mathf.Max(1.6f, triggerSize.z * 0.52f);
            CreateMeshObject("Hazard_Zone_Ring", root.transform, ringMesh, mats["HazardRed"],
                new Vector3(0f, 0.06f, 0f), new Vector3(ringX, 1f, ringZ), Vector3.zero, false);
            CreateWorldLabel(root.transform, $"HAZARD:\n{title}",
                new Vector3(0f, 2.1f, 0f), Vector3.zero, new Color(1f, 0.45f, 0.25f), 21, true);

            if (addSparks)
            {
                CreateSparkParticles($"{name}_Sparks", root.transform, new Vector3(0f, 1.4f, 0f));
            }
            if (addFumes)
            {
                CreateDustParticles($"{name}_Fumes", root.transform, new Vector3(0f, 0.5f, 0f),
                    new Vector3(triggerSize.x * 0.7f, 0.4f, triggerSize.z * 0.7f), fumeColor, 18f, true);
            }

            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, triggerSize.y * 0.5f, 0f);
            bc.size = triggerSize;

            HazardZone hz = root.AddComponent<HazardZone>();
            hz.hazardTitle = title;
            hz.safetyMessage = safetyMsg;
            hz.damageAmount = damage;
            hz.pointPenalty = penalty;
            hz.spawnFallingDebris = spawnDebris;
            hz.spawnInterval = 2.6f;
            hz.spawnHeight = spawnHeight;
            hz.spawnAreaSize = new Vector2(triggerSize.x * 0.7f, triggerSize.z * 0.7f);
            hz.debrisMaterial = debrisMat != null ? debrisMat : mats["Rubble"];
        }

        private static ExitDoor BuildReusableExitDoor(Transform parent, Vector3 pos, float rotY, string labelText)
        {
            GameObject root = new GameObject("Emergency_Exit_Door");
            root.transform.SetParent(parent);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            CreateBox("FrameL", root.transform, new Vector3(-1.05f, 1.45f, 0f), new Vector3(0.18f, 2.9f, 0.32f), mats["White"]);
            CreateBox("FrameR", root.transform, new Vector3(1.05f, 1.45f, 0f), new Vector3(0.18f, 2.9f, 0.32f), mats["White"]);
            CreateBox("FrameTop", root.transform, new Vector3(0f, 2.95f, 0f), new Vector3(2.28f, 0.22f, 0.32f), mats["White"]);

            CreateBox("ExitSign", root.transform, new Vector3(0f, 3.28f, 0f), new Vector3(1.8f, 0.42f, 0.16f), mats["EvacSign"], false);
            CreateWorldLabel(root.transform, labelText, new Vector3(0f, 3.28f, 0.12f), new Vector3(0f, 180f, 0f), Color.white, 20);
            CreateWorldLabel(root.transform, labelText, new Vector3(0f, 3.28f, -0.12f), Vector3.zero, Color.white, 20);

            GameObject pivot = new GameObject("DoorPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(-0.92f, 0f, 0f);

            GameObject leaf = CreateBox("DoorLeaf", pivot.transform, new Vector3(0.92f, 1.42f, 0f), new Vector3(1.84f, 2.82f, 0.14f), mats["SafeGreen"]);
            CreateBox("PushBar", leaf.transform, new Vector3(0f, -0.1f, 0.65f), new Vector3(0.75f, 0.06f, 0.35f), mats["SilverMetal"], false);

            BoxCollider trig = root.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 1.4f, 0f);
            trig.size = new Vector3(2.6f, 3.0f, 2.2f);

            ExitDoor ed = root.AddComponent<ExitDoor>();
            ed.doorPivot = pivot.transform;
            ed.openAngle = 105f;
            return ed;
        }

        private static void BuildReusableElevatorTrap(Transform parent, Vector3 pos, float rotY, string title)
        {
            GameObject root = new GameObject("Elevator_Trap");
            root.transform.SetParent(parent);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            CreateBox("ElevFrame", root.transform, new Vector3(0f, 1.55f, 0f), new Vector3(2.5f, 3.1f, 0.25f), mats["Metal"]);
            CreateBox("DoorL", root.transform, new Vector3(-0.55f, 1.42f, 0.14f), new Vector3(1.02f, 2.75f, 0.08f), mats["SilverMetal"]);
            CreateBox("DoorR", root.transform, new Vector3(0.55f, 1.42f, 0.14f), new Vector3(1.02f, 2.75f, 0.08f), mats["SilverMetal"]);
            CreateBox("WarnStrip", root.transform, new Vector3(0f, 3.25f, 0.14f), new Vector3(2.4f, 0.42f, 0.12f), mats["HazardStripes"], false);
            CreateWorldLabel(root.transform, $"{title}\nDO NOT USE IN QUAKE!", new Vector3(0f, 3.25f, 0.24f), new Vector3(0f, 180f, 0f), Color.yellow, 18);

            BoxCollider trig = root.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 1.4f, 0.7f);
            trig.size = new Vector3(2.4f, 2.8f, 1.8f);
            root.AddComponent<ElevatorTrap>();
        }

        private static void AddFallingProp(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat,
            float delay, Vector3 push, string hazardLabel)
        {
            GameObject obj = CreateBox(name, parent, localPos, scale, mat, true);
            Rigidbody rb = obj.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = true;
            IndoorFallingProp prop = obj.AddComponent<IndoorFallingProp>();
            prop.fallDelaySeconds = delay;
            prop.tumbleImpulse = push;
        }

        private static void AddShatteringGlass(string name, Transform parent, Vector3 localPos, Vector3 size, float delay)
        {
            GameObject holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            GameObject pane = CreateBox("IntactGlassPane", holder.transform, Vector3.zero, size, mats["Glass"], false);
            ShatteringWindow sw = holder.AddComponent<ShatteringWindow>();
            sw.intactGlassPane = pane;
            sw.shatterDelaySeconds = delay;
            sw.glassShardMaterial = mats["GlassShard"];
            sw.shardCount = 12;
        }

        private static void AddLocCitizen(string objName, Transform parent, Vector3 pos, string displayName,
            Material shirtMat, Material pantsMat, float heightScale, bool hasBackpack, SafeZoneTrigger safeZone,
            SchoolUniformRole uniformRole = SchoolUniformRole.None)
        {
            Vector3 evacBase = safeZone != null ? safeZone.transform.position : Vector3.zero;
            Transform evacPt = CreatePoint(parent, $"{objName}_EvacPt", evacBase + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(2f, 5f)));
            Transform covPt = CreatePoint(parent, $"{objName}_CovPt", pos);
            bool isFemale = IsFemaleCharacterName(displayName);
            Material hairMat = (uniformRole != SchoolUniformRole.None && isFemale) ? mats["HairBrown"] : mats["HairDark"];
            Material skinMat = (uniformRole != SchoolUniformRole.None)
                ? (isFemale ? mats["SkinLight"] : (Mathf.Abs(displayName.GetHashCode()) % 2 == 0 ? mats["Skin"] : mats["SkinWarm"]))
                : mats["Skin"];
            BuildCitizenNPC(objName, parent, pos, displayName, CrowdBehaviorMode.FamilyIndoor,
                shirtMat, pantsMat, hairMat, skinMat, heightScale,
                uniformRole != SchoolUniformRole.None ? isFemale : !hasBackpack, hasBackpack, covPt, evacPt, pos, pos, uniformRole);
        }

        private static void AddLocRubble(string objName, Transform parent, Vector3 pos, string personName,
            Material shirtMat, float heightScale, SafeZoneTrigger safeZone, string voiceFile,
            SchoolUniformRole uniformRole = SchoolUniformRole.None)
        {
            Vector3 evacBase = safeZone != null ? safeZone.transform.position : Vector3.zero;
            Transform evacPt = CreatePoint(parent, $"{objName}_EvacPt", evacBase + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(3f, 6f)));
            BuildSingleRubbleRescue(objName, parent, pos, personName, voiceFile, shirtMat, mats["HairDark"], heightScale, true, evacPt, uniformRole);
        }

        private static void AddLocPanicker(string objName, Transform parent, Vector3 startPos, string displayName,
            string dangerName, Vector3 dangerTarget, Vector3 evacDestPos, Material shirtMat,
            SchoolUniformRole uniformRole = SchoolUniformRole.None)
        {
            Transform evacPt = CreatePoint(parent, $"{objName}_EvacPt", evacDestPos);
            BuildSinglePanicker(objName, parent, startPos, displayName, dangerName, dangerTarget, shirtMat, evacPt, uniformRole);
        }

        private static List<EmergencySupplyItem> BuildStandard4Supplies(Transform parent, Vector3 pFirstAid, Vector3 pFlash, Vector3 pWater, Vector3 pGoBag)
        {
            List<EmergencySupplyItem> list = new List<EmergencySupplyItem>();
            list.Add(BuildSupplyItem("Supply_FirstAid", parent, pFirstAid, 0, "First-Aid Kit",
                "Press [H] anytime to apply sterile bandages and stop bleeding wounds!", mats["FirstAidRed"], true, false, true, false, false));
            list.Add(BuildSupplyItem("Supply_Flashlight", parent, pFlash, 1, "Emergency Flashlight",
                "Press [F] to illuminate dark interiors during a power outage — never light matches!", mats["SupplyGold"], false, true, false, false, false));
            list.Add(BuildSupplyItem("Supply_Water", parent, pWater, 2, "Bottled Water",
                "Press [1] to drink clean water and stay hydrated during long evacuations!", mats["WaterBlue"], false, false, false, true, false));
            list.Add(BuildSupplyItem("Supply_GoBag", parent, pGoBag, 3, "Emergency Go-Bag",
                "Contains Food Rations [2] and Rescue Whistle [Q] to locate survivors under rubble!", mats["GoBagOrange"], false, false, false, false, true));
            return list;
        }

        private static void BuildEvacArrowStrip(Transform parent, Vector3[] points)
        {
            GameObject root = new GameObject("Floor_Evac_Arrows");
            root.transform.SetParent(parent);
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[i + 1];
                Vector3 dir = b - a;
                float rotY = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"EvacArrow_{i + 1}";
                q.transform.SetParent(root.transform, false);
                q.transform.position = a + Vector3.up * 0.16f;
                q.transform.rotation = Quaternion.Euler(90f, rotY, 0f);
                q.transform.localScale = new Vector3(1.8f, 1.8f, 1f);
                q.GetComponent<Renderer>().sharedMaterial = mats["FloorArrow"];
                Object.DestroyImmediate(q.GetComponent<Collider>());
            }
        }

        private static void AddPerimeterBoundary(Transform parent, float halfSize)
        {
            GameObject walls = new GameObject("World_Perimeter_Bounds");
            walls.transform.SetParent(parent);
            CreateBox("Bound_N", walls.transform, new Vector3(0f, 4f, halfSize), new Vector3(halfSize * 2f, 8f, 2f), mats["Rubble"]);
            CreateBox("Bound_S", walls.transform, new Vector3(0f, 4f, -halfSize), new Vector3(halfSize * 2f, 8f, 2f), mats["Rubble"]);
            CreateBox("Bound_E", walls.transform, new Vector3(halfSize, 4f, 0f), new Vector3(2f, 8f, halfSize * 2f), mats["Rubble"]);
            CreateBox("Bound_W", walls.transform, new Vector3(-halfSize, 4f, 0f), new Vector3(2f, 8f, halfSize * 2f), mats["Rubble"]);
        }

        // =========================================================================
        // LEVEL 2: SCHOOL CAMPUS (Level_School.unity)
        // =========================================================================

        private static void BuildLevel_School()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironmentLighting();

            GameObject env = new GameObject("School_Campus_Environment");
            CreateBox("Campus_Ground", env.transform, new Vector3(0f, -0.5f, 0f), new Vector3(170f, 1f, 170f), mats["Grass"]);
            CreateBox("Campus_Courtyard", env.transform, new Vector3(0f, 0.04f, -26f), new Vector3(66f, 0.08f, 54f), mats["Sidewalk"]);
            CreateBox("School_Bus_Road", env.transform, new Vector3(0f, 0.03f, -62f), new Vector3(150f, 0.06f, 11f), mats["Road"]);
            AddPerimeterBoundary(env.transform, 82f);
            BuildSkyClouds(env.transform);

            // --- ENHANCED START INTERIOR: ROOM 204 CLASSROOM (X: -9..9, Z: -6.5..6.5) ---
            GameObject room = new GameObject("Classroom_Room204");
            room.transform.SetParent(env.transform);
            CreateBox("Classroom_Floor", room.transform, new Vector3(0f, 0.06f, 0f), new Vector3(18.4f, 0.12f, 13.4f), mats["WoodFloor"]);
            CreateBox("Classroom_Ceiling", room.transform, new Vector3(0f, 4.25f, 0f), new Vector3(18.6f, 0.25f, 13.6f), mats["White"]);
            CreateBox("Wall_North", room.transform, new Vector3(0f, 2.12f, 6.6f), new Vector3(18.4f, 4.25f, 0.3f), mats["SchoolWall"]);
            CreateBox("Wall_West", room.transform, new Vector3(-9.1f, 2.12f, 0f), new Vector3(0.3f, 4.25f, 13.4f), mats["SchoolWall"]);
            CreateBox("Wall_East", room.transform, new Vector3(9.1f, 2.12f, 0f), new Vector3(0.3f, 4.25f, 13.4f), mats["SchoolWall"]);
            // Front wall with exit door opening in center + wide framed classroom windows on both sides
            CreateBox("Wall_South_L", room.transform, new Vector3(-5.2f, 2.12f, -6.6f), new Vector3(7.8f, 4.25f, 0.3f), mats["SchoolWall"]);
            CreateBox("Wall_South_R", room.transform, new Vector3(5.2f, 2.12f, -6.6f), new Vector3(7.8f, 4.25f, 0.3f), mats["SchoolWall"]);
            CreateBox("Wall_South_Top", room.transform, new Vector3(0f, 3.65f, -6.6f), new Vector3(2.8f, 1.2f, 0.3f), mats["SchoolWall"]);

            // Baseboard Trim & Wainscoting Accent along Classroom Walls
            CreateBox("Trim_North", room.transform, new Vector3(0f, 0.55f, 6.42f), new Vector3(18.1f, 0.90f, 0.06f), mats["SchoolTrim"], false);
            CreateBox("Trim_West", room.transform, new Vector3(-8.92f, 0.55f, 0f), new Vector3(0.06f, 0.90f, 13.1f), mats["SchoolTrim"], false);
            CreateBox("Trim_East", room.transform, new Vector3(8.92f, 0.55f, 0f), new Vector3(0.06f, 0.90f, 13.1f), mats["SchoolTrim"], false);

            // Framed Green Chalkboard, Chalk Ledge, Eraser, Alphabet/DRRM Header Strip, Wall Clock & DepEd Boards!
            CreateBox("ChalkboardFrame", room.transform, new Vector3(0f, 2.20f, 6.40f), new Vector3(7.6f, 2.08f, 0.10f), mats["OakWood"], false);
            CreateBox("Chalkboard", room.transform, new Vector3(0f, 2.20f, 6.35f), new Vector3(7.2f, 1.82f, 0.08f), mats["SafeGreen"], false);
            CreateBox("ChalkTray", room.transform, new Vector3(0f, 1.22f, 6.26f), new Vector3(7.4f, 0.08f, 0.24f), mats["OakWood"], false);
            CreateBox("ChalkEraser", room.transform, new Vector3(1.8f, 1.29f, 6.26f), new Vector3(0.28f, 0.08f, 0.12f), mats["ShoeDark"], false);
            CreateBox("ChalkPiece1", room.transform, new Vector3(-1.2f, 1.27f, 6.26f), new Vector3(0.16f, 0.03f, 0.03f), mats["White"], false);
            CreateBox("ChalkPiece2", room.transform, new Vector3(-0.9f, 1.27f, 6.26f), new Vector3(0.14f, 0.03f, 0.03f), mats["SupplyGold"], false);
            CreateWorldLabel(room.transform, "ROOM 204 — PHIVOLCS EARTHQUAKE DRILL\n1. DROP  •  2. COVER  •  3. HOLD ON!", new Vector3(0f, 2.26f, 6.26f), Vector3.zero, Color.white, 22);

            // DepEd Mission/Vision & Panatang Makabayan Framed Boards flanking the Chalkboard!
            CreateBox("Frame_Panatang", room.transform, new Vector3(-5.15f, 2.35f, 6.41f), new Vector3(1.85f, 1.35f, 0.07f), mats["OakWood"], false);
            CreateBox("Board_Panatang", room.transform, new Vector3(-5.15f, 2.35f, 6.37f), new Vector3(1.68f, 1.18f, 0.05f), mats["White"], false);
            CreateWorldLabel(room.transform, "PANATANG\nMAKABAYAN\n& DEPED VISION", new Vector3(-5.15f, 2.38f, 6.32f), Vector3.zero, new Color(0.08f, 0.20f, 0.45f), 14);

            CreateBox("Frame_DRRMGuide", room.transform, new Vector3(5.15f, 2.35f, 6.41f), new Vector3(1.85f, 1.35f, 0.07f), mats["OakWood"], false);
            CreateBox("Board_DRRMGuide", room.transform, new Vector3(5.15f, 2.35f, 6.37f), new Vector3(1.68f, 1.18f, 0.05f), mats["SupplyGold"], false);
            CreateWorldLabel(room.transform, "PHIVOLCS\nEMERGENCY\nHOTLINE 911", new Vector3(5.15f, 2.38f, 6.32f), Vector3.zero, new Color(0.12f, 0.12f, 0.14f), 14);

            // School Intercom & Earthquake Bell Box on North Wall
            CreateBox("SchoolBellBox", room.transform, new Vector3(-2.85f, 3.62f, 6.40f), new Vector3(0.55f, 0.42f, 0.12f), mats["SilverMetal"], false);
            CreateCylinder("SchoolAlarmBell", room.transform, new Vector3(-2.35f, 3.62f, 6.36f), new Vector3(0.32f, 0.08f, 0.32f), mats["FirstAidRed"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Classroom Wall Clock above Chalkboard
            CreateCylinder("WallClock_Rim", room.transform, new Vector3(0f, 3.65f, 6.42f), new Vector3(0.68f, 0.07f, 0.68f), mats["ShoeDark"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateCylinder("WallClock_Face", room.transform, new Vector3(0f, 3.65f, 6.38f), new Vector3(0.58f, 0.06f, 0.58f), mats["White"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateBox("ClockHand_H", room.transform, new Vector3(0.08f, 3.69f, 6.34f), new Vector3(0.18f, 0.03f, 0.02f), mats["ShoeDark"], false);
            CreateBox("ClockHand_M", room.transform, new Vector3(0f, 3.74f, 6.34f), new Vector3(0.03f, 0.22f, 0.02f), mats["FirstAidRed"], false);

            // Authentic Philippine Classroom Front Header Plaque, Framed Portraits, Chalk Tray & Overhead LCD Projector!
            CreateBox("RoomHeaderPlaque", room.transform, new Vector3(0f, 3.12f, 6.42f), new Vector3(5.6f, 0.36f, 0.06f), mats["SchoolTrim"], false);
            CreateWorldLabel(room.transform, "ROOM 204 • GRADE 10 — RIZAL (DEPED DRRM CLASSROOM)", new Vector3(0f, 3.12f, 6.37f), Vector3.zero, new Color(1f, 0.92f, 0.42f), 14);
            CreateBox("PortraitFrame_L", room.transform, new Vector3(-3.55f, 3.55f, 6.42f), new Vector3(0.62f, 0.74f, 0.06f), mats["OakWood"], false);
            CreateBox("PortraitArt_L", room.transform, new Vector3(-3.55f, 3.55f, 6.38f), new Vector3(0.50f, 0.62f, 0.04f), mats["Painting"], false);
            CreateBox("PortraitFrame_R", room.transform, new Vector3(3.55f, 3.55f, 6.42f), new Vector3(0.62f, 0.74f, 0.06f), mats["OakWood"], false);
            CreateBox("PortraitArt_R", room.transform, new Vector3(3.55f, 3.55f, 6.38f), new Vector3(0.50f, 0.62f, 0.04f), mats["Painting"], false);

            // Chalk Tray, Chalk Sticks & Felt Eraser + Pull-Down Projection Screen + Ceiling LCD Projector!
            CreateBox("ChalkTray", room.transform, new Vector3(0f, 1.10f, 6.34f), new Vector3(7.2f, 0.08f, 0.18f), mats["OakWood"], false);
            CreateBox("ChalkEraser", room.transform, new Vector3(0.95f, 1.18f, 6.32f), new Vector3(0.24f, 0.07f, 0.10f), mats["DarkWood"], false);
            CreateBox("ChalkStick1", room.transform, new Vector3(-0.6f, 1.16f, 6.32f), new Vector3(0.16f, 0.03f, 0.03f), mats["White"], false);
            CreateBox("ChalkStick2", room.transform, new Vector3(-0.3f, 1.16f, 6.32f), new Vector3(0.16f, 0.03f, 0.03f), mats["SupplyGold"], false);
            CreateBox("ProjectorScreenHousing", room.transform, new Vector3(5.6f, 3.55f, 6.35f), new Vector3(2.4f, 0.16f, 0.16f), mats["ShoeDark"], false);
            CreateBox("ProjectorScreenSheet", room.transform, new Vector3(5.6f, 2.55f, 6.38f), new Vector3(2.2f, 1.85f, 0.03f), mats["White"], false);
            CreateCylinder("ProjectorMount", room.transform, new Vector3(0f, 3.88f, 2.1f), new Vector3(0.08f, 0.25f, 0.08f), mats["SilverMetal"], false);
            CreateBox("ProjectorBody", room.transform, new Vector3(0f, 3.66f, 2.1f), new Vector3(0.54f, 0.18f, 0.44f), mats["White"], false);
            CreateCylinder("ProjectorLens", room.transform, new Vector3(0.14f, 3.66f, 2.34f), new Vector3(0.11f, 0.06f, 0.11f), mats["Glass"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Split-Type Classroom Air Conditioner on East Wall + Water Dispenser Station + Filipino Walis Cleaning Corner!
            CreateBox("ClassroomAC_Unit", room.transform, new Vector3(8.72f, 3.45f, 2.9f), new Vector3(0.32f, 0.44f, 1.65f), mats["White"], false);
            CreateBox("ClassroomAC_Vent", room.transform, new Vector3(8.55f, 3.30f, 2.9f), new Vector3(0.04f, 0.10f, 1.45f), mats["ShoeDark"], false);
            CreateBox("WaterDispenserBase", room.transform, new Vector3(7.95f, 0.62f, -5.15f), new Vector3(0.56f, 1.05f, 0.56f), mats["White"]);
            CreateCylinder("WaterDispenserJug", room.transform, new Vector3(7.95f, 1.42f, -5.15f), new Vector3(0.42f, 0.30f, 0.42f), mats["WaterBlue"], false);
            // Classroom Cleaning Corner (Walis Tambo Broom + Dustpan neatly tucked in rear-left corner!)
            CreateCylinder("WalisHandle", room.transform, new Vector3(-7.45f, 0.78f, -5.95f), new Vector3(0.05f, 0.68f, 0.05f), mats["OakWood"], false);
            CreateMeshObject("WalisBrush", room.transform, treeConeMesh, mats["SupplyGold"], new Vector3(-7.45f, 0.14f, -5.95f), new Vector3(0.34f, 0.24f, 0.12f), Vector3.zero, false);
            CreateBox("DustpanScoop", room.transform, new Vector3(-7.05f, 0.18f, -6.02f), new Vector3(0.36f, 0.12f, 0.32f), mats["ShirtBlue"], false);
            CreateCylinder("DustpanHandle", room.transform, new Vector3(-7.05f, 0.62f, -6.08f), new Vector3(0.04f, 0.45f, 0.04f), mats["SilverMetal"], false);
            // Teacher's Wooden Lecture Podium beside Flag Stand
            CreateBox("TeacherPodiumBase", room.transform, new Vector3(-6.45f, 0.62f, 4.75f), new Vector3(0.68f, 1.05f, 0.58f), mats["OakWood"]);
            GameObject podTop = CreateBox("TeacherPodiumSlant", room.transform, new Vector3(-6.45f, 1.18f, 4.75f), new Vector3(0.76f, 0.08f, 0.66f), mats["DarkWood"], false);
            podTop.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            // AUTHENTIC PHILIPPINE NATIONAL FLAG (Watawat ng Pilipinas!) on Stepped Pedestal Pole in Front-Left Corner!
            GameObject phFlagStand = new GameObject("Philippine_Flag_Stand");
            phFlagStand.transform.SetParent(room.transform, false);
            phFlagStand.transform.localPosition = new Vector3(-7.75f, 0.12f, 5.45f);
            CreateCylinder("FlagBase1", phFlagStand.transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.62f, 0.06f, 0.62f), mats["OakWood"], false);
            CreateCylinder("FlagBase2", phFlagStand.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.42f, 0.06f, 0.42f), mats["SupplyGold"], false);
            CreateCylinder("FlagPole", phFlagStand.transform, new Vector3(0f, 1.72f, 0f), new Vector3(0.065f, 1.68f, 0.065f), mats["OakWood"], false);
            CreateSphere("FlagFinial", phFlagStand.transform, new Vector3(0f, 3.46f, 0f), new Vector3(0.16f, 0.24f, 0.16f), mats["SupplyGold"], false);
            // Authentic 2:1 Philippine Flag Cloth (Blue ALWAYS on top, Red ALWAYS on bottom, White triangle at pole on BOTH sides!)
            GameObject phCloth = CreateMeshObject("PhilippineFlag_Cloth", phFlagStand.transform, doubleSidedFlagMesh, mats["PhilippineFlag"],
                new Vector3(0.04f, 2.86f, 0f), new Vector3(1.66f, 0.84f, 1f), new Vector3(0f, -12f, 0f), false);
            CreateWorldLabel(phFlagStand.transform, "REPUBLIKA NG PILIPINAS", new Vector3(0.75f, 2.25f, -0.15f), Vector3.zero, new Color(1f, 0.90f, 0.38f), 13);

            // Potted Ornamental Classroom Plants (North-East & South-West corners)
            CreateCylinder("CornerPot", room.transform, new Vector3(7.9f, 0.38f, 5.5f), new Vector3(0.55f, 0.32f, 0.55f), mats["WallTerracotta"], false);
            CreateSphere("CornerPlant", room.transform, new Vector3(7.9f, 0.95f, 5.5f), new Vector3(0.85f, 0.85f, 0.85f), mats["SafeGreen"], false);
            CreateCylinder("CornerPot2", room.transform, new Vector3(-7.9f, 0.38f, -5.6f), new Vector3(0.48f, 0.28f, 0.48f), mats["WallTerracotta"], false);
            CreateSphere("CornerPlant2", room.transform, new Vector3(-7.9f, 0.88f, -5.6f), new Vector3(0.74f, 0.74f, 0.74f), mats["SafeGreen"], false);

            // Enhanced Teacher's Desk with Laptop, Textbook Stack, Globe, Coffee Mug, Attendance Folder & Teacher's Chair!
            CreateBox("Teacher_Desk", room.transform, new Vector3(-4.6f, 0.45f, 4.6f), new Vector3(2.3f, 0.90f, 1.15f), mats["OakWood"]);
            CreateBox("Teacher_DeskFrontPanel", room.transform, new Vector3(-4.6f, 0.48f, 4.02f), new Vector3(2.1f, 0.72f, 0.06f), mats["DarkWood"], false);
            CreateBox("Teacher_LaptopBase", room.transform, new Vector3(-5.1f, 0.93f, 4.65f), new Vector3(0.45f, 0.04f, 0.34f), mats["SilverMetal"], false);
            GameObject lapScr = CreateBox("Teacher_LaptopScreen", room.transform, new Vector3(-5.1f, 1.08f, 4.82f), new Vector3(0.45f, 0.30f, 0.03f), mats["Glass"], false);
            lapScr.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            CreateBox("Teacher_BookStack1", room.transform, new Vector3(-3.85f, 0.95f, 4.85f), new Vector3(0.38f, 0.09f, 0.28f), mats["ShirtBlue"], false);
            CreateBox("Teacher_BookStack2", room.transform, new Vector3(-3.88f, 1.03f, 4.84f), new Vector3(0.35f, 0.08f, 0.25f), mats["FirstAidRed"], false);
            CreateCylinder("Teacher_Mug", room.transform, new Vector3(-4.35f, 0.98f, 4.35f), new Vector3(0.11f, 0.08f, 0.11f), mats["White"], false);
            CreateBox("Teacher_Pointer", room.transform, new Vector3(-4.60f, 0.92f, 4.22f), new Vector3(0.85f, 0.025f, 0.025f), mats["SupplyGold"], false);
            CreateCylinder("GlobeStand", room.transform, new Vector3(-5.55f, 0.98f, 4.25f), new Vector3(0.18f, 0.08f, 0.18f), mats["ShoeDark"], false);
            CreateSphere("ClassroomGlobe", room.transform, new Vector3(-5.55f, 1.24f, 4.25f), new Vector3(0.34f, 0.34f, 0.34f), mats["WaterBlue"], false);
            // Teacher Chair behind desk
            CreateBox("TeacherChairSeat", room.transform, new Vector3(-4.6f, 0.48f, 5.45f), new Vector3(0.62f, 0.09f, 0.56f), mats["ShoeDark"], false);
            CreateBox("TeacherChairBack", room.transform, new Vector3(-4.6f, 0.88f, 5.72f), new Vector3(0.62f, 0.72f, 0.08f), mats["ShoeDark"], false);

            // Detailed Steel Lockers along West Wall (with silver handles & vents!)
            for (int l = 0; l < 6; l++)
            {
                float lz = -4.2f + l * 1.65f;
                CreateBox($"Locker_{l}", room.transform, new Vector3(-8.55f, 1.18f, lz), new Vector3(0.68f, 2.25f, 1.48f), mats["SchoolTrim"]);
                CreateBox($"LockerHandle_{l}", room.transform, new Vector3(-8.19f, 1.25f, lz + 0.45f), new Vector3(0.05f, 0.18f, 0.05f), mats["SilverMetal"], false);
                CreateBox($"LockerVent_{l}", room.transform, new Vector3(-8.19f, 1.98f, lz), new Vector3(0.04f, 0.18f, 0.72f), mats["ShoeDark"], false);
            }

            // East Wall DRRM Bulletin Board + Reading Corner Shelf with Colorful Books & Volcano Science Model!
            CreateBox("BulletinFrame", room.transform, new Vector3(8.88f, 2.28f, -0.5f), new Vector3(0.10f, 1.78f, 4.6f), mats["OakWood"], false);
            CreateBox("BulletinCork", room.transform, new Vector3(8.84f, 2.28f, -0.5f), new Vector3(0.08f, 1.58f, 4.35f), mats["WallCream"], false);
            CreateBox("Poster_PHIVOLCS", room.transform, new Vector3(8.79f, 2.38f, 0.85f), new Vector3(0.04f, 1.05f, 1.05f), mats["SupplyGold"], false);
            CreateBox("Poster_EvacMap", room.transform, new Vector3(8.79f, 2.33f, -0.50f), new Vector3(0.04f, 1.10f, 1.25f), mats["SafeGreen"], false);
            CreateBox("Poster_HonorRoll", room.transform, new Vector3(8.79f, 2.38f, -1.85f), new Vector3(0.04f, 1.00f, 0.95f), mats["ShirtBlue"], false);
            CreateWorldLabel(room.transform, "DRRM SAFETY BOARD\nEVACUATE CALMLY!", new Vector3(8.72f, 2.32f, -0.50f), new Vector3(0f, 90f, 0f), new Color(0.05f, 0.15f, 0.25f), 16);

            // Low Science & Reading Display Counter under East Bulletin Board (Colorful Books + PHIVOLCS Volcano Model!)
            CreateBox("ScienceShelfBase", room.transform, new Vector3(8.50f, 0.52f, -0.5f), new Vector3(0.75f, 0.92f, 4.4f), mats["OakWood"]);
            Material[] bookMats = { mats["FirstAidRed"], mats["ShirtBlue"], mats["SupplyGold"], mats["SafeGreen"], mats["ShirtPurple"], mats["ShirtTeal"] };
            for (int b = 0; b < 8; b++)
            {
                CreateBox($"LibraryBook_{b}", room.transform, new Vector3(8.48f, 1.12f, -2.35f + b * 0.22f), new Vector3(0.32f, 0.30f + (b % 3) * 0.04f, 0.14f), bookMats[b % bookMats.Length], false);
            }
            // PHIVOLCS Volcano & Earth Science Diorama Model on Science Shelf!
            CreateBox("VolcanoBoard", room.transform, new Vector3(8.48f, 1.00f, 0.85f), new Vector3(0.62f, 0.05f, 0.85f), mats["Grass"], false);
            CreateMeshObject("VolcanoCone", room.transform, treeConeMesh, mats["MountainRock"], new Vector3(8.48f, 1.03f, 0.85f), new Vector3(0.45f, 0.52f, 0.45f), Vector3.zero, false);
            CreateSphere("VolcanoCraterGlow", room.transform, new Vector3(8.48f, 1.54f, 0.85f), new Vector3(0.14f, 0.08f, 0.14f), mats["GoBagOrange"], false);

            // Wall-Mounted Red Fire Extinguisher Cabinet & White First-Aid Wall Box (near Exit Door!)
            CreateBox("WallExtinguisherCab", room.transform, new Vector3(3.15f, 1.55f, -6.36f), new Vector3(0.55f, 0.92f, 0.24f), mats["FirstAidRed"], false);
            CreateBox("WallExtinguisherGlass", room.transform, new Vector3(3.15f, 1.55f, -6.23f), new Vector3(0.40f, 0.72f, 0.03f), mats["Glass"], false);
            CreateBox("WallFirstAidCab", room.transform, new Vector3(-3.15f, 1.65f, -6.36f), new Vector3(0.62f, 0.62f, 0.20f), mats["White"], false);
            CreateBox("WallFirstAidCrossH", room.transform, new Vector3(-3.15f, 1.65f, -6.25f), new Vector3(0.32f, 0.10f, 0.02f), mats["FirstAidRed"], false);
            CreateBox("WallFirstAidCrossV", room.transform, new Vector3(-3.15f, 1.65f, -6.25f), new Vector3(0.10f, 0.32f, 0.02f), mats["FirstAidRed"], false);

            // Framed Classroom Windows with Wooden Sills & Horizontal Blinds on South Wall!
            float[] winX = { -5.2f, 5.2f };
            for (int w = 0; w < 2; w++)
            {
                CreateBox($"WinFrameTop_{w}", room.transform, new Vector3(winX[w], 3.12f, -6.42f), new Vector3(3.65f, 0.12f, 0.18f), mats["OakWood"], false);
                CreateBox($"WinSill_{w}", room.transform, new Vector3(winX[w], 1.38f, -6.40f), new Vector3(3.68f, 0.12f, 0.24f), mats["OakWood"], false);
                CreateBox($"WinBlinds_{w}", room.transform, new Vector3(winX[w], 2.90f, -6.42f), new Vector3(3.45f, 0.34f, 0.06f), mats["WallCream"], false);
            }

            // Classroom Structural Ceiling Beams, 4 Recessed Fluorescent Panels & 2 SPINNING Ceiling Fans (stop on blackout!)
            for (int bm = -1; bm <= 1; bm++)
                CreateBox($"CeilingBeam_{bm + 1}", room.transform, new Vector3(bm * 5.2f, 4.05f, 0f), new Vector3(0.32f, 0.24f, 13.1f), mats["White"], false);

            Vector3[] fanSpots = { new Vector3(-3.8f, 3.85f, 0.5f), new Vector3(3.8f, 3.85f, 0.5f) };
            for (int f = 0; f < fanSpots.Length; f++)
            {
                GameObject fan = new GameObject($"ClassroomFan_{f}");
                fan.transform.SetParent(room.transform, false);
                fan.transform.localPosition = fanSpots[f];
                CreateCylinder("FanRod", fan.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.08f, 0.25f, 0.08f), mats["SilverMetal"], false);

                GameObject hub = new GameObject("FanBladesHub");
                hub.transform.SetParent(fan.transform, false);
                CreateCylinder("FanHub", hub.transform, Vector3.zero, new Vector3(0.34f, 0.12f, 0.34f), mats["White"], false);
                CreateBox("FanBladeA", hub.transform, Vector3.zero, new Vector3(2.05f, 0.04f, 0.22f), mats["White"], false);
                CreateBox("FanBladeB", hub.transform, Vector3.zero, new Vector3(0.22f, 0.04f, 2.05f), mats["White"], false);

                CeilingFanSpinner spinner = fan.AddComponent<CeilingFanSpinner>();
                spinner.bladesHub = hub.transform;
                spinner.normalSpinSpeed = f == 0 ? 245f : -230f;

                ShakeableObject fsh = fan.AddComponent<ShakeableObject>();
                fsh.motionType = ShakeMotionType.Sway;
                fsh.rotationAmplitude = 18f;
                fsh.frequency = 6f;
            }
            for (int fl = 0; fl < 4; fl++)
            {
                float fx = fl % 2 == 0 ? -4.8f : 4.8f;
                float fz = fl < 2 ? 3.2f : -2.6f;
                CreateBox($"CeilingLightPanel_{fl}", room.transform, new Vector3(fx, 4.10f, fz), new Vector3(2.4f, 0.08f, 0.45f), mats["LampGlow"], false);
            }

            // Welcome Mat, Sanitizer Stand & Classroom Trash Bin near Exit Door
            CreateBox("ClassroomWelcomeMat", room.transform, new Vector3(0f, 0.13f, -5.65f), new Vector3(2.2f, 0.03f, 1.1f), mats["Rug"], false);
            CreateCylinder("SanitizerStand", room.transform, new Vector3(2.2f, 0.65f, -5.9f), new Vector3(0.18f, 0.60f, 0.18f), mats["White"], false);
            CreateCylinder("TrashBin", room.transform, new Vector3(-2.3f, 0.35f, -5.9f), new Vector3(0.42f, 0.34f, 0.42f), mats["SchoolTrim"], false);

            // 10 Detailed Student Desks & Chairs with Open Notebooks, Pencils, Water Tumblers & Hanging Backpacks!
            Vector3[] deskSpots = {
                new Vector3(-5.8f, 0f, 2.2f),  new Vector3(-2.8f, 0f, 2.2f),  new Vector3(3.0f, 0f, 2.2f),  new Vector3(6.0f, 0f, 2.2f),
                new Vector3(-5.8f, 0f, -0.4f), new Vector3(3.0f, 0f, -0.4f),  new Vector3(6.0f, 0f, -0.4f),
                new Vector3(-5.8f, 0f, -3.0f), new Vector3(3.0f, 0f, -3.0f),  new Vector3(6.0f, 0f, -3.0f)
            };
            Material[] notebookColors = { mats["ShirtBlue"], mats["ShirtCoral"], mats["SupplyGold"], mats["SafeGreen"], mats["ShirtPurple"] };
            Material[] bagColors = { mats["GoBagOrange"], mats["ShirtBlue"], mats["ShirtTeal"], mats["ShirtCoral"], mats["ShirtPurple"] };
            for (int i = 0; i < deskSpots.Length; i++)
            {
                Vector3 d = deskSpots[i];
                // Desk surface + 4 metallic legs + notebook + pencil + water tumbler + chair + hanging backpack!
                CreateBox($"StudentDeskTop_{i}", room.transform, d + new Vector3(0f, 0.74f, 0f), new Vector3(1.55f, 0.10f, 0.88f), mats["OakWood"]);
                CreateBox($"DeskShelf_{i}", room.transform, d + new Vector3(0f, 0.54f, 0f), new Vector3(1.38f, 0.05f, 0.72f), mats["DarkWood"], false);
                CreateBox($"DeskLegFL_{i}", room.transform, d + new Vector3(-0.68f, 0.38f, 0.36f), new Vector3(0.08f, 0.70f, 0.08f), mats["SilverMetal"], false);
                CreateBox($"DeskLegFR_{i}", room.transform, d + new Vector3(0.68f, 0.38f, 0.36f), new Vector3(0.08f, 0.70f, 0.08f), mats["SilverMetal"], false);
                CreateBox($"DeskLegBL_{i}", room.transform, d + new Vector3(-0.68f, 0.38f, -0.36f), new Vector3(0.08f, 0.70f, 0.08f), mats["SilverMetal"], false);
                CreateBox($"DeskLegBR_{i}", room.transform, d + new Vector3(0.68f, 0.38f, -0.36f), new Vector3(0.08f, 0.70f, 0.08f), mats["SilverMetal"], false);
                CreateBox($"DeskNotebook_{i}", room.transform, d + new Vector3(-0.22f, 0.81f, 0.04f), new Vector3(0.34f, 0.04f, 0.25f), notebookColors[i % notebookColors.Length], false);
                CreateBox($"DeskPencil_{i}", room.transform, d + new Vector3(0.20f, 0.80f, 0.05f), new Vector3(0.22f, 0.02f, 0.03f), mats["SupplyGold"], false);
                CreateCylinder($"DeskTumbler_{i}", room.transform, d + new Vector3(0.54f, 0.88f, 0.22f), new Vector3(0.09f, 0.11f, 0.09f), mats["WaterBlue"], false);
                // Student Chair + Backpack hung cleanly on chair back
                CreateBox($"StudentChairSeat_{i}", room.transform, d + new Vector3(0f, 0.44f, -0.68f), new Vector3(0.52f, 0.07f, 0.48f), mats["SchoolTrim"], false);
                CreateBox($"StudentChairBack_{i}", room.transform, d + new Vector3(0f, 0.76f, -0.88f), new Vector3(0.52f, 0.56f, 0.07f), mats["SchoolTrim"], false);
                CreateBox($"ChairBackpack_{i}", room.transform, d + new Vector3(0f, 0.62f, -1.04f), new Vector3(0.36f, 0.42f, 0.18f), bagColors[i % bagColors.Length], false);
            }

            // Sturdy Center Student Desk (Safe Spot A) + Heavy Teacher's Desk (Safe Spot B) + Exit Door + School Elevator Trap
            CoverTable coverTable = BuildReusableCoverTable(room.transform, new Vector3(0f, 0.12f, 0.3f), "STURDY STUDENT DESK", mats["OakWood"], new Vector3(2.4f, 0.88f, 1.45f),
                "School Drill Safe Spot! Drop under your sturdy student desk and grip the legs firmly until shaking stops!");
            BuildCustomSafeSpot(room.transform, new Vector3(-4.6f, 0.12f, 3.5f), "HEAVY TEACHER'S DESK",
                "DROP, COVER & HOLD ON (Under Heavy Teacher's Desk)",
                "Backup School Safe Spot! A heavy hardwood teacher's desk away from windows shields you from falling classroom lights!", 1.4f, new Vector3(0f, 0.05f, -1.6f));
            ExitDoor exitDoor = BuildReusableExitDoor(room.transform, new Vector3(0f, 0.12f, -6.6f), 180f, "STAIRS / EXIT ->");
            BuildReusableElevatorTrap(room.transform, new Vector3(6.4f, 0.12f, -6.32f), 0f, "SCHOOL ELEVATOR");

            // Classroom Falling Ceilings, Fluorescent Lights, Tipping Steel Locker, Bookshelf, Shattering Windows
            AddFallingProp("Falling_Fluorescent_1", room.transform, new Vector3(-3.2f, 3.95f, 1.5f), new Vector3(2.2f, 0.14f, 0.35f), mats["LampGlow"], 1.2f, new Vector3(0.6f, -1f, -0.5f), "Hanging Classroom Light");
            AddFallingProp("Falling_CeilingPanel_1", room.transform, new Vector3(3.4f, 4.02f, -0.8f), new Vector3(1.8f, 0.12f, 1.8f), mats["CeilingTile"], 2.3f, new Vector3(-0.8f, -1.2f, 0.4f), "Ceiling Acoustic Tile");
            AddFallingProp("Tipping_SchoolLocker", room.transform, new Vector3(-8.2f, 1.15f, -0.5f), new Vector3(0.65f, 2.2f, 1.5f), mats["SchoolTrim"], 1.5f, new Vector3(3.8f, 0.2f, 0f), "Tipping Classroom Locker");
            AddFallingProp("Falling_Bookshelf", room.transform, new Vector3(8.3f, 1.3f, 3.2f), new Vector3(0.55f, 2.4f, 1.8f), mats["DarkWood"], 1.8f, new Vector3(-3.4f, 0.2f, 0f), "Classroom Bookshelf");
            AddFallingProp("Falling_ClassroomTV", room.transform, new Vector3(6.0f, 2.9f, 6.15f), new Vector3(1.5f, 0.95f, 0.16f), mats["Tire"], 3.1f, new Vector3(0f, -0.5f, -2.6f), "Wall-Mounted Classroom TV");
            AddShatteringGlass("Classroom_Window_L", room.transform, new Vector3(-5.2f, 2.25f, -6.76f), new Vector3(3.4f, 1.65f, 0.08f), 1.6f);
            AddShatteringGlass("Classroom_Window_R", room.transform, new Vector3(5.2f, 2.25f, -6.76f), new Vector3(3.4f, 1.65f, 0.08f), 2.8f);

            // UNIQUE SCHOOL HAZARD: Science Lab Chemical Spill outside Science Wing!
            CreateBox("ChemSpill_Puddle", env.transform, new Vector3(-22f, 0.09f, -16f), new Vector3(4.2f, 0.05f, 3.6f), mats["SafeGreen"], false);
            CreateCylinder("ChemSpill_Flask1", env.transform, new Vector3(-21.2f, 0.28f, -15.6f), new Vector3(0.32f, 0.35f, 0.32f), mats["Glass"], false).transform.localRotation = Quaternion.Euler(78f, 20f, 0f);
            BuildUniqueHazardZone("School_ScienceLab_ChemSpill", env.transform, new Vector3(-22f, 0.08f, -16f), new Vector3(4.8f, 2.8f, 4.4f),
                "SCIENCE LAB CHEMICAL SPILL",
                "Earthquakes shatter lab glassware and spill toxic chemicals! Stay well upwind and report chemical spills to school responders!",
                16f, 35, false, null, 0f, false, true, new Color(0.28f, 0.96f, 0.34f, 0.52f));

            // Interior Classroom Lights & Ceiling Dust
            GameObject l1Obj = new GameObject("ClassroomLight_1"); l1Obj.transform.SetParent(room.transform); l1Obj.transform.localPosition = new Vector3(-3f, 3.5f, 0f);
            Light light1 = l1Obj.AddComponent<Light>(); light1.type = LightType.Point; light1.range = 16f; light1.intensity = 4.6f;
            GameObject l2Obj = new GameObject("ClassroomLight_2"); l2Obj.transform.SetParent(room.transform); l2Obj.transform.localPosition = new Vector3(3.5f, 3.5f, 0f);
            Light light2 = l2Obj.AddComponent<Light>(); light2.type = LightType.Point; light2.range = 16f; light2.intensity = 4.0f;
            ParticleSystem dust = CreateDustParticles("Classroom_Dust", room.transform, new Vector3(0f, 3.6f, 0f), new Vector3(12f, 0.4f, 9f), new Color(0.82f, 0.78f, 0.70f, 0.48f), 22f, false);

            // 4 Supplies inside Classroom
            List<EmergencySupplyItem> supplies = BuildStandard4Supplies(room.transform,
                new Vector3(-4.2f, 1.15f, 4.2f), new Vector3(6.6f, 0.75f, 3.8f),
                new Vector3(-6.2f, 0.75f, -3.5f), new Vector3(6.2f, 0.75f, -3.5f));

            // --- ENHANCED ALL-SCHOOL CAMPUS ARCHITECTURE AROUND COURTYARD ---
            // 1. Main Academic Building Exterior Superstructure (2nd Floor + Pitched Roof + Front Veranda above Room 204!)
            BuildMainSchoolUpperExterior(room.transform);

            // 2. Left 2-Story Science & STEM School Building (DepEd Philippine School Architecture!)
            BuildDetailedSchoolWing("Science_STEM_SchoolWing", env.transform, new Vector3(-36f, 0f, -8f), 0f,
                22f, 14f, mats["SchoolWall"], mats["SchoolTrim"], "SCIENCE & STEM SCHOOL BUILDING", false);

            // 3. Right 2-Story Walk-in School Library Reading Hall & School Clinic Wing!
            BuildSchoolLibraryAndClinicWing("Library_Clinic_SchoolWing", env.transform, new Vector3(36f, 0f, -8f));

            // 4. South-East Enhanced School Canteen & Dining Pavilion (Menu Board, Food Warmer Trays, Drink Cooler, Handwash & Tables!)
            BuildSchoolCanteenPavilion("School_Canteen_Hall", env.transform, new Vector3(38f, 0f, -38f));

            // 5. North-East 2-Story Junior High & Grade School Annex Building
            BuildDetailedSchoolWing("JuniorHigh_SchoolAnnex", env.transform, new Vector3(36f, 0f, 22f), 180f,
                22f, 13f, mats["SchoolWall"], mats["ShirtBlue"], "GRADE SCHOOL & JUNIOR HIGH ANNEX", false);

            // 6. Grand Campus Entrance Archway at South School Gate
            BuildSchoolEntranceArch(env.transform, new Vector3(0f, 0f, -55.5f));

            // 7. GRAND CENTER-CAMPUS PHILIPPINE FLAGPOLE MONUMENT (Watawat ng Pilipinas right in center of courtyard!)
            BuildCampusCenterPhilippineFlagpole(env.transform, new Vector3(0f, 0.08f, -21.5f));

            // 8. ENHANCED PHILIPPINE SCHOOL CAMPUS DETAILS (Covered Walkways, Flag Ceremony PA Stage, Guardhouse, Benches & Flower Beds!)
            EnhanceSchoolCampusDetails(env.transform);

            BuildSchoolPlayground(env.transform, new Vector3(-36f, 0f, -38f));
            BuildSchoolPracticeHalfCourt(env.transform, new Vector3(-24.0f, 0f, -37.5f));
            BuildSchoolGymnasium(env.transform, new Vector3(-44f, 0f, 22f));
            BuildDamagedStructure(env.transform, new Vector3(-28f, 0f, -20f), true);
            BuildFallenPoleWithLiveWires("School_FallenPole", env.transform, new Vector3(26f, 0f, -24f), 25f, true);
            BuildBrokenRoadPatch("School_BrokenRoad", env.transform, new Vector3(-6f, 0.05f, -61f), 12f);
            BuildEmergencySirenTower(env.transform, new Vector3(-16f, 0f, -18f));
            BuildRescueHelicopter("School_Rescue_Heli", env.transform);
            BuildPostQuakeFire("School_LabFire", env.transform, new Vector3(-25f, 0.08f, -10f), "Science Lab Electrical Fire");
            BuildJammedSupplyGate("School_JammedLocker", env.transform, new Vector3(18f, 0.08f, -16f), 0f, "Jammed School Clinic Gate");
            BuildAmbientBirdFlock(env.transform, new Vector3(0f, 22f, -24f), 32f);

            // School Courtyard Evacuation Safe Zone (includeFlagpole = false so Campus has ONE grand center flagpole only!)
            SafeZoneTrigger safeZone = BuildEvacuationCenter(env.transform, new Vector3(0f, 0f, -38f), true, false);
            BuildAmbulance("School_Ambulance", env.transform, new Vector3(-16f, 0f, -45f), 25f);
            BuildFireTruck("School_FireTruck", env.transform, new Vector3(17f, 0f, -45f), -25f);
            BuildTrafficCar("SchoolBus_1", env.transform, new Vector3(-32f, 0f, -62f), 1, mats["ShirtYellow"]);
            BuildTrafficCar("ParentCar_1", env.transform, new Vector3(36f, 0f, -62f), -1, mats["CarNavy"]);

            BuildEvacArrowStrip(env.transform, new[] {
                new Vector3(0f, 0f, -9.5f), new Vector3(4.5f, 0f, -16.5f), new Vector3(4.5f, 0f, -25.5f), new Vector3(0f, 0f, -32.5f)
            });

            // Tall Campus Trees surrounding the Basketball Court & Courtyard Perimeter
            Vector3[] trees = { new Vector3(-22f, 0f, -52f), new Vector3(22f, 0f, -52f), new Vector3(-55f, 0f, -25f), new Vector3(55f, 0f, -25f), new Vector3(0f, 0f, 24f), new Vector3(-18f, 0f, 18f), new Vector3(18f, 0f, 18f) };
            for (int i = 0; i < trees.Length; i++) BuildTree($"CampusTree_{i}", env.transform, trees[i], 1.15f);

            // Full Lively Classroom Roster: Teacher Ms. Dizon (DepEd Teacher Uniform) + 10 Students in Matching Philippine School Uniforms!
            // Every student stands at attention with right hand over heart during Lupang Hinirang, then performs DROP, COVER & HOLD ON when the earthquake strikes!
            Material stShirt = mats["StudentUniformWhite"];
            Material stBottom = mats["StudentUniformNavy"];
            Material tcShirt = mats["TeacherUniformBlouse"];
            Material tcBottom = mats["TeacherUniformSlacks"];

            AddLocCitizen("Teacher_MsDizon", env.transform, new Vector3(-4.6f, 0.12f, 3.6f), "Teacher Ms. Dizon", tcShirt, tcBottom, 0.98f, false, safeZone, SchoolUniformRole.Teacher);
            AddLocCitizen("Student_Paolo", env.transform, new Vector3(-5.8f, 0.12f, 1.35f), "Student Paolo", stShirt, stBottom, 0.88f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Student_Trixie", env.transform, new Vector3(-2.8f, 0.12f, 1.35f), "Student Trixie", stShirt, stBottom, 0.86f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Student_Miguel", env.transform, new Vector3(3.0f, 0.12f, 1.35f), "Student Miguel", stShirt, stBottom, 0.90f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Student_Bianca", env.transform, new Vector3(6.0f, 0.12f, 1.35f), "Student Bianca", stShirt, stBottom, 0.85f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Student_Joshua", env.transform, new Vector3(-5.8f, 0.12f, -1.25f), "Student Joshua", stShirt, stBottom, 0.89f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Student_Hannah", env.transform, new Vector3(3.0f, 0.12f, -1.25f), "Student Hannah", stShirt, stBottom, 0.84f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Student_Raffy", env.transform, new Vector3(6.0f, 0.12f, -1.25f), "Student Raffy", stShirt, stBottom, 0.88f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Student_Kyla", env.transform, new Vector3(-5.8f, 0.12f, -3.85f), "Student Kyla", stShirt, stBottom, 0.86f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Student_Marco", env.transform, new Vector3(3.0f, 0.12f, -3.85f), "Student Marco", stShirt, stBottom, 0.91f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Student_Sofia", env.transform, new Vector3(6.0f, 0.12f, -3.85f), "Student Sofia", stShirt, stBottom, 0.85f, true, safeZone, SchoolUniformRole.Student);

            // Courtyard Morning Flag Ceremony Formation (Teacher Sir Reyes + 6 Uniformed Students facing the Philippine Flagpole!)
            AddLocCitizen("Teacher_SirReyes", env.transform, new Vector3(-4.8f, 0.08f, -24.8f), "Teacher Sir Reyes", tcShirt, tcBottom, 1.00f, false, safeZone, SchoolUniformRole.Teacher);
            AddLocCitizen("Courtyard_Student_Lian", env.transform, new Vector3(-2.6f, 0.08f, -26.2f), "Student Lian", stShirt, stBottom, 0.86f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Courtyard_Student_Kenji", env.transform, new Vector3(0.0f, 0.08f, -26.2f), "Student Kenji", stShirt, stBottom, 0.89f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Courtyard_Student_Aira", env.transform, new Vector3(2.6f, 0.08f, -26.2f), "Student Aira", stShirt, stBottom, 0.85f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Courtyard_Student_Gelo", env.transform, new Vector3(-2.6f, 0.08f, -28.4f), "Student Gelo", stShirt, stBottom, 0.88f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Courtyard_Student_Mika", env.transform, new Vector3(0.0f, 0.08f, -28.4f), "Student Mika", stShirt, stBottom, 0.84f, true, safeZone, SchoolUniformRole.Student);
            AddLocCitizen("Courtyard_Student_Nico", env.transform, new Vector3(2.6f, 0.08f, -28.4f), "Student Nico", stShirt, stBottom, 0.90f, true, safeZone, SchoolUniformRole.Student);

            // Philippine National Anthem ("Lupang Hinirang") Morning Flag Ceremony Controller
            GameObject ceremonyObj = new GameObject("School_FlagCeremony_Controller");
            ceremonyObj.transform.SetParent(env.transform);
            SchoolFlagCeremonyController ceremony = ceremonyObj.AddComponent<SchoolFlagCeremonyController>();
            ceremony.anthemClip = LoadAudio("BGM_LupangHinirang.wav");
            ceremony.classroomFlagPos = new Vector3(-7.75f, 0.12f, 5.45f);
            ceremony.courtyardFlagPos = new Vector3(0f, 0.08f, -21.5f);
            ceremony.anthemVolume = 0.78f;

            // 6 Rescuable School NPCs (4 Escort + 2 Carry-to-Safety!) — Matching School Student & Faculty Uniforms!
            List<RescueNPC> npcs = new List<RescueNPC>();
            GameObject npcRoot = new GameObject("School_Rescue_NPCs");
            npcRoot.transform.SetParent(env.transform);
            npcs.Add(BuildSingleNPC("School_ClassmateAna", npcRoot.transform, new Vector3(-16f, 0.08f, -16f), "Classmate Ana", "I ran out of the hallway — please guide me to the Courtyard Safe Zone!", "Walk calmly in single file during school evacuations.", stShirt, stBottom, 0.88f, false, 150, SchoolUniformRole.Student));
            npcs.Add(BuildSingleNPC("School_LibrarianTess", npcRoot.transform, new Vector3(25f, 0.08f, -16f), "Librarian Ms. Tess", "Books fell off every library shelf! Let's head to the Safe Zone!", "Stay away from tall unsecured bookshelves during quakes.", tcShirt, tcBottom, 0.96f, false, 150, SchoolUniformRole.Teacher));
            npcs.Add(BuildSingleNPC("School_CoachGabe", npcRoot.transform, new Vector3(-35f, 0.08f, 14f), "Coach Gabe", "I cleared the basketball court! Lead the way to the assembly plaza!", "Open courts are safe holding spots until assembly check-in.", mats["TeacherUniformTrim"], tcBottom, 1.03f, false, 150, SchoolUniformRole.PECoach));
            npcs.Add(BuildSingleNPC("School_CanteenLola", npcRoot.transform, new Vector3(28f, 0.08f, -35f), "Canteen Ate Rose", "I turned off the kitchen stove before evacuating! Guide me to safety!", "Turning off stoves prevents secondary post-quake fires.", mats["ShirtYellow"], mats["PantsDark"], 0.95f));
            npcs.Add(BuildSingleNPC("School_CarryLeo", npcRoot.transform, new Vector3(-22f, 0.08f, -34f), "Injured Classmate Leo", "I twisted my ankle on the stairs — thank you for carrying me to safety!", "Carry injured classmates gently to the School Clinic / Safe Zone.", stShirt, stBottom, 0.86f, true, 250, SchoolUniformRole.Student));
            npcs.Add(BuildSingleNPC("School_CarryMaya", npcRoot.transform, new Vector3(-38f, 0.08f, -44f), "Little Maya (Kindergartner)", "I'm scared of the loud bell! Thank you for carrying me to Teacher!", "Young children need calm carrying & reassurance during drills.", stShirt, stBottom, 0.70f, true, 250, SchoolUniformRole.Student));

            // Rubble-Trapped & Panicking School Side Objectives (Students wear the exact same matching school uniform!)
            GameObject sideRoot = new GameObject("School_Side_Objectives");
            sideRoot.transform.SetParent(env.transform);
            AddLocRubble("Rubble_Jomar", sideRoot.transform, new Vector3(36f, 0.08f, -17.5f), "Classmate Jomar",
                stShirt, 0.88f, safeZone, "VO_RubbleHelp1.wav", SchoolUniformRole.Student);
            AddLocRubble("Rubble_JanitorBen", sideRoot.transform, new Vector3(32f, 0.08f, -45.5f), "Janitor Mang Ben",
                mats["ShirtBlue"], 0.98f, safeZone, "VO_RubbleHelp2.wav");

            AddLocPanicker("Panic_StudentCarlo", sideRoot.transform, new Vector3(-12f, 0.08f, -22f), "Panicking Student Carlo",
                "Damaged Science Wing", new Vector3(-28f, 0.08f, -14f), safeZone.transform.position + new Vector3(-3f, 0f, 3f), stShirt, SchoolUniformRole.Student);
            AddLocPanicker("Panic_StudentRina", sideRoot.transform, new Vector3(14f, 0.08f, -25f), "Panicking Student Rina",
                "Live Campus Wires", new Vector3(26f, 0.08f, -24f), safeZone.transform.position + new Vector3(3f, 0f, 3f), stShirt, SchoolUniformRole.Student);

            // Mission 5 Relief Crates & Mission 6 Hazard Sites
            GameObject m5Root = new GameObject("School_Relief_Crates"); m5Root.transform.SetParent(env.transform);
            List<ReliefSupplyCrate> crates = new List<ReliefSupplyCrate>
            {
                BuildSingleReliefCrate("School_Crate_Clinic", m5Root.transform, new Vector3(35f, 0.45f, -16.5f), "School Clinic Med Crate", "School clinics store trauma kits & splints for students!", mats["FirstAidRed"]),
                BuildSingleReliefCrate("School_Crate_Canteen", m5Root.transform, new Vector3(36f, 0.45f, -31.5f), "Canteen Water & Food Crate", "Clean water and biscuits keep students energized at assembly!", mats["WaterBlue"]),
                BuildSingleReliefCrate("School_Crate_Gym", m5Root.transform, new Vector3(-40f, 0.45f, 15.5f), "Emergency Blankets Crate", "Sports gyms store emergency mats & whistles for disasters!", mats["GoBagOrange"])
            };

            GameObject m6Root = new GameObject("School_Hazard_Sites"); m6Root.transform.SetParent(env.transform);
            List<HazardWarningPoint> hazards = new List<HazardWarningPoint>
            {
                BuildSingleHazardPoint("School_Haz_Science", m6Root.transform, new Vector3(-28f, 0.1f, -13.5f), "Damaged Science Wing", "Cordoning off cracked lab buildings prevents chemical & debris injuries!"),
                BuildSingleHazardPoint("School_Haz_Pole", m6Root.transform, new Vector3(26f, 0.1f, -21.5f), "Sparking Campus Power Pole", "Warning cones keep students far away from live fallen wires!"),
                BuildSingleHazardPoint("School_Haz_Road", m6Root.transform, new Vector3(-6f, 0.1f, -57.5f), "Cracked School Bus Lane", "Marking buckled roads protects arriving emergency ambulances!")
            };

            PlayerController player = BuildPlayer(new Vector3(0.4f, 0.18f, -3.2f));
            FinalizeLocationScene(scene, "Level_School", "LEVEL 2: SCHOOL CAMPUS", "Room 204 classroom", "sturdy classroom desk",
                "Exit Room 204 via the Emergency Stairs Door (NEVER the school elevator!), survive the aftershock, and assemble at the Courtyard Safe Zone!",
                "Science Wing, Library, Canteen, Playground & Basketball Court", "School Clinic, Canteen & Gym",
                "Damaged Science Wing, Sparking Campus Pole & Cracked Bus Lane",
                true, new Bounds(new Vector3(0f, 2f, 0f), new Vector3(18.4f, 6f, 13.4f)),
                new Vector3(0f, 0f, -18f), 14f, false,
                player, coverTable, exitDoor, safeZone, light1, light2, dust, supplies, npcs, crates, hazards,
                new Vector3(-34f, 22f, -52f), new Vector3(4f, 11f, -20f), new Vector3(0f, 2f, -15f), new Vector3(0f, 2f, 0f));
        }

        // =========================================================================
        // LEVEL 3: SHOPPING MALL (Level_Mall.unity)
        // =========================================================================

        private static void BuildLevel_Mall()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironmentLighting();

            GameObject env = new GameObject("Shopping_Mall_Environment");
            CreateBox("Parking_Asphalt", env.transform, new Vector3(0f, -0.5f, 0f), new Vector3(180f, 1f, 180f), mats["Road"]);
            CreateBox("Plaza_Sidewalk", env.transform, new Vector3(0f, 0.04f, -16f), new Vector3(70f, 0.08f, 14f), mats["Sidewalk"]);
            AddPerimeterBoundary(env.transform, 86f);
            BuildSkyClouds(env.transform);

            // --- GRAND ULTRA-ENHANCED 3-STORY SHOPPING MALL ATRIUM (X: -12.5..12.5, Z: -9.5..9.5, Height: 11.4m!) ---
            GameObject mall = new GameObject("Mall_Atrium_Interior");
            mall.transform.SetParent(env.transform);
            CreateBox("Atrium_Floor", mall.transform, new Vector3(0f, 0.06f, 0f), new Vector3(25.4f, 0.12f, 19.4f), mats["Sidewalk"]);
            // Luxury Checkered Marble Floor Tiles & Gold Inlaid Walkways!
            for (int gx = -5; gx <= 5; gx++)
            {
                for (int gz = -4; gz <= 4; gz++)
                {
                    if ((gx + gz) % 2 == 0)
                        CreateBox($"MarbleTile_{gx}_{gz}", mall.transform, new Vector3(gx * 2.2f, 0.124f, gz * 2.1f), new Vector3(2.12f, 0.012f, 2.02f), mats["WallCream"], false);
                }
            }
            CreateBox("FloorTrim_L", mall.transform, new Vector3(-2.6f, 0.128f, 0f), new Vector3(0.20f, 0.016f, 18.6f), mats["SupplyGold"], false);
            CreateBox("FloorTrim_R", mall.transform, new Vector3(2.6f, 0.128f, 0f), new Vector3(0.20f, 0.016f, 18.6f), mats["SupplyGold"], false);
            CreateBox("FloorCrossTrim_N", mall.transform, new Vector3(0f, 0.128f, 3.0f), new Vector3(24.0f, 0.016f, 0.20f), mats["SupplyGold"], false);
            CreateBox("FloorCrossTrim_S", mall.transform, new Vector3(0f, 0.128f, -5.8f), new Vector3(24.0f, 0.016f, 0.20f), mats["SupplyGold"], false);

            // Vaulted 3-Story High Ceiling (11.4m) + Steel-Trussed Glass Skylight + Warm LED Perimeter Cove Lights!
            CreateBox("Atrium_RoofL", mall.transform, new Vector3(-8.4f, 11.4f, 0f), new Vector3(8.8f, 0.35f, 19.6f), mats["White"]);
            CreateBox("Atrium_RoofR", mall.transform, new Vector3(8.4f, 11.4f, 0f), new Vector3(8.8f, 0.35f, 19.6f), mats["White"]);
            CreateBox("Skylight_Glass", mall.transform, new Vector3(0f, 11.45f, 0f), new Vector3(8.4f, 0.12f, 19.0f), mats["Glass"], false);
            CreateBox("Skylight_Ridge", mall.transform, new Vector3(0f, 11.35f, 0f), new Vector3(0.26f, 0.28f, 19.0f), mats["SilverMetal"], false);
            CreateBox("Skylight_LED_L", mall.transform, new Vector3(-4.15f, 11.22f, 0f), new Vector3(0.14f, 0.10f, 18.8f), mats["LampGlow"], false);
            CreateBox("Skylight_LED_R", mall.transform, new Vector3(4.15f, 11.22f, 0f), new Vector3(0.14f, 0.10f, 18.8f), mats["LampGlow"], false);
            for (int tr = 0; tr < 7; tr++)
                CreateBox($"Skylight_Truss_{tr}", mall.transform, new Vector3(0f, 11.32f, -8.4f + tr * 2.8f), new Vector3(8.6f, 0.20f, 0.22f), mats["SilverMetal"], false);

            // 3 Ornate Multi-Tier Crystal Atrium Chandeliers along Skylight Spine (sway during quake!)
            float[] chandZ = { -5.2f, 0.0f, 5.2f };
            for (int ch = 0; ch < chandZ.Length; ch++)
            {
                GameObject chan = new GameObject($"GrandChandelier_{ch}");
                chan.transform.SetParent(mall.transform, false);
                chan.transform.localPosition = new Vector3(0f, 11.15f, chandZ[ch]);
                CreateCylinder("ChanRod", chan.transform, new Vector3(0f, -0.45f, 0f), new Vector3(0.08f, 0.45f, 0.08f), mats["SupplyGold"], false);
                CreateCylinder("ChanTier1", chan.transform, new Vector3(0f, -0.95f, 0f), new Vector3(1.65f, 0.14f, 1.65f), mats["LampGlow"], false);
                CreateCylinder("ChanGoldRing1", chan.transform, new Vector3(0f, -0.95f, 0f), new Vector3(1.75f, 0.06f, 1.75f), mats["SupplyGold"], false);
                CreateCylinder("ChanTier2", chan.transform, new Vector3(0f, -1.28f, 0f), new Vector3(1.05f, 0.14f, 1.05f), mats["LampGlow"], false);
                ShakeableObject csh = chan.AddComponent<ShakeableObject>();
                csh.motionType = ShakeMotionType.Sway;
                csh.rotationAmplitude = 14f;
                csh.frequency = 5.5f;
            }

            // Full 3-Story Perimeter Walls (Height: 11.4m)
            CreateBox("Mall_WallN", mall.transform, new Vector3(0f, 5.7f, 9.6f), new Vector3(25.4f, 11.4f, 0.35f), mats["WallCream"]);
            CreateBox("Mall_WallW", mall.transform, new Vector3(-12.6f, 5.7f, 0f), new Vector3(0.35f, 11.4f, 19.4f), mats["WallCream"]);
            CreateBox("Mall_WallE", mall.transform, new Vector3(12.6f, 5.7f, 0f), new Vector3(0.35f, 11.4f, 19.4f), mats["WallCream"]);
            CreateBox("Mall_WallSL", mall.transform, new Vector3(-6.9f, 5.7f, -9.6f), new Vector3(11.4f, 11.4f, 0.35f), mats["WallCream"]);
            CreateBox("Mall_WallSR", mall.transform, new Vector3(6.9f, 5.7f, -9.6f), new Vector3(11.4f, 11.4f, 0.35f), mats["WallCream"]);
            CreateBox("Mall_WallSTop", mall.transform, new Vector3(0f, 7.3f, -9.6f), new Vector3(2.8f, 8.2f, 0.35f), mats["WallCream"]);

            // WALKABLE 2ND FLOOR MEZZANINE DECK (Solid Floors + Solid Glass Railings + Glowing Underside LED Strips!)
            // Top walkable surface of all 4 2nd-floor decks = Y: 3.94m!
            CreateBox("Mezzanine_W", mall.transform, new Vector3(-10.5f, 3.80f, 0f), new Vector3(4.0f, 0.28f, 19.0f), mats["White"]);
            CreateBox("MezzLED_W", mall.transform, new Vector3(-8.52f, 3.64f, 0f), new Vector3(0.12f, 0.08f, 18.8f), mats["LampGlow"], false);
            // Leave a clean 2.2m entry gap at North-West (z: +4.1..+6.3) so players step smoothly onto Flight-2 Stairs (2F -> 3F)!
            CreateBox("MezzGlass_W_N", mall.transform, new Vector3(-8.55f, 4.44f, 0.5f), new Vector3(0.10f, 1.00f, 7.2f), mats["Glass"]);
            CreateBox("MezzRail_W_N", mall.transform, new Vector3(-8.55f, 4.96f, 0.5f), new Vector3(0.14f, 0.08f, 7.4f), mats["SupplyGold"], false);

            CreateBox("Mezzanine_E", mall.transform, new Vector3(10.5f, 3.80f, 0f), new Vector3(4.0f, 0.28f, 19.0f), mats["White"]);
            CreateBox("MezzLED_E", mall.transform, new Vector3(8.52f, 3.64f, 0f), new Vector3(0.12f, 0.08f, 18.8f), mats["LampGlow"], false);
            CreateBox("MezzGlass_E", mall.transform, new Vector3(8.55f, 4.44f, 0.6f), new Vector3(0.10f, 1.00f, 14.2f), mats["Glass"]);
            CreateBox("MezzRail_E", mall.transform, new Vector3(8.55f, 4.96f, 0.6f), new Vector3(0.14f, 0.08f, 14.4f), mats["SupplyGold"], false);

            CreateBox("Mezzanine_N", mall.transform, new Vector3(0f, 3.80f, 7.9f), new Vector3(17.4f, 0.28f, 3.2f), mats["White"]);
            CreateBox("MezzLED_N", mall.transform, new Vector3(0f, 3.64f, 6.32f), new Vector3(17.2f, 0.08f, 0.12f), mats["LampGlow"], false);
            CreateBox("MezzGlass_N", mall.transform, new Vector3(0f, 4.44f, 6.34f), new Vector3(17.2f, 1.00f, 0.10f), mats["Glass"]);
            CreateBox("MezzRail_N", mall.transform, new Vector3(0f, 4.96f, 6.34f), new Vector3(17.4f, 0.08f, 0.14f), mats["SupplyGold"], false);

            // 2nd-Floor South Skybridge connecting the Working Glass Elevator (East) and Emergency Stairs (West)!
            CreateBox("Mezzanine_S_Skybridge", mall.transform, new Vector3(-1.3f, 3.80f, -8.1f), new Vector3(14.8f, 0.28f, 2.8f), mats["White"]);
            CreateBox("MezzLED_S", mall.transform, new Vector3(-1.3f, 3.64f, -6.72f), new Vector3(14.6f, 0.08f, 0.12f), mats["LampGlow"], false);
            // Leave open 2.2m entry landing at West end (x: -8.6..-6.4) for the top of the Green Emergency Stairs!
            CreateBox("MezzGlass_S", mall.transform, new Vector3(-0.2f, 4.44f, -6.74f), new Vector3(12.4f, 1.00f, 0.10f), mats["Glass"]);
            CreateBox("MezzRail_S", mall.transform, new Vector3(-0.2f, 4.96f, -6.74f), new Vector3(12.6f, 0.08f, 0.14f), mats["SupplyGold"], false);

            // 2nd-Floor Attractions: Cinema Popcorn Kiosk, Sneaker Rack, Home Showroom Sofa, Watch Cases & 2F Safe Cover Spot!
            CreateBox("CinemaPopcornCounter", mall.transform, new Vector3(0f, 4.44f, 8.85f), new Vector3(4.2f, 1.00f, 1.0f), mats["FirstAidRed"]);
            CreateBox("PopcornMachine", mall.transform, new Vector3(-1.1f, 5.25f, 8.85f), new Vector3(0.75f, 0.72f, 0.65f), mats["Glass"], false);
            CreateBox("PopcornGlowTop", mall.transform, new Vector3(-1.1f, 5.66f, 8.85f), new Vector3(0.80f, 0.14f, 0.70f), mats["SupplyGold"], false);
            CreateBox("ShowroomSofa_2F", mall.transform, new Vector3(-11.4f, 4.34f, 4.2f), new Vector3(1.1f, 0.76f, 2.8f), mats["Sofa"]);
            CreateBox("SneakerDisplay_2F", mall.transform, new Vector3(-11.5f, 4.65f, -1.8f), new Vector3(0.8f, 1.4f, 2.6f), mats["OakWood"]);
            CreateBox("WatchCase_2F", mall.transform, new Vector3(11.3f, 4.42f, -2.5f), new Vector3(1.1f, 0.92f, 3.2f), mats["White"]);
            CreateBox("WatchGlass_2F", mall.transform, new Vector3(11.3f, 5.02f, -2.5f), new Vector3(1.05f, 0.30f, 3.1f), mats["Glass"], false);
            CreateBox("SpaReception_2F", mall.transform, new Vector3(11.3f, 4.44f, 3.8f), new Vector3(1.1f, 0.96f, 2.8f), mats["OakWood"]);
            BuildCustomSafeSpot(mall.transform, new Vector3(-4.6f, 3.94f, 7.8f), "2ND FLOOR CINEMA CAFE TABLE",
                "DROP, COVER & HOLD ON (Under 2nd-Floor Café Table)",
                "2nd-Floor Safe Spot! Drop under this sturdy upper-level table during shaking, then take the Green Emergency Stairs down!", 1.4f, new Vector3(0f, 0.05f, -0.8f));
            CreateBox("CafeTable_2F", mall.transform, new Vector3(-4.6f, 4.78f, 7.8f), new Vector3(2.2f, 0.12f, 1.2f), mats["OakWood"]);

            // Giant Glowing Level-2 Digital Mall LED Screen on North Mezzanine Wall!
            CreateBox("GiantLED_Frame", mall.transform, new Vector3(0f, 5.95f, 9.35f), new Vector3(10.6f, 1.85f, 0.16f), mats["ShoeDark"], false);
            CreateBox("GiantLED_Glow", mall.transform, new Vector3(0f, 5.95f, 9.24f), new Vector3(10.1f, 1.55f, 0.06f), mats["SchoolTrim"], false);
            CreateWorldLabel(mall.transform, "METRO PLAZA GRAND MALL — LEVEL 2\nIMAX CINEMA • SPORTS • WATCHES • SPA", new Vector3(0f, 5.98f, 9.16f), Vector3.zero, new Color(1f, 0.90f, 0.32f), 22);

            // 2nd-Floor Illuminated Storefronts along West & East Mezzanine Walls!
            CreateBox("UpperStoreW1_Win", mall.transform, new Vector3(-12.35f, 5.25f, -3.5f), new Vector3(0.12f, 2.1f, 6.2f), mats["Glass"], false);
            CreateBox("UpperStoreW1_Sign", mall.transform, new Vector3(-12.28f, 6.55f, -3.5f), new Vector3(0.16f, 0.55f, 6.4f), mats["ShirtBlue"], false);
            CreateWorldLabel(mall.transform, "SPORT & SNEAKER HUB", new Vector3(-12.16f, 6.56f, -3.5f), new Vector3(0f, -90f, 0f), Color.white, 17);

            CreateBox("UpperStoreW2_Win", mall.transform, new Vector3(-12.35f, 5.25f, 3.8f), new Vector3(0.12f, 2.1f, 6.2f), mats["Glass"], false);
            CreateBox("UpperStoreW2_Sign", mall.transform, new Vector3(-12.28f, 6.55f, 3.8f), new Vector3(0.16f, 0.55f, 6.4f), mats["SafeGreen"], false);
            CreateWorldLabel(mall.transform, "HOME & LIVING GALLERY", new Vector3(-12.16f, 6.56f, 3.8f), new Vector3(0f, -90f, 0f), Color.white, 17);

            CreateBox("UpperStoreE1_Win", mall.transform, new Vector3(12.35f, 5.25f, -3.5f), new Vector3(0.12f, 2.1f, 6.2f), mats["Glass"], false);
            CreateBox("UpperStoreE1_Sign", mall.transform, new Vector3(12.28f, 6.55f, -3.5f), new Vector3(0.16f, 0.55f, 6.4f), mats["ShirtPurple"], false);
            CreateWorldLabel(mall.transform, "OPTICAL & LUXURY WATCHES", new Vector3(12.16f, 6.56f, -3.5f), new Vector3(0f, 90f, 0f), Color.white, 17);

            CreateBox("UpperStoreE2_Win", mall.transform, new Vector3(12.35f, 5.25f, 3.8f), new Vector3(0.12f, 2.1f, 6.2f), mats["Glass"], false);
            CreateBox("UpperStoreE2_Sign", mall.transform, new Vector3(12.28f, 6.55f, 3.8f), new Vector3(0.16f, 0.55f, 6.4f), mats["ShirtCoral"], false);
            CreateWorldLabel(mall.transform, "BEAUTY & WELLNESS SPA", new Vector3(12.16f, 6.56f, 3.8f), new Vector3(0f, 90f, 0f), Color.white, 17);

            // =========================================================================
            // WALKABLE 3RD FLOOR SKY DECK (Y = 7.74m — SKY GARDEN, VIP IMAX & LOUNGE!)
            // =========================================================================
            CreateBox("Mezzanine3F_W", mall.transform, new Vector3(-10.5f, 7.60f, 0f), new Vector3(4.0f, 0.28f, 19.0f), mats["White"]);
            CreateBox("Mezz3LED_W", mall.transform, new Vector3(-8.52f, 7.44f, 0f), new Vector3(0.12f, 0.08f, 18.8f), mats["LampGlow"], false);
            // Split West 3F glass railing around open Flight-2 Stairs top landing (z: -1.6..+0.8 open!)
            CreateBox("Mezz3Glass_W_S", mall.transform, new Vector3(-8.55f, 8.24f, -4.15f), new Vector3(0.10f, 1.00f, 5.1f), mats["Glass"]);
            CreateBox("Mezz3Rail_W_S", mall.transform, new Vector3(-8.55f, 8.76f, -4.15f), new Vector3(0.14f, 0.08f, 5.2f), mats["SupplyGold"], false);
            CreateBox("Mezz3Glass_W_N", mall.transform, new Vector3(-8.55f, 8.24f, 3.60f), new Vector3(0.10f, 1.00f, 5.6f), mats["Glass"]);
            CreateBox("Mezz3Rail_W_N", mall.transform, new Vector3(-8.55f, 8.76f, 3.60f), new Vector3(0.14f, 0.08f, 5.7f), mats["SupplyGold"], false);

            CreateBox("Mezzanine3F_E", mall.transform, new Vector3(10.5f, 7.60f, 0f), new Vector3(4.0f, 0.28f, 19.0f), mats["White"]);
            CreateBox("Mezz3LED_E", mall.transform, new Vector3(8.52f, 7.44f, 0f), new Vector3(0.12f, 0.08f, 18.8f), mats["LampGlow"], false);
            CreateBox("Mezz3Glass_E", mall.transform, new Vector3(8.55f, 8.24f, 0.6f), new Vector3(0.10f, 1.00f, 14.2f), mats["Glass"]);
            CreateBox("Mezz3Rail_E", mall.transform, new Vector3(8.55f, 8.76f, 0.6f), new Vector3(0.14f, 0.08f, 14.4f), mats["SupplyGold"], false);

            CreateBox("Mezzanine3F_N", mall.transform, new Vector3(0f, 7.60f, 7.9f), new Vector3(17.4f, 0.28f, 3.2f), mats["White"]);
            CreateBox("Mezz3LED_N", mall.transform, new Vector3(0f, 7.44f, 6.32f), new Vector3(17.2f, 0.08f, 0.12f), mats["LampGlow"], false);
            CreateBox("Mezz3Glass_N", mall.transform, new Vector3(0f, 8.24f, 6.34f), new Vector3(17.2f, 1.00f, 0.10f), mats["Glass"]);
            CreateBox("Mezz3Rail_N", mall.transform, new Vector3(0f, 8.76f, 6.34f), new Vector3(17.4f, 0.08f, 0.14f), mats["SupplyGold"], false);

            // 3rd-Floor South Skybridge connecting the 3-Story Panoramic Glass Elevator Landing across the Atrium!
            CreateBox("Mezzanine3F_S_Skybridge", mall.transform, new Vector3(-1.3f, 7.60f, -8.1f), new Vector3(14.8f, 0.28f, 2.8f), mats["White"]);
            CreateBox("Mezz3LED_S", mall.transform, new Vector3(-1.3f, 7.44f, -6.72f), new Vector3(14.6f, 0.08f, 0.12f), mats["LampGlow"], false);
            CreateBox("Mezz3Glass_S", mall.transform, new Vector3(-1.3f, 8.24f, -6.74f), new Vector3(14.6f, 1.00f, 0.10f), mats["Glass"]);
            CreateBox("Mezz3Rail_S", mall.transform, new Vector3(-1.3f, 8.76f, -6.74f), new Vector3(14.8f, 0.08f, 0.14f), mats["SupplyGold"], false);

            // 3rd-Floor West: SKY GARDEN & ROOFTOP LOUNGE (Lush Indoor Planters, Trees, Benches & Warm Garden Lamps!)
            CreateBox("SkyGarden_Sign", mall.transform, new Vector3(-12.28f, 10.35f, 0f), new Vector3(0.16f, 0.60f, 11.8f), mats["SafeGreen"], false);
            CreateWorldLabel(mall.transform, "LEVEL 3 • SKY GARDEN & ROOFTOP LOUNGE", new Vector3(-12.14f, 10.36f, 0f), new Vector3(0f, -90f, 0f), Color.white, 19);
            float[] gardenZ = { -5.2f, 1.8f, 5.4f };
            for (int gp = 0; gp < gardenZ.Length; gp++)
            {
                CreateBox($"SkyPlanter_{gp}", mall.transform, new Vector3(-11.4f, 8.06f, gardenZ[gp]), new Vector3(1.15f, 0.62f, 1.95f), mats["OakWood"]);
                CreateBox($"SkyPlanterSoil_{gp}", mall.transform, new Vector3(-11.4f, 8.39f, gardenZ[gp]), new Vector3(1.02f, 0.08f, 1.82f), mats["SafeGreen"], false);
                CreateCylinder($"SkyTreeTrunk_{gp}", mall.transform, new Vector3(-11.4f, 8.92f, gardenZ[gp]), new Vector3(0.14f, 0.55f, 0.14f), mats["DarkWood"], false);
                CreateSphere($"SkyTreeCrown_{gp}", mall.transform, new Vector3(-11.4f, 9.62f, gardenZ[gp]), new Vector3(1.15f, 0.95f, 1.15f), mats["SafeGreen"], false);
            }
            CreateBox("SkyBench_W", mall.transform, new Vector3(-11.4f, 8.04f, -1.8f), new Vector3(0.85f, 0.46f, 2.4f), mats["Sofa"]);

            // 3rd-Floor East: VIP IMAX SKY CINEMA & BOWLING ARCADE (Red VIP Carpet, Glowing Doors & Arcade Machines!)
            CreateBox("VIPCinema_Sign", mall.transform, new Vector3(12.28f, 10.35f, 0f), new Vector3(0.16f, 0.60f, 12.0f), mats["FirstAidRed"], false);
            CreateWorldLabel(mall.transform, "LEVEL 3 • VIP IMAX SKY CINEMA & ARCADE", new Vector3(12.14f, 10.36f, 0f), new Vector3(0f, 90f, 0f), new Color(1f, 0.92f, 0.35f), 19);
            CreateBox("VIPRedCarpet_3F", mall.transform, new Vector3(10.5f, 7.752f, 0.4f), new Vector3(2.1f, 0.02f, 14.2f), mats["FirstAidRed"], false);
            CreateBox("VIPCinemaDoors_3F", mall.transform, new Vector3(12.35f, 9.05f, -2.5f), new Vector3(0.14f, 2.4f, 5.2f), mats["ShoeDark"], false);
            CreateBox("VIPCinemaMarquee_3F", mall.transform, new Vector3(12.25f, 9.85f, -2.5f), new Vector3(0.12f, 0.42f, 5.4f), mats["LampGlow"], false);
            Material[] skyArcadeCols = { mats["ShirtBlue"], mats["SupplyGold"], mats["ShirtPurple"] };
            for (int sa = 0; sa < 3; sa++)
            {
                float saz = 2.2f + sa * 1.6f;
                CreateBox($"SkyArcade_{sa}", mall.transform, new Vector3(11.65f, 8.78f, saz), new Vector3(0.82f, 2.0f, 0.92f), skyArcadeCols[sa], false);
                CreateBox($"SkyArcadeScr_{sa}", mall.transform, new Vector3(11.20f, 9.12f, saz), new Vector3(0.06f, 0.56f, 0.62f), mats["LampGlow"], false);
            }

            // 3rd-Floor North: SKY OBSERVATION DECK, COFFEE BAR, GIANT LEVEL-3 BANNER & 3RD-FLOOR SAFE COVER TABLE!
            CreateBox("SkyCoffeeCounter_3F", mall.transform, new Vector3(2.4f, 8.24f, 8.85f), new Vector3(4.2f, 1.00f, 1.0f), mats["OakWood"]);
            CreateBox("SkyCoffeeTop_3F", mall.transform, new Vector3(2.4f, 8.78f, 8.85f), new Vector3(4.35f, 0.09f, 1.12f), mats["White"], false);
            CreateBox("GiantLED3F_Frame", mall.transform, new Vector3(0f, 9.85f, 9.35f), new Vector3(11.4f, 1.85f, 0.16f), mats["ShoeDark"], false);
            CreateBox("GiantLED3F_Glow", mall.transform, new Vector3(0f, 9.85f, 9.24f), new Vector3(10.9f, 1.55f, 0.06f), mats["SafeGreen"], false);
            CreateWorldLabel(mall.transform, "METRO PLAZA GRAND MALL — LEVEL 3\nSKY GARDEN • VIP IMAX • OBSERVATION DECK", new Vector3(0f, 9.88f, 9.16f), Vector3.zero, Color.white, 22);

            BuildCustomSafeSpot(mall.transform, new Vector3(-4.6f, 7.74f, 7.8f), "3RD FLOOR SKY LOUNGE TABLE",
                "DROP, COVER & HOLD ON (Under 3rd-Floor Sky Lounge Table)",
                "3rd-Floor Safe Spot! Drop under this sturdy Sky Deck table during shaking, then take the Green Emergency Stairs down!", 1.4f, new Vector3(0f, 0.05f, -0.8f));
            CreateBox("SkyLoungeTable_3F", mall.transform, new Vector3(-4.6f, 8.58f, 7.8f), new Vector3(2.2f, 0.12f, 1.2f), mats["OakWood"]);

            // Colorful Hanging Mall Sale Banners!
            Material[] bannerMats = { mats["FirstAidRed"], mats["ShirtBlue"], mats["SupplyGold"], mats["SafeGreen"] };
            for (int bn = 0; bn < 4; bn++)
            {
                float bz = -4.6f + bn * 3.1f;
                CreateBox($"MallBannerL_{bn}", mall.transform, new Vector3(-8.85f, 5.10f, bz), new Vector3(0.05f, 2.1f, 0.95f), bannerMats[bn], false);
                CreateBox($"MallBannerR_{bn}", mall.transform, new Vector3(8.85f, 5.10f, bz), new Vector3(0.05f, 2.1f, 0.95f), bannerMats[(bn + 2) % 4], false);
            }

            // 4-Stall Gourmet Food Court (North Wall) with Glowing Menu Lightboxes, Glass Pastry Cases & Registers!
            string[] stallNames = { "MANILA GRILL", "BOBA & CAFE", "TOKYO RAMEN", "PIZZA & PASTA" };
            Material[] stallColors = { mats["FirstAidRed"], mats["ShirtTeal"], mats["GoBagOrange"], mats["SafeGreen"] };
            for (int fs = 0; fs < 4; fs++)
            {
                float fx = -7.2f + fs * 4.8f;
                CreateBox($"FoodStallCounter_{fs}", mall.transform, new Vector3(fx, 0.62f, 8.6f), new Vector3(4.3f, 1.05f, 1.25f), mats["OakWood"]);
                CreateBox($"FoodStallTop_{fs}", mall.transform, new Vector3(fx, 1.18f, 8.6f), new Vector3(4.45f, 0.09f, 1.38f), mats["White"], false);
                CreateBox($"FoodGlassCase_{fs}", mall.transform, new Vector3(fx - 0.8f, 1.44f, 8.55f), new Vector3(1.5f, 0.44f, 0.72f), mats["Glass"], false);
                CreateBox($"FoodStallAwning_{fs}", mall.transform, new Vector3(fx, 3.15f, 8.65f), new Vector3(4.5f, 0.48f, 1.45f), stallColors[fs], false);
                CreateBox($"FoodStallMenu_{fs}", mall.transform, new Vector3(fx, 2.40f, 9.35f), new Vector3(3.7f, 0.92f, 0.08f), mats["LampGlow"], false);
                CreateBox($"FoodRegister_{fs}", mall.transform, new Vector3(fx + 1.25f, 1.38f, 8.55f), new Vector3(0.45f, 0.34f, 0.36f), mats["SilverMetal"], false);
                CreateWorldLabel(mall.transform, stallNames[fs], new Vector3(fx, 3.16f, 7.86f), Vector3.zero, Color.white, 15);
            }

            // 6 Food Court Dining Sets (with trays, drinks & cushioned chairs!)
            Vector3[] fcTables = {
                new Vector3(-5.0f, 0f, 6.2f), new Vector3(5.0f, 0f, 6.2f),
                new Vector3(-5.0f, 0f, 3.6f), new Vector3(5.0f, 0f, 3.6f),
                new Vector3(-5.0f, 0f, 1.0f), new Vector3(5.0f, 0f, 1.0f)
            };
            for (int ft = 0; ft < fcTables.Length; ft++)
            {
                Vector3 tp = fcTables[ft];
                CreateCylinder($"FCTableBase_{ft}", mall.transform, tp + new Vector3(0f, 0.44f, 0f), new Vector3(0.24f, 0.42f, 0.24f), mats["SilverMetal"], false);
                CreateCylinder($"FCTableTop_{ft}", mall.transform, tp + new Vector3(0f, 0.86f, 0f), new Vector3(1.55f, 0.07f, 1.55f), mats["White"]);
                CreateBox($"FoodTray_{ft}", mall.transform, tp + new Vector3(0.18f, 0.92f, 0.10f), new Vector3(0.46f, 0.04f, 0.32f), mats["GoBagOrange"], false);
                CreateCylinder($"DrinkCup_{ft}", mall.transform, tp + new Vector3(-0.22f, 0.99f, -0.10f), new Vector3(0.11f, 0.12f, 0.11f), mats["WaterBlue"], false);
                CreateBox($"FCChairA_{ft}", mall.transform, tp + new Vector3(-1.05f, 0.44f, 0f), new Vector3(0.46f, 0.46f, 0.46f), mats["SchoolTrim"], false);
                CreateBox($"FCChairB_{ft}", mall.transform, tp + new Vector3(1.05f, 0.44f, 0f), new Vector3(0.46f, 0.46f, 0.46f), mats["SchoolTrim"], false);
            }

            // West Wall Ground Floor: CYBER TECH & GADGETS + PLAYZONE TOYS & ARCADE + TWIN BANK ATMs!
            CreateBox("TechSignBar", mall.transform, new Vector3(-12.25f, 3.18f, 2.8f), new Vector3(0.22f, 0.65f, 8.2f), mats["SchoolTrim"], false);
            CreateWorldLabel(mall.transform, "CYBER TECH & GADGETS", new Vector3(-12.08f, 3.20f, 2.8f), new Vector3(0f, -90f, 0f), new Color(0.4f, 0.96f, 1f), 20);
            for (int td = 0; td < 2; td++)
            {
                float tz = 0.6f + td * 4.2f;
                CreateBox($"TechDisplayCounter_{td}", mall.transform, new Vector3(-10.8f, 0.56f, tz), new Vector3(1.45f, 0.96f, 2.6f), mats["White"]);
                CreateBox($"TechDisplayGlass_{td}", mall.transform, new Vector3(-10.8f, 1.15f, tz), new Vector3(1.38f, 0.26f, 2.5f), mats["Glass"], false);
                CreateBox($"DemoLaptop_{td}", mall.transform, new Vector3(-10.8f, 1.32f, tz - 0.6f), new Vector3(0.44f, 0.04f, 0.34f), mats["SilverMetal"], false);
                CreateBox($"DemoPhone_{td}", mall.transform, new Vector3(-10.8f, 1.32f, tz + 0.6f), new Vector3(0.20f, 0.04f, 0.30f), mats["ShoeDark"], false);
                CreateBox($"WallTV_{td}", mall.transform, new Vector3(-12.35f, 1.95f, tz), new Vector3(0.10f, 1.15f, 1.95f), mats["ShoeDark"], false);
                CreateBox($"WallTVGlow_{td}", mall.transform, new Vector3(-12.28f, 1.95f, tz), new Vector3(0.04f, 0.98f, 1.78f), mats["WaterBlue"], false);
            }

            CreateBox("ToysSignBar", mall.transform, new Vector3(-12.25f, 3.18f, -4.4f), new Vector3(0.22f, 0.65f, 5.4f), mats["GoBagOrange"], false);
            CreateWorldLabel(mall.transform, "PLAYZONE TOYS & ARCADE", new Vector3(-12.08f, 3.20f, -4.4f), new Vector3(0f, -90f, 0f), Color.white, 19);
            Material[] toyCols = { mats["SupplyGold"], mats["FirstAidRed"], mats["ShirtBlue"], mats["SafeGreen"], mats["FlowerPink"] };
            for (int ar = 0; ar < 3; ar++)
            {
                float az = -5.8f + ar * 1.45f;
                CreateBox($"ArcadeCab_{ar}", mall.transform, new Vector3(-11.8f, 1.15f, az), new Vector3(0.85f, 2.1f, 0.92f), toyCols[ar], false);
                CreateBox($"ArcadeScreen_{ar}", mall.transform, new Vector3(-11.35f, 1.50f, az), new Vector3(0.06f, 0.58f, 0.64f), mats["LampGlow"], false);
            }
            // Twin Bank ATMs near South-West corner
            for (int atm = 0; atm < 2; atm++)
            {
                CreateBox($"Mall_ATM_{atm}", mall.transform, new Vector3(-11.4f, 1.12f, -8.4f + atm * 1.15f), new Vector3(0.92f, 2.05f, 0.88f), mats["ShirtBlue"]);
                CreateBox($"Mall_ATMScreen_{atm}", mall.transform, new Vector3(-10.92f, 1.42f, -8.4f + atm * 1.15f), new Vector3(0.05f, 0.48f, 0.56f), mats["LampGlow"], false);
            }

            // East Wall Ground Floor: LUXE FASHION BOUTIQUE (Mannequins + Racks!) + GRAND BOOKSTORE & COFFEE LOUNGE!
            CreateBox("FashionSignBar", mall.transform, new Vector3(12.25f, 3.18f, -3.2f), new Vector3(0.22f, 0.65f, 7.6f), mats["ShirtPurple"], false);
            CreateWorldLabel(mall.transform, "LUXE FASHION BOUTIQUE", new Vector3(12.08f, 3.20f, -3.2f), new Vector3(0f, 90f, 0f), new Color(1f, 0.88f, 0.96f), 20);
            Material[] clothMats = { mats["ShirtCoral"], mats["ShirtYellow"], mats["FlowerPink"], mats["ShirtTeal"], mats["ShirtBlue"] };
            for (int rk = 0; rk < 2; rk++)
            {
                float rz = -5.4f + rk * 3.4f;
                CreateCylinder($"RackPoleA_{rk}", mall.transform, new Vector3(10.8f, 0.88f, rz - 0.9f), new Vector3(0.06f, 0.82f, 0.06f), mats["SilverMetal"], false);
                CreateCylinder($"RackPoleB_{rk}", mall.transform, new Vector3(10.8f, 0.88f, rz + 0.9f), new Vector3(0.06f, 0.82f, 0.06f), mats["SilverMetal"], false);
                CreateBox($"RackBar_{rk}", mall.transform, new Vector3(10.8f, 1.68f, rz), new Vector3(0.07f, 0.07f, 1.9f), mats["SilverMetal"], false);
                for (int cl = 0; cl < 5; cl++)
                    CreateBox($"HangingShirt_{rk}_{cl}", mall.transform, new Vector3(10.8f, 1.24f, rz - 0.68f + cl * 0.34f), new Vector3(0.45f, 0.72f, 0.14f), clothMats[(cl + rk * 2) % clothMats.Length], false);
            }
            // Sculpted Lit Boutique Mannequin Pedestal!
            CreateCylinder("MannequinPedestal", mall.transform, new Vector3(11.4f, 0.25f, -3.7f), new Vector3(1.1f, 0.25f, 1.1f), mats["White"], false);
            CreateCylinder("MannequinTorso", mall.transform, new Vector3(11.4f, 1.25f, -3.7f), new Vector3(0.42f, 0.45f, 0.28f), mats["FlowerPink"], false);
            CreateSphere("MannequinHead", mall.transform, new Vector3(11.4f, 1.88f, -3.7f), new Vector3(0.28f, 0.34f, 0.28f), mats["White"], false);

            CreateBox("BookstoreSignBar", mall.transform, new Vector3(12.25f, 3.18f, 4.2f), new Vector3(0.22f, 0.65f, 6.8f), mats["OakWood"], false);
            CreateWorldLabel(mall.transform, "BOOKSTORE & COFFEE LOUNGE", new Vector3(12.08f, 3.20f, 4.2f), new Vector3(0f, 90f, 0f), new Color(1f, 0.92f, 0.62f), 19);
            // Multi-Tier Bookstore Display Wall packed with colorful books + Concierge Desk!
            CreateBox("BookWallBack", mall.transform, new Vector3(12.1f, 1.45f, 4.2f), new Vector3(0.55f, 2.6f, 5.6f), mats["DarkWood"]);
            for (int sh = 0; sh < 3; sh++)
            {
                for (int bk = 0; bk < 8; bk++)
                    CreateBox($"MallBook_{sh}_{bk}", mall.transform, new Vector3(11.82f, 0.65f + sh * 0.75f, 1.8f + bk * 0.62f), new Vector3(0.26f, 0.44f, 0.22f), toyCols[(bk + sh) % toyCols.Length], false);
            }
            CreateBox("ConciergeDesk", mall.transform, new Vector3(9.8f, 0.58f, 5.4f), new Vector3(1.45f, 1.02f, 2.8f), mats["OakWood"]);
            CreateBox("ConciergeTrim", mall.transform, new Vector3(9.05f, 0.58f, 5.4f), new Vector3(0.06f, 0.25f, 2.7f), mats["SupplyGold"], false);
            CreateWorldLabel(mall.transform, "MALL INFO &\nSECURITY DESK", new Vector3(8.98f, 1.48f, 5.4f), new Vector3(0f, 90f, 0f), new Color(1f, 0.90f, 0.38f), 15);

            // 2 LIVE ANIMATED TIERED INDOOR MARBLE FOUNTAINS (with Shimmering Turquoise Water Pools & Water Jets!)
            Vector3[] fountainSpots = { new Vector3(-3.8f, 0.12f, -4.6f), new Vector3(3.8f, 0.12f, -4.6f) };
            for (int fn = 0; fn < fountainSpots.Length; fn++)
            {
                GameObject fObj = new GameObject($"Mall_Atrium_Fountain_{fn}");
                fObj.transform.SetParent(mall.transform, false);
                fObj.transform.localPosition = fountainSpots[fn];
                CreateCylinder("FountainBasinRim", fObj.transform, new Vector3(0f, 0.30f, 0f), new Vector3(2.35f, 0.28f, 2.35f), mats["White"]);
                CreateCylinder("FountainGoldBand", fObj.transform, new Vector3(0f, 0.56f, 0f), new Vector3(2.42f, 0.06f, 2.42f), mats["SupplyGold"], false);
                CreateCylinder("FountainWaterPool", fObj.transform, new Vector3(0f, 0.48f, 0f), new Vector3(2.05f, 0.08f, 2.05f), mats["OceanWater"], false);
                CreateCylinder("FountainPedestal", fObj.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.52f, 0.35f, 0.52f), mats["White"], false);
                CreateCylinder("FountainUpperBowl", fObj.transform, new Vector3(0f, 0.96f, 0f), new Vector3(0.95f, 0.12f, 0.95f), mats["White"], false);
                fObj.AddComponent<MallFountainController>();
            }

            // Cushioned Mall Lounge Benches + Potted Indoor Palms + Overhead Glowing Green Fire Exit Sign!
            CreateBox("AtriumBench_L", mall.transform, new Vector3(-3.8f, 0.42f, -1.6f), new Vector3(0.75f, 0.38f, 2.2f), mats["OakWood"]);
            CreateBox("AtriumBench_R", mall.transform, new Vector3(3.8f, 0.42f, -1.6f), new Vector3(0.75f, 0.38f, 2.2f), mats["OakWood"]);
            CreateBox("OverheadExitBox", mall.transform, new Vector3(0f, 3.45f, -9.25f), new Vector3(2.1f, 0.52f, 0.18f), mats["SafeGreen"], false);
            CreateWorldLabel(mall.transform, "EXIT ->", new Vector3(0f, 3.46f, -9.12f), new Vector3(0f, 180f, 0f), Color.white, 22);

            // 4 Marble-Trimmed Reinforced 3-Story Atrium Columns with Gold Capital Rings & Digital Directory Kiosk!
            Vector3[] colSpots = { new Vector3(-7.0f, 0f, 4.6f), new Vector3(7.0f, 0f, 4.6f), new Vector3(-5.8f, 0f, -4.6f), new Vector3(5.8f, 0f, -4.6f) };
            for (int i = 0; i < colSpots.Length; i++)
            {
                Vector3 cp = colSpots[i];
                CreateCylinder($"AtriumCol_{i + 1}", mall.transform, cp + new Vector3(0f, 5.7f, 0f), new Vector3(0.84f, 5.7f, 0.84f), mats["White"]);
                CreateCylinder($"ColBase_{i}", mall.transform, cp + new Vector3(0f, 0.32f, 0f), new Vector3(1.12f, 0.28f, 1.12f), mats["ShoeDark"], false);
                CreateCylinder($"ColGoldRing_{i}", mall.transform, cp + new Vector3(0f, 11.05f, 0f), new Vector3(0.98f, 0.14f, 0.98f), mats["SupplyGold"], false);
            }
            CreateBox("DirectoryStand", mall.transform, new Vector3(-2.6f, 1.05f, -7.8f), new Vector3(0.95f, 1.95f, 0.22f), mats["ShoeDark"]);
            CreateBox("DirectoryScreen", mall.transform, new Vector3(-2.6f, 1.25f, -7.68f), new Vector3(0.78f, 1.18f, 0.04f), mats["LampGlow"], false);
            CreateWorldLabel(mall.transform, "MALL MAP\n& EXITS", new Vector3(-2.6f, 1.28f, -7.62f), Vector3.zero, new Color(0.05f, 0.14f, 0.26f), 14);

            CreateWorldLabel(mall.transform, "CENTRAL FOOD COURT", new Vector3(0f, 4.18f, 6.86f), Vector3.zero, new Color(1f, 0.88f, 0.32f), 26);

            // Safe Spot A: Heavy Food Court Table + Safe Spot B: Reinforced Concrete Atrium Pillar!
            CoverTable coverTable = BuildReusableCoverTable(mall.transform, new Vector3(0f, 0.12f, 4.4f), "HEAVY FOOD COURT TABLE", mats["OakWood"], new Vector3(2.8f, 0.90f, 1.6f),
                "Mall Safe Spot! Sheltering under a heavy food court table away from glass storefronts protects you from falling mall signs & chandeliers!");
            BuildCustomSafeSpot(mall.transform, new Vector3(-7.0f, 0.12f, 3.0f), "REINFORCED ATRIUM PILLAR",
                "DROP, COVER & HOLD ON (Beside Concrete Mall Pillar)",
                "Mall Structural Safe Spot! Squatting low beside a reinforced concrete pillar away from the overhead glass skylight protects you from falling debris!", 1.5f, new Vector3(1.6f, 0.05f, 0f));

            ExitDoor exitDoor = BuildReusableExitDoor(mall.transform, new Vector3(0f, 0.12f, -9.6f), 180f, "MALL FIRE EXIT");

            // REAL WORKING 3-STORY PANORAMIC GLASS ELEVATOR (Ride Floor 1 <-> Floor 2 <-> Floor 3 when calm; PHIVOLCS-locked during Earthquake!)
            BuildWorkingMallGlassElevator(mall.transform, new Vector3(7.4f, 0.14f, -8.15f));

            // REAL WALKABLE GREEN MALL EMERGENCY STAIRCASES connecting Floor 1 <-> Floor 2 AND Floor 2 <-> Floor 3!
            BuildWalkableMallEmergencyStairs(mall.transform, new Vector3(-7.55f, 0.12f, -3.7f), "UP TO 2ND FLOOR", "DOWN TO 1F EXIT");
            BuildWalkableMallEmergencyStairs(mall.transform, new Vector3(-7.55f, 3.94f, 2.7f), "UP TO 3RD FLOOR", "DOWN TO 2ND FLOOR");

            // UNIQUE MALL HAZARD 1: Stopped Escalator Trap (3D angled escalator steps — DO NOT CROWD!)
            GameObject esc = new GameObject("Stopped_Escalator_Trap");
            esc.transform.SetParent(mall.transform);
            esc.transform.localPosition = new Vector3(-4.2f, 0.12f, -7.8f);
            for (int st = 0; st < 6; st++)
                CreateBox($"EscStep_{st}", esc.transform, new Vector3(0f, 0.25f + st * 0.28f, -0.8f + st * 0.35f), new Vector3(1.9f, 0.22f, 0.42f), mats["SilverMetal"]);
            CreateBox("EscRailL", esc.transform, new Vector3(-1.05f, 1.1f, 0.1f), new Vector3(0.14f, 1.0f, 2.8f), mats["Tire"]).transform.localRotation = Quaternion.Euler(-34f, 0f, 0f);
            CreateBox("EscRailR", esc.transform, new Vector3(1.05f, 1.1f, 0.1f), new Vector3(0.14f, 1.0f, 2.8f), mats["Tire"]).transform.localRotation = Quaternion.Euler(-34f, 0f, 0f);
            CreateWorldLabel(esc.transform, "STOPPED ESCALATOR\nDO NOT USE — TRIP HAZARD!", new Vector3(0f, 2.5f, -0.5f), new Vector3(0f, 180f, 0f), Color.yellow, 18);
            BoxCollider escCol = esc.AddComponent<BoxCollider>(); escCol.isTrigger = true; escCol.center = new Vector3(0f, 1.2f, 0f); escCol.size = new Vector3(2.4f, 2.4f, 3.0f);
            esc.AddComponent<ElevatorTrap>();

            // UNIQUE MALL HAZARD 2: Shattering Overhead Glass Skylight Danger Zone right in center atrium!
            BuildUniqueHazardZone("Mall_Skylight_FallZone", mall.transform, new Vector3(0f, 0.12f, -1.5f), new Vector3(5.6f, 4.5f, 4.8f),
                "SHATTERING GLASS SKYLIGHT ZONE",
                "NEVER stand in the center of a mall atrium under overhead glass skylights! Move beside a concrete pillar or heavy food court table!",
                18f, 35, true, mats["GlassShard"], 5.8f, false, false, Color.clear);

            // Falling Mall Hazards: Skylight Pane, Chandelier, Retail Shelving, Display TVs, Shattering Storefront Glass!
            AddFallingProp("Mall_Chandelier", mall.transform, new Vector3(-3.8f, 9.6f, 2.2f), new Vector3(1.6f, 0.55f, 1.6f), mats["LampGlow"], 1.1f, new Vector3(0.5f, -1.5f, -0.4f), "Mall Atrium Chandelier");
            AddFallingProp("Mall_SkylightPanel", mall.transform, new Vector3(3.4f, 10.6f, -1.2f), new Vector3(2.4f, 0.14f, 2.4f), mats["Glass"], 2.2f, new Vector3(-0.6f, -1.8f, 0.5f), "Atrium Skylight Panel");
            AddFallingProp("Mall_RetailShelf", mall.transform, new Vector3(9.8f, 1.3f, 2.5f), new Vector3(0.7f, 2.4f, 2.8f), mats["DarkWood"], 1.7f, new Vector3(-3.8f, 0.2f, 0f), "Store Display Shelf");
            AddFallingProp("Mall_DisplayTV", mall.transform, new Vector3(-9.8f, 2.2f, 1.5f), new Vector3(0.2f, 1.4f, 2.4f), mats["Tire"], 2.6f, new Vector3(3.5f, -0.2f, 0f), "Electronics Display TV");
            AddShatteringGlass("Storefront_Glass_W", mall.transform, new Vector3(-10.6f, 2.0f, -3.5f), new Vector3(0.1f, 3.2f, 4.5f), 1.5f);
            AddShatteringGlass("Storefront_Glass_E", mall.transform, new Vector3(10.6f, 2.0f, -3.5f), new Vector3(0.1f, 3.2f, 4.5f), 2.7f);

            GameObject ml1 = new GameObject("MallLight_1"); ml1.transform.SetParent(mall.transform); ml1.transform.localPosition = new Vector3(-4f, 5.2f, 0f);
            Light light1 = ml1.AddComponent<Light>(); light1.type = LightType.Point; light1.range = 24f; light1.intensity = 5.2f;
            GameObject ml2 = new GameObject("MallLight_2"); ml2.transform.SetParent(mall.transform); ml2.transform.localPosition = new Vector3(4f, 5.2f, 0f);
            Light light2 = ml2.AddComponent<Light>(); light2.type = LightType.Point; light2.range = 24f; light2.intensity = 4.6f;
            GameObject ml3 = new GameObject("MallLight_3_SkyDeck"); ml3.transform.SetParent(mall.transform); ml3.transform.localPosition = new Vector3(0f, 9.8f, 0f);
            Light light3 = ml3.AddComponent<Light>(); light3.type = LightType.Point; light3.range = 28f; light3.intensity = 5.2f;
            ParticleSystem dust = CreateDustParticles("Mall_Dust", mall.transform, new Vector3(0f, 10.2f, 0f), new Vector3(18f, 0.5f, 14f), new Color(0.84f, 0.80f, 0.74f, 0.45f), 28f, false);

            // All 4 Mission 1 Emergency Supplies (First-Aid, Flashlight, Bottled Water & Go-Bag) placed right along the
            // wide-open Ground-Floor Marble Promenade so every item — especially Bottled Water — is super easy to collect!
            List<EmergencySupplyItem> supplies = BuildStandard4Supplies(mall.transform,
                new Vector3(-1.8f, 0.75f, -2.0f), new Vector3(1.8f, 0.75f, -2.0f),
                new Vector3(-1.8f, 0.75f, 1.2f), new Vector3(1.8f, 0.75f, 1.2f));

            // --- MONUMENTAL 3-STORY EXTERIOR GRAND MALL COMPLEX, CAFE TERRACE & PARKING PLAZA (NO FLAGPOLE!) ---
            // 1. Towering 3-Story Glass Curtain-Wall Entrance Pavilion + Sweeping Drop-Off Portico Canopy!
            CreateBox("Mall_UpperParapet", mall.transform, new Vector3(0f, 13.15f, -9.65f), new Vector3(26.4f, 3.55f, 0.72f), mats["SchoolTrim"]);
            CreateBox("Mall_CrownSignPlate", mall.transform, new Vector3(0f, 13.15f, -10.04f), new Vector3(24.8f, 2.75f, 0.10f), mats["TeacherUniformTrim"], false);
            CreateBox("Mall_GoldFacadeBand", mall.transform, new Vector3(0f, 11.35f, -9.90f), new Vector3(26.6f, 0.40f, 0.34f), mats["SupplyGold"], false);
            CreateBox("Mall_RoofCrownGlow", mall.transform, new Vector3(0f, 14.95f, -9.85f), new Vector3(26.2f, 0.24f, 0.26f), mats["LampGlow"], false);
            // Architectural Vertical Gold Facade Fins
            for (int fn = 0; fn < 7; fn++)
                CreateBox($"FacadeFin_{fn}", mall.transform, new Vector3(-11.4f + fn * 3.8f, 6.8f, -9.95f), new Vector3(0.24f, 9.6f, 0.48f), mats["SupplyGold"], false);

            CreateBox("Mall_EntranceCanopy", mall.transform, new Vector3(0f, 4.45f, -12.4f), new Vector3(13.6f, 0.38f, 5.4f), mats["Glass"], false);
            CreateBox("CanopyRim", mall.transform, new Vector3(0f, 4.45f, -15.1f), new Vector3(13.8f, 0.44f, 0.32f), mats["SupplyGold"], false);
            CreateBox("CanopyGlowStrip", mall.transform, new Vector3(0f, 4.24f, -14.8f), new Vector3(12.8f, 0.08f, 0.14f), mats["LampGlow"], false);
            // Eye-Level Grand Entrance Fascia Signboard right above the Drop-Off Portico!
            CreateBox("CanopyNameplate", mall.transform, new Vector3(0f, 5.26f, -15.12f), new Vector3(13.2f, 1.32f, 0.24f), mats["TeacherUniformTrim"], false);
            CreateBox("CanopyNameplateTopGold", mall.transform, new Vector3(0f, 5.95f, -15.12f), new Vector3(13.4f, 0.12f, 0.28f), mats["SupplyGold"], false);
            CreateWorldLabel(mall.transform, "METRO PLAZA GRAND MALL", new Vector3(0f, 5.46f, -15.28f), Vector3.zero, Color.white, 60);
            CreateWorldLabel(mall.transform, "MAIN ENTRANCE — 3 FLOORS", new Vector3(0f, 4.86f, -15.28f), Vector3.zero, new Color(1f, 0.90f, 0.34f), 30);

            float[] portColX = { -6.0f, -2.6f, 2.6f, 6.0f };
            for (int pcIdx = 0; pcIdx < portColX.Length; pcIdx++)
                CreateCylinder($"EntrancePillar_{pcIdx}", mall.transform, new Vector3(portColX[pcIdx], 2.20f, -14.5f), new Vector3(0.56f, 2.20f, 0.56f), mats["White"]);

            CreateBox("Mall_GlassCurtainL", mall.transform, new Vector3(-8.2f, 5.6f, -9.85f), new Vector3(6.8f, 9.8f, 0.12f), mats["Glass"], false);
            CreateBox("Mall_GlassCurtainR", mall.transform, new Vector3(8.2f, 5.6f, -9.85f), new Vector3(6.8f, 9.8f, 0.12f), mats["Glass"], false);
            // Giant High-Contrast Rooftop Crown Name Sign (effortless to read from across the entire Mall Plaza!)
            CreateWorldLabel(mall.transform, "METRO PLAZA GRAND MALL", new Vector3(0f, 13.52f, -10.16f), Vector3.zero, Color.white, 138);
            CreateWorldLabel(mall.transform, "SHOPPING • DINING • IMAX CINEMA • SUPERMARKET", new Vector3(0f, 12.32f, -10.16f), Vector3.zero, new Color(1f, 0.90f, 0.32f), 50);

            // Outdoor Cafe Terrace with Colorful Patio Umbrellas & Bistro Tables flanking the Mall Entrance!
            Vector3[] patioSpots = { new Vector3(-11.5f, 0.08f, -14.2f), new Vector3(-15.5f, 0.08f, -14.2f), new Vector3(11.5f, 0.08f, -14.2f), new Vector3(15.5f, 0.08f, -14.2f) };
            Material[] umbMats = { mats["FirstAidRed"], mats["ShirtTeal"], mats["GoBagOrange"], mats["ShirtBlue"] };
            for (int pt = 0; pt < patioSpots.Length; pt++)
            {
                Vector3 pp = patioSpots[pt];
                CreateCylinder($"PatioTable_{pt}", env.transform, pp + new Vector3(0f, 0.78f, 0f), new Vector3(1.45f, 0.08f, 1.45f), mats["White"], false);
                CreateCylinder($"PatioPole_{pt}", env.transform, pp + new Vector3(0f, 1.35f, 0f), new Vector3(0.08f, 1.35f, 0.08f), mats["SilverMetal"], false);
                CreateMeshObject($"PatioUmbrella_{pt}", env.transform, treeConeMesh, umbMats[pt], pp + new Vector3(0f, 2.35f, 0f), new Vector3(1.55f, 0.42f, 1.55f), Vector3.zero, false);
            }

            // Towering 14m Illuminated Mall Roadside Pylon Totem Sign near Boulevard!
            GameObject pylon = new GameObject("Mall_Highway_PylonSign");
            pylon.transform.SetParent(env.transform);
            pylon.transform.position = new Vector3(-20f, 0f, -54f);
            CreateBox("PylonBase", pylon.transform, new Vector3(0f, 0.6f, 0f), new Vector3(4.2f, 1.2f, 1.4f), mats["ShoeDark"]);
            CreateBox("PylonTower", pylon.transform, new Vector3(0f, 7.2f, 0f), new Vector3(3.6f, 12.6f, 0.85f), mats["SchoolTrim"]);
            CreateBox("PylonGoldRimL", pylon.transform, new Vector3(-1.85f, 7.2f, 0f), new Vector3(0.18f, 12.8f, 0.92f), mats["SupplyGold"], false);
            CreateBox("PylonGoldRimR", pylon.transform, new Vector3(1.85f, 7.2f, 0f), new Vector3(0.18f, 12.8f, 0.92f), mats["SupplyGold"], false);
            CreateBox("PylonHeaderGlow", pylon.transform, new Vector3(0f, 11.8f, -0.46f), new Vector3(3.2f, 2.2f, 0.08f), mats["FirstAidRed"], false);
            CreateWorldLabel(pylon.transform, "METRO\nPLAZA", new Vector3(0f, 11.8f, -0.56f), Vector3.zero, new Color(1f, 0.92f, 0.35f), 42);
            CreateWorldLabel(pylon.transform, "HYPERMARKET\nIMAX CINEMA\nFOOD COURT\nTECH ZONE", new Vector3(0f, 6.8f, -0.54f), Vector3.zero, Color.white, 28);

            // 2. Detailed West Wing: HYPERMARKET & DEPARTMENT STORE (+ Shopping Cart Corral & 6 Metallic Carts!)
            CreateBox("Mall_WestWing", env.transform, new Vector3(-29f, 4.8f, 4f), new Vector3(32f, 9.6f, 22f), mats["WallTerracotta"]);
            CreateBox("WestWing_TopTrim", env.transform, new Vector3(-29f, 9.75f, 4f), new Vector3(32.8f, 0.55f, 22.8f), mats["White"], false);
            CreateBox("WestWing_MidBand", env.transform, new Vector3(-29f, 4.85f, -7.15f), new Vector3(32.4f, 0.45f, 0.32f), mats["SupplyGold"], false);
            CreateBox("WestWing_Canopy", env.transform, new Vector3(-29f, 3.95f, -8.5f), new Vector3(28f, 0.32f, 3.0f), mats["FirstAidRed"], false);
            for (int w = 0; w < 5; w++)
            {
                float wx = -41f + w * 6.0f;
                CreateBox($"WestStoreWin_{w}", env.transform, new Vector3(wx, 2.15f, -7.12f), new Vector3(4.4f, 3.0f, 0.14f), mats["Glass"], false);
                CreateBox($"WestUpperWin_{w}", env.transform, new Vector3(wx, 7.15f, -7.12f), new Vector3(4.4f, 2.4f, 0.14f), mats["Glass"], false);
            }
            // Shopping Cart Corral with 6 3D Metallic Shopping Carts!
            CreateBox("CartCorralRailL", env.transform, new Vector3(-22.5f, 0.55f, -20.5f), new Vector3(0.12f, 0.95f, 4.2f), mats["SilverMetal"], false);
            CreateBox("CartCorralRailR", env.transform, new Vector3(-20.2f, 0.55f, -20.5f), new Vector3(0.12f, 0.95f, 4.2f), mats["SilverMetal"], false);
            for (int ct = 0; ct < 5; ct++)
                CreateBox($"ShoppingCart_{ct}", env.transform, new Vector3(-21.35f, 0.52f, -22.0f + ct * 0.72f), new Vector3(0.72f, 0.68f, 0.85f), mats["SilverMetal"], false);

            CreateBox("WestHVAC_1", env.transform, new Vector3(-35f, 10.6f, 4f), new Vector3(4.2f, 1.4f, 3.6f), mats["SilverMetal"], false);
            CreateBox("WestHVAC_2", env.transform, new Vector3(-23f, 10.6f, 4f), new Vector3(3.6f, 1.2f, 3.0f), mats["SilverMetal"], false);
            CreateBox("WestWing_SignPlate", env.transform, new Vector3(-29f, 8.95f, -7.22f), new Vector3(24.0f, 1.45f, 0.16f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(env.transform, "HYPERMARKET & DEPARTMENT STORE", new Vector3(-29f, 8.96f, -7.36f), Vector3.zero, Color.white, 64);

            // 3. Detailed East Wing: IMAX CINEMA COMPLEX, ARCADE, TICKET BOOTH & MALL CLINIC!
            CreateBox("Mall_EastWing", env.transform, new Vector3(29f, 4.8f, 4f), new Vector3(32f, 9.6f, 22f), mats["WallBlue"]);
            CreateBox("EastWing_TopTrim", env.transform, new Vector3(29f, 9.75f, 4f), new Vector3(32.8f, 0.55f, 22.8f), mats["White"], false);
            CreateBox("EastWing_Marquee", env.transform, new Vector3(29f, 4.45f, -8.8f), new Vector3(23f, 1.15f, 3.6f), mats["ShoeDark"], false);
            CreateBox("EastWing_MarqueeGlow", env.transform, new Vector3(29f, 4.45f, -10.65f), new Vector3(22.4f, 0.70f, 0.14f), mats["LampGlow"], false);
            // Cinema Ticket Box Office Booth outside East Wing!
            CreateBox("TicketBoothBase", env.transform, new Vector3(22.5f, 0.72f, -10.2f), new Vector3(2.4f, 1.25f, 1.8f), mats["FirstAidRed"]);
            CreateBox("TicketBoothGlass", env.transform, new Vector3(22.5f, 1.95f, -10.2f), new Vector3(2.2f, 1.25f, 1.6f), mats["Glass"], false);
            CreateBox("TicketBoothCap", env.transform, new Vector3(22.5f, 2.72f, -10.2f), new Vector3(2.6f, 0.32f, 2.0f), mats["SupplyGold"], false);
            CreateWorldLabel(env.transform, "IMAX TICKETS", new Vector3(22.5f, 2.74f, -11.25f), Vector3.zero, Color.black, 22);

            Material[] posterMats = { mats["FirstAidRed"], mats["SupplyGold"], mats["ShirtPurple"], mats["ShirtTeal"], mats["GoBagOrange"] };
            for (int p = 0; p < 5; p++)
            {
                float px = 17.5f + p * 4.5f;
                CreateBox($"CinemaPosterFrame_{p}", env.transform, new Vector3(px, 2.2f, -7.12f), new Vector3(2.3f, 2.9f, 0.16f), mats["White"], false);
                CreateBox($"CinemaPoster_{p}", env.transform, new Vector3(px, 2.2f, -7.22f), new Vector3(2.0f, 2.6f, 0.08f), posterMats[p], false);
            }
            CreateBox("MallClinicCrossV", env.transform, new Vector3(40.5f, 7.2f, -7.18f), new Vector3(0.45f, 1.65f, 0.12f), mats["FirstAidRed"], false);
            CreateBox("MallClinicCrossH", env.transform, new Vector3(40.5f, 7.2f, -7.18f), new Vector3(1.65f, 0.45f, 0.12f), mats["FirstAidRed"], false);
            CreateBox("EastWing_SignPlate", env.transform, new Vector3(29f, 8.95f, -7.22f), new Vector3(25.5f, 1.45f, 0.16f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(env.transform, "IMAX CINEMA • ARCADE • 24/7 MALL CLINIC", new Vector3(29f, 8.96f, -7.36f), Vector3.zero, new Color(1f, 0.90f, 0.35f), 62);

            // 4. Parking Plaza Details: Crosswalks, Speed Bumps, 6 Floodlights, 14 Parked Cars & 3 Moving Boulevard Vehicles!
            for (int cw = 0; cw < 7; cw++)
                CreateBox($"PlazaCrosswalk_{cw}", env.transform, new Vector3(-3.9f + cw * 1.3f, 0.055f, -24.5f), new Vector3(0.65f, 0.02f, 3.6f), mats["White"], false);
            CreateBox("SpeedBump_W", env.transform, new Vector3(-16f, 0.07f, -24.5f), new Vector3(0.65f, 0.10f, 6.4f), mats["SupplyGold"], false);
            CreateBox("SpeedBump_E", env.transform, new Vector3(16f, 0.07f, -24.5f), new Vector3(0.65f, 0.10f, 6.4f), mats["SupplyGold"], false);

            Material[] carMats = { mats["CarRed"], mats["CarNavy"], mats["White"], mats["ShirtYellow"], mats["CarSilver"] };
            for (int c = 0; c < 7; c++)
            {
                float cx = -48f + c * 7.6f;
                BuildCar($"MallParkedCar_Row1_{c}", env.transform, new Vector3(cx, 0f, -34f), 0f, carMats[c % carMats.Length]);
                CreateBox($"ParkLine1_{c}", env.transform, new Vector3(cx - 3.8f, 0.05f, -34f), new Vector3(0.16f, 0.02f, 5.2f), mats["White"], false);
            }
            for (int c = 0; c < 7; c++)
            {
                float cx = -48f + c * 7.6f;
                BuildCar($"MallParkedCar_Row2_{c}", env.transform, new Vector3(cx, 0f, -46f), 180f, carMats[(c + 2) % carMats.Length]);
                CreateBox($"ParkLine2_{c}", env.transform, new Vector3(cx - 3.8f, 0.05f, -46f), new Vector3(0.16f, 0.02f, 5.2f), mats["White"], false);
            }

            Vector3[] floodSpots = {
                new Vector3(-42f, 0f, -24f), new Vector3(-14f, 0f, -40f), new Vector3(14f, 0f, -36f),
                new Vector3(44f, 0f, -24f), new Vector3(-42f, 0f, -54f), new Vector3(44f, 0f, -54f)
            };
            for (int fl = 0; fl < floodSpots.Length; fl++)
            {
                Vector3 fp = floodSpots[fl];
                CreateCylinder($"ParkingPole_{fl}", env.transform, fp + new Vector3(0f, 4.6f, 0f), new Vector3(0.22f, 4.6f, 0.22f), mats["SilverMetal"]);
                CreateBox($"ParkingLampHead_{fl}", env.transform, fp + new Vector3(0f, 9.2f, 0f), new Vector3(1.85f, 0.24f, 0.45f), mats["LampGlow"], false);
            }
            BuildTrafficCar("Mall_Blvd_Taxi", env.transform, new Vector3(-38f, 0f, -60f), 1, mats["ShirtYellow"]);
            BuildTrafficCar("Mall_Blvd_Sedan", env.transform, new Vector3(38f, 0f, -64f), -1, mats["CarRed"]);
            BuildTrafficCar("Mall_Blvd_Shuttle", env.transform, new Vector3(-8f, 0f, -60f), 1, mats["CarNavy"]);

            Vector3[] mallTrees = { new Vector3(-52f, 0f, -16f), new Vector3(-52f, 0f, -42f), new Vector3(52f, 0f, -16f), new Vector3(52f, 0f, -34f), new Vector3(-26f, 0f, -16f), new Vector3(26f, 0f, -16f) };
            for (int t = 0; t < mallTrees.Length; t++) BuildTree($"MallPlazaTree_{t}", env.transform, mallTrees[t], 1.15f);

            BuildDamagedStructure(env.transform, new Vector3(-34f, 0f, -15f), true);
            BuildFallenPoleWithLiveWires("Mall_FallenPole", env.transform, new Vector3(10f, 0f, -26f), -20f, true);
            BuildBrokenRoadPatch("Mall_BrokenParking", env.transform, new Vector3(-10f, 0.05f, -28f), 15f);
            BuildEmergencySirenTower(env.transform, new Vector3(14f, 0f, -14f));
            BuildRescueHelicopter("Mall_Rescue_Heli", env.transform);
            BuildPostQuakeFire("Mall_KitchenFire", env.transform, new Vector3(14f, 0.08f, -18f), "Mall Generator & Kitchen Fire");
            BuildJammedSupplyGate("Mall_JammedGate", env.transform, new Vector3(-16f, 0.08f, -20f), 0f, "Jammed Mall First-Aid Gate");
            BuildAmbientBirdFlock(env.transform, new Vector3(0f, 24f, -26f), 34f);

            SafeZoneTrigger safeZone = BuildEvacuationCenter(env.transform, new Vector3(28f, 0f, -44f), true, false);
            BuildAmbulance("Mall_Ambulance", env.transform, new Vector3(10f, 0f, -48f), 30f);
            BuildFireTruck("Mall_FireTruck", env.transform, new Vector3(45f, 0f, -48f), -30f);
            BuildEvacArrowStrip(env.transform, new[] {
                new Vector3(0f, 0f, -12f), new Vector3(8f, 0f, -20f), new Vector3(18f, 0f, -32f), new Vector3(26f, 0f, -40f)
            });

            // Lively 14-Person Mall Crowd (Ground Floor Shoppers, Cashiers, Guards + 2nd-Floor Mezzanine Shoppers!)
            AddLocCitizen("Mall_CashierJoy", env.transform, new Vector3(-7.2f, 0.12f, 7.2f), "Grill Cashier Joy", mats["ShirtCoral"], mats["PantsDark"], 0.94f, false, safeZone);
            AddLocCitizen("Mall_BaristaCarlo", env.transform, new Vector3(-2.4f, 0.12f, 7.2f), "Boba Barista Carlo", mats["ShirtTeal"], mats["PantsDark"], 0.98f, false, safeZone);
            AddLocCitizen("Mall_ChefNora", env.transform, new Vector3(2.4f, 0.12f, 7.2f), "Ramen Chef Nora", mats["GoBagOrange"], mats["PantsDark"], 0.95f, false, safeZone);
            AddLocCitizen("Mall_PizzaCrew", env.transform, new Vector3(7.2f, 0.12f, 7.2f), "Pizza Crew Leo", mats["SafeGreen"], mats["PantsDark"], 0.97f, false, safeZone);
            AddLocCitizen("Mall_ShopperKen", env.transform, new Vector3(5.0f, 0.12f, 4.9f), "Shopper Ken", mats["ShirtBlue"], mats["PantsDark"], 1.00f, true, safeZone);
            AddLocCitizen("Mall_ShopperBea", env.transform, new Vector3(-5.0f, 0.12f, 4.9f), "Shopper Bea", mats["FlowerPink"], mats["PantsDark"], 0.93f, true, safeZone);
            AddLocCitizen("Mall_MomCarla", env.transform, new Vector3(-5.0f, 0.12f, 2.2f), "Mom Carla", mats["ShirtPurple"], mats["PantsDark"], 0.94f, false, safeZone);
            AddLocCitizen("Mall_KidLucas", env.transform, new Vector3(-3.8f, 0.12f, 2.2f), "Little Lucas", mats["ShirtYellow"], mats["PantsDark"], 0.72f, true, safeZone);
            AddLocCitizen("Mall_TechClerk", env.transform, new Vector3(-9.2f, 0.12f, 1.5f), "Tech Clerk Paolo", mats["ShirtBlue"], mats["PantsDark"], 0.97f, false, safeZone);
            AddLocCitizen("Mall_BoutiqueStaff", env.transform, new Vector3(9.4f, 0.12f, -3.5f), "Boutique Stylist Ana", mats["ShirtCoral"], mats["PantsDark"], 0.94f, false, safeZone);
            AddLocCitizen("Mall_AtriumGuard", env.transform, new Vector3(8.2f, 0.12f, 5.2f), "Concierge Guard", mats["SchoolTrim"], mats["PantsDark"], 1.02f, false, safeZone);
            // 3 Additional Ground-Floor Shoppers + 2 Upper-Floor Mezzanine & Sky-Garden Visitors!
            AddLocCitizen("Mall_ArcadeGamer", env.transform, new Vector3(-9.6f, 0.12f, -4.4f), "Arcade Gamer Miko", mats["ShirtYellow"], mats["PantsDark"], 0.90f, true, safeZone);
            AddLocCitizen("Mall_BookReader", env.transform, new Vector3(9.4f, 0.12f, 2.2f), "Bookstore Shopper Ria", mats["ShirtTeal"], mats["PantsDark"], 0.94f, false, safeZone);
            AddLocCitizen("Mall_FountainVisitor", env.transform, new Vector3(3.8f, 0.12f, -2.9f), "Mall Visitor Tino", mats["ShirtPurple"], mats["PantsDark"], 0.98f, false, safeZone);
            AddLocCitizen("Mall_2F_Shopper", env.transform, new Vector3(10.0f, 3.94f, 0.6f), "2F Watch Shopper Dina", mats["ShirtCoral"], mats["PantsDark"], 0.94f, false, safeZone);
            AddLocCitizen("Mall_3F_Visitor", env.transform, new Vector3(0.0f, 7.74f, 7.2f), "3F Sky Garden Guest Omar", mats["ShirtBlue"], mats["PantsDark"], 0.98f, false, safeZone);

            // 6 Rescuable Mall NPCs (4 Escort + 2 Carry-to-Safety!)
            List<RescueNPC> npcs = new List<RescueNPC>();
            GameObject npcRoot = new GameObject("Mall_Rescue_NPCs"); npcRoot.transform.SetParent(env.transform);
            npcs.Add(BuildSingleNPC("Mall_GuardLito", npcRoot.transform, new Vector3(24f, 0.08f, -12f), "Mall Guard Lito", "I unlocked all fire exits! Let's lead shoppers to the Parking Lot Safe Zone!", "Follow mall guards and green Fire Exit signs — never use escalators!", mats["SchoolTrim"], mats["PantsDark"], 1.02f));
            npcs.Add(BuildSingleNPC("Mall_ShopperGrace", npcRoot.transform, new Vector3(-16f, 0.08f, -14f), "Shopper Grace", "Display windows shattered behind me! Please guide me to the assembly lot!", "Stay away from glass storefronts and hanging mall signage.", mats["ShirtPurple"], mats["PantsDark"], 0.95f));
            npcs.Add(BuildSingleNPC("Mall_TeenMarco", npcRoot.transform, new Vector3(-36f, 0.08f, -26f), "Teenager Marco", "I dropped behind a parked car when the shaking hit! Guide me to safety!", "In parking lots, move to open lanes away from concrete canopies.", mats["ShirtBlue"], mats["PantsDark"], 0.92f));
            npcs.Add(BuildSingleNPC("Mall_NurseMae", npcRoot.transform, new Vector3(38f, 0.08f, -14f), "Mall Clinic Nurse", "I grabbed the trauma bag! Let's head down to the Emergency Tent!", "First-aid responders report directly to the Evacuation Center.", mats["White"], mats["PantsDark"], 0.95f));
            npcs.Add(BuildSingleNPC("Mall_CarryLolaTita", npcRoot.transform, new Vector3(-6f, 0.08f, -19f), "Lola Tita (Elderly)", "My knees are shaking too hard to walk — thank you for carrying me to safety!", "Carry elderly shoppers who cannot walk across cracked parking lots.", mats["ShirtCoral"], mats["PantsDark"], 0.92f, true, 250));
            npcs.Add(BuildSingleNPC("Mall_CarryChildNico", npcRoot.transform, new Vector3(16f, 0.08f, -18f), "Lost Child Nico", "I got separated from my Mom in the mall! Thank you for carrying me!", "Keep children close and carry frightened kids safely to the DRRM desk.", mats["ShirtYellow"], mats["PantsDark"], 0.72f, true, 250));

            // Rubble-Trapped & Panicking Shoppers
            GameObject sideRoot = new GameObject("Mall_Side_Objectives"); sideRoot.transform.SetParent(env.transform);
            AddLocRubble("Rubble_ClerkBea", sideRoot.transform, new Vector3(-22f, 0.08f, -10.5f), "Boutique Clerk Bea",
                mats["FlowerPink"], 0.94f, safeZone, "VO_RubbleHelp1.wav");
            AddLocRubble("Rubble_DeliveryRico", sideRoot.transform, new Vector3(-44f, 0.08f, -12f), "Delivery Driver Rico",
                mats["GoBagOrange"], 1.0f, safeZone, "VO_RubbleHelp2.wav");

            AddLocPanicker("Panic_ShopperMina", sideRoot.transform, new Vector3(-2f, 0.08f, -24f), "Panicking Shopper Mina",
                "Cracked Mall Entrance", new Vector3(-34f, 0.08f, -10f), safeZone.transform.position + new Vector3(-3f, 0f, 3f), mats["CarRed"]);
            AddLocPanicker("Panic_ShopperDex", sideRoot.transform, new Vector3(20f, 0.08f, -24f), "Panicking Shopper Dex",
                "Live Parking Wires", new Vector3(10f, 0.08f, -26f), safeZone.transform.position + new Vector3(3f, 0f, 3f), mats["ShirtTeal"]);

            // Relief Crates & Hazard Sites
            GameObject m5Root = new GameObject("Mall_Relief_Crates"); m5Root.transform.SetParent(env.transform);
            List<ReliefSupplyCrate> crates = new List<ReliefSupplyCrate>
            {
                BuildSingleReliefCrate("Mall_Crate_Clinic", m5Root.transform, new Vector3(34f, 0.45f, -10f), "Mall First-Aid Crate", "Mall clinics carry defibrillators and sterile trauma dressings!", mats["FirstAidRed"]),
                BuildSingleReliefCrate("Mall_Crate_Market", m5Root.transform, new Vector3(-32f, 0.45f, -10f), "Supermarket Water Crate", "Bottled water & canned food sustain stranded mall evacuees!", mats["WaterBlue"]),
                BuildSingleReliefCrate("Mall_Crate_Security", m5Root.transform, new Vector3(18f, 0.45f, -10f), "Emergency Radios & Blankets", "Two-way radios keep security teams coordinated during blackouts!", mats["GoBagOrange"])
            };

            GameObject m6Root = new GameObject("Mall_Hazard_Sites"); m6Root.transform.SetParent(env.transform);
            List<HazardWarningPoint> hazards = new List<HazardWarningPoint>
            {
                BuildSingleHazardPoint("Mall_Haz_Canopy", m6Root.transform, new Vector3(-34f, 0.1f, -9f), "Cracked Mall Canopy", "Damaged concrete awnings can collapse during strong aftershocks!"),
                BuildSingleHazardPoint("Mall_Haz_Pole", m6Root.transform, new Vector3(10f, 0.1f, -22.5f), "Sparking Parking Pole", "Cordon off downed parking floodlights until power is cut!"),
                BuildSingleHazardPoint("Mall_Haz_Asphalt", m6Root.transform, new Vector3(-10f, 0.1f, -25.5f), "Buckled Parking Driveway", "Marking fissures routes ambulances cleanly to the assembly zone!")
            };

            PlayerController player = BuildPlayer(new Vector3(0.4f, 0.18f, -4.5f));
            FinalizeLocationScene(scene, "Level_Mall", "LEVEL 3: SHOPPING MALL", "the Shopping Mall Atrium", "sturdy food court table",
                "Exit via the green MALL FIRE EXIT (NEVER the glass elevator or stopped escalator!) and evacuate to the Open Parking Lot Safe Zone!",
                "Supermarket Dock, Cinema Wing, Storefronts & Parking Bays", "Mall Clinic, Supermarket & Security Office",
                "Cracked Mall Canopy, Sparking Parking Pole & Buckled Driveway",
                true, new Bounds(new Vector3(0f, 5.7f, 0f), new Vector3(25.4f, 12.0f, 19.4f)),
                new Vector3(10f, 0f, -22f), 14f, false,
                player, coverTable, exitDoor, safeZone, light1, light2, dust, supplies, npcs, crates, hazards,
                new Vector3(-36f, 26f, -58f), new Vector3(6f, 14f, -24f), new Vector3(0f, 4f, -10f), new Vector3(0f, 2f, 0f));
        }

        // =========================================================================
        // =========================================================================
        // LEVEL 4: ULTRA-ENHANCED OFFICE & HIGH-RISE SKYSCRAPER DISTRICT (Level_Office.unity)
        // =========================================================================

        private static void BuildLevel_Office()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironmentLighting();

            GameObject env = new GameObject("Office_Tower_Environment");
            CreateBox("City_Ground", env.transform, new Vector3(0f, -0.5f, 0f), new Vector3(200f, 1f, 200f), mats["Sidewalk"]);
            CreateBox("City_Avenue", env.transform, new Vector3(0f, 0.03f, -28f), new Vector3(180f, 0.06f, 15f), mats["Road"]);
            // Crisp Avenue Lane Dashes & Downtown Pedestrian Crosswalk!
            for (int ld = -7; ld <= 7; ld++)
                CreateBox($"AveDash_{ld}", env.transform, new Vector3(ld * 11f, 0.064f, -28f), new Vector3(5.2f, 0.012f, 0.28f), mats["SupplyGold"], false);
            for (int cw = 0; cw < 7; cw++)
                CreateBox($"AveCrosswalk_{cw}", env.transform, new Vector3(-3.9f + cw * 1.3f, 0.064f, -28f), new Vector3(0.65f, 0.012f, 11.5f), mats["White"], false);

            CreateBox("City_Park_Grass", env.transform, new Vector3(-32f, 0.04f, -52f), new Vector3(52f, 0.08f, 36f), mats["Grass"]);
            CreateBox("City_Park_Curb", env.transform, new Vector3(-32f, 0.09f, -34f), new Vector3(52.4f, 0.14f, 0.45f), mats["White"], false);
            // Modern Downtown Streetlamps along Financial Avenue
            for (int sl = -3; sl <= 3; sl++)
            {
                float sx = sl * 22f;
                CreateCylinder($"CityLampPoleN_{sl}", env.transform, new Vector3(sx, 3.4f, -20.2f), new Vector3(0.16f, 3.4f, 0.16f), mats["SilverMetal"]);
                CreateBox($"CityLampArmN_{sl}", env.transform, new Vector3(sx, 6.7f, -21.2f), new Vector3(0.16f, 0.16f, 2.2f), mats["SilverMetal"], false);
                CreateBox($"CityLampHeadN_{sl}", env.transform, new Vector3(sx, 6.55f, -22.1f), new Vector3(0.75f, 0.14f, 0.48f), mats["LampGlow"], false);
            }
            // Downtown Glass Bus Shelter across the Avenue!
            CreateBox("BusShelter_Roof", env.transform, new Vector3(24f, 2.65f, -36.5f), new Vector3(5.2f, 0.14f, 2.2f), mats["SchoolTrim"], false);
            CreateBox("BusShelter_Glass", env.transform, new Vector3(24f, 1.35f, -37.5f), new Vector3(4.8f, 2.4f, 0.08f), mats["Glass"], false);
            CreateBox("BusShelter_Bench", env.transform, new Vector3(24f, 0.50f, -36.9f), new Vector3(3.6f, 0.14f, 0.55f), mats["OakWood"], false);
            CreateWorldLabel(env.transform, "CBD SHUTTLE STOP", new Vector3(24f, 2.68f, -35.35f), Vector3.zero, Color.white, 15);

            AddPerimeterBoundary(env.transform, 94f);
            BuildSkyClouds(env.transform);

            // --- ULTRA-ENHANCED SKYLINE CORPORATE TOWER INTERIOR (X: -10..10, Z: -8..8, Height: 5.0m!) ---
            GameObject office = new GameObject("Skyline_Office_Floor");
            office.transform.SetParent(env.transform);
            CreateBox("Office_Floor", office.transform, new Vector3(0f, 0.06f, 0f), new Vector3(20.4f, 0.12f, 16.4f), mats["Sidewalk"]);
            // Sleek Corporate Carpet Zones + Polished Central Marble Executive Aisle with Gold Inlay!
            CreateBox("CarpetZone_W", office.transform, new Vector3(-6.2f, 0.124f, 0.4f), new Vector3(6.8f, 0.012f, 14.4f), mats["WallBlue"], false);
            CreateBox("CarpetZone_E", office.transform, new Vector3(6.2f, 0.124f, 0.4f), new Vector3(6.8f, 0.012f, 14.4f), mats["WallBlue"], false);
            CreateBox("ExecAisle_Marble", office.transform, new Vector3(0f, 0.126f, 0f), new Vector3(4.6f, 0.012f, 15.8f), mats["WallCream"], false);
            CreateBox("ExecAisle_GoldL", office.transform, new Vector3(-2.32f, 0.128f, 0f), new Vector3(0.14f, 0.014f, 15.6f), mats["SupplyGold"], false);
            CreateBox("ExecAisle_GoldR", office.transform, new Vector3(2.32f, 0.128f, 0f), new Vector3(0.14f, 0.014f, 15.6f), mats["SupplyGold"], false);

            // Architectural Suspended Ceiling (Y = 5.0m) with Acoustic Grid Beams & 6 Glowing LED Troffer Panels!
            CreateBox("Office_Ceiling", office.transform, new Vector3(0f, 5.0f, 0f), new Vector3(20.6f, 0.25f, 16.6f), mats["White"]);
            for (int gx = -2; gx <= 2; gx++)
                CreateBox($"CeilBeamX_{gx}", office.transform, new Vector3(gx * 4.0f, 4.84f, 0f), new Vector3(0.14f, 0.10f, 16.0f), mats["SilverMetal"], false);
            for (int gz = -2; gz <= 2; gz++)
                CreateBox($"CeilBeamZ_{gz}", office.transform, new Vector3(0f, 4.84f, gz * 3.2f), new Vector3(20.0f, 0.10f, 0.14f), mats["SilverMetal"], false);
            float[] ledX = { -6.0f, 0.0f, 6.0f };
            float[] ledZ = { -3.2f, 3.2f };
            for (int lx = 0; lx < ledX.Length; lx++)
            {
                for (int lz = 0; lz < ledZ.Length; lz++)
                    CreateBox($"OfficeLED_{lx}_{lz}", office.transform, new Vector3(ledX[lx], 4.85f, ledZ[lz]), new Vector3(2.8f, 0.06f, 1.15f), mats["LampGlow"], false);
            }

            // MONUMENTAL 36-STORY ARCHITECTURAL GLASS SKYSCRAPER RISING 46m DIRECTLY ABOVE THE OFFICE FLOOR!
            BuildArchitecturalSkyscraper(
                "Skyline_HQ_Superstructure",
                office.transform,
                new Vector3(0f, 5.1f, 0f),
                20.8f, 41.0f, 16.8f,
                mats["Glass"], mats["SchoolTrim"], mats["SupplyGold"],
                "SKYLINE CORPORATE TOWER (36F)",
                includePodium: false,
                includeHelipad: true,
                includeSpire: true
            );

            // Grand Corporate Glass Entrance Canopy & Illuminated Eye-Level Lobby Signboard outside South Wall!
            CreateBox("Skyline_Canopy", office.transform, new Vector3(0f, 4.15f, -10.5f), new Vector3(11.4f, 0.28f, 4.6f), mats["Glass"], false);
            CreateBox("Skyline_CanopyRim", office.transform, new Vector3(0f, 4.15f, -12.8f), new Vector3(11.6f, 0.34f, 0.24f), mats["SupplyGold"], false);
            CreateBox("Skyline_CanopyLED", office.transform, new Vector3(0f, 3.98f, -12.5f), new Vector3(10.8f, 0.06f, 0.14f), mats["LampGlow"], false);
            CreateBox("Skyline_LobbySignPlate", office.transform, new Vector3(0f, 4.92f, -12.82f), new Vector3(11.4f, 1.18f, 0.20f), mats["TeacherUniformTrim"], false);
            CreateBox("Skyline_LobbySignGold", office.transform, new Vector3(0f, 5.54f, -12.82f), new Vector3(11.6f, 0.10f, 0.24f), mats["SupplyGold"], false);
            CreateWorldLabel(office.transform, "SKYLINE CORPORATE TOWER", new Vector3(0f, 5.10f, -12.96f), Vector3.zero, Color.white, 54);
            CreateWorldLabel(office.transform, "MAIN LOBBY • 36 FLOORS", new Vector3(0f, 4.56f, -12.96f), Vector3.zero, new Color(1f, 0.90f, 0.34f), 28);
            CreateCylinder("Skyline_CanopyColL", office.transform, new Vector3(-5.2f, 2.05f, -12.4f), new Vector3(0.42f, 2.05f, 0.42f), mats["SilverMetal"]);
            CreateCylinder("Skyline_CanopyColR", office.transform, new Vector3(5.2f, 2.05f, -12.4f), new Vector3(0.42f, 2.05f, 0.42f), mats["SilverMetal"]);

            // Perimeter Interior Walls (Height: 5.0m) with Panoramic Curtain-Wall Windows & Wood Accent Panels!
            CreateBox("Office_WallN", office.transform, new Vector3(0f, 2.5f, 8.1f), new Vector3(20.4f, 5.0f, 0.3f), mats["WallCream"]);
            CreateBox("Office_WallW", office.transform, new Vector3(-10.1f, 2.5f, 0f), new Vector3(0.3f, 5.0f, 16.4f), mats["WallCream"]);
            CreateBox("Office_WallE", office.transform, new Vector3(10.1f, 2.5f, 0f), new Vector3(0.3f, 5.0f, 16.4f), mats["WallCream"]);
            CreateBox("Office_WallSL", office.transform, new Vector3(-5.6f, 2.5f, -8.1f), new Vector3(9.2f, 5.0f, 0.3f), mats["WallCream"]);
            CreateBox("Office_WallSR", office.transform, new Vector3(5.6f, 2.5f, -8.1f), new Vector3(9.2f, 5.0f, 0.3f), mats["WallCream"]);
            CreateBox("Office_WallSTop", office.transform, new Vector3(0f, 4.0f, -8.1f), new Vector3(2.8f, 2.0f, 0.3f), mats["WallCream"]);

            // Executive Backlit Corporate Logo Feature Wall (North Wall) + Boardroom 85" Smart Display & Whiteboard!
            CreateBox("ExecLogoWall", office.transform, new Vector3(0f, 2.75f, 7.88f), new Vector3(7.4f, 3.4f, 0.14f), mats["SchoolTrim"], false);
            CreateBox("ExecLogoGoldBar", office.transform, new Vector3(0f, 4.35f, 7.80f), new Vector3(7.5f, 0.14f, 0.10f), mats["SupplyGold"], false);
            CreateBox("BoardroomSmartTV", office.transform, new Vector3(0f, 2.65f, 7.78f), new Vector3(3.4f, 1.75f, 0.10f), mats["ShoeDark"], false);
            CreateBox("BoardroomTVGlow", office.transform, new Vector3(0f, 2.65f, 7.71f), new Vector3(3.15f, 1.52f, 0.04f), mats["WaterBlue"], false);
            CreateWorldLabel(office.transform, "SKYLINE CORP • FLOOR 18\nPHIVOLCS DRRM SAFETY COMMAND", new Vector3(0f, 2.70f, 7.64f), Vector3.zero, Color.white, 24);
            CreateBox("OfficeWhiteboard", office.transform, new Vector3(-5.8f, 2.35f, 7.90f), new Vector3(2.8f, 1.45f, 0.08f), mats["White"], false);
            CreateWorldLabel(office.transform, "FLOOR 18 EVAC PLAN\nSTAIRS ONLY!", new Vector3(-5.8f, 2.38f, 7.82f), Vector3.zero, new Color(0.06f, 0.32f, 0.18f), 20);

            // Office Pantry & Espresso Coffee Station (North-West Corner)
            CreateBox("PantryCounter", office.transform, new Vector3(-8.4f, 0.56f, 6.8f), new Vector3(2.8f, 1.00f, 1.15f), mats["OakWood"]);
            CreateBox("PantryTop", office.transform, new Vector3(-8.4f, 1.10f, 6.8f), new Vector3(2.9f, 0.08f, 1.24f), mats["White"], false);
            CreateBox("CoffeeMachine", office.transform, new Vector3(-8.8f, 1.42f, 6.95f), new Vector3(0.55f, 0.56f, 0.45f), mats["ShoeDark"], false);
            CreateBox("WaterCoolerBase", office.transform, new Vector3(-6.4f, 0.62f, 7.1f), new Vector3(0.56f, 1.12f, 0.56f), mats["White"]);
            CreateCylinder("WaterCoolerJug", office.transform, new Vector3(-6.4f, 1.45f, 7.1f), new Vector3(0.38f, 0.30f, 0.38f), mats["WaterBlue"], false);

            // 6 Detailed Executive Workstations (3 West + 3 East) with Frosted Glass Partitions, Dual Monitors & Chairs!
            for (int c = 0; c < 3; c++)
            {
                float cz = -2.8f + c * 3.4f;
                // West Pod
                CreateBox($"CubicleW_Base_{c}", office.transform, new Vector3(-6.4f, 0.62f, cz), new Vector3(3.0f, 1.15f, 0.14f), mats["SchoolTrim"]);
                CreateBox($"CubicleW_Glass_{c}", office.transform, new Vector3(-6.4f, 1.45f, cz), new Vector3(2.96f, 0.52f, 0.08f), mats["Glass"], false);
                CreateBox($"DeskW_{c}", office.transform, new Vector3(-6.4f, 0.44f, cz + 0.72f), new Vector3(2.6f, 0.80f, 0.95f), mats["OakWood"]);
                CreateBox($"MonitorWL_{c}", office.transform, new Vector3(-6.9f, 1.14f, cz + 0.46f), new Vector3(0.68f, 0.44f, 0.06f), mats["ShoeDark"], false);
                CreateBox($"MonitorWLGlow_{c}", office.transform, new Vector3(-6.9f, 1.14f, cz + 0.50f), new Vector3(0.60f, 0.36f, 0.02f), mats["LampGlow"], false);
                CreateBox($"MonitorWR_{c}", office.transform, new Vector3(-5.9f, 1.14f, cz + 0.46f), new Vector3(0.68f, 0.44f, 0.06f), mats["ShoeDark"], false);
                CreateBox($"MonitorWRGlow_{c}", office.transform, new Vector3(-5.9f, 1.14f, cz + 0.50f), new Vector3(0.60f, 0.36f, 0.02f), mats["WaterBlue"], false);
                CreateBox($"KeyboardW_{c}", office.transform, new Vector3(-6.4f, 0.87f, cz + 0.82f), new Vector3(0.55f, 0.04f, 0.20f), mats["ShoeDark"], false);
                CreateBox($"OfficeChairW_{c}", office.transform, new Vector3(-6.4f, 0.52f, cz + 1.52f), new Vector3(0.56f, 0.92f, 0.54f), mats["ShoeDark"], false);

                // East Pod (South & Mid pods; North-East reserved for Data Center Server Room!)
                if (c < 2)
                {
                    CreateBox($"CubicleE_Base_{c}", office.transform, new Vector3(6.4f, 0.62f, cz - 0.6f), new Vector3(3.0f, 1.15f, 0.14f), mats["SchoolTrim"]);
                    CreateBox($"CubicleE_Glass_{c}", office.transform, new Vector3(6.4f, 1.45f, cz - 0.6f), new Vector3(2.96f, 0.52f, 0.08f), mats["Glass"], false);
                    CreateBox($"DeskE_{c}", office.transform, new Vector3(6.4f, 0.44f, cz + 0.12f), new Vector3(2.6f, 0.80f, 0.95f), mats["OakWood"]);
                    CreateBox($"MonitorE_{c}", office.transform, new Vector3(6.4f, 1.14f, cz - 0.14f), new Vector3(0.76f, 0.46f, 0.06f), mats["ShoeDark"], false);
                    CreateBox($"MonitorEGlow_{c}", office.transform, new Vector3(6.4f, 1.14f, cz - 0.10f), new Vector3(0.68f, 0.38f, 0.02f), mats["WaterBlue"], false);
                    CreateBox($"OfficeChairE_{c}", office.transform, new Vector3(6.4f, 0.52f, cz + 0.92f), new Vector3(0.56f, 0.92f, 0.54f), mats["ShoeDark"], false);
                }
            }

            // Modern Data Center Server Room (North-East) with 3 Glass-Front Server Racks & Glowing Blade LEDs!
            for (int sr = 0; sr < 3; sr++)
            {
                float sz = 2.6f + sr * 1.65f;
                CreateBox($"ServerRack_{sr + 1}", office.transform, new Vector3(8.7f, 1.38f, sz), new Vector3(1.15f, 2.65f, 1.18f), mats["ShoeDark"]);
                CreateBox($"ServerGlass_{sr + 1}", office.transform, new Vector3(8.10f, 1.38f, sz), new Vector3(0.06f, 2.35f, 0.96f), mats["Glass"], false);
                for (int led = 0; led < 5; led++)
                    CreateBox($"ServerLED_{sr}_{led}", office.transform, new Vector3(8.06f, 0.55f + led * 0.42f, sz), new Vector3(0.03f, 0.07f, 0.72f), (led % 2 == 0) ? mats["SafeGreen"] : mats["WaterBlue"], false);
            }
            CreateWorldLabel(office.transform, "DATA CENTER\nHIGH VOLTAGE", new Vector3(8.0f, 3.10f, 4.2f), new Vector3(0f, 90f, 0f), new Color(1f, 0.72f, 0.22f), 22);

            // ENHANCED CORPORATE OFFICE INTERIOR & FINANCIAL DISTRICT PLAZA DETAILS!
            EnhanceOfficeInteriorAndPlaza(office.transform, env.transform);

            // Potted Indoor Office Plants & Waiting Lounge Sofa near Reception!
            Vector3[] officePlants = { new Vector3(-9.0f, 0.12f, -6.8f), new Vector3(9.0f, 0.12f, -6.8f), new Vector3(-3.2f, 0.12f, 7.0f), new Vector3(3.2f, 0.12f, 7.0f) };
            for (int op = 0; op < officePlants.Length; op++)
            {
                CreateCylinder($"OfficePot_{op}", office.transform, officePlants[op] + new Vector3(0f, 0.34f, 0f), new Vector3(0.55f, 0.34f, 0.55f), mats["White"], false);
                CreateSphere($"OfficeFoliage_{op}", office.transform, officePlants[op] + new Vector3(0f, 1.05f, 0f), new Vector3(0.88f, 0.95f, 0.88f), mats["SafeGreen"], false);
            }

            // Safe Spot A: Heavy Executive Steel Conference Desk (with 4 Conference Chairs!) + Safe Spot B: Reinforced Stairwell Core!
            CoverTable coverTable = BuildReusableCoverTable(office.transform, new Vector3(0.5f, 0.12f, 2.4f), "STEEL CONFERENCE DESK", mats["DarkWood"], new Vector3(3.2f, 0.90f, 1.65f),
                "High-Rise Office Safe Spot! Heavy conference desks away from exterior glass curtain walls protect you from falling ceiling grids!");
            CreateBox("ConfChair_L1", office.transform, new Vector3(-1.55f, 0.50f, 2.4f), new Vector3(0.55f, 0.88f, 0.55f), mats["ShoeDark"], false);
            CreateBox("ConfChair_R1", office.transform, new Vector3(2.55f, 0.50f, 2.4f), new Vector3(0.55f, 0.88f, 0.55f), mats["ShoeDark"], false);

            BuildCustomSafeSpot(office.transform, new Vector3(-3.2f, 0.12f, -6.5f), "REINFORCED STAIRWELL CORE WALL",
                "DROP, COVER & HOLD ON (Against Concrete Core Wall)",
                "Skyscraper Structural Safe Spot! The reinforced concrete stairwell core is the strongest part of a tall building — far safer than glass walls!", 1.4f, new Vector3(0f, 0.05f, 1.8f));
            CreateBox("StairCoreSign", office.transform, new Vector3(-3.2f, 3.1f, -7.88f), new Vector3(2.4f, 0.56f, 0.10f), mats["SafeGreen"], false);
            CreateWorldLabel(office.transform, "REINFORCED CORE\nSAFE SHELTER", new Vector3(-3.2f, 3.12f, -7.80f), new Vector3(0f, 180f, 0f), Color.white, 14);

            ExitDoor exitDoor = BuildReusableExitDoor(office.transform, new Vector3(0f, 0.12f, -8.1f), 180f, "STAIRWELL EXIT");
            BuildReusableElevatorTrap(office.transform, new Vector3(5.8f, 0.12f, -7.85f), 0f, "TOWER ELEVATORS");

            // UNIQUE OFFICE HAZARD 1: Arcing Data Center Server Rack Electrical Hazard inside office!
            BuildUniqueHazardZone("Office_ServerRack_ArcHazard", office.transform, new Vector3(7.6f, 0.12f, 4.2f), new Vector3(3.2f, 2.8f, 4.4f),
                "ARCING SERVER RACK (HIGH VOLTAGE)",
                "Unsecured server racks can tip and arc high-voltage electricity during quakes! Stay well away from datacenter cabinets!",
                16f, 30, false, null, 0f, true, false, Color.clear);

            // UNIQUE OFFICE HAZARD 2: High-Rise Falling Curtain-Wall Glass Perimeter right outside Skyline Tower!
            BuildUniqueHazardZone("Office_Skyscraper_GlassZone", env.transform, new Vector3(7.0f, 0.08f, -11.8f), new Vector3(9.0f, 4.0f, 4.4f),
                "FALLING SKYSCRAPER CURTAIN GLASS",
                "Tall glass towers shed shattered window panes from upper floors even after shaking stops! Move quickly out into the open City Park!",
                20f, 40, true, mats["GlassShard"], 15.0f, false, false, Color.clear);

            // Falling Office Hazards: Suspended Ceiling Grid, Filing Cabinet, Pendant Light, Shattering Curtain Glass!
            AddFallingProp("Office_CeilingGrid", office.transform, new Vector3(-2.6f, 4.65f, 1.2f), new Vector3(2.4f, 0.12f, 2.2f), mats["White"], 1.3f, new Vector3(0.6f, -1.3f, -0.4f), "Suspended Ceiling Grid");
            AddFallingProp("Office_LightFixture", office.transform, new Vector3(3.6f, 4.55f, -1.6f), new Vector3(2.0f, 0.15f, 0.45f), mats["LampGlow"], 2.1f, new Vector3(-0.5f, -1.2f, 0.5f), "Hanging Office Light");
            AddFallingProp("Office_FilingCabinet", office.transform, new Vector3(8.8f, 1.15f, -1.2f), new Vector3(0.7f, 2.2f, 1.1f), mats["SilverMetal"], 1.8f, new Vector3(-3.6f, 0.2f, 0f), "Steel Filing Cabinet");
            AddFallingProp("Office_PresentationTV", office.transform, new Vector3(0f, 3.0f, 7.65f), new Vector3(2.4f, 1.3f, 0.16f), mats["Tire"], 2.9f, new Vector3(0f, -0.4f, -3.0f), "Boardroom Wall TV");
            AddShatteringGlass("CurtainWall_L", office.transform, new Vector3(-5.6f, 2.4f, -8.28f), new Vector3(4.2f, 3.4f, 0.10f), 1.5f);
            AddShatteringGlass("CurtainWall_R", office.transform, new Vector3(5.6f, 2.4f, -8.28f), new Vector3(4.2f, 3.4f, 0.10f), 2.6f);

            GameObject ol1 = new GameObject("OfficeLight_1"); ol1.transform.SetParent(office.transform); ol1.transform.localPosition = new Vector3(-4.5f, 4.4f, 0f);
            Light light1 = ol1.AddComponent<Light>(); light1.type = LightType.Point; light1.range = 22f; light1.intensity = 5.0f;
            GameObject ol2 = new GameObject("OfficeLight_2"); ol2.transform.SetParent(office.transform); ol2.transform.localPosition = new Vector3(4.5f, 4.4f, 0f);
            Light light2 = ol2.AddComponent<Light>(); light2.type = LightType.Point; light2.range = 22f; light2.intensity = 4.6f;
            GameObject ol3 = new GameObject("OfficeLight_3"); ol3.transform.SetParent(office.transform); ol3.transform.localPosition = new Vector3(0f, 4.4f, 4.2f);
            Light light3 = ol3.AddComponent<Light>(); light3.type = LightType.Point; light3.range = 18f; light3.intensity = 3.8f;
            ParticleSystem dust = CreateDustParticles("Office_Dust", office.transform, new Vector3(0f, 4.5f, 0f), new Vector3(16f, 0.4f, 12f), new Color(0.80f, 0.80f, 0.82f, 0.46f), 26f, false);

            // All 4 Mission 1 Emergency Supplies neatly placed along the open Central Executive Aisle — super easy to collect!
            List<EmergencySupplyItem> supplies = BuildStandard4Supplies(office.transform,
                new Vector3(-1.6f, 0.75f, -1.8f), new Vector3(1.6f, 0.75f, -1.8f),
                new Vector3(-1.6f, 0.75f, 0.6f), new Vector3(1.6f, 0.75f, 0.6f));

            // --- BREATHTAKING 6-TOWER DOWNTOWN FINANCIAL DISTRICT SKYLINE (ALL TALL BUILDINGS ULTRA-ENHANCED!) ---
            // 1. West Landmark: APEX BANK TOWER (44m Stepped Glass & Gold Corporate Skyscraper + Helipad + Spire!)
            BuildArchitecturalSkyscraper(
                "Tower_ApexBank_West", env.transform, new Vector3(-42f, 0f, 8f),
                24f, 44f, 20f, mats["Glass"], mats["SchoolTrim"], mats["SupplyGold"],
                "APEX BANK TOWER (42F)", includePodium: true, includeHelipad: true, includeSpire: true
            );

            // 2. East Landmark: CENTRAL BUSINESS ANNEX (36m Champagne/Terracotta & Glass High-Rise + Crown Spire!)
            BuildArchitecturalSkyscraper(
                "Tower_CentralAnnex_East", env.transform, new Vector3(42f, 0f, 8f),
                22f, 36f, 18f, mats["WallTerracotta"], mats["ShoeDark"], mats["SilverMetal"],
                "CENTRAL BUSINESS ANNEX (30F)", includePodium: true, includeHelipad: false, includeSpire: true
            );

            // 3. Far-North Center Megatower: PACIFIC GLOBAL EXCHANGE (52m Iconic Twin-Crown Skyscraper!)
            BuildArchitecturalSkyscraper(
                "Tower_PacificExchange_North", env.transform, new Vector3(0f, 0f, 42f),
                26f, 52f, 22f, mats["Glass"], mats["WallBlue"], mats["SupplyGold"],
                "PACIFIC GLOBAL EXCHANGE (50F)", includePodium: true, includeHelipad: true, includeSpire: true
            );

            // 4. North-West Tech Skyscraper: METRO TECH PLAZA (48m Sleek Blue-Steel High-Rise!)
            BuildArchitecturalSkyscraper(
                "Tower_MetroTech_NW", env.transform, new Vector3(-46f, 0f, 42f),
                22f, 48f, 20f, mats["WallBlue"], mats["SilverMetal"], mats["WaterBlue"],
                "METRO TECH PLAZA (45F)", includePodium: true, includeHelipad: false, includeSpire: true
            );

            // 5. North-East Financial Tower: ONE HORIZON CENTER (42m Modern White & Glass High-Rise!)
            BuildArchitecturalSkyscraper(
                "Tower_OneHorizon_NE", env.transform, new Vector3(46f, 0f, 42f),
                22f, 42f, 20f, mats["White"], mats["SchoolTrim"], mats["SupplyGold"],
                "ONE HORIZON CENTER (38F)", includePodium: true, includeHelipad: true, includeSpire: true
            );

            // Falling glass / skyscraper debris perimeter hazards!
            BuildDamagedStructure(env.transform, new Vector3(32f, 0f, -12f), true);
            BuildFallenPoleWithLiveWires("City_FallenPole", env.transform, new Vector3(-12f, 0f, -26f), 18f, true);
            BuildBrokenRoadPatch("City_BrokenAvenue", env.transform, new Vector3(12f, 0.05f, -28f), -10f);
            BuildTrafficCar("CityTaxi_1", env.transform, new Vector3(-45f, 0f, -25f), 1, mats["ShirtYellow"]);
            BuildTrafficCar("CitySedan_2", env.transform, new Vector3(45f, 0f, -31f), -1, mats["CarNavy"]);
            BuildTrafficCar("CityShuttle_3", env.transform, new Vector3(-12f, 0f, -31f), -1, mats["White"]);
            BuildTrafficCar("CitySUV_4", env.transform, new Vector3(18f, 0f, -25f), 1, mats["CarRed"]);
            BuildEmergencySirenTower(env.transform, new Vector3(-16f, 0f, -15f));
            BuildRescueHelicopter("Office_Rescue_Heli", env.transform);
            BuildPostQuakeFire("Office_TransformerFire", env.transform, new Vector3(18f, 0.08f, -26f), "Downtown Transformer Fire");
            BuildJammedSupplyGate("Office_JammedSupply", env.transform, new Vector3(-22f, 0.08f, -24f), 0f, "Jammed Tower Emergency Locker");
            BuildAmbientBirdFlock(env.transform, new Vector3(0f, 38f, -24f), 42f);

            // Open City Park Safe Zone (well clear of tall glass towers!) + Park Benches & Granite Plaza Fountain!
            SafeZoneTrigger safeZone = BuildEvacuationCenter(env.transform, new Vector3(-32f, 0f, -52f), true);
            BuildAmbulance("City_Ambulance", env.transform, new Vector3(-50f, 0f, -52f), 55f);
            BuildFireTruck("City_FireTruck", env.transform, new Vector3(-12f, 0f, -52f), -55f);
            CreateBox("ParkBench_1", env.transform, new Vector3(-18f, 0.45f, -38f), new Vector3(2.4f, 0.48f, 0.72f), mats["OakWood"]);
            CreateBox("ParkBench_2", env.transform, new Vector3(-46f, 0.45f, -38f), new Vector3(2.4f, 0.48f, 0.72f), mats["OakWood"]);
            BuildEvacArrowStrip(env.transform, new[] {
                new Vector3(0f, 0f, -12f), new Vector3(-6f, 0f, -22f), new Vector3(-18f, 0f, -36f), new Vector3(-28f, 0f, -46f)
            });

            Vector3[] parkTrees = { new Vector3(-54f, 0f, -40f), new Vector3(-54f, 0f, -64f), new Vector3(-10f, 0f, -64f), new Vector3(24f, 0f, -46f), new Vector3(-32f, 0f, -68f) };
            for (int i = 0; i < parkTrees.Length; i++) BuildTree($"ParkTree_{i}", env.transform, parkTrees[i], 1.2f);

            // 5 Lively Office Coworkers & Floor Warden inside Floor 18 (Proper Corporate Business Attire & Security Uniforms!)
            Material corpSlacks = mats["TeacherUniformSlacks"];
            AddLocCitizen("Office_ManagerDan", env.transform, new Vector3(-4.0f, 0.12f, 4.8f), "Floor Warden Dan", mats["StudentUniformWhite"], corpSlacks, 1.0f, false, safeZone, SchoolUniformRole.SecurityGuard);
            AddLocCitizen("Office_AnalystKim", env.transform, new Vector3(4.2f, 0.12f, 3.6f), "Analyst Kim", mats["StudentUniformWhite"], corpSlacks, 0.94f, true, safeZone, SchoolUniformRole.OfficeWorker);
            AddLocCitizen("Office_ITMarco", env.transform, new Vector3(5.6f, 0.12f, -1.2f), "IT Engineer Marco", mats["TeacherUniformBlouse"], corpSlacks, 0.98f, false, safeZone, SchoolUniformRole.OfficeWorker);
            AddLocCitizen("Office_CoordBea", env.transform, new Vector3(-4.4f, 0.12f, -0.8f), "HR Coordinator Bea", mats["StudentUniformWhite"], corpSlacks, 0.93f, false, safeZone, SchoolUniformRole.OfficeWorker);
            AddLocCitizen("Office_InternSam", env.transform, new Vector3(-4.4f, 0.12f, 2.2f), "Intern Sam", mats["TeacherUniformBlouse"], corpSlacks, 0.92f, true, safeZone, SchoolUniformRole.OfficeWorker);
            // 4 Additional Outdoor Corporate Commuters along Financial Avenue & City Park Plaza!
            AddLocCitizen("Office_Commuter_Nico", env.transform, new Vector3(-19.5f, 0.08f, -18.2f), "Executive Nico", mats["StudentUniformWhite"], corpSlacks, 0.99f, false, safeZone, SchoolUniformRole.OfficeWorker);
            AddLocCitizen("Office_Commuter_Ella", env.transform, new Vector3(15.5f, 0.08f, -16.2f), "Accountant Ella", mats["TeacherUniformBlouse"], corpSlacks, 0.93f, false, safeZone, SchoolUniformRole.OfficeWorker);
            AddLocCitizen("Office_Commuter_Mark", env.transform, new Vector3(-25.5f, 0.08f, -36.5f), "Architect Mark", mats["StudentUniformWhite"], corpSlacks, 1.00f, true, safeZone, SchoolUniformRole.OfficeWorker);
            AddLocCitizen("Office_Commuter_Mae", env.transform, new Vector3(28.0f, 0.08f, -42.5f), "Analyst Mae", mats["StudentUniformWhite"], corpSlacks, 0.94f, false, safeZone, SchoolUniformRole.OfficeWorker);

            // 6 Rescuable Office NPCs (4 Escort + 2 Carry!) — Tailored Corporate Suits & Security Guard Uniforms!
            List<RescueNPC> npcs = new List<RescueNPC>();
            GameObject npcRoot = new GameObject("Office_Rescue_NPCs"); npcRoot.transform.SetParent(env.transform);
            npcs.Add(BuildSingleNPC("Office_ReceptionistMia", npcRoot.transform, new Vector3(12f, 0.08f, -12f), "Receptionist Mia", "Glass rained down from the upper floors! Let's get to the open park!", "Move far away from glass curtain walls on high-rise towers!", mats["StudentUniformWhite"], corpSlacks, 0.94f, false, 150, SchoolUniformRole.OfficeWorker));
            npcs.Add(BuildSingleNPC("Office_EngineerRico", npcRoot.transform, new Vector3(-24f, 0.08f, -12f), "Engineer Rico", "We used the emergency stairwell instead of the elevator! Lead the way!", "High-rise elevators trap passengers during power loss — always use stairs.", mats["TeacherUniformBlouse"], corpSlacks, 1.01f, false, 150, SchoolUniformRole.OfficeWorker));
            npcs.Add(BuildSingleNPC("Office_BankerLisa", npcRoot.transform, new Vector3(-42f, 0.08f, -14f), "Banker Lisa", "Apex Tower shook violently! Please escort me to the City Park Safe Zone!", "Stay clear of narrow alleys between skyscrapers after an earthquake.", mats["StudentUniformWhite"], corpSlacks, 0.95f, false, 150, SchoolUniformRole.OfficeWorker));
            npcs.Add(BuildSingleNPC("Office_CourierBen", npcRoot.transform, new Vector3(24f, 0.08f, -38f), "Courier Ben", "The avenue cracked right in front of me! Let's join the Evacuation Center!", "Watch for broken curbs, glass shards, and halted city traffic.", mats["ShirtYellow"], mats["PantsDark"], 0.98f));
            npcs.Add(BuildSingleNPC("Office_CarryGuardRaul", npcRoot.transform, new Vector3(-14f, 0.08f, -14f), "Elderly Guard Mang Raul", "My leg got bruised clearing the lobby door — thank you for carrying me!", "Help injured security staff & elderly coworkers reach open ground.", mats["StudentUniformWhite"], corpSlacks, 0.96f, true, 250, SchoolUniformRole.SecurityGuard));
            npcs.Add(BuildSingleNPC("Office_CarryInternChloe", npcRoot.transform, new Vector3(18f, 0.08f, -20f), "Intern Chloe (Sprained Ankle)", "I tripped coming down the fire stairs! Thank you for carrying me to safety!", "Never leave injured coworkers behind near tall glass facades.", mats["TeacherUniformBlouse"], corpSlacks, 0.90f, true, 250, SchoolUniformRole.OfficeWorker));

            // Rubble-Trapped & Panicking Office Side Objectives (Corporate Office Attire!)
            GameObject sideRoot = new GameObject("Office_Side_Objectives"); sideRoot.transform.SetParent(env.transform);
            AddLocRubble("Rubble_ITPaolo", sideRoot.transform, new Vector3(15f, 0.08f, -9.5f), "IT Staff Paolo",
                mats["TeacherUniformBlouse"], 0.98f, safeZone, "VO_RubbleHelp1.wav", SchoolUniformRole.OfficeWorker);
            AddLocRubble("Rubble_ExecGrace", sideRoot.transform, new Vector3(-34f, 0.08f, -6.5f), "Assistant Grace",
                mats["StudentUniformWhite"], 0.93f, safeZone, "VO_RubbleHelp2.wav", SchoolUniformRole.OfficeWorker);

            AddLocPanicker("Panic_EmployeeVic", sideRoot.transform, new Vector3(8f, 0.08f, -19f), "Panicking Employee Vic",
                "Falling Glass Annex", new Vector3(32f, 0.08f, -6f), safeZone.transform.position + new Vector3(-3f, 0f, 3f), mats["StudentUniformWhite"], SchoolUniformRole.OfficeWorker);
            AddLocPanicker("Panic_EmployeeJoy", sideRoot.transform, new Vector3(-22f, 0.08f, -26f), "Panicking Employee Joy",
                "Sparking Avenue Pole", new Vector3(-12f, 0.08f, -26f), safeZone.transform.position + new Vector3(3f, 0f, 3f), mats["TeacherUniformBlouse"], SchoolUniformRole.OfficeWorker);

            // Relief Crates & Hazard Inspection Sites
            GameObject m5Root = new GameObject("Office_Relief_Crates"); m5Root.transform.SetParent(env.transform);
            List<ReliefSupplyCrate> crates = new List<ReliefSupplyCrate>
            {
                BuildSingleReliefCrate("Office_Crate_Clinic", m5Root.transform, new Vector3(-34f, 0.45f, -11f), "Apex Tower Trauma Kit", "Corporate towers maintain trauma kits & hard hats for floor wardens!", mats["FirstAidRed"]),
                BuildSingleReliefCrate("Office_Crate_Lobby", m5Root.transform, new Vector3(10f, 0.45f, -12f), "Skyline Water & Rations", "Emergency water drums supply hundreds of office evacuees!", mats["WaterBlue"]),
                BuildSingleReliefCrate("Office_Crate_Annex", m5Root.transform, new Vector3(36f, 0.45f, -22f), "Rescue Helmets & Lamps", "Hard hats protect responders from falling upper-floor glass!", mats["GoBagOrange"])
            };

            GameObject m6Root = new GameObject("Office_Hazard_Sites"); m6Root.transform.SetParent(env.transform);
            List<HazardWarningPoint> hazards = new List<HazardWarningPoint>
            {
                BuildSingleHazardPoint("Office_Haz_Annex", m6Root.transform, new Vector3(32f, 0.1f, -6.5f), "Falling Glass Business Annex", "Tall buildings shed glass shards long after the main shock!"),
                BuildSingleHazardPoint("Office_Haz_Pole", m6Root.transform, new Vector3(-12f, 0.1f, -22.5f), "Sparking Downtown Power Pole", "Keep pedestrian crowds away from downed city power lines!"),
                BuildSingleHazardPoint("Office_Haz_Avenue", m6Root.transform, new Vector3(12f, 0.1f, -25.0f), "Buckled Financial Avenue", "Marking ruptured avenues clears safe lanes for fire trucks!")
            };

            PlayerController player = BuildPlayer(new Vector3(0.4f, 0.18f, -4.4f));
            FinalizeLocationScene(scene, "Level_Office", "LEVEL 4: OFFICE / TALL BUILDING", "the Skyline Corporate Tower office floor", "heavy conference desk",
                "Exit via the green EMERGENCY STAIRWELL (NEVER use high-rise elevators!), clear the falling glass perimeter, and reach the Open City Park Safe Zone!",
                "Skyline Tower Lobby, Apex Bank Tower & Financial Avenue", "Apex Tower Clinic, Skyline Lobby & Business Annex",
                "Falling Glass Annex, Sparking Downtown Pole & Buckled Avenue",
                true, new Bounds(new Vector3(0f, 2.6f, 0f), new Vector3(20.4f, 6.2f, 16.4f)),
                new Vector3(-12f, 0f, -26f), 15f, false,
                player, coverTable, exitDoor, safeZone, light1, light2, dust, supplies, npcs, crates, hazards,
                new Vector3(-44f, 38f, -66f), new Vector3(4f, 20f, -26f), new Vector3(0f, 14f, 0f), new Vector3(0f, 3f, 0f));
        }

        // =========================================================================
        // LEVEL 5: ROAD / BRIDGE (Level_RoadBridge.unity)
        // =========================================================================

        private static void BuildLevel_RoadBridge()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironmentLighting();

            GameObject env = new GameObject("Road_Bridge_Environment");
            BuildSkyClouds(env.transform);

            // North & South Riverbank Land Masses separated by a 54m River Canyon (Z: -27..+27)
            CreateBox("South_Land", env.transform, new Vector3(0f, -0.5f, -62f), new Vector3(180f, 1f, 70f), mats["Grass"]);
            CreateBox("North_Land", env.transform, new Vector3(0f, -0.5f, 62f), new Vector3(180f, 1f, 70f), mats["Grass"]);
            CreateBox("River_Bed", env.transform, new Vector3(0f, -6.0f, 0f), new Vector3(180f, 1f, 60f), mats["Rubble"]);
            CreateBox("River_Water", env.transform, new Vector3(0f, -4.2f, 0f), new Vector3(180f, 0.3f, 56f), mats["OceanWater"], false);
            CreateBox("Riverbank_Cliff_S", env.transform, new Vector3(0f, -2.5f, -27.5f), new Vector3(180f, 5f, 2f), mats["Rubble"]);
            CreateBox("Riverbank_Cliff_N", env.transform, new Vector3(0f, -2.5f, 27.5f), new Vector3(180f, 5f, 2f), mats["Rubble"]);

            // Main North-South Express Highway & 58m Suspension River Bridge Deck (Y = 0.0)
            CreateBox("Highway_South", env.transform, new Vector3(0f, 0.04f, -58f), new Vector3(20f, 0.08f, 62f), mats["Road"]);
            CreateBox("Highway_North", env.transform, new Vector3(0f, 0.04f, 58f), new Vector3(20f, 0.08f, 62f), mats["Road"]);
            CreateBox("Bridge_Deck", env.transform, new Vector3(0f, -0.35f, 0f), new Vector3(20f, 0.85f, 58f), mats["Road"]);
            CreateBox("Bridge_SteelGirder_W", env.transform, new Vector3(-9.7f, -0.95f, 0f), new Vector3(0.65f, 0.85f, 58f), mats["FirstAidRed"], false);
            CreateBox("Bridge_SteelGirder_E", env.transform, new Vector3(9.7f, -0.95f, 0f), new Vector3(0.65f, 0.85f, 58f), mats["FirstAidRed"], false);
            CreateBox("Bridge_Walkway_W", env.transform, new Vector3(-8.6f, 0.14f, 0f), new Vector3(2.8f, 0.22f, 58f), mats["Sidewalk"]);
            CreateBox("Bridge_Walkway_E", env.transform, new Vector3(8.6f, 0.14f, 0f), new Vector3(2.8f, 0.22f, 58f), mats["Sidewalk"]);
            // Crisp Solid Bridge Safety Parapets + Steel Top Handrails & Yellow Edge Lines!
            CreateBox("Bridge_Rail_W", env.transform, new Vector3(-9.9f, 0.65f, 0f), new Vector3(0.45f, 1.05f, 58f), mats["White"]);
            CreateBox("Bridge_Rail_E", env.transform, new Vector3(9.9f, 0.65f, 0f), new Vector3(0.45f, 1.05f, 58f), mats["White"]);
            CreateBox("Bridge_TopRail_W", env.transform, new Vector3(-9.9f, 1.32f, 0f), new Vector3(0.16f, 0.14f, 58f), mats["FirstAidRed"], false);
            CreateBox("Bridge_TopRail_E", env.transform, new Vector3(9.9f, 1.32f, 0f), new Vector3(0.16f, 0.14f, 58f), mats["FirstAidRed"], false);
            CreateBox("HighwayEdgeLine_W", env.transform, new Vector3(-6.8f, 0.095f, 0f), new Vector3(0.22f, 0.02f, 168f), mats["SupplyGold"], false);
            CreateBox("HighwayEdgeLine_E", env.transform, new Vector3(6.8f, 0.095f, 0f), new Vector3(0.22f, 0.02f, 168f), mats["SupplyGold"], false);
            // Highway Concrete Jersey Barriers flanking North & South approaches
            for (int jb = 0; jb < 2; jb++)
            {
                float jz = jb == 0 ? -42f : 42f;
                CreateBox($"JerseyBarrier_W_{jb}", env.transform, new Vector3(-10.1f, 0.45f, jz), new Vector3(0.45f, 0.85f, 22f), mats["Sidewalk"]);
                CreateBox($"JerseyBarrier_E_{jb}", env.transform, new Vector3(10.1f, 0.45f, jz), new Vector3(0.45f, 0.85f, 22f), mats["Sidewalk"]);
            }
            // Double-Sided Express Highway & Bridge Streetlamps along the entire 150m corridor!
            for (int lz = -66; lz <= 66; lz += 16)
            {
                if (Mathf.Abs(lz - 54) < 5) continue;
                CreateCylinder($"HwyLampW_{lz}", env.transform, new Vector3(-9.8f, 3.6f, lz), new Vector3(0.16f, 3.6f, 0.16f), mats["SilverMetal"], false);
                CreateBox($"HwyLampArmW_{lz}", env.transform, new Vector3(-8.8f, 7.1f, lz), new Vector3(2.2f, 0.14f, 0.14f), mats["SilverMetal"], false);
                CreateBox($"HwyLampGlowW_{lz}", env.transform, new Vector3(-7.9f, 6.98f, lz), new Vector3(0.70f, 0.12f, 0.36f), mats["LampGlow"], false);

                CreateCylinder($"HwyLampE_{lz}", env.transform, new Vector3(9.8f, 3.6f, lz), new Vector3(0.16f, 3.6f, 0.16f), mats["SilverMetal"], false);
                CreateBox($"HwyLampArmE_{lz}", env.transform, new Vector3(8.8f, 7.1f, lz), new Vector3(2.2f, 0.14f, 0.14f), mats["SilverMetal"], false);
                CreateBox($"HwyLampGlowE_{lz}", env.transform, new Vector3(7.9f, 6.98f, lz), new Vector3(0.70f, 0.12f, 0.36f), mats["LampGlow"], false);
            }
            // River Boats floating below the Suspension Bridge!
            CreateBox("RiverBarge_Hull", env.transform, new Vector3(-28f, -3.75f, 4f), new Vector3(11.5f, 1.0f, 3.6f), mats["CarNavy"], false);
            CreateBox("RiverBarge_Cabin", env.transform, new Vector3(-31f, -2.75f, 4f), new Vector3(3.2f, 1.4f, 2.6f), mats["White"], false);
            CreateBox("RiverBarge_Cargo", env.transform, new Vector3(-25.5f, -2.95f, 4f), new Vector3(4.5f, 1.1f, 2.4f), mats["GoBagOrange"], false);
            CreateBox("RiverBoat_Hull", env.transform, new Vector3(30f, -3.85f, -6f), new Vector3(6.8f, 0.85f, 2.4f), mats["White"], false);
            CreateBox("RiverBoat_Canopy", env.transform, new Vector3(30f, -2.85f, -6f), new Vector3(3.4f, 0.14f, 2.1f), mats["ShirtBlue"], false);

            // Invisible safety curbs along riverbanks so player stays on bridge & approaches
            CreateBox("River_Fence_SL", env.transform, new Vector3(-50f, 1.2f, -28f), new Vector3(80f, 2.4f, 0.6f), mats["HazardStripes"]);
            CreateBox("River_Fence_SR", env.transform, new Vector3(50f, 1.2f, -28f), new Vector3(80f, 2.4f, 0.6f), mats["HazardStripes"]);
            CreateBox("River_Fence_NL", env.transform, new Vector3(-50f, 1.2f, 28f), new Vector3(80f, 2.4f, 0.6f), mats["HazardStripes"]);
            CreateBox("River_Fence_NR", env.transform, new Vector3(50f, 1.2f, 28f), new Vector3(80f, 2.4f, 0.6f), mats["HazardStripes"]);

            // Twin Monumental Red-Steel Suspension Bridge Towers, Concrete River Piers, Main Catenary Cables & Vertical Hangers!
            float[] towerZs = { -13f, 13f };
            for (int t = 0; t < towerZs.Length; t++)
            {
                float tz = towerZs[t];
                // Concrete River Caisson Piers anchored cleanly down into the San Miguel Riverbed!
                CreateBox($"RiverPierW_{t}", env.transform, new Vector3(-9.6f, -2.5f, tz), new Vector3(3.2f, 5.2f, 4.4f), mats["Sidewalk"]);
                CreateBox($"RiverPierE_{t}", env.transform, new Vector3(9.6f, -2.5f, tz), new Vector3(3.2f, 5.2f, 4.4f), mats["Sidewalk"]);

                GameObject twr = new GameObject($"Suspension_Tower_{t + 1}");
                twr.transform.SetParent(env.transform);
                twr.transform.position = new Vector3(0f, 0f, tz);
                ShakeableObject twrShake = twr.AddComponent<ShakeableObject>();
                twrShake.positionAmplitude = 0.08f;
                twrShake.rotationAmplitude = 2.6f;

                CreateBox("Pillar_W", twr.transform, new Vector3(-9.6f, 11.2f, 0f), new Vector3(1.65f, 22.8f, 1.95f), mats["FirstAidRed"]);
                CreateBox("Pillar_E", twr.transform, new Vector3(9.6f, 11.2f, 0f), new Vector3(1.65f, 22.8f, 1.95f), mats["FirstAidRed"]);
                CreateBox("PillarGoldCap_W", twr.transform, new Vector3(-9.6f, 22.8f, 0f), new Vector3(1.9f, 0.45f, 2.15f), mats["SupplyGold"], false);
                CreateBox("PillarGoldCap_E", twr.transform, new Vector3(9.6f, 22.8f, 0f), new Vector3(1.9f, 0.45f, 2.15f), mats["SupplyGold"], false);
                CreateSphere("TowerBeacon_W", twr.transform, new Vector3(-9.6f, 23.6f, 0f), new Vector3(0.55f, 0.55f, 0.55f), mats["EmergencyRed"], false);
                CreateSphere("TowerBeacon_E", twr.transform, new Vector3(9.6f, 23.6f, 0f), new Vector3(0.55f, 0.55f, 0.55f), mats["EmergencyRed"], false);

                CreateBox("CrossBeam_Top", twr.transform, new Vector3(0f, 20.5f, 0f), new Vector3(20.8f, 1.5f, 1.6f), mats["FirstAidRed"]);
                CreateBox("CrossBeam_Upper", twr.transform, new Vector3(0f, 15.2f, 0f), new Vector3(20.4f, 1.1f, 1.3f), mats["FirstAidRed"]);
                CreateBox("CrossBeam_Mid", twr.transform, new Vector3(0f, 10.2f, 0f), new Vector3(20.2f, 1.0f, 1.2f), mats["FirstAidRed"]);
                // Diagonal X-Bracing between Upper & Top beams
                CreateBox("XBrace_A", twr.transform, new Vector3(0f, 17.8f, 0f), new Vector3(19.2f, 0.35f, 0.35f), mats["White"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
                CreateBox("XBrace_B", twr.transform, new Vector3(0f, 17.8f, 0f), new Vector3(19.2f, 0.35f, 0.35f), mats["White"], false).transform.localRotation = Quaternion.Euler(0f, 0f, -14f);

                // Sweeping Suspension Cables & Vertical Suspender Hangers!
                for (int s = -1; s <= 1; s += 2)
                {
                    GameObject cabW = CreateCylinder($"CableW_{s}", twr.transform, new Vector3(-9.6f, 11.2f, s * 8.2f), new Vector3(0.24f, 11.4f, 0.24f), mats["SilverMetal"], false);
                    cabW.transform.localRotation = Quaternion.Euler(s * 38f, 0f, 0f);
                    GameObject cabE = CreateCylinder($"CableE_{s}", twr.transform, new Vector3(9.6f, 11.2f, s * 8.2f), new Vector3(0.24f, 11.4f, 0.24f), mats["SilverMetal"], false);
                    cabE.transform.localRotation = Quaternion.Euler(s * 38f, 0f, 0f);
                    // 3 Vertical Suspender Hanger Cables per cable side
                    for (int h = 1; h <= 3; h++)
                    {
                        float hz = s * (h * 3.8f);
                        float hLen = Mathf.Lerp(17.5f, 6.0f, h / 3.2f);
                        CreateCylinder($"HangerW_{s}_{h}", twr.transform, new Vector3(-9.6f, hLen * 0.5f + 0.5f, hz), new Vector3(0.08f, hLen * 0.5f, 0.08f), mats["SilverMetal"], false);
                        CreateCylinder($"HangerE_{s}_{h}", twr.transform, new Vector3(9.6f, hLen * 0.5f + 0.5f, hz), new Vector3(0.08f, hLen * 0.5f, 0.08f), mats["SilverMetal"], false);
                    }
                }
            }
            // Center Main Span Catenary Cable connecting Tower 1 & Tower 2 + Hangers!
            Vector3 prevW = new Vector3(-9.6f, 21.7f, -13f);
            Vector3 prevE = new Vector3(9.6f, 21.7f, -13f);
            for (int seg = 1; seg <= 13; seg++)
            {
                float zCur = Mathf.Lerp(-13f, 13f, seg / 13f);
                float norm = Mathf.Abs(zCur) / 13f;
                float topY = 7.2f + norm * norm * 14.5f;
                Vector3 curW = new Vector3(-9.6f, topY, zCur);
                Vector3 curE = new Vector3(9.6f, topY, zCur);
                // Smooth steel catenary main cable segment between previous & current node
                Vector3 midW = (prevW + curW) * 0.5f;
                float len = Vector3.Distance(prevW, curW);
                GameObject segW = CreateCylinder($"MainCatenaryW_{seg}", env.transform, midW, new Vector3(0.26f, len * 0.52f, 0.26f), mats["SilverMetal"], false);
                segW.transform.up = (curW - prevW).normalized;
                Vector3 midE = (prevE + curE) * 0.5f;
                GameObject segE = CreateCylinder($"MainCatenaryE_{seg}", env.transform, midE, new Vector3(0.26f, len * 0.52f, 0.26f), mats["SilverMetal"], false);
                segE.transform.up = (curE - prevE).normalized;
                prevW = curW;
                prevE = curE;
            }
            for (int hz = -10; hz <= 10; hz += 4)
            {
                float norm = Mathf.Abs(hz) / 13f;
                float topY = 7.2f + norm * norm * 14.5f;
                CreateCylinder($"MidHangerW_{hz}", env.transform, new Vector3(-9.6f, topY * 0.5f, hz), new Vector3(0.08f, topY * 0.5f, 0.08f), mats["SilverMetal"], false);
                CreateCylinder($"MidHangerE_{hz}", env.transform, new Vector3(9.6f, topY * 0.5f, hz), new Vector3(0.08f, topY * 0.5f, 0.08f), mats["SilverMetal"], false);
            }
            // High-Contrast Double-Sided Bridge Nameplates on BOTH North & South Suspension Towers!
            CreateBox("BridgeNamePlate_N", env.transform, new Vector3(0f, 10.2f, 13.72f), new Vector3(17.2f, 1.55f, 0.16f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(env.transform, "SAN MIGUEL RIVER SUSPENSION BRIDGE", new Vector3(0f, 10.22f, 13.86f), new Vector3(0f, 180f, 0f), new Color(1f, 0.92f, 0.36f), 54);
            CreateBox("BridgeNamePlate_S", env.transform, new Vector3(0f, 10.2f, -13.72f), new Vector3(17.2f, 1.55f, 0.16f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(env.transform, "SAN MIGUEL RIVER SUSPENSION BRIDGE", new Vector3(0f, 10.22f, -13.86f), Vector3.zero, new Color(1f, 0.92f, 0.36f), 54);

            // Road Center Dashes
            for (int z = -76; z <= 76; z += 6)
                CreateBox($"RoadDash_{z}", env.transform, new Vector3(0f, 0.10f, z), new Vector3(0.28f, 0.02f, 3.0f), mats["Crosswalk"], false);

            // North Overhead Highway Gantry + Crisp Large Signage + Falling Highway Signs!
            CreateBox("Gantry_PostW", env.transform, new Vector3(-10.5f, 3.8f, 30f), new Vector3(0.55f, 7.6f, 0.55f), mats["SilverMetal"]);
            CreateBox("Gantry_PostE", env.transform, new Vector3(10.5f, 3.8f, 30f), new Vector3(0.55f, 7.6f, 0.55f), mats["SilverMetal"]);
            CreateBox("Gantry_Beam", env.transform, new Vector3(0f, 7.4f, 30f), new Vector3(21.8f, 0.72f, 0.72f), mats["SilverMetal"]);
            CreateBox("Gantry_MainSign", env.transform, new Vector3(0f, 7.85f, 30.42f), new Vector3(15.2f, 1.25f, 0.14f), mats["SafeGreen"], false);
            CreateWorldLabel(env.transform, "METRO SKYWAY EXPRESS — SOUTHBOUND", new Vector3(0f, 7.86f, 30.56f), new Vector3(0f, 180f, 0f), Color.white, 38);
            AddFallingProp("Falling_HighwaySign_1", env.transform, new Vector3(-4.2f, 6.4f, 29.6f), new Vector3(4.2f, 1.6f, 0.16f), mats["SafeGreen"], 1.3f, new Vector3(0f, -1.8f, -1.2f), "Highway Overhead Sign");
            AddFallingProp("Falling_HighwaySign_2", env.transform, new Vector3(4.5f, 6.4f, 29.6f), new Vector3(3.8f, 1.6f, 0.16f), mats["SchoolTrim"], 2.4f, new Vector3(0f, -1.8f, 1.0f), "Bridge Speed Sign");
            AddFallingProp("Falling_BridgeLamp", env.transform, new Vector3(8.5f, 5.8f, 38f), new Vector3(0.6f, 0.3f, 1.4f), mats["LampGlow"], 2.0f, new Vector3(-1.5f, -1.5f, 0f), "Highway Streetlight Fixture");

            // South Overhead Highway Evacuation Gantry pointing straight to the Safe Zone!
            CreateBox("SouthGantry_W", env.transform, new Vector3(-10.5f, 3.8f, -31f), new Vector3(0.55f, 7.6f, 0.55f), mats["SilverMetal"]);
            CreateBox("SouthGantry_E", env.transform, new Vector3(10.5f, 3.8f, -31f), new Vector3(0.55f, 7.6f, 0.55f), mats["SilverMetal"]);
            CreateBox("SouthGantry_Beam", env.transform, new Vector3(0f, 7.4f, -31f), new Vector3(21.8f, 0.72f, 0.72f), mats["SilverMetal"]);
            CreateBox("SouthGantry_Sign", env.transform, new Vector3(0f, 6.55f, -30.6f), new Vector3(14.8f, 1.85f, 0.18f), mats["SafeGreen"], false);
            CreateWorldLabel(env.transform, "EMERGENCY EVACUATION STAGING -> 30m AHEAD", new Vector3(0f, 6.58f, -30.42f), new Vector3(0f, 180f, 0f), Color.white, 36);

            // ULTRA-ENHANCED EXPRESSWAY TOLL PLAZA (3 Glass Toll Booths, Raised Barrier Arms, RFID/CASH LED Lanes!)
            CreateBox("Toll_Canopy", env.transform, new Vector3(0f, 5.5f, 54f), new Vector3(26f, 0.85f, 7.6f), mats["SchoolTrim"]);
            CreateBox("Toll_CanopyGoldRim", env.transform, new Vector3(0f, 5.1f, 50.1f), new Vector3(26.2f, 0.24f, 0.20f), mats["SupplyGold"], false);
            CreateBox("Toll_CanopyLED", env.transform, new Vector3(0f, 5.02f, 54f), new Vector3(22f, 0.08f, 2.2f), mats["LampGlow"], false);
            CreateBox("Toll_SignPlate", env.transform, new Vector3(0f, 6.35f, 50.16f), new Vector3(23.5f, 1.45f, 0.16f), mats["TeacherUniformTrim"], false);
            float[] boothXs = { -9.2f, 0f, 9.2f };
            string[] laneTags = { "RFID FAST LANE", "EMERGENCY LANE", "CASH / RESCUE" };
            for (int tb = 0; tb < boothXs.Length; tb++)
            {
                float bx = boothXs[tb];
                CreateBox($"TollIsland_{tb}", env.transform, new Vector3(bx, 0.25f, 54f), new Vector3(2.8f, 0.5f, 7.8f), mats["Sidewalk"]);
                CreateBox($"TollBooth_{tb}", env.transform, new Vector3(bx, 1.95f, 54f), new Vector3(2.2f, 3.2f, 4.2f), mats["White"]);
                CreateBox($"TollGlass_{tb}", env.transform, new Vector3(bx, 2.25f, 54f), new Vector3(2.28f, 1.45f, 2.8f), mats["Glass"], false);
                CreateBox($"TollLaneSign_{tb}", env.transform, new Vector3(bx, 4.78f, 50.18f), new Vector3(4.6f, 0.72f, 0.14f), tb == 1 ? mats["SafeGreen"] : mats["ShirtBlue"], false);
                // Raised Red/White Barrier Arm (raised open for emergency evacuation!)
                GameObject arm = CreateBox($"TollBarrierArm_{tb}", env.transform, new Vector3(bx + (tb == 2 ? -2.2f : 2.2f), 2.35f, 51.4f), new Vector3(3.4f, 0.14f, 0.14f), mats["FirstAidRed"], false);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, tb == 2 ? -58f : 58f);
                CreateWorldLabel(env.transform, laneTags[tb], new Vector3(bx, 4.79f, 50.06f), Vector3.zero, Color.white, 20);
            }
            CreateWorldLabel(env.transform, "SAN MIGUEL EXPRESSWAY TOLL PLAZA & FIRST-AID POST", new Vector3(0f, 6.38f, 50.02f), Vector3.zero, new Color(1f, 0.92f, 0.36f), 46);

            // Enhanced 2-Story Bridge Operations & Maintenance HQ (East North Approach)
            GameObject ops = new GameObject("Bridge_Operations_HQ");
            ops.transform.SetParent(env.transform);
            ops.transform.position = new Vector3(25f, 0f, 42f);
            CreateBox("Ops_Base", ops.transform, new Vector3(0f, 0.2f, 0f), new Vector3(13.2f, 0.4f, 10.2f), mats["Sidewalk"]);
            CreateBox("Ops_Body", ops.transform, new Vector3(0f, 3.2f, 0f), new Vector3(12.2f, 6.0f, 9.2f), mats["WallTerracotta"]);
            CreateBox("Ops_MidTrim", ops.transform, new Vector3(0f, 3.3f, 0f), new Vector3(12.5f, 0.35f, 9.5f), mats["White"], false);
            CreateBox("Ops_Roof", ops.transform, new Vector3(0f, 6.35f, 0f), new Vector3(12.8f, 0.35f, 9.8f), mats["SchoolTrim"]);
            CreateBox("Ops_GarageDoor", ops.transform, new Vector3(-2.6f, 1.55f, -4.64f), new Vector3(4.2f, 2.8f, 0.14f), mats["SilverMetal"]);
            CreateBox("Ops_EntryDoor", ops.transform, new Vector3(3.4f, 1.35f, -4.64f), new Vector3(1.8f, 2.4f, 0.14f), mats["Glass"]);
            CreateBox("Ops_Canopy", ops.transform, new Vector3(3.4f, 2.75f, -5.4f), new Vector3(3.2f, 0.22f, 1.5f), mats["SchoolTrim"], false);
            CreateBox("Ops_UpWinL", ops.transform, new Vector3(-3.0f, 4.75f, -4.64f), new Vector3(3.2f, 1.4f, 0.12f), mats["Glass"], false);
            CreateBox("Ops_UpWinR", ops.transform, new Vector3(3.0f, 4.75f, -4.64f), new Vector3(3.2f, 1.4f, 0.12f), mats["Glass"], false);
            CreateCylinder("Ops_RadioMast", ops.transform, new Vector3(4.5f, 8.6f, 2.0f), new Vector3(0.14f, 2.2f, 0.14f), mats["SilverMetal"], false);
            CreateBox("Ops_SignPlate", ops.transform, new Vector3(0f, 3.45f, -4.74f), new Vector3(11.4f, 0.92f, 0.12f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(ops.transform, "EXPRESSWAY OPS & MAINTENANCE HQ", new Vector3(0f, 3.46f, -4.86f), Vector3.zero, Color.white, 30);

            // NEW: Expressway Fuel & Rest Stop Service Station (West North Approach, well clear of spawn!)
            GameObject gas = new GameObject("Expressway_Service_Station");
            gas.transform.SetParent(env.transform);
            gas.transform.position = new Vector3(-26f, 0f, 58f);
            CreateBox("Gas_Pad", gas.transform, new Vector3(0f, 0.12f, 0f), new Vector3(16f, 0.24f, 14f), mats["Sidewalk"]);
            CreateBox("Gas_Canopy", gas.transform, new Vector3(0f, 4.6f, 2.2f), new Vector3(13.5f, 0.65f, 6.8f), mats["FirstAidRed"]);
            CreateBox("Gas_CanopyStripe", gas.transform, new Vector3(0f, 4.32f, -1.24f), new Vector3(13.6f, 0.20f, 0.12f), mats["SupplyGold"], false);
            CreateCylinder("Gas_ColL", gas.transform, new Vector3(-4.8f, 2.3f, 2.2f), new Vector3(0.38f, 2.3f, 0.38f), mats["White"]);
            CreateCylinder("Gas_ColR", gas.transform, new Vector3(4.8f, 2.3f, 2.2f), new Vector3(0.38f, 2.3f, 0.38f), mats["White"]);
            CreateBox("Gas_Pump1", gas.transform, new Vector3(-2.4f, 1.05f, 2.2f), new Vector3(0.95f, 1.85f, 0.65f), mats["White"]);
            CreateBox("Gas_Pump2", gas.transform, new Vector3(2.4f, 1.05f, 2.2f), new Vector3(0.95f, 1.85f, 0.65f), mats["White"]);
            CreateBox("Gas_Mart", gas.transform, new Vector3(0f, 2.1f, -4.4f), new Vector3(12f, 4.0f, 4.6f), mats["WallCream"]);
            CreateBox("Gas_MartGlass", gas.transform, new Vector3(0f, 1.6f, -2.06f), new Vector3(8.5f, 2.2f, 0.10f), mats["Glass"], false);
            CreateBox("Gas_SignPlate", gas.transform, new Vector3(0f, 4.65f, -1.26f), new Vector3(12.2f, 0.92f, 0.12f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(gas.transform, "PETRO-SAFE EXPRESS GAS & MART", new Vector3(0f, 4.66f, -1.38f), Vector3.zero, new Color(1f, 0.94f, 0.38f), 32);

            // ENHANCED EXPRESSWAY FLEET, RIVER VALLEY MOUNTAINS, OVERLOOK REST STOP & BRIDGE SOS CALL BOXES!
            EnhanceRoadBridgeEnvironment(env.transform);

            // Roadside Pines framing the Riverbanks & Highway Approaches!
            Vector3[] bridgeTrees = {
                new Vector3(-22f, 0f, -36f), new Vector3(24f, 0f, -38f), new Vector3(-28f, 0f, -58f),
                new Vector3(28f, 0f, -58f), new Vector3(24f, 0f, 58f), new Vector3(-40f, 0f, 40f)
            };
            for (int bt = 0; bt < bridgeTrees.Length; bt++) BuildTree($"HighwayTree_{bt}", env.transform, bridgeTrees[bt], 1.15f);

            // UNIQUE ROAD/BRIDGE SAFE SPOT A: Open Clear Highway Shoulder (clear of overhead gantries, bridge towers & wires!)
            CoverTable coverTable = BuildCustomSafeSpot(env.transform, new Vector3(-13.5f, 0.06f, 36.5f), "OPEN CLEAR HIGHWAY SHOULDER",
                "DROP, COVER & HOLD ON (Open Highway Shoulder — Clear of Wires & Bridge)",
                "Highway Safe Spot! Dropping low on wide open ground far from bridge towers, overhead signs, and power lines keeps you completely safe!", 2.2f, new Vector3(2.4f, 0.05f, 0f));

            // UNIQUE ROAD/BRIDGE SAFE SPOT B: Inside Pulled-Over Vehicle (Parking Brake Set, Clear of Bridge!)
            BuildCar("Player_PulledOver_Car", env.transform, new Vector3(-5.5f, 0.08f, 37f), 180f, mats["CarNavy"]);
            BuildCustomSafeSpot(env.transform, new Vector3(-7.6f, 0.08f, 37.0f), "PULLED-OVER VEHICLE (BRAKE SET)",
                "STAY LOW BY PULLED-OVER VEHICLE (Handbrake Set, Clear of Overpass)",
                "DRRM Driving Rule! If driving when a quake strikes, pull over away from bridges, overpasses & power lines, set the handbrake, and stay low until shaking stops!", 1.5f, new Vector3(-2.0f, 0.05f, 0f));

            // UNIQUE BRIDGE HAZARD 1: Buckled Bridge Expansion Gap Hazard (must detour around via intact side walkway!)
            BuildUniqueHazardZone("Bridge_Expansion_Gap_Hazard", env.transform, new Vector3(-3.5f, 0.10f, 5.0f), new Vector3(5.2f, 2.5f, 3.6f),
                "BUCKLED BRIDGE EXPANSION GAP",
                "Earthquakes rupture bridge expansion joints! Never walk across cracked concrete gaps — stay on the intact bridge side walkway!",
                16f, 30, false, null, 0f, false, true, new Color(0.68f, 0.65f, 0.60f, 0.48f));

            // UNIQUE BRIDGE HAZARD 2: Swaying Suspension Tower Falling Concrete / Steel Rivets Zone!
            BuildUniqueHazardZone("Bridge_Tower_FallZone", env.transform, new Vector3(4.5f, 0.10f, 13.0f), new Vector3(5.6f, 4.0f, 4.4f),
                "SWAYING SUSPENSION TOWER DEBRIS",
                "Overhead steel bridge towers shed bolts and concrete spalling during earthquakes and aftershocks — pass along the clear lane!",
                18f, 35, true, mats["Rubble"], 14.0f, false, false, Color.clear);

            ParticleSystem dust = CreateDustParticles("Bridge_Dust", env.transform, new Vector3(0f, 5.5f, 32f), new Vector3(20f, 0.6f, 18f), new Color(0.76f, 0.72f, 0.66f, 0.44f), 24f, false);

            // 4 Supplies around the Pulled-Over Response Car & Highway Shoulder
            List<EmergencySupplyItem> supplies = BuildStandard4Supplies(env.transform,
                new Vector3(-7.6f, 0.65f, 34.0f), new Vector3(-3.2f, 0.65f, 39.2f),
                new Vector3(-7.5f, 0.65f, 42.2f), new Vector3(-11.5f, 0.65f, 39.5f));

            // Stranded Vehicles, Broken Bridge Patches, Hanging Live Wires & Overpass Hazard
            BuildCar("BridgeCar_1", env.transform, new Vector3(4.5f, 0.08f, 18f), 175f, mats["CarRed"]);
            BuildCar("BridgeCar_2", env.transform, new Vector3(-4.2f, 0.08f, -6f), 5f, mats["ShirtYellow"]);
            BuildCar("SchoolBus_Bridge", env.transform, new Vector3(4.8f, 0.08f, -18f), 180f, mats["GoBagOrange"]);
            BuildBrokenRoadPatch("Bridge_Crack_1", env.transform, new Vector3(-3.5f, 0.09f, 5f), 12f);
            BuildBrokenRoadPatch("Bridge_Crack_2", env.transform, new Vector3(3.5f, 0.09f, -10f), -18f);
            BuildFallenPoleWithLiveWires("Bridge_LiveWire", env.transform, new Vector3(13f, 0f, -34f), 25f, true);
            BuildDamagedStructure(env.transform, new Vector3(-24f, 0f, 40f), true);
            // Distant Metro City Skyline Towers flanking the Highway Horizon!
            BuildArchitecturalSkyscraper("BridgeSkyline_W", env.transform, new Vector3(-56f, 0f, 48f), 20f, 38f, 18f, mats["Glass"], mats["SchoolTrim"], mats["SupplyGold"], "METRO BAY TOWER", true, false, true);
            BuildArchitecturalSkyscraper("BridgeSkyline_E", env.transform, new Vector3(56f, 0f, 46f), 18f, 32f, 16f, mats["WallBlue"], mats["SilverMetal"], mats["WaterBlue"], "HARBOR COMMERCE PLAZA", true, false, true);
            BuildEmergencySirenTower(env.transform, new Vector3(-16f, 0f, -34f));
            BuildRescueHelicopter("Bridge_Rescue_Heli", env.transform);
            BuildPostQuakeFire("Bridge_SedanFire", env.transform, new Vector3(4.5f, 0.08f, 15.2f), "Crashed Bridge Vehicle Fire");
            BuildJammedSupplyGate("Bridge_JammedToolGate", env.transform, new Vector3(-12f, 0.08f, -42f), 90f, "Jammed Highway Patrol Locker");
            BuildAmbientBirdFlock(env.transform, new Vector3(0f, 24f, 0f), 36f);
            AddPerimeterBoundary(env.transform, 86f);

            // South Open Land Highway Evacuation Safe Zone (well clear of bridge!)
            SafeZoneTrigger safeZone = BuildEvacuationCenter(env.transform, new Vector3(0f, 0f, -60f), true);
            BuildAmbulance("Bridge_Ambulance", env.transform, new Vector3(-18f, 0f, -62f), 40f);
            BuildFireTruck("Bridge_FireTruck", env.transform, new Vector3(18f, 0f, -62f), -40f);
            BuildEvacArrowStrip(env.transform, new[] {
                new Vector3(0f, 0f, 24f), new Vector3(0f, 0f, 8f), new Vector3(0f, 0f, -8f),
                new Vector3(0f, 0f, -24f), new Vector3(0f, 0f, -40f), new Vector3(0f, 0f, -52f)
            });

            // 6 Rescuable Highway & Bridge NPCs (4 Escort + 2 Carry!) — Patrol Officer in Security/Highway Uniform!
            List<RescueNPC> npcs = new List<RescueNPC>();
            GameObject npcRoot = new GameObject("Bridge_Rescue_NPCs"); npcRoot.transform.SetParent(env.transform);
            npcs.Add(BuildSingleNPC("Bridge_TollClerk", npcRoot.transform, new Vector3(-5.5f, 0.1f, 50f), "Toll Officer Dan", "I raised all toll barriers so motorists can evacuate! Lead the way across!", "Pull over clear of bridges & overpasses, then evacuate on foot if damaged.", mats["TeacherUniformBlouse"], mats["TeacherUniformSlacks"], 1.0f, false, 150, SchoolUniformRole.SecurityGuard));

            // 4 Additional Highway Patrol & Rest-Stop Commuters (all perform Drop, Cover & Hold On!)
            AddLocCitizen("Hwy_PatrolOfficerRey", env.transform, new Vector3(-13.8f, 0.08f, 45.2f), "Highway Patrol Rey", mats["TeacherUniformBlouse"], mats["TeacherUniformSlacks"], 1.01f, false, safeZone, SchoolUniformRole.SecurityGuard);
            AddLocCitizen("Hwy_GasAttendantJun", env.transform, new Vector3(-21.5f, 0.08f, 55.5f), "Attendant Jun", mats["FirstAidRed"], mats["PantsDark"], 0.97f, false, safeZone);
            AddLocCitizen("Hwy_RestTravelerMia", env.transform, new Vector3(23.5f, 0.08f, -43.5f), "Traveler Mia", mats["ShirtCoral"], mats["PantsDark"], 0.93f, true, safeZone);
            AddLocCitizen("Hwy_OpsEngineerLeo", env.transform, new Vector3(22.5f, 0.08f, 36.5f), "Bridge Engineer Leo", mats["StudentUniformWhite"], mats["TeacherUniformSlacks"], 0.99f, false, safeZone, SchoolUniformRole.OfficeWorker);
            npcs.Add(BuildSingleNPC("Bridge_MotoristSara", npcRoot.transform, new Vector3(6.8f, 0.1f, 16f), "Motorist Sara", "The bridge swayed like a hammock! Please guide me off the span!", "Never stay parked under bridge towers or hanging traffic gantries.", mats["ShirtCoral"], mats["PantsDark"], 0.95f));
            npcs.Add(BuildSingleNPC("Bridge_BusDriver", npcRoot.transform, new Vector3(7.2f, 0.1f, -20f), "Bus Driver Mang Fred", "I set the parking brake right away! Let's move to the South Staging Area!", "Pull smoothly to the shoulder and set the hazard lights & handbrake.", mats["ShirtTeal"], mats["PantsDark"], 1.02f));
            npcs.Add(BuildSingleNPC("Bridge_CyclistJude", npcRoot.transform, new Vector3(-7.2f, 0.1f, -36f), "Cyclist Jude", "The highway cracked ahead — thank you for guiding me to the Safe Zone!", "Watch for wide asphalt fissures and downed highway power lines.", mats["ShirtGreen"], mats["PantsDark"], 0.96f));
            npcs.Add(BuildSingleNPC("Bridge_CarryTitoJun", npcRoot.transform, new Vector3(-6.8f, 0.1f, -4f), "Injured Motorist Tito Jun", "My ankle twisted stepping out of my car — thank you for carrying me off the bridge!", "Carry injured motorists off unstable bridges immediately!", mats["ShirtBlue"], mats["PantsDark"], 0.96f, true, 250));
            npcs.Add(BuildSingleNPC("Bridge_CarryChildElla", npcRoot.transform, new Vector3(6.8f, 0.1f, -15f), "Child Passenger Ella", "The bridge shaking scared me! Thank you for carrying me to Mom at the Safe Zone!", "Reassure and carry young passengers clear of highway traffic & bridges.", mats["FlowerPink"], mats["PantsDark"], 0.72f, true, 250));

            // Rubble-Trapped & Panicking Motorists
            GameObject sideRoot = new GameObject("Bridge_Side_Objectives"); sideRoot.transform.SetParent(env.transform);
            AddLocRubble("Rubble_TruckerMarco", sideRoot.transform, new Vector3(14f, 0.08f, 34f), "Trucker Marco",
                mats["GoBagOrange"], 1.02f, safeZone, "VO_RubbleHelp1.wav");
            AddLocRubble("Rubble_MotoristAnna", sideRoot.transform, new Vector3(-16f, 0.08f, -42f), "Motorist Anna",
                mats["ShirtPurple"], 0.94f, safeZone, "VO_RubbleHelp2.wav");

            AddLocPanicker("Panic_CommuterRex", sideRoot.transform, new Vector3(-8f, 0.08f, 32f), "Panicking Commuter Rex",
                "Damaged Overpass Pier", new Vector3(-24f, 0.08f, 44f), safeZone.transform.position + new Vector3(-3f, 0f, 3f), mats["CarRed"]);
            AddLocPanicker("Panic_CommuterBea", sideRoot.transform, new Vector3(4f, 0.08f, -38f), "Panicking Motorist Bea",
                "Live Highway Wires", new Vector3(13f, 0.08f, -34f), safeZone.transform.position + new Vector3(3f, 0f, 3f), mats["ShirtYellow"]);

            // Relief Crates & Hazard Sites
            GameObject m5Root = new GameObject("Bridge_Relief_Crates"); m5Root.transform.SetParent(env.transform);
            List<ReliefSupplyCrate> crates = new List<ReliefSupplyCrate>
            {
                BuildSingleReliefCrate("Bridge_Crate_Toll", m5Root.transform, new Vector3(-6.2f, 0.45f, 54f), "Toll Plaza Trauma Crate", "Highway toll plazas store roadside trauma kits and flares!", mats["FirstAidRed"]),
                BuildSingleReliefCrate("Bridge_Crate_Shed", m5Root.transform, new Vector3(20f, 0.45f, 37f), "Maintenance Water & Tools", "Bridge crews keep bottled water, crowbars, and rescue ropes ready!", mats["WaterBlue"]),
                BuildSingleReliefCrate("Bridge_Crate_Bus", m5Root.transform, new Vector3(7.5f, 0.45f, -24f), "Highway Patrol Relief Crate", "Emergency blankets & reflective vests keep stranded commuters visible!", mats["GoBagOrange"])
            };

            GameObject m6Root = new GameObject("Bridge_Hazard_Sites"); m6Root.transform.SetParent(env.transform);
            List<HazardWarningPoint> hazards = new List<HazardWarningPoint>
            {
                BuildSingleHazardPoint("Bridge_Haz_Joint", m6Root.transform, new Vector3(-3.5f, 0.14f, 8f), "Buckled Bridge Expansion Joint", "Marking bridge deck cracks prevents vehicles from crossing an unsafe span!"),
                BuildSingleHazardPoint("Bridge_Haz_Pier", m6Root.transform, new Vector3(-24f, 0.1f, 46f), "Cracked Overpass Structure", "Keep motorists clear of cracked concrete overpasses during aftershocks!"),
                BuildSingleHazardPoint("Bridge_Haz_Pole", m6Root.transform, new Vector3(13f, 0.1f, -31f), "Downed Highway Power Pole", "Warning cones alert approaching emergency trucks to live highway wires!")
            };

            PlayerController player = BuildPlayer(new Vector3(-9.5f, 0.18f, 36.5f));
            FinalizeLocationScene(scene, "Level_RoadBridge", "LEVEL 5: ROAD / BRIDGE", "the Highway Bridge Approach", "Highway Safety Shelter (or press [C] in open shoulder)",
                "Cross the San Miguel River Bridge carefully (avoiding buckled joints, falling signs & downed wires) to the Highway Staging Safe Zone!",
                "Toll Plaza, Suspension Bridge Span, Maintenance Shed & South Highway", "Toll Plaza, Maintenance Shed & Stranded Bus",
                "Buckled Bridge Joint, Cracked Overpass & Downed Highway Pole",
                false, new Bounds(Vector3.zero, Vector3.zero),
                new Vector3(0f, 0f, 0f), 14f, false,
                player, coverTable, null, safeZone, null, null, dust, supplies, npcs, crates, hazards,
                new Vector3(-38f, 26f, -50f), new Vector3(-16f, 14f, 24f), new Vector3(0f, 6f, 0f), new Vector3(-6f, 2f, 36f));
        }

        // =========================================================================
        // LEVEL 6: SEASIDE (TSUNAMI) (Level_Seaside.unity)
        // =========================================================================

        private static void BuildLevel_Seaside()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironmentLighting();

            GameObject env = new GameObject("Seaside_Tsunami_Environment");
            BuildSkyClouds(env.transform);

            // --- TOPOGRAPHY: EAST OCEAN -> SANDY BEACH -> COASTAL VILLAGE -> UPHILL RAMP -> HIGHLAND PLATEAU (Y = +7.5m) ---
            // Lower Coastal Village & Beach Ground (Y = 0)
            CreateBox("Coastal_Village_Ground", env.transform, new Vector3(4f, -0.5f, 0f), new Vector3(36f, 1f, 160f), mats["Grass"]);
            CreateBox("Sandy_Beach", env.transform, new Vector3(34f, -0.45f, 0f), new Vector3(36f, 1f, 160f), mats["BeachSand"]);
            CreateBox("Village_Road_NS", env.transform, new Vector3(4f, 0.04f, 0f), new Vector3(9f, 0.08f, 140f), mats["Road"]);
            CreateBox("Evac_Road_EW", env.transform, new Vector3(6f, 0.05f, 0f), new Vector3(30f, 0.08f, 10f), mats["Road"]);

            // Wooden Pier jutting East over the ocean
            CreateBox("Seaside_Pier_Deck", env.transform, new Vector3(48f, 0.65f, -14f), new Vector3(24f, 0.25f, 5.5f), mats["OakWood"]);
            for (int px = 38; px <= 58; px += 5)
            {
                CreateCylinder($"PierPilingN_{px}", env.transform, new Vector3(px, -0.8f, -11.6f), new Vector3(0.35f, 1.8f, 0.35f), mats["DarkWood"]);
                CreateCylinder($"PierPilingS_{px}", env.transform, new Vector3(px, -0.8f, -16.4f), new Vector3(0.35f, 1.8f, 0.35f), mats["DarkWood"]);
            }
            CreateWorldLabel(env.transform, "FISHERMEN'S PIER — TSUNAMI DANGER ZONE!", new Vector3(38f, 3.2f, -14f), new Vector3(0f, -90f, 0f), new Color(1f, 0.85f, 0.25f), 26);

            // Fishing Boats along the sandy shore
            for (int b = 0; b < 3; b++)
            {
                float bz = 14f + b * 12f;
                CreateBox($"BoatHull_{b}", env.transform, new Vector3(38f, 0.35f, bz), new Vector3(4.5f, 0.7f, 1.6f), b % 2 == 0 ? mats["CarNavy"] : mats["CarRed"]);
                CreateBox($"BoatBench_{b}", env.transform, new Vector3(38f, 0.65f, bz), new Vector3(0.4f, 0.2f, 1.5f), mats["OakWood"], false);
            }

            // ACTIVE RISING TSUNAMI OCEAN, TOWERING WAVE WALL, FOAMING CREST, SPRAY MIST & SCATTERED ROAD FLOODWATER!
            GameObject ocean = CreateBox("Tsunami_Ocean_Plane", env.transform, new Vector3(86f, -0.35f, 0f), new Vector3(86f, 0.5f, 190f), mats["OceanWater"], false);
            GameObject waveWall = CreateBox("Tsunami_Wave_Wall", env.transform, new Vector3(49f, 0.9f, 0f), new Vector3(6.4f, 3.6f, 178f), mats["OceanWater"], false);
            waveWall.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            waveWall.SetActive(false);
            GameObject crest = CreateBox("Tsunami_Wave_Crest", env.transform, new Vector3(46f, 0.4f, 0f), new Vector3(3.8f, 1.9f, 178f), mats["White"], false);
            crest.SetActive(false);

            // Rushing floodwater sheet & 14 scattered surging water puddles/foam patches that flow across the coastal road during Tsunami!
            GameObject roadFlood = CreateBox("Tsunami_RoadFloodSheet", env.transform, new Vector3(14f, 0.16f, 0f), new Vector3(18f, 0.12f, 148f), mats["OceanWater"], false);
            roadFlood.SetActive(false);
            Transform[] roadPuddles = new Transform[14];
            for (int p = 0; p < roadPuddles.Length; p++)
            {
                float px = -2.5f + (p % 4) * 4.4f;
                float pz = -42f + p * 6.4f;
                bool isFoam = (p % 3 == 0);
                GameObject pud = CreateCylinder($"TsunamiRoadPuddle_{p}", env.transform,
                    new Vector3(px, 0.11f, pz),
                    new Vector3(isFoam ? 3.2f : 4.8f, 0.04f, isFoam ? 2.4f : 5.4f),
                    isFoam ? mats["White"] : mats["OceanWater"], false);
                pud.SetActive(false);
                roadPuddles[p] = pud.transform;
            }
            ParticleSystem sprayPs = CreateDustParticles("Tsunami_Spray_Mist", env.transform, new Vector3(38f, 2.2f, 0f),
                new Vector3(4f, 1.8f, 110f), new Color(0.88f, 0.96f, 1f, 0.55f), 42f, false);

            GameObject tsunamiMgrObj = new GameObject("Seaside_Tsunami_Hazard");
            tsunamiMgrObj.transform.SetParent(env.transform);
            TsunamiCoastalHazard tsunami = tsunamiMgrObj.AddComponent<TsunamiCoastalHazard>();
            tsunami.waterPlane = ocean.transform;
            tsunami.waveWallVisual = waveWall.transform;
            tsunami.waveCrestVisual = crest.transform;
            tsunami.roadFloodSheet = roadFlood.transform;
            tsunami.scatteredRoadPuddles = roadPuddles;
            tsunami.surgeSprayParticles = sprayPs;
            tsunami.baseWaterX = 86f;
            tsunami.surgeInwardDistance = 34f;
            tsunami.calmWaterY = -0.35f;
            tsunami.surgeWaterY = 3.25f;
            tsunami.warningTriggerX = 2f;
            tsunami.floodDangerX = 15f;
            tsunami.safeElevationY = 4.2f;
            tsunami.waveSpeed = 2.1f;
            tsunami.isSeasideTsunamiLevel = true;

            // --- WIDE SMOOTH CONCRETE UPHILL TSUNAMI EVACUATION RAMP (X = -8 -> -38, Y = 0 -> +7.5m) ---
            // Slope angle: atan2(7.5, 30) = 14.036 degrees, length = sqrt(30^2 + 7.5^2) = 30.923m
            GameObject ramp = CreateBox("Highland_Evacuation_Ramp", env.transform, new Vector3(-23f, 3.65f, 0f), new Vector3(31.4f, 0.5f, 14f), mats["Sidewalk"]);
            ramp.transform.localRotation = Quaternion.Euler(0f, 0f, -14.04f);
            // Ramp Guardrails
            GameObject railN = CreateBox("Ramp_Rail_N", env.transform, new Vector3(-23f, 4.45f, 6.8f), new Vector3(31.4f, 1.1f, 0.35f), mats["SafeGreen"]);
            railN.transform.localRotation = Quaternion.Euler(0f, 0f, -14.04f);
            GameObject railS = CreateBox("Ramp_Rail_S", env.transform, new Vector3(-23f, 4.45f, -6.8f), new Vector3(31.4f, 1.1f, 0.35f), mats["SafeGreen"]);
            railS.transform.localRotation = Quaternion.Euler(0f, 0f, -14.04f);
            // Hillside slopes flanking the ramp
            CreateBox("Hill_Cliff_North", env.transform, new Vector3(-28f, 3.6f, 40f), new Vector3(26f, 8.2f, 66f), mats["MountainRock"]);
            CreateBox("Hill_Cliff_South", env.transform, new Vector3(-28f, 3.6f, -40f), new Vector3(26f, 8.2f, 66f), mats["MountainRock"]);

            // --- HIGHLAND EVACUATION HILLTOP PLATEAU (X = -82..-36, Y = +7.5m) ---
            CreateBox("Highland_Plateau", env.transform, new Vector3(-60f, 3.75f, 0f), new Vector3(48f, 7.5f, 150f), mats["Grass"]);
            CreateBox("HighGroundSignPlate", env.transform, new Vector3(-36.9f, 11.4f, 0f), new Vector3(0.18f, 1.75f, 18.5f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(env.transform, "HIGH GROUND — TSUNAMI SAFE ZONE (+8M)", new Vector3(-36.74f, 11.42f, 0f), new Vector3(0f, -90f, 0f), new Color(0.45f, 1f, 0.65f), 46);
            CreateBox("RampArchPostN", env.transform, new Vector3(-8.2f, 2.2f, 6.8f), new Vector3(0.45f, 4.4f, 0.45f), mats["SafeGreen"]);
            CreateBox("RampArchPostS", env.transform, new Vector3(-8.2f, 2.2f, -6.8f), new Vector3(0.45f, 4.4f, 0.45f), mats["SafeGreen"]);
            CreateBox("RampArchBeam", env.transform, new Vector3(-8.2f, 4.2f, 0f), new Vector3(0.48f, 1.25f, 14.2f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(env.transform, "TSUNAMI EVACUATION RAMP -> CLIMB TO HIGH GROUND!", new Vector3(-7.88f, 4.22f, 0f), new Vector3(0f, -90f, 0f), new Color(1f, 0.92f, 0.25f), 36);

            // Highland Safe Zone at (-54, 7.5, 0) completely above Tsunami surge!
            SafeZoneTrigger safeZone = BuildEvacuationCenter(env.transform, new Vector3(-54f, 7.5f, 0f), true);
            BuildAmbulance("Seaside_Ambulance", env.transform, new Vector3(-54f, 7.5f, -18f), 85f);
            BuildFireTruck("Seaside_FireTruck", env.transform, new Vector3(-54f, 7.5f, 18f), 95f);

            // --- START INTERIOR: BEACHFRONT FAMILY COTTAGE (X: +12..+26, Z: -6..+6) ---
            GameObject cottage = new GameObject("Beachfront_Cottage");
            cottage.transform.SetParent(env.transform);
            cottage.transform.position = new Vector3(19f, 0f, 0f);
            CreateBox("Cottage_Floor", cottage.transform, new Vector3(0f, 0.12f, 0f), new Vector3(14.4f, 0.24f, 12.4f), mats["WoodFloor"]);
            CreateBox("Cottage_Ceiling", cottage.transform, new Vector3(0f, 3.8f, 0f), new Vector3(14.6f, 0.25f, 12.6f), mats["OakWood"]);
            GameObject cRoof = CreateMeshObject("Cottage_Roof", cottage.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 3.92f, 0f), new Vector3(15.2f, 2.2f, 13.4f), Vector3.zero, false);
            cRoof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            CreateBox("Cot_WallN", cottage.transform, new Vector3(0f, 1.95f, 6.1f), new Vector3(14.4f, 3.8f, 0.3f), mats["WallCream"]);
            CreateBox("Cot_WallS", cottage.transform, new Vector3(0f, 1.95f, -6.1f), new Vector3(14.4f, 3.8f, 0.3f), mats["WallCream"]);
            CreateBox("Cot_WallE", cottage.transform, new Vector3(7.1f, 1.95f, 0f), new Vector3(0.3f, 3.8f, 12.4f), mats["WallCream"]);
            // West Wall facing Evacuation Hill has the Exit Door in center!
            CreateBox("Cot_WallWL", cottage.transform, new Vector3(-7.1f, 1.95f, -3.7f), new Vector3(0.3f, 3.8f, 5.0f), mats["WallCream"]);
            CreateBox("Cot_WallWR", cottage.transform, new Vector3(-7.1f, 1.95f, 3.7f), new Vector3(0.3f, 3.8f, 5.0f), mats["WallCream"]);
            CreateBox("Cot_WallWTop", cottage.transform, new Vector3(-7.1f, 3.4f, 0f), new Vector3(0.3f, 1.0f, 2.8f), mats["WallCream"]);

            // Safe Spot A (During Quake): Sturdy Cottage Dining Table!
            CoverTable coverTable = BuildReusableCoverTable(cottage.transform, new Vector3(19.5f, 0.24f, 0.5f), "COTTAGE HARDWOOD TABLE", mats["OakWood"], new Vector3(2.4f, 0.88f, 1.5f),
                "Seaside Quake Safe Spot! Drop under the heavy cottage table while shaking lasts — then IMMEDIATELY sprint uphill away from the sea!");
            // Safe Spot B (Tsunami High-Ground Concrete Shelter on Highland Plateau +7.5m!)
            GameObject bunker = new GameObject("Highland_Tsunami_Bunker");
            bunker.transform.SetParent(env.transform);
            bunker.transform.position = new Vector3(-44f, 7.5f, -12f);
            CreateBox("Bunker_Roof", bunker.transform, new Vector3(0f, 2.7f, 0f), new Vector3(5.6f, 0.4f, 4.4f), mats["Rubble"]);
            CreateBox("Bunker_WallW", bunker.transform, new Vector3(-2.6f, 1.35f, 0f), new Vector3(0.4f, 2.7f, 4.2f), mats["Rubble"]);
            BuildCustomSafeSpot(env.transform, new Vector3(-44f, 7.55f, -12f), "HIGHLAND TSUNAMI SHELTER (+7.5M)",
                "DROP, COVER & HOLD ON (Highland Concrete Shelter — Above Tsunami Surge!)",
                "Ultimate Tsunami Safe Spot! Reinforced high-ground shelter (+7.5m elevation) protects against both aftershocks and rising ocean waves!", 1.8f, new Vector3(2.8f, 0.05f, 0f));

            // UNIQUE SEASIDE HAZARD 1: Collapsing Wooden Pier & Rip-Current Undertow Zone!
            BuildUniqueHazardZone("Seaside_Pier_Undertow", env.transform, new Vector3(41f, 0.7f, -14f), new Vector3(9.0f, 3.0f, 5.4f),
                "COLLAPSING PIER & TSUNAMI UNDERTOW",
                "NEVER run onto piers or beaches after a coastal earthquake — tsunami undertow & surging waves can sweep entire wooden piers away!",
                22f, 40, false, null, 0f, false, true, new Color(0.58f, 0.88f, 1f, 0.55f));

            // UNIQUE SEASIDE HAZARD 2: Coastal Cliffside Rockfall / Landslide beside Hill Road!
            GameObject cliffSlide = new GameObject("Seaside_Cliff_Landslide");
            cliffSlide.transform.SetParent(env.transform);
            cliffSlide.transform.position = new Vector3(-22f, 0.08f, 18f);
            CreateMeshObject("CliffSlide_Ring", cliffSlide.transform, ringMesh, mats["HazardRed"], new Vector3(0f, 0.08f, 0f), new Vector3(4.8f, 1f, 4.8f), Vector3.zero, false);
            CreateWorldLabel(cliffSlide.transform, "HAZARD: COASTAL CLIFF ROCKFALL!", new Vector3(0f, 2.4f, 0f), Vector3.zero, new Color(1f, 0.55f, 0.22f), 22, true);
            BoxCollider csCol = cliffSlide.AddComponent<BoxCollider>(); csCol.isTrigger = true; csCol.center = new Vector3(0f, 1.8f, 0f); csCol.size = new Vector3(8.5f, 4f, 8.5f);
            LandslideZone lsz = cliffSlide.AddComponent<LandslideZone>();
            lsz.boulderMaterial = mats["MountainRock"];
            lsz.spawnOriginOffset = new Vector3(-3f, 8.5f, 6f);
            lsz.spawnSpreadX = 8f;
            lsz.warningTriggerZ = 12f;
            lsz.warningTriggerMaxX = -10f;
            lsz.spawnInterval = 3.2f;

            ExitDoor exitDoor = BuildReusableExitDoor(cottage.transform, new Vector3(11.9f, 0.24f, 0f), 90f, "HIGH GROUND EXIT ->");
            BuildEvacArrowStrip(env.transform, new[] {
                new Vector3(9.5f, 0.02f, 0f), new Vector3(2.0f, 0.02f, 0f), new Vector3(-5.0f, 0.02f, 0f),
                new Vector3(-14.0f, 1.5f, 0f), new Vector3(-24.0f, 4.0f, 0f), new Vector3(-34.0f, 6.6f, 0f),
                new Vector3(-44.0f, 7.52f, 0f)
            });

            // Falling Cottage Props & Ocean-View Shattering Glass
            AddFallingProp("Cottage_Lantern", cottage.transform, new Vector3(-2.4f, 3.3f, 1.8f), new Vector3(0.65f, 0.55f, 0.65f), mats["LampGlow"], 1.1f, new Vector3(0.8f, -1.2f, -0.5f), "Hanging Beach Lantern");
            AddFallingProp("Cottage_CeilingBeam", cottage.transform, new Vector3(2.8f, 3.5f, -1.5f), new Vector3(1.8f, 0.16f, 2.0f), mats["OakWood"], 2.3f, new Vector3(-0.7f, -1.4f, 0.4f), "Wooden Ceiling Panel");
            AddFallingProp("Cottage_Shelf", cottage.transform, new Vector3(6.3f, 1.3f, 2.5f), new Vector3(0.6f, 2.2f, 2.0f), mats["DarkWood"], 1.7f, new Vector3(-3.4f, 0.2f, 0f), "Cottage Wall Shelf");
            AddFallingProp("Cottage_TV", cottage.transform, new Vector3(0f, 2.2f, 5.75f), new Vector3(1.6f, 0.95f, 0.16f), mats["Tire"], 2.8f, new Vector3(0f, -0.4f, -2.8f), "Cottage Wall TV");
            AddShatteringGlass("OceanWindow_1", cottage.transform, new Vector3(7.28f, 2.0f, -2.5f), new Vector3(0.08f, 1.8f, 3.4f), 1.5f);
            AddShatteringGlass("OceanWindow_2", cottage.transform, new Vector3(7.28f, 2.0f, 2.5f), new Vector3(0.08f, 1.8f, 3.4f), 2.6f);

            GameObject cl1 = new GameObject("CottageLight_1"); cl1.transform.SetParent(cottage.transform); cl1.transform.localPosition = new Vector3(-2f, 3.2f, 0f);
            Light light1 = cl1.AddComponent<Light>(); light1.type = LightType.Point; light1.range = 15f; light1.intensity = 4.6f;
            GameObject cl2 = new GameObject("CottageLight_2"); cl2.transform.SetParent(cottage.transform); cl2.transform.localPosition = new Vector3(3f, 3.2f, 0f);
            Light light2 = cl2.AddComponent<Light>(); light2.type = LightType.Point; light2.range = 15f; light2.intensity = 4.0f;
            ParticleSystem dust = CreateDustParticles("Cottage_Dust", cottage.transform, new Vector3(0f, 3.3f, 0f), new Vector3(11f, 0.4f, 9f), new Color(0.84f, 0.80f, 0.72f, 0.48f), 24f, false);

            List<EmergencySupplyItem> supplies = BuildStandard4Supplies(cottage.transform,
                new Vector3(-4.5f, 0.75f, 4.2f), new Vector3(4.5f, 0.75f, 4.2f),
                new Vector3(-4.5f, 0.75f, -4.2f), new Vector3(4.5f, 0.75f, -4.2f));

            // Coastal Village Huts, Enhanced Philippine Coast Guard Station & Elevated Glass Tsunami Watchtower!
            BuildExteriorHouse("Coastal_Hut_N", env.transform, new Vector3(14f, 0f, 24f), 90f, mats["WallTerracotta"]);
            BuildExteriorHouse("Coastal_Hut_S", env.transform, new Vector3(14f, 0f, -26f), 90f, mats["WallBlue"]);

            GameObject cg = new GameObject("CoastGuard_Highland_Station");
            cg.transform.SetParent(env.transform);
            cg.transform.position = new Vector3(-42f, 7.5f, 18f);
            CreateBox("CG_Base", cg.transform, new Vector3(0f, 0.2f, 0f), new Vector3(10.2f, 0.4f, 8.8f), mats["Sidewalk"]);
            CreateBox("CG_Body", cg.transform, new Vector3(0f, 2.4f, 0f), new Vector3(9.4f, 4.4f, 8.0f), mats["White"]);
            CreateBox("CG_StripeBlue", cg.transform, new Vector3(0f, 2.5f, 0f), new Vector3(9.6f, 0.42f, 8.2f), mats["SchoolTrim"], false);
            CreateBox("CG_StripeOrange", cg.transform, new Vector3(0f, 2.1f, 0f), new Vector3(9.6f, 0.24f, 8.2f), mats["GoBagOrange"], false);
            CreateBox("CG_Roof", cg.transform, new Vector3(0f, 4.75f, 0f), new Vector3(10.0f, 0.35f, 8.6f), mats["SchoolTrim"]);
            CreateBox("CG_Door", cg.transform, new Vector3(4.74f, 1.35f, 0f), new Vector3(0.14f, 2.4f, 2.0f), mats["Glass"], false);
            CreateBox("CG_WinL", cg.transform, new Vector3(4.74f, 3.45f, -2.2f), new Vector3(0.14f, 1.25f, 2.0f), mats["Glass"], false);
            CreateBox("CG_WinR", cg.transform, new Vector3(4.74f, 3.45f, 2.2f), new Vector3(0.14f, 1.25f, 2.0f), mats["Glass"], false);
            CreateCylinder("CG_RadarMast", cg.transform, new Vector3(-1.5f, 6.4f, 0f), new Vector3(0.18f, 1.6f, 0.18f), mats["SilverMetal"], false);
            CreateSphere("CG_RadarDome", cg.transform, new Vector3(-1.5f, 8.0f, 0f), new Vector3(1.1f, 0.85f, 1.1f), mats["White"], false);
            CreateBox("CG_SignPlate", cg.transform, new Vector3(4.82f, 3.75f, 0f), new Vector3(0.14f, 0.95f, 7.6f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(cg.transform, "COAST GUARD HIGHLAND POST", new Vector3(4.96f, 3.76f, 0f), new Vector3(0f, -90f, 0f), Color.white, 28);

            // ENHANCED PHILIPPINE SEASIDE COTTAGE INTERIOR, PALM TREES, LIGHTHOUSE, NIPA KUBOS & HIGHLAND VIEWDECK!
            EnhanceSeasideVillageDetails(cottage.transform, env.transform);

            GameObject wt = new GameObject("Coastal_Tsunami_Watchtower");
            wt.transform.SetParent(env.transform);
            wt.transform.position = new Vector3(24f, 0f, 22f);
            float[] legO = { -1.35f, 1.35f };
            for (int lx = 0; lx < 2; lx++)
                for (int lz = 0; lz < 2; lz++)
                    CreateBox($"WT_Leg_{lx}_{lz}", wt.transform, new Vector3(legO[lx], 2.6f, legO[lz]), new Vector3(0.30f, 5.2f, 0.30f), mats["DarkWood"]);
            CreateBox("WT_Deck", wt.transform, new Vector3(0f, 5.25f, 0f), new Vector3(4.6f, 0.28f, 4.6f), mats["OakWood"]);
            CreateBox("WT_CabinBase", wt.transform, new Vector3(0f, 6.0f, 0f), new Vector3(3.4f, 1.2f, 3.4f), mats["White"]);
            CreateBox("WT_CabinGlass", wt.transform, new Vector3(0f, 7.2f, 0f), new Vector3(3.3f, 1.25f, 3.3f), mats["Glass"], false);
            GameObject wtRoof = CreateMeshObject("WT_Roof", wt.transform, gableRoofMesh, mats["FirstAidRed"], new Vector3(0f, 7.9f, 0f), new Vector3(4.4f, 1.4f, 4.4f), Vector3.zero, false);
            wtRoof.transform.localRotation = Quaternion.identity;
            CreateSphere("WT_Beacon", wt.transform, new Vector3(0f, 9.5f, 0f), new Vector3(0.55f, 0.55f, 0.55f), mats["EmergencyRed"], false);
            CreateWorldLabel(wt.transform, "TSUNAMI WATCHTOWER", new Vector3(0f, 10.6f, 0f), Vector3.zero, Color.yellow, 22, true);

            BuildFallenPoleWithLiveWires("Coastal_FallenPole", env.transform, new Vector3(4f, 0f, 14f), 12f, true);
            BuildBrokenRoadPatch("Coastal_BrokenRoad", env.transform, new Vector3(4f, 0.06f, -14f), 8f);
            BuildEmergencySirenTower(env.transform, new Vector3(-4f, 0f, 10f));
            BuildRescueHelicopter("Seaside_Rescue_Heli", env.transform);
            BuildPostQuakeFire("Seaside_GeneratorFire", env.transform, new Vector3(8f, 0.08f, 12f), "Coastal Village Generator Fire");
            BuildJammedSupplyGate("Seaside_JammedCG", env.transform, new Vector3(-44f, 7.5f, 12f), 90f, "Jammed Coast Guard Supply Gate");
            BuildAmbientBirdFlock(env.transform, new Vector3(-10f, 26f, 0f), 38f);
            AddPerimeterBoundary(env.transform, 84f);

            // Trees along village & hilltop
            Vector3[] seasideTrees = {
                new Vector3(-46f, 7.5f, -26f), new Vector3(-68f, 7.5f, -20f), new Vector3(-68f, 7.5f, 20f),
                new Vector3(-46f, 7.5f, 28f), new Vector3(24f, 0f, -18f), new Vector3(24f, 0f, 32f)
            };
            for (int i = 0; i < seasideTrees.Length; i++) BuildTree($"SeasideTree_{i}", env.transform, seasideTrees[i], 1.15f);

            // Family inside Beach Cottage + Coast Guard Officer on Highland Ridge!
            AddLocCitizen("Seaside_Mom", env.transform, new Vector3(16.5f, 0.24f, 3.0f), "Mom (Elena)", mats["ShirtCoral"], mats["PantsDark"], 0.96f, false, safeZone);
            AddLocCitizen("Seaside_Brother", env.transform, new Vector3(22.5f, 0.24f, -2.5f), "Brother Carlo", mats["ShirtBlue"], mats["PantsDark"], 0.88f, true, safeZone);
            AddLocCitizen("Seaside_CoastGuard", env.transform, new Vector3(-36.5f, 7.56f, 16.5f), "Coast Guard Chief Rex", mats["TeacherUniformBlouse"], mats["TeacherUniformSlacks"], 1.02f, false, safeZone, SchoolUniformRole.SecurityGuard);
            AddLocCitizen("Seaside_BeachVendor", env.transform, new Vector3(10.5f, 0.08f, -15.5f), "Ate Minda (Market)", mats["ShirtTeal"], mats["PantsDark"], 0.94f, false, safeZone);

            // 6 Rescuable Coastal Locals (placed on safe village edge & hilltop approach so they remain reachable during surge!)
            List<RescueNPC> npcs = new List<RescueNPC>();
            GameObject npcRoot = new GameObject("Seaside_Rescue_NPCs"); npcRoot.transform.SetParent(env.transform);
            npcs.Add(BuildSingleNPC("Seaside_FisherLito", npcRoot.transform, new Vector3(2f, 0.1f, -8f), "Fisherman Lito", "The sea receded right after the quake — that means a TSUNAMI! Let's run uphill!", "Receding ocean water after a coastal quake is nature's #1 tsunami warning!", mats["ShirtTeal"], mats["PantsDark"], 1.0f));
            npcs.Add(BuildSingleNPC("Seaside_LifeguardSam", npcRoot.transform, new Vector3(2f, 0.1f, 10f), "Lifeguard Sam", "I cleared the beach boardwalk! Let's head straight up the Tsunami Ramp!", "Never stay at the beach to watch incoming tsunami waves — climb high immediately!", mats["CarRed"], mats["PantsDark"], 1.02f));
            npcs.Add(BuildSingleNPC("Seaside_TouristKate", npcRoot.transform, new Vector3(-16f, 2.2f, 3.5f), "Tourist Kate", "I'm halfway up the hill ramp! Let's keep climbing to the Highland Safe Zone!", "Keep moving inland and upward until authorities give the official All-Clear.", mats["ShirtYellow"], mats["PantsDark"], 0.94f));
            npcs.Add(BuildSingleNPC("Seaside_VendorBelen", npcRoot.transform, new Vector3(-40f, 7.55f, -14f), "Vendor Aling Belen", "We made it up to the ridge! Please guide me into the Highland Evacuation Tent!", "Stay on High Ground — tsunamis arrive in multiple waves over hours!", mats["ShirtPurple"], mats["PantsDark"], 0.94f));
            npcs.Add(BuildSingleNPC("Seaside_CarryTatayBerto", npcRoot.transform, new Vector3(-4f, 0.1f, -3.5f), "Tatay Berto (Elderly Fisher)", "I can't climb this steep hill alone — thank you for carrying me to High Ground!", "Elderly coastal residents need physical help climbing tsunami evacuation ramps!", mats["ShirtBlue"], mats["PantsDark"], 0.94f, true, 250));
            npcs.Add(BuildSingleNPC("Seaside_CarryBabyNika", npcRoot.transform, new Vector3(-20f, 3.1f, -3.5f), "Little Nika (Child)", "The ocean waves are so loud! Thank you for carrying me up the hill!", "Carry small children briskly up to elevated tsunami assembly areas!", mats["FlowerPink"], mats["PantsDark"], 0.70f, true, 250));

            // Rubble-Trapped & Panicking Tourists running BACK toward the Tsunami waves!
            GameObject sideRoot = new GameObject("Seaside_Side_Objectives"); sideRoot.transform.SetParent(env.transform);
            AddLocRubble("Rubble_SurferKiko", sideRoot.transform, new Vector3(-3f, 0.08f, -20f), "Surfer Kiko",
                mats["ShirtGreen"], 0.96f, safeZone, "VO_RubbleHelp1.wav");
            AddLocRubble("Rubble_VendorNena", sideRoot.transform, new Vector3(-3f, 0.08f, 22f), "Fish Vendor Nena",
                mats["ShirtCoral"], 0.93f, safeZone, "VO_RubbleHelp2.wav");

            AddLocPanicker("Panic_TouristLeo", sideRoot.transform, new Vector3(-6f, 0.08f, 4f), "Panicking Tourist Leo",
                "Rising Tsunami Waves", new Vector3(32f, 0.08f, 6f), safeZone.transform.position + new Vector3(4f, 0f, 3f), mats["CarRed"]);
            AddLocPanicker("Panic_TouristMina", sideRoot.transform, new Vector3(-6f, 0.08f, -6f), "Panicking Tourist Mina",
                "Flooded Beachfront", new Vector3(32f, 0.08f, -8f), safeZone.transform.position + new Vector3(4f, 0f, -3f), mats["ShirtYellow"]);

            // Relief Crates (placed safely on High Ground & Mid-Hill!) & Hazard Sites
            GameObject m5Root = new GameObject("Seaside_Relief_Crates"); m5Root.transform.SetParent(env.transform);
            List<ReliefSupplyCrate> crates = new List<ReliefSupplyCrate>
            {
                BuildSingleReliefCrate("Seaside_Crate_CG", m5Root.transform, new Vector3(-42f, 7.95f, 13f), "Coast Guard Med Crate", "Highland Coast Guard posts stockpile trauma kits above flood lines!", mats["FirstAidRed"]),
                BuildSingleReliefCrate("Seaside_Crate_HillS", m5Root.transform, new Vector3(-44f, 7.95f, -22f), "Highland Drinking Water", "Tsunami floodwaters contaminate wells — highland water tanks save lives!", mats["WaterBlue"]),
                BuildSingleReliefCrate("Seaside_Crate_Mid", m5Root.transform, new Vector3(-39f, 7.95f, 28f), "Emergency Blankets & Radios", "Dry blankets & VHF marine radios keep coastal evacuees safe on high ground!", mats["GoBagOrange"])
            };

            GameObject m6Root = new GameObject("Seaside_Hazard_Sites"); m6Root.transform.SetParent(env.transform);
            List<HazardWarningPoint> hazards = new List<HazardWarningPoint>
            {
                BuildSingleHazardPoint("Seaside_Haz_FloodRoad", m6Root.transform, new Vector3(-2f, 0.1f, -12f), "Tsunami Flooded Village Road", "Never re-enter flooded coastal roads — waves arrive in multiple surges!"),
                BuildSingleHazardPoint("Seaside_Haz_Pole", m6Root.transform, new Vector3(0f, 0.1f, 14f), "Downed Coastal Power Line", "Water plus live fallen electric wires creates extreme electrocution danger!"),
                BuildSingleHazardPoint("Seaside_Haz_Ridge", m6Root.transform, new Vector3(-36f, 7.6f, 10f), "Unstable Hillside Cliff Edge", "Stay back from rain-softened or quake-cracked coastal cliff edges!")
            };

            PlayerController player = BuildPlayer(new Vector3(16.0f, 0.30f, -2.5f));
            FinalizeLocationScene(scene, "Level_Seaside", "LEVEL 6: SEASIDE (TSUNAMI)", "the Beachfront Cottage", "sturdy cottage dining table",
                "TSUNAMI WARNING! The ocean is surging inland! Exit West immediately and sprint UP the Tsunami Evacuation Ramp to the Highland Safe Zone (+8m)!",
                "Coastal Village Road, Tsunami Ramp & Highland Ridge", "Coast Guard Post, South Ridge & North Ridge",
                "Flooded Village Road, Downed Coastal Power Line & Hillside Cliff Edge",
                true, new Bounds(new Vector3(19f, 2f, 0f), new Vector3(14.4f, 6f, 12.4f)),
                new Vector3(-16f, 2f, 0f), 14f, true,
                player, coverTable, exitDoor, safeZone, light1, light2, dust, supplies, npcs, crates, hazards,
                new Vector3(44f, 26f, -46f), new Vector3(-4f, 16f, -18f), new Vector3(-15f, 4f, 0f), new Vector3(19f, 2f, 0f));
        }

        // =========================================================================
        // ENHANCED PHILIPPINE SCHOOL ARCHITECTURE & CENTER CAMPUS FLAGPOLE BUILDERS
        // =========================================================================

        private static void BuildMainSchoolUpperExterior(Transform roomTransform)
        {
            GameObject upper = new GameObject("MainSchool_UpperFacade");
            upper.transform.SetParent(roomTransform, false);

            // 2nd Floor Academic Wing cleanly sitting above Room 204's ceiling (y = 4.35..8.45)
            CreateBox("UpperFloor_Body", upper.transform, new Vector3(0f, 6.45f, 0f), new Vector3(18.6f, 4.1f, 13.6f), mats["SchoolWall"]);
            CreateBox("UpperFloor_TrimBand", upper.transform, new Vector3(0f, 4.45f, 0f), new Vector3(19.0f, 0.42f, 14.0f), mats["SchoolTrim"], false);
            CreateBox("UpperFloor_Eaves", upper.transform, new Vector3(0f, 8.60f, 0f), new Vector3(19.6f, 0.35f, 14.6f), mats["White"], false);

            // Pitched Gable School Roof + Clock Pediment
            GameObject roof = CreateMeshObject("MainSchool_Roof", upper.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 8.75f, 0f), new Vector3(15.2f, 3.2f, 20.0f), Vector3.zero, false);
            roof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Covered Front Porch Awning & 6 White Corridor Pillars along South Facade (Z = -8.4)
            CreateBox("FrontCorridor_Canopy", upper.transform, new Vector3(0f, 4.28f, -7.75f), new Vector3(18.8f, 0.28f, 2.2f), mats["SchoolTrim"], false);
            CreateBox("UpperBalcony_Rail", upper.transform, new Vector3(0f, 5.15f, -8.65f), new Vector3(18.6f, 0.14f, 0.14f), mats["White"], false);
            float[] colX = { -8.6f, -5.2f, -2.1f, 2.1f, 5.2f, 8.6f };
            for (int i = 0; i < colX.Length; i++)
            {
                CreateBox($"FrontPillar_{i}", upper.transform, new Vector3(colX[i], 2.18f, -8.55f), new Vector3(0.42f, 4.25f, 0.42f), mats["White"]);
                CreateBox($"UpperPillar_{i}", upper.transform, new Vector3(colX[i], 6.45f, -8.55f), new Vector3(0.36f, 4.10f, 0.36f), mats["White"], false);
            }

            // 2nd-Floor Framed Classroom Windows across South Facade
            float[] winX = { -6.6f, -3.5f, 0f, 3.5f, 6.6f };
            for (int i = 0; i < winX.Length; i++)
            {
                CreateBox($"UpperWinFrame_{i}", upper.transform, new Vector3(winX[i], 6.55f, -6.82f), new Vector3(2.35f, 1.55f, 0.14f), mats["White"], false);
                CreateBox($"UpperWinGlass_{i}", upper.transform, new Vector3(winX[i], 6.55f, -6.87f), new Vector3(2.10f, 1.32f, 0.08f), mats["Glass"], false);
            }

            // Bold School Main Building Fascia Sign & Clock Medallion
            CreateBox("MainSignBoard", upper.transform, new Vector3(0f, 8.35f, -8.72f), new Vector3(11.6f, 1.15f, 0.18f), mats["SchoolTrim"], false);
            CreateWorldLabel(upper.transform, "NATIONAL HIGH SCHOOL — MAIN ACADEMIC BUILDING", new Vector3(0f, 8.36f, -8.86f), Vector3.zero, new Color(1f, 0.90f, 0.35f), 26);
        }

        private static void BuildDetailedSchoolWing(string name, Transform parent, Vector3 pos, float rotY,
            float width, float depth, Material wallMat, Material trimMat, string buildingTitle, bool hasClinicCross)
        {
            GameObject b = new GameObject(name);
            b.transform.SetParent(parent);
            b.transform.position = pos;
            b.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            float halfD = depth * 0.5f;
            // Concrete Foundation + 2-Story Academic Body + Trim Bands
            CreateBox("Foundation", b.transform, new Vector3(0f, 0.25f, 0f), new Vector3(width + 0.8f, 0.50f, depth + 2.6f), mats["Sidewalk"]);
            CreateBox("Body", b.transform, new Vector3(0f, 4.45f, 0f), new Vector3(width, 8.4f, depth), wallMat);
            CreateBox("MidFloorBand", b.transform, new Vector3(0f, 4.35f, 0f), new Vector3(width + 0.45f, 0.42f, depth + 0.45f), trimMat, false);
            CreateBox("TopCornice", b.transform, new Vector3(0f, 8.75f, 0f), new Vector3(width + 0.9f, 0.38f, depth + 0.9f), mats["White"], false);

            // Pitched Tiled Roof
            GameObject roof = CreateMeshObject("PitchedRoof", b.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 8.90f, 0f), new Vector3(depth + 1.4f, 3.1f, width + 1.4f), Vector3.zero, false);
            roof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Front Covered School Veranda (Corridor Floor, Upper Walkway, Columns & Safety Railings!)
            float verandaZ = -(halfD + 1.25f);
            CreateBox("UpperCorridorSlab", b.transform, new Vector3(0f, 4.35f, verandaZ), new Vector3(width + 0.4f, 0.28f, 2.5f), mats["White"], false);
            CreateBox("UpperBalconyRail", b.transform, new Vector3(0f, 5.25f, verandaZ - 1.12f), new Vector3(width + 0.2f, 0.14f, 0.12f), trimMat, false);
            CreateBox("UpperBalconyMidRail", b.transform, new Vector3(0f, 4.82f, verandaZ - 1.12f), new Vector3(width + 0.2f, 0.08f, 0.08f), mats["White"], false);

            int pillarCount = 6;
            for (int i = 0; i < pillarCount; i++)
            {
                float px = Mathf.Lerp(-width * 0.46f, width * 0.46f, i / (float)(pillarCount - 1));
                CreateBox($"VerandaCol_{i}", b.transform, new Vector3(px, 4.45f, verandaZ - 1.12f), new Vector3(0.42f, 8.4f, 0.42f), mats["White"], false);
            }

            // Ground & 2nd-Floor Framed Classroom Windows + Classroom Doors
            int bayCount = 5;
            for (int i = 0; i < bayCount; i++)
            {
                float bx = Mathf.Lerp(-width * 0.38f, width * 0.38f, i / (float)(bayCount - 1));
                // 2nd Floor Window
                CreateBox($"Win2Frame_{i}", b.transform, new Vector3(bx, 6.55f, -halfD - 0.06f), new Vector3(2.4f, 1.55f, 0.12f), mats["White"], false);
                CreateBox($"Win2Glass_{i}", b.transform, new Vector3(bx, 6.55f, -halfD - 0.10f), new Vector3(2.15f, 1.32f, 0.06f), mats["Glass"], false);

                if (i == 2)
                {
                    // Center Double School Entrance Door + Entrance Stairs
                    CreateBox("MainDoorFrame", b.transform, new Vector3(bx, 1.75f, -halfD - 0.06f), new Vector3(2.6f, 2.95f, 0.14f), mats["White"], false);
                    CreateBox("MainDoor", b.transform, new Vector3(bx, 1.68f, -halfD - 0.10f), new Vector3(2.3f, 2.75f, 0.08f), mats["OakWood"], false);
                    CreateBox("DoorGlassL", b.transform, new Vector3(bx - 0.52f, 2.05f, -halfD - 0.15f), new Vector3(0.65f, 1.1f, 0.04f), mats["Glass"], false);
                    CreateBox("DoorGlassR", b.transform, new Vector3(bx + 0.52f, 2.05f, -halfD - 0.15f), new Vector3(0.65f, 1.1f, 0.04f), mats["Glass"], false);
                }
                else
                {
                    // 1st Floor Classroom Window
                    CreateBox($"Win1Frame_{i}", b.transform, new Vector3(bx, 2.35f, -halfD - 0.06f), new Vector3(2.4f, 1.55f, 0.12f), mats["White"], false);
                    CreateBox($"Win1Glass_{i}", b.transform, new Vector3(bx, 2.35f, -halfD - 0.10f), new Vector3(2.15f, 1.32f, 0.06f), mats["Glass"], false);
                }
            }

            // Optional Clinic Red Cross Emblem
            if (hasClinicCross)
            {
                CreateBox("ClinicCrossV", b.transform, new Vector3(width * 0.36f, 7.65f, verandaZ - 1.24f), new Vector3(0.32f, 1.15f, 0.08f), mats["FirstAidRed"], false);
                CreateBox("ClinicCrossH", b.transform, new Vector3(width * 0.36f, 7.65f, verandaZ - 1.24f), new Vector3(1.15f, 0.32f, 0.08f), mats["FirstAidRed"], false);
            }

            // Bold School Wing Fascia Signboard
            CreateBox("WingSignBoard", b.transform, new Vector3(0f, 8.45f, verandaZ - 1.24f), new Vector3(width * 0.72f, 1.05f, 0.16f), trimMat, false);
            CreateWorldLabel(b.transform, buildingTitle, new Vector3(0f, 8.46f, verandaZ - 1.36f), Vector3.zero, Color.white, 26);
        }

        private static void BuildSchoolCanteenPavilion(string name, Transform parent, Vector3 pos)
        {
            GameObject c = new GameObject(name);
            c.transform.SetParent(parent);
            c.transform.position = pos;

            // 1. Raised Tiled Canteen Floor Pad + Bright Cream Kitchen Building Core
            CreateBox("CanteenPad", c.transform, new Vector3(0f, 0.20f, 0f), new Vector3(19.8f, 0.40f, 14.2f), mats["Sidewalk"]);
            CreateBox("CanteenDiningTile", c.transform, new Vector3(0f, 0.41f, 3.2f), new Vector3(18.6f, 0.04f, 7.0f), mats["WallCream"], false);
            CreateBox("KitchenBlock", c.transform, new Vector3(0f, 2.75f, -3.2f), new Vector3(18.2f, 5.1f, 6.2f), mats["WallCream"]);
            CreateBox("KitchenTrimBand", c.transform, new Vector3(0f, 4.95f, -3.2f), new Vector3(18.5f, 0.36f, 6.5f), mats["SchoolTrim"], false);
            CreateBox("KitchenBacksplash", c.transform, new Vector3(0f, 2.15f, -0.04f), new Vector3(16.6f, 2.4f, 0.08f), mats["WaterBlue"], false);

            // 2. Full Filipino Turo-Turo Serving Counter, Hot Food Steam Trays, Sneeze Guard & Cashier Station!
            CreateBox("ServingCounterBase", c.transform, new Vector3(-1.2f, 0.92f, 0.65f), new Vector3(13.2f, 1.05f, 1.15f), mats["OakWood"]);
            CreateBox("ServingCounterTop", c.transform, new Vector3(-1.2f, 1.48f, 0.65f), new Vector3(13.4f, 0.10f, 1.28f), mats["SilverMetal"], false);
            CreateBox("SneezeGuardGlass", c.transform, new Vector3(-1.2f, 1.88f, 1.15f), new Vector3(9.4f, 0.72f, 0.06f), mats["Glass"], false);
            CreateBox("SneezeGuardTop", c.transform, new Vector3(-1.2f, 2.24f, 0.92f), new Vector3(9.4f, 0.05f, 0.52f), mats["Glass"], false);
            // 6 Stainless Steam Food Warmer Trays with Colorful Filipino Meals (Rice, Adobo, Pancit, Veggies, Soup, Fruit!)
            Material[] dishMats = { mats["White"], mats["DarkWood"], mats["SupplyGold"], mats["SafeGreen"], mats["GoBagOrange"], mats["FirstAidRed"] };
            for (int d = 0; d < 6; d++)
            {
                float dx = -5.2f + d * 1.55f;
                CreateBox($"FoodPan_{d}", c.transform, new Vector3(dx, 1.56f, 0.65f), new Vector3(1.22f, 0.12f, 0.76f), mats["SilverMetal"], false);
                CreateBox($"FoodDish_{d}", c.transform, new Vector3(dx, 1.63f, 0.65f), new Vector3(1.06f, 0.06f, 0.62f), dishMats[d], false);
            }
            // Cashier Register & Tray Stack on East End of Serving Counter
            CreateBox("CashRegisterBase", c.transform, new Vector3(4.35f, 1.68f, 0.65f), new Vector3(0.75f, 0.34f, 0.62f), mats["ShoeDark"], false);
            CreateBox("CashRegisterScreen", c.transform, new Vector3(4.35f, 1.98f, 0.58f), new Vector3(0.55f, 0.32f, 0.08f), mats["Glass"], false);
            CreateBox("TrayStack", c.transform, new Vector3(-6.85f, 1.66f, 0.65f), new Vector3(0.72f, 0.28f, 0.52f), mats["ShirtBlue"], false);

            // Illuminated Glass-Door Beverages & Juice Cooler Fridge beside Counter!
            CreateBox("DrinksCoolerBody", c.transform, new Vector3(7.15f, 1.65f, 0.35f), new Vector3(1.85f, 2.55f, 1.10f), mats["White"]);
            CreateBox("DrinksCoolerHeader", c.transform, new Vector3(7.15f, 2.75f, 0.92f), new Vector3(1.75f, 0.34f, 0.06f), mats["ShirtBlue"], false);
            CreateBox("DrinksCoolerGlass", c.transform, new Vector3(7.15f, 1.48f, 0.92f), new Vector3(1.62f, 1.98f, 0.05f), mats["Glass"], false);
            Material[] drinkMats = { mats["WaterBlue"], mats["SafeGreen"], mats["GoBagOrange"], mats["FirstAidRed"] };
            for (int sh = 0; sh < 3; sh++)
            {
                float sy = 0.85f + sh * 0.58f;
                for (int bt = -2; bt <= 2; bt++)
                    CreateCylinder($"CoolerDrink_{sh}_{bt + 2}", c.transform, new Vector3(7.15f + bt * 0.28f, sy, 0.72f), new Vector3(0.14f, 0.22f, 0.14f), drinkMats[(sh + bt + 4) % drinkMats.Length], false);
            }

            // Colorful Overhead Canteen Menu & Price Board!
            CreateBox("CanteenMenuBoard", c.transform, new Vector3(-1.2f, 3.62f, 0.02f), new Vector3(11.4f, 1.42f, 0.12f), mats["TeacherUniformTrim"], false);
            CreateBox("CanteenMenuTrim", c.transform, new Vector3(-1.2f, 4.35f, 0.02f), new Vector3(11.6f, 0.12f, 0.16f), mats["SupplyGold"], false);
            CreateWorldLabel(c.transform, "SCHOOL CANTEEN MENU\nRICE MEALS P45  •  PANCIT P25  •  FRUIT JUICE P15  •  WATER P15",
                new Vector3(-1.2f, 3.64f, 0.12f), new Vector3(0f, 180f, 0f), new Color(1f, 0.92f, 0.42f), 22);

            // 3. Eco-School Handwashing Sink Station & 3-Color Waste Segregation Bins on West Side!
            CreateBox("HandwashCounter", c.transform, new Vector3(-8.45f, 0.90f, 2.2f), new Vector3(1.1f, 1.0f, 2.6f), mats["White"]);
            CreateBox("HandwashBasin1", c.transform, new Vector3(-8.40f, 1.42f, 1.6f), new Vector3(0.65f, 0.06f, 0.75f), mats["SilverMetal"], false);
            CreateBox("HandwashBasin2", c.transform, new Vector3(-8.40f, 1.42f, 2.8f), new Vector3(0.65f, 0.06f, 0.75f), mats["SilverMetal"], false);
            CreateWorldLabel(c.transform, "WASH HANDS\nBEFORE EATING", new Vector3(-8.45f, 2.25f, 2.2f), new Vector3(0f, -90f, 0f), new Color(0.45f, 0.94f, 1f), 16);
            Material[] binMats = { mats["SafeGreen"], mats["ShirtBlue"], mats["FirstAidRed"] };
            for (int b = 0; b < 3; b++)
                CreateBox($"EcoTrashBin_{b}", c.transform, new Vector3(-8.45f, 0.85f, 4.35f + b * 0.72f), new Vector3(0.55f, 0.90f, 0.55f), binMats[b]);

            // 4. Open Covered Dining Pavilion Roof, Columns, Spinning Ceiling Fans & Hanging Pendant Lamps!
            CreateBox("PavilionFascia", c.transform, new Vector3(0f, 5.25f, 0f), new Vector3(20.0f, 0.52f, 14.4f), mats["SchoolTrim"], false);
            CreateBox("PavilionGoldTrim", c.transform, new Vector3(0f, 4.98f, 0f), new Vector3(20.1f, 0.12f, 14.5f), mats["SupplyGold"], false);
            GameObject roof = CreateMeshObject("CanteenRoof", c.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 5.50f, 0f), new Vector3(15.0f, 2.7f, 20.6f), Vector3.zero, false);
            roof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            for (int i = 0; i < 5; i++)
            {
                float px = -8.6f + i * 4.3f;
                CreateBox($"DiningCol_{i}", c.transform, new Vector3(px, 2.70f, 6.55f), new Vector3(0.40f, 5.0f, 0.40f), mats["White"]);
            }

            // 2 Spinning Canteen Ceiling Fans + 3 Warm Hanging Pendant Lamps!
            float[] cfX = { -4.2f, 4.2f };
            for (int f = 0; f < 2; f++)
            {
                GameObject fan = new GameObject($"CanteenFan_{f}");
                fan.transform.SetParent(c.transform, false);
                fan.transform.localPosition = new Vector3(cfX[f], 4.65f, 3.8f);
                CreateCylinder("Rod", fan.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.08f, 0.30f, 0.08f), mats["SilverMetal"], false);
                GameObject hub = new GameObject("Blades");
                hub.transform.SetParent(fan.transform, false);
                CreateCylinder("Hub", hub.transform, Vector3.zero, new Vector3(0.32f, 0.12f, 0.32f), mats["White"], false);
                CreateBox("B1", hub.transform, Vector3.zero, new Vector3(2.3f, 0.04f, 0.24f), mats["White"], false);
                CreateBox("B2", hub.transform, Vector3.zero, new Vector3(0.24f, 0.04f, 2.3f), mats["White"], false);
                CeilingFanSpinner sp = fan.AddComponent<CeilingFanSpinner>();
                sp.bladesHub = hub.transform;
                sp.normalSpinSpeed = f == 0 ? 210f : -195f;
            }
            for (int lp = -1; lp <= 1; lp++)
            {
                CreateCylinder($"CanteenLampCord_{lp + 1}", c.transform, new Vector3(lp * 5.2f, 4.65f, 3.8f), new Vector3(0.04f, 0.45f, 0.04f), mats["ShoeDark"], false);
                CreateSphere($"CanteenLampShade_{lp + 1}", c.transform, new Vector3(lp * 5.2f, 4.18f, 3.8f), new Vector3(0.56f, 0.34f, 0.56f), mats["LampGlow"], false);
            }

            // 5. 4 Detailed Student Dining Tables with Benches, Lunch Trays, Juice Cups & Napkin Holders!
            float[] tblX = { -5.4f, -1.5f, 2.4f, 6.3f };
            for (int t = 0; t < tblX.Length; t++)
            {
                float tx = tblX[t];
                CreateBox($"LunchTable_{t}", c.transform, new Vector3(tx, 1.02f, 4.0f), new Vector3(2.85f, 0.12f, 1.25f), mats["OakWood"]);
                CreateBox($"LunchTableLegL_{t}", c.transform, new Vector3(tx - 1.15f, 0.70f, 4.0f), new Vector3(0.14f, 0.58f, 0.95f), mats["ShoeDark"], false);
                CreateBox($"LunchTableLegR_{t}", c.transform, new Vector3(tx + 1.15f, 0.70f, 4.0f), new Vector3(0.14f, 0.58f, 0.95f), mats["ShoeDark"], false);
                CreateBox($"LunchBenchA_{t}", c.transform, new Vector3(tx, 0.66f, 4.98f), new Vector3(2.75f, 0.10f, 0.42f), mats["SchoolTrim"]);
                CreateBox($"LunchBenchB_{t}", c.transform, new Vector3(tx, 0.66f, 3.02f), new Vector3(2.75f, 0.10f, 0.42f), mats["SchoolTrim"]);
                // Lunch Trays, Drink Cups & Napkin Dispenser on Table
                CreateBox($"LunchTrayA_{t}", c.transform, new Vector3(tx - 0.68f, 1.11f, 3.85f), new Vector3(0.62f, 0.04f, 0.44f), mats["ShirtBlue"], false);
                CreateCylinder($"LunchCupA_{t}", c.transform, new Vector3(tx - 0.50f, 1.21f, 3.82f), new Vector3(0.11f, 0.10f, 0.11f), mats["GoBagOrange"], false);
                CreateBox($"LunchTrayB_{t}", c.transform, new Vector3(tx + 0.68f, 1.11f, 4.18f), new Vector3(0.62f, 0.04f, 0.44f), mats["SafeGreen"], false);
                CreateCylinder($"LunchCupB_{t}", c.transform, new Vector3(tx + 0.52f, 1.21f, 4.20f), new Vector3(0.11f, 0.10f, 0.11f), mats["WaterBlue"], false);
                CreateBox($"NapkinBox_{t}", c.transform, new Vector3(tx, 1.16f, 4.0f), new Vector3(0.22f, 0.16f, 0.16f), mats["White"], false);
            }

            // Crisp Bold Signboards facing BOTH Courtyard North (+Z) and Courtyard West (-X)!
            CreateBox("CanteenSignNorth", c.transform, new Vector3(0f, 5.28f, 7.24f), new Vector3(11.2f, 1.05f, 0.12f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(c.transform, "SCHOOL CANTEEN & DINING PAVILION", new Vector3(0f, 5.30f, 7.36f), new Vector3(0f, 180f, 0f), new Color(1f, 0.92f, 0.38f), 36);
            CreateBox("CanteenSignWest", c.transform, new Vector3(-10.04f, 5.28f, 1.2f), new Vector3(0.12f, 1.05f, 9.6f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(c.transform, "SCHOOL CANTEEN", new Vector3(-10.16f, 5.30f, 1.2f), new Vector3(0f, 90f, 0f), new Color(1f, 0.92f, 0.38f), 36);
        }

        private static void BuildSchoolLibraryAndClinicWing(string name, Transform parent, Vector3 pos)
        {
            GameObject b = new GameObject(name);
            b.transform.SetParent(parent);
            b.transform.position = pos;

            float width = 22f;
            float depth = 14f;
            float halfD = depth * 0.5f;
            float verandaZ = -(halfD + 1.25f);

            // 1. Concrete Foundation + Warm Hardwood Walk-In Library Floor!
            CreateBox("Foundation", b.transform, new Vector3(0f, 0.18f, 0f), new Vector3(width + 0.8f, 0.36f, depth + 2.6f), mats["Sidewalk"]);
            CreateBox("LibraryWoodFloor", b.transform, new Vector3(-3.0f, 0.38f, 0f), new Vector3(15.6f, 0.06f, depth - 0.4f), mats["WoodFloor"], false);

            // 2. OPEN WALK-IN GROUND-FLOOR LIBRARY SHELL (Back Wall, West Wall, Divider to Clinic, Front Framed Archway!)
            CreateBox("LibWall_Back", b.transform, new Vector3(-3.0f, 2.35f, halfD - 0.15f), new Vector3(16.0f, 4.1f, 0.30f), mats["WallCream"]);
            CreateBox("LibWall_West", b.transform, new Vector3(-10.85f, 2.35f, 0f), new Vector3(0.30f, 4.1f, depth), mats["WallCream"]);
            CreateBox("LibWall_FrontL", b.transform, new Vector3(-8.4f, 2.35f, -halfD + 0.15f), new Vector3(5.0f, 4.1f, 0.30f), mats["WallCream"]);
            CreateBox("LibWall_FrontR", b.transform, new Vector3(2.4f, 2.35f, -halfD + 0.15f), new Vector3(4.8f, 4.1f, 0.30f), mats["WallCream"]);
            CreateBox("LibWall_Header", b.transform, new Vector3(-3.0f, 3.85f, -halfD + 0.15f), new Vector3(6.2f, 1.10f, 0.30f), mats["WallCream"]);
            // Big Panoramic Library Display Windows flanking the wide open Library Entrance!
            CreateBox("LibWinGlass_L", b.transform, new Vector3(-8.4f, 2.35f, -halfD - 0.04f), new Vector3(3.6f, 2.1f, 0.08f), mats["Glass"], false);
            CreateBox("LibWinGlass_R", b.transform, new Vector3(2.4f, 2.35f, -halfD - 0.04f), new Vector3(3.4f, 2.1f, 0.08f), mats["Glass"], false);
            CreateBox("LibEntrancePlaque", b.transform, new Vector3(-3.0f, 3.85f, -halfD - 0.06f), new Vector3(5.6f, 0.68f, 0.10f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(b.transform, "SCHOOL LIBRARY — READING HALL", new Vector3(-3.0f, 3.86f, -halfD - 0.16f), Vector3.zero, new Color(1f, 0.92f, 0.42f), 24);

            // Right-End Ground Floor: Enclosed School Clinic Room (x = +4.8 .. +11.0)
            CreateBox("ClinicRoomBlock", b.transform, new Vector3(7.9f, 2.35f, 0f), new Vector3(6.2f, 4.1f, depth), mats["White"]);
            CreateBox("ClinicDoor", b.transform, new Vector3(7.9f, 1.72f, -halfD - 0.05f), new Vector3(2.1f, 2.7f, 0.10f), mats["OakWood"], false);
            CreateBox("ClinicDoorCrossV", b.transform, new Vector3(7.9f, 2.15f, -halfD - 0.12f), new Vector3(0.24f, 0.78f, 0.04f), mats["FirstAidRed"], false);
            CreateBox("ClinicDoorCrossH", b.transform, new Vector3(7.9f, 2.15f, -halfD - 0.12f), new Vector3(0.78f, 0.24f, 0.04f), mats["FirstAidRed"], false);
            CreateWorldLabel(b.transform, "SCHOOL CLINIC", new Vector3(7.9f, 3.55f, -halfD - 0.14f), Vector3.zero, new Color(1f, 0.35f, 0.32f), 22);

            // 3. RICH WALK-IN LIBRARY INTERIOR (6 Tall Book-Filled Oak Bookshelves, Checkout Desk, Study Tables & Lamps!)
            Material[] bookCols = { mats["BookRed"], mats["BookBlue"], mats["BookGreen"], mats["BookYellow"], mats["ShirtPurple"], mats["ShirtTeal"] };
            // 3 Tall Wall Bookshelves along the North Library Wall + 3 Free-Standing Double-Sided Reading Aisles!
            for (int bs = 0; bs < 3; bs++)
            {
                float bx = -8.2f + bs * 4.8f;
                CreateBox($"LibWallShelf_{bs}", b.transform, new Vector3(bx, 1.75f, 6.25f), new Vector3(3.8f, 2.75f, 0.65f), mats["DarkWood"]);
                for (int row = 0; row < 3; row++)
                {
                    float ry = 0.92f + row * 0.78f;
                    for (int bk = 0; bk < 8; bk++)
                    {
                        float bkx = (bx - 1.52f) + bk * 0.43f;
                        CreateBox($"LibWBook_{bs}_{row}_{bk}", b.transform, new Vector3(bkx, ry, 5.88f),
                            new Vector3(0.32f, 0.44f + (bk % 2) * 0.08f, 0.24f), bookCols[(bs + row + bk) % bookCols.Length], false);
                    }
                }
            }

            // 3 Double-Sided Oak Library Book Stacks on the West Reading Zone (x = -8.4, -5.8, -3.2 at z = +2.0)
            string[] shelfTopics = { "SCIENCE & DRRM", "PHILIPPINE HISTORY", "LITERATURE" };
            for (int st = 0; st < 3; st++)
            {
                float sx = -8.6f + st * 2.7f;
                CreateBox($"LibStack_{st}", b.transform, new Vector3(sx, 1.52f, 1.8f), new Vector3(0.75f, 2.25f, 4.4f), mats["OakWood"]);
                for (int row = 0; row < 3; row++)
                {
                    float ry = 0.88f + row * 0.62f;
                    for (int bk = 0; bk < 6; bk++)
                    {
                        float bkz = -0.05f + bk * 0.72f;
                        CreateBox($"LibSBookL_{st}_{row}_{bk}", b.transform, new Vector3(sx - 0.40f, ry, bkz),
                            new Vector3(0.18f, 0.38f, 0.48f), bookCols[(st + row + bk) % bookCols.Length], false);
                        CreateBox($"LibSBookR_{st}_{row}_{bk}", b.transform, new Vector3(sx + 0.40f, ry, bkz),
                            new Vector3(0.18f, 0.38f, 0.48f), bookCols[(st + row + bk + 2) % bookCols.Length], false);
                    }
                }
                CreateWorldLabel(b.transform, shelfTopics[st], new Vector3(sx, 2.86f, -0.45f), Vector3.zero, new Color(1f, 0.90f, 0.40f), 14);
            }

            // Librarian's Checkout & Book-Return Desk (Front-Left of Library Interior!)
            CreateBox("LibrarianDeskMain", b.transform, new Vector3(-7.6f, 0.92f, -4.4f), new Vector3(3.2f, 1.05f, 1.05f), mats["DarkWood"]);
            CreateBox("LibrarianDeskSide", b.transform, new Vector3(-9.1f, 0.92f, -3.1f), new Vector3(0.95f, 1.05f, 2.0f), mats["DarkWood"]);
            CreateBox("LibPCMonitor", b.transform, new Vector3(-7.9f, 1.72f, -4.35f), new Vector3(0.68f, 0.44f, 0.08f), mats["TVScreen"], false);
            CreateBox("LibPCKeyboard", b.transform, new Vector3(-7.9f, 1.48f, -4.05f), new Vector3(0.52f, 0.04f, 0.22f), mats["ShoeDark"], false);
            CreateBox("LibBookReturnStack", b.transform, new Vector3(-6.55f, 1.58f, -4.35f), new Vector3(0.45f, 0.24f, 0.34f), mats["BookRed"], false);
            CreateWorldLabel(b.transform, "LIBRARIAN DESK\nBORROW & RETURN", new Vector3(-7.6f, 2.35f, -4.4f), Vector3.zero, Color.white, 15);

            // 3 Wooden Library Study Tables with Chairs, Open Books & Glowing Reading Lamps on East Reading Zone!
            CreateBox("ReadingAreaRug", b.transform, new Vector3(1.6f, 0.42f, -0.2f), new Vector3(5.6f, 0.03f, 8.8f), mats["Rug"], false);
            float[] tblZ = { -3.4f, -0.2f, 3.0f };
            for (int t = 0; t < tblZ.Length; t++)
            {
                float tz = tblZ[t];
                CreateBox($"LibStudyTable_{t}", b.transform, new Vector3(1.6f, 1.08f, tz), new Vector3(3.1f, 0.12f, 1.35f), mats["OakWood"]);
                CreateBox($"LibTableLeg1_{t}", b.transform, new Vector3(0.25f, 0.72f, tz - 0.52f), new Vector3(0.12f, 0.68f, 0.12f), mats["DarkWood"], false);
                CreateBox($"LibTableLeg2_{t}", b.transform, new Vector3(2.95f, 0.72f, tz - 0.52f), new Vector3(0.12f, 0.68f, 0.12f), mats["DarkWood"], false);
                CreateBox($"LibTableLeg3_{t}", b.transform, new Vector3(0.25f, 0.72f, tz + 0.52f), new Vector3(0.12f, 0.68f, 0.12f), mats["DarkWood"], false);
                CreateBox($"LibTableLeg4_{t}", b.transform, new Vector3(2.95f, 0.72f, tz + 0.52f), new Vector3(0.12f, 0.68f, 0.12f), mats["DarkWood"], false);
                // Study Chairs + Open Textbooks + Glowing Banker Study Lamp!
                CreateBox($"LibChairN_{t}", b.transform, new Vector3(1.0f, 0.74f, tz + 0.92f), new Vector3(0.55f, 0.10f, 0.52f), mats["DarkWood"], false);
                CreateBox($"LibChairS_{t}", b.transform, new Vector3(2.2f, 0.74f, tz - 0.92f), new Vector3(0.55f, 0.10f, 0.52f), mats["DarkWood"], false);
                CreateBox($"LibOpenBook_{t}", b.transform, new Vector3(1.0f, 1.18f, tz + 0.18f), new Vector3(0.46f, 0.05f, 0.34f), mats["White"], false);
                CreateCylinder($"LibLampBase_{t}", b.transform, new Vector3(1.6f, 1.24f, tz), new Vector3(0.16f, 0.16f, 0.16f), mats["SupplyGold"], false);
                CreateBox($"LibLampShade_{t}", b.transform, new Vector3(1.6f, 1.48f, tz), new Vector3(0.42f, 0.18f, 0.24f), mats["SafeGreen"], false);
            }

            // Warm Interior Library Ceiling Light Panels + Interior "SILENCE PLEASE" Sign + Warm Point Light!
            for (int fl = 0; fl < 3; fl++)
                CreateBox($"LibCeilLight_{fl}", b.transform, new Vector3(-7.2f + fl * 4.6f, 4.18f, 0f), new Vector3(2.4f, 0.08f, 0.55f), mats["LampGlow"], false);
            CreateWorldLabel(b.transform, "QUIET READING ZONE — SILENCE PLEASE", new Vector3(-3.0f, 3.65f, 6.02f), Vector3.zero, new Color(0.10f, 0.24f, 0.46f), 20);
            GameObject libLightObj = new GameObject("LibraryInteriorLight");
            libLightObj.transform.SetParent(b.transform, false);
            libLightObj.transform.localPosition = new Vector3(-2.5f, 3.65f, 0f);
            Light libLight = libLightObj.AddComponent<Light>();
            libLight.type = LightType.Point;
            libLight.color = new Color(1f, 0.95f, 0.84f);
            libLight.intensity = 4.2f;
            libLight.range = 18f;

            // 4. 2ND FLOOR ACADEMIC WING, VERANDA BALCONY, COLUMNS, PITCHED ROOF & BOLD FASCIA SIGNBOARD!
            CreateBox("SecondFloorBody", b.transform, new Vector3(0f, 6.50f, 0f), new Vector3(width, 4.2f, depth), mats["WallCream"]);
            CreateBox("MidFloorBand", b.transform, new Vector3(0f, 4.35f, 0f), new Vector3(width + 0.45f, 0.42f, depth + 0.45f), mats["SchoolTrim"], false);
            CreateBox("TopCornice", b.transform, new Vector3(0f, 8.75f, 0f), new Vector3(width + 0.9f, 0.38f, depth + 0.9f), mats["White"], false);

            GameObject roof = CreateMeshObject("PitchedRoof", b.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 8.90f, 0f), new Vector3(depth + 1.4f, 3.1f, width + 1.4f), Vector3.zero, false);
            roof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            CreateBox("UpperCorridorSlab", b.transform, new Vector3(0f, 4.35f, verandaZ), new Vector3(width + 0.4f, 0.28f, 2.5f), mats["White"], false);
            CreateBox("UpperBalconyRail", b.transform, new Vector3(0f, 5.25f, verandaZ - 1.12f), new Vector3(width + 0.2f, 0.14f, 0.12f), mats["SchoolTrim"], false);
            CreateBox("UpperBalconyMidRail", b.transform, new Vector3(0f, 4.82f, verandaZ - 1.12f), new Vector3(width + 0.2f, 0.08f, 0.08f), mats["White"], false);

            for (int i = 0; i < 6; i++)
            {
                float px = Mathf.Lerp(-width * 0.46f, width * 0.46f, i / 5f);
                CreateBox($"VerandaCol_{i}", b.transform, new Vector3(px, 4.45f, verandaZ - 1.12f), new Vector3(0.42f, 8.4f, 0.42f), mats["White"]);
            }
            for (int i = 0; i < 5; i++)
            {
                float bx = Mathf.Lerp(-width * 0.38f, width * 0.38f, i / 4f);
                CreateBox($"Win2Frame_{i}", b.transform, new Vector3(bx, 6.55f, -halfD - 0.06f), new Vector3(2.4f, 1.55f, 0.12f), mats["White"], false);
                CreateBox($"Win2Glass_{i}", b.transform, new Vector3(bx, 6.55f, -halfD - 0.10f), new Vector3(2.15f, 1.32f, 0.06f), mats["Glass"], false);
            }

            // Clinic Red Cross Emblem + Grand Bold Wing Signboard!
            CreateBox("ClinicCrossV", b.transform, new Vector3(width * 0.38f, 7.65f, verandaZ - 1.24f), new Vector3(0.32f, 1.15f, 0.08f), mats["FirstAidRed"], false);
            CreateBox("ClinicCrossH", b.transform, new Vector3(width * 0.38f, 7.65f, verandaZ - 1.24f), new Vector3(1.15f, 0.32f, 0.08f), mats["FirstAidRed"], false);
            CreateBox("WingSignBoard", b.transform, new Vector3(-0.6f, 8.45f, verandaZ - 1.24f), new Vector3(15.2f, 1.18f, 0.16f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(b.transform, "SCHOOL LIBRARY, READING HALL & CLINIC", new Vector3(-0.6f, 8.46f, verandaZ - 1.38f), Vector3.zero, new Color(1f, 0.92f, 0.42f), 32);
        }

        private static void BuildSchoolGymnasium(Transform parent, Vector3 pos)
        {
            GameObject gym = new GameObject("School_Covered_Gymnasium");
            gym.transform.SetParent(parent);
            gym.transform.position = pos;

            // 1. Wide Concrete Gymnasium Apron + Polished Maple Hardwood Basketball Court + Pro Court Lines!
            CreateBox("Gym_ConcreteApron", gym.transform, new Vector3(0f, 0.08f, 0f), new Vector3(27.5f, 0.16f, 19.2f), mats["Sidewalk"]);
            CreateBox("Gym_HardwoodCourt", gym.transform, new Vector3(0f, 0.18f, 0f), new Vector3(22.4f, 0.04f, 13.6f), mats["OakWood"], false);
            CreateBox("Gym_BorderPaintN", gym.transform, new Vector3(0f, 0.21f, 6.8f), new Vector3(22.6f, 0.02f, 0.18f), mats["White"], false);
            CreateBox("Gym_BorderPaintS", gym.transform, new Vector3(0f, 0.21f, -6.8f), new Vector3(22.6f, 0.02f, 0.18f), mats["White"], false);
            CreateBox("Gym_BorderPaintW", gym.transform, new Vector3(-11.2f, 0.21f, 0f), new Vector3(0.18f, 0.02f, 13.8f), mats["White"], false);
            CreateBox("Gym_BorderPaintE", gym.transform, new Vector3(11.2f, 0.21f, 0f), new Vector3(0.18f, 0.02f, 13.8f), mats["White"], false);
            CreateBox("Gym_HalfCourtLine", gym.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.16f, 0.02f, 13.6f), mats["White"], false);
            CreateBox("Gym_KeyL", gym.transform, new Vector3(-8.5f, 0.21f, 0f), new Vector3(5.2f, 0.02f, 4.4f), mats["SchoolTrim"], false);
            CreateBox("Gym_KeyR", gym.transform, new Vector3(8.5f, 0.21f, 0f), new Vector3(5.2f, 0.02f, 4.4f), mats["SchoolTrim"], false);
            CreateCylinder("Gym_CenterCircleOuter", gym.transform, new Vector3(0f, 0.21f, 0f), new Vector3(3.6f, 0.02f, 3.6f), mats["SchoolTrim"], false);
            CreateCylinder("Gym_CenterCircleInner", gym.transform, new Vector3(0f, 0.22f, 0f), new Vector3(2.8f, 0.02f, 2.8f), mats["SupplyGold"], false);

            // 2. Pro Shatterproof Glass Basketball Backboards, Padded Stanchions, Breakaway Rims & Nets!
            // (Wired with BasketballHoopTarget so the player can shoot hoops and update the live Gymnasium Scoreboard!)
            BasketballHoopTarget[] gymHoops = new BasketballHoopTarget[2];
            int hoopIdx = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBox($"HoopPadBase_{side}", gym.transform, new Vector3(side * 11.4f, 1.05f, 0f), new Vector3(0.75f, 1.95f, 0.85f), mats["SchoolTrim"]);
                CreateCylinder($"HoopStanchion_{side}", gym.transform, new Vector3(side * 11.1f, 2.85f, 0f), new Vector3(0.22f, 1.75f, 0.22f), mats["SilverMetal"]);
                CreateBox($"HoopBoomArm_{side}", gym.transform, new Vector3(side * 10.6f, 3.55f, 0f), new Vector3(1.15f, 0.18f, 0.22f), mats["ShoeDark"], false);
                CreateBox($"BackboardFrame_{side}", gym.transform, new Vector3(side * 10.05f, 3.65f, 0f), new Vector3(0.08f, 1.48f, 2.18f), mats["White"], false);
                CreateBox($"BackboardGlass_{side}", gym.transform, new Vector3(side * 10.00f, 3.65f, 0f), new Vector3(0.09f, 1.32f, 2.00f), mats["Glass"], false);
                CreateBox($"ShooterSquare_{side}", gym.transform, new Vector3(side * 9.95f, 3.45f, 0f), new Vector3(0.04f, 0.48f, 0.64f), mats["White"], false);
                GameObject rimObj = CreateBox($"BreakawayRim_{side}", gym.transform, new Vector3(side * 9.52f, 3.20f, 0f), new Vector3(0.68f, 0.07f, 0.68f), mats["GoBagOrange"], false);
                GameObject netObj = CreateCylinder($"HoopNet_{side}", gym.transform, new Vector3(side * 9.52f, 2.92f, 0f), new Vector3(0.46f, 0.26f, 0.46f), mats["White"], false);

                BasketballHoopTarget hoop = rimObj.AddComponent<BasketballHoopTarget>();
                hoop.rimCenter = rimObj.transform;
                hoop.netTransform = netObj.transform;
                hoop.courtForward = new Vector3(-side, 0f, 0f);
                hoop.scoreboardTitle = "SAN ISIDRO NHS GYM";
                hoop.homeScore = 78;
                hoop.guestScore = 74;
                gymHoops[hoopIdx++] = hoop;
            }

            // 3. Elevated Multi-Purpose Gymnasium Stage on West End + 3-Tier Spectator Bleachers on North Side!
            CreateBox("GymStageDeck", gym.transform, new Vector3(-13.4f, 0.62f, 0f), new Vector3(2.8f, 1.15f, 11.5f), mats["OakWood"]);
            CreateBox("GymStageBackdrop", gym.transform, new Vector3(-14.65f, 3.45f, 0f), new Vector3(0.24f, 4.6f, 11.4f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(gym.transform, "SAN ISIDRO NHS GYMNASIUM\nSPORTS & DRRM MULTI-PURPOSE HALL",
                new Vector3(-14.48f, 3.85f, 0f), new Vector3(0f, -90f, 0f), new Color(1f, 0.92f, 0.42f), 24);

            for (int tier = 0; tier < 3; tier++)
            {
                CreateBox($"GymBleacher_{tier}", gym.transform, new Vector3(0f, 0.48f + tier * 0.46f, 7.65f + tier * 0.78f),
                    new Vector3(17.5f, 0.36f, 0.72f), tier % 2 == 0 ? mats["OakWood"] : mats["SchoolTrim"]);
            }

            // South Sideline: Official Scorer's Table, Team Benches, Water Cooler & Rolling Basketball Rack!
            CreateBox("ScorersTable", gym.transform, new Vector3(0f, 0.56f, -7.75f), new Vector3(3.4f, 0.92f, 0.95f), mats["TeacherUniformTrim"]);
            CreateWorldLabel(gym.transform, "OFFICIAL SCORER'S TABLE", new Vector3(0f, 0.62f, -8.28f), Vector3.zero, new Color(1f, 0.92f, 0.42f), 14);
            CreateBox("TeamBench_Home", gym.transform, new Vector3(-6.2f, 0.44f, -7.75f), new Vector3(6.2f, 0.38f, 0.72f), mats["ShirtBlue"]);
            CreateBox("TeamBench_Guest", gym.transform, new Vector3(6.2f, 0.44f, -7.75f), new Vector3(6.2f, 0.38f, 0.72f), mats["FirstAidRed"]);
            CreateCylinder("GymWaterCooler", gym.transform, new Vector3(-2.45f, 0.58f, -7.75f), new Vector3(0.54f, 0.45f, 0.54f), mats["GoBagOrange"], false);
            // Rolling Basketball Rack with 4 Basketballs!
            CreateBox("BallRackFrame", gym.transform, new Vector3(2.85f, 0.52f, -7.75f), new Vector3(1.55f, 0.85f, 0.48f), mats["SilverMetal"], false);
            for (int b = 0; b < 4; b++)
                CreateSphere($"RackBall_{b}", gym.transform, new Vector3(2.32f + b * 0.35f, 0.95f, -7.75f), new Vector3(0.30f, 0.30f, 0.30f), mats["GoBagOrange"], false);

            // 3 Playable Interactive Basketballs on the Hardwood Court (Center + Both Free-Throw Arcs!)
            BuildPlayableBasketball("CenterTipOffBall", gym.transform, new Vector3(0f, 0.36f, 0f), pos.y + 0.36f);
            BuildPlayableBasketball("GymBall_West", gym.transform, new Vector3(-5.2f, 0.36f, 0f), pos.y + 0.36f);
            BuildPlayableBasketball("GymBall_East", gym.transform, new Vector3(5.2f, 0.36f, 0f), pos.y + 0.36f);

            // 4. High-Vaulted Steel-Trussed Covered Gymnasium Roof, Floodlights, Championship Banners & Digital Scoreboard!
            float[] colX = { -13.2f, -4.4f, 4.4f, 13.2f };
            float[] colZ = { -8.8f, 8.8f };
            for (int ix = 0; ix < colX.Length; ix++)
            {
                for (int iz = 0; iz < colZ.Length; iz++)
                {
                    CreateBox($"GymCol_{ix}_{iz}", gym.transform, new Vector3(colX[ix], 3.9f, colZ[iz]), new Vector3(0.46f, 7.6f, 0.46f), mats["SchoolTrim"]);
                    CreateBox($"GymColBase_{ix}_{iz}", gym.transform, new Vector3(colX[ix], 0.55f, colZ[iz]), new Vector3(0.66f, 0.95f, 0.66f), mats["White"], false);
                }
                // Overhead Steel Cross-Truss Beam
                CreateBox($"GymTruss_{ix}", gym.transform, new Vector3(colX[ix], 7.45f, 0f), new Vector3(0.28f, 0.42f, 18.0f), mats["SilverMetal"], false);
            }
            CreateBox("GymFasciaS", gym.transform, new Vector3(0f, 7.65f, -9.05f), new Vector3(27.8f, 1.05f, 0.24f), mats["SchoolTrim"], false);
            CreateBox("GymFasciaGoldS", gym.transform, new Vector3(0f, 7.10f, -9.08f), new Vector3(27.9f, 0.14f, 0.28f), mats["SupplyGold"], false);
            GameObject gymRoof = CreateMeshObject("Gym_VaultedRoof", gym.transform, gableRoofMesh, mats["SchoolTrim"],
                new Vector3(0f, 7.95f, 0f), new Vector3(28.6f, 3.4f, 20.2f), Vector3.zero, false);
            gymRoof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Bright Overhead LED Gymnasium Floodlights
            for (int fl = -1; fl <= 1; fl++)
            {
                CreateBox($"GymLED_A_{fl}", gym.transform, new Vector3(fl * 7.8f, 7.25f, -3.2f), new Vector3(1.8f, 0.16f, 0.85f), mats["LampGlow"], false);
                CreateBox($"GymLED_B_{fl}", gym.transform, new Vector3(fl * 7.8f, 7.25f, 3.2f), new Vector3(1.8f, 0.16f, 0.85f), mats["LampGlow"], false);
            }

            // 4 Hanging School Championship Pennant Banners!
            Material[] banMats = { mats["SupplyGold"], mats["ShirtBlue"], mats["SafeGreen"], mats["FirstAidRed"] };
            string[] banText = { "BASKETBALL\nCHAMPIONS", "VOLLEYBALL\nCHAMPIONS", "DRRM MODEL\nSCHOOL", "INTRAMURALS\nOVERALL" };
            for (int bn = 0; bn < 4; bn++)
            {
                float bx = -7.8f + bn * 5.2f;
                CreateBox($"ChampBanner_{bn}", gym.transform, new Vector3(bx, 6.25f, 8.35f), new Vector3(2.2f, 2.15f, 0.08f), banMats[bn], false);
                CreateWorldLabel(gym.transform, banText[bn], new Vector3(bx, 6.28f, 8.26f), Vector3.zero, Color.white, 15);
            }

            // Giant Digital Gymnasium Scoreboard (LIVE-UPDATED when player scores!) + Bold Exterior Fascia Signboard!
            CreateBox("GymScoreboard", gym.transform, new Vector3(0f, 5.55f, 8.55f), new Vector3(7.4f, 1.85f, 0.28f), mats["ShoeDark"], false);
            CreateBox("GymScoreboardTrim", gym.transform, new Vector3(0f, 6.50f, 8.55f), new Vector3(7.55f, 0.14f, 0.32f), mats["SupplyGold"], false);
            TextMesh gymScoreText = CreateWorldLabel(gym.transform, "SAN ISIDRO NHS GYM\nHOME 78  •  Q4 02:14  •  GUEST 74", new Vector3(0f, 5.55f, 8.36f), Vector3.zero, new Color(1f, 0.88f, 0.28f), 26);
            for (int hi = 0; hi < gymHoops.Length; hi++)
            {
                if (gymHoops[hi] != null) gymHoops[hi].scoreboardText = gymScoreText;
            }

            CreateBox("GymExteriorSign", gym.transform, new Vector3(0f, 7.68f, -9.22f), new Vector3(16.8f, 1.15f, 0.16f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(gym.transform, "SCHOOL GYMNASIUM & COVERED COURT", new Vector3(0f, 7.70f, -9.36f), Vector3.zero, new Color(1f, 0.92f, 0.42f), 38);
        }

        private static void BuildSchoolPracticeHalfCourt(Transform parent, Vector3 pos)
        {
            GameObject hc = new GameObject("School_Courtyard_PracticeHoop");
            hc.transform.SetParent(parent);
            hc.transform.position = pos;

            // Painted Outdoor Practice Half-Court Pad right beside the School Playground & Courtyard!
            CreateBox("PracticeCourt_Slab", hc.transform, new Vector3(0f, 0.04f, 0f), new Vector3(9.6f, 0.08f, 8.8f), mats["Sidewalk"], false);
            CreateBox("PracticeCourt_Paint", hc.transform, new Vector3(0f, 0.09f, 0f), new Vector3(8.6f, 0.02f, 7.8f), mats["ShirtBlue"], false);
            CreateBox("PracticeCourt_Key", hc.transform, new Vector3(-2.4f, 0.11f, 0f), new Vector3(3.8f, 0.02f, 3.6f), mats["SchoolTrim"], false);
            CreateBox("PracticeCourt_BorderN", hc.transform, new Vector3(0f, 0.11f, 3.9f), new Vector3(8.7f, 0.02f, 0.14f), mats["White"], false);
            CreateBox("PracticeCourt_BorderS", hc.transform, new Vector3(0f, 0.11f, -3.9f), new Vector3(8.7f, 0.02f, 0.14f), mats["White"], false);

            // Outdoor Steel Stanchion, Glass Backboard, Breakaway Orange Ring & Swishing Net (facing East toward Courtyard!)
            CreateBox("PracticeHoop_Base", hc.transform, new Vector3(-4.5f, 0.95f, 0f), new Vector3(0.62f, 1.85f, 0.68f), mats["SchoolTrim"]);
            CreateCylinder("PracticeHoop_Post", hc.transform, new Vector3(-4.3f, 2.75f, 0f), new Vector3(0.20f, 1.70f, 0.20f), mats["SilverMetal"]);
            CreateBox("PracticeHoop_Arm", hc.transform, new Vector3(-3.85f, 3.45f, 0f), new Vector3(1.05f, 0.16f, 0.20f), mats["ShoeDark"], false);
            CreateBox("PracticeHoop_BoardFrame", hc.transform, new Vector3(-3.35f, 3.55f, 0f), new Vector3(0.08f, 1.42f, 2.08f), mats["White"], false);
            CreateBox("PracticeHoop_BoardGlass", hc.transform, new Vector3(-3.30f, 3.55f, 0f), new Vector3(0.09f, 1.26f, 1.90f), mats["Glass"], false);
            CreateBox("PracticeHoop_Square", hc.transform, new Vector3(-3.24f, 3.36f, 0f), new Vector3(0.04f, 0.44f, 0.60f), mats["White"], false);
            GameObject rim = CreateBox("PracticeHoop_Rim", hc.transform, new Vector3(-2.82f, 3.12f, 0f), new Vector3(0.68f, 0.07f, 0.68f), mats["GoBagOrange"], false);
            GameObject net = CreateCylinder("PracticeHoop_Net", hc.transform, new Vector3(-2.82f, 2.84f, 0f), new Vector3(0.46f, 0.26f, 0.46f), mats["White"], false);

            TextMesh practiceBoard = CreateWorldLabel(hc.transform, "CAMPUS SHOOTOUT\nHOME 0  •  Q4 02:14  •  GUEST 0",
                new Vector3(-3.25f, 4.65f, 0f), new Vector3(0f, -90f, 0f), new Color(1f, 0.92f, 0.36f), 20);

            BasketballHoopTarget hoop = rim.AddComponent<BasketballHoopTarget>();
            hoop.rimCenter = rim.transform;
            hoop.netTransform = net.transform;
            hoop.courtForward = Vector3.right;
            hoop.scoreboardText = practiceBoard;
            hoop.scoreboardTitle = "CAMPUS SHOOTOUT";
            hoop.homeScore = 0;
            hoop.guestScore = 0;

            BuildPlayableBasketball("Courtyard_PracticeBall", hc.transform, new Vector3(1.8f, 0.26f, 0f), pos.y + 0.26f);
        }

        private static void BuildSchoolEntranceArch(Transform parent, Vector3 pos)
        {
            GameObject gate = new GameObject("School_Campus_EntranceArch");
            gate.transform.SetParent(parent);
            gate.transform.position = pos;

            // 1. Monumental Twin Main Gate Pillars + Side Pedestrian Arch Pillars (Stepped Plinths, White Pilasters & Glowing Gate Lamps!)
            float[] pillarX = { -12.8f, -7.5f, 7.5f, 12.8f };
            for (int i = 0; i < pillarX.Length; i++)
            {
                bool isMain = Mathf.Abs(pillarX[i]) < 9f;
                float h = isMain ? 6.8f : 4.8f;
                float w = isMain ? 1.55f : 1.15f;
                float px = pillarX[i];

                CreateBox($"GatePlinth_{i}", gate.transform, new Vector3(px, 0.45f, 0f), new Vector3(w + 0.45f, 0.90f, w + 0.45f), mats["Sidewalk"]);
                CreateBox($"GatePillar_{i}", gate.transform, new Vector3(px, h * 0.5f, 0f), new Vector3(w, h, w), mats["Brick"]);
                CreateBox($"GatePilasterF_{i}", gate.transform, new Vector3(px, h * 0.5f, -w * 0.52f), new Vector3(w * 0.55f, h - 0.6f, 0.14f), mats["White"], false);
                CreateBox($"GatePilasterB_{i}", gate.transform, new Vector3(px, h * 0.5f, w * 0.52f), new Vector3(w * 0.55f, h - 0.6f, 0.14f), mats["White"], false);
                CreateBox($"GateCap1_{i}", gate.transform, new Vector3(px, h + 0.18f, 0f), new Vector3(w + 0.36f, 0.36f, w + 0.36f), mats["White"], false);
                CreateBox($"GateCap2_{i}", gate.transform, new Vector3(px, h + 0.44f, 0f), new Vector3(w + 0.12f, 0.18f, w + 0.12f), mats["SchoolTrim"], false);
                // Glowing Ornamental Lamp Globe atop every pillar!
                CreateCylinder($"GateLampBase_{i}", gate.transform, new Vector3(px, h + 0.64f, 0f), new Vector3(0.32f, 0.14f, 0.32f), mats["ShoeDark"], false);
                CreateSphere($"GateLampGlobe_{i}", gate.transform, new Vector3(px, h + 0.96f, 0f), new Vector3(0.56f, 0.56f, 0.56f), mats["LampGlow"], false);
            }

            // 2. Grand Main Overhead Arch Beam, High-Contrast Recessed Nameplate, Stepped Pediment & Gold School Seal!
            CreateBox("ArchBeamMain", gate.transform, new Vector3(0f, 6.22f, 0f), new Vector3(16.8f, 2.20f, 0.92f), mats["SchoolTrim"], false);
            CreateBox("ArchNameplateFront", gate.transform, new Vector3(0f, 6.22f, -0.49f), new Vector3(15.8f, 1.72f, 0.06f), mats["TeacherUniformTrim"], false);
            CreateBox("ArchNameplateBack", gate.transform, new Vector3(0f, 6.22f, 0.49f), new Vector3(15.8f, 1.72f, 0.06f), mats["TeacherUniformTrim"], false);
            CreateBox("ArchTopCornice", gate.transform, new Vector3(0f, 7.42f, 0f), new Vector3(17.4f, 0.24f, 1.18f), mats["White"], false);
            CreateBox("ArchGoldTrimTop", gate.transform, new Vector3(0f, 7.22f, 0f), new Vector3(17.1f, 0.14f, 1.00f), mats["SupplyGold"], false);
            CreateBox("ArchGoldTrimBot", gate.transform, new Vector3(0f, 5.12f, 0f), new Vector3(17.1f, 0.18f, 1.00f), mats["SupplyGold"], false);

            // Central Architectural Pediment Peak + Gold-Rimmed School Seal Medallion!
            GameObject ped = CreateMeshObject("ArchPediment", gate.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 7.52f, 0f), new Vector3(1.25f, 1.65f, 11.4f), Vector3.zero, false);
            ped.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            CreateCylinder("SchoolSealOuter", gate.transform, new Vector3(0f, 8.12f, -0.66f), new Vector3(1.15f, 0.10f, 1.15f), mats["SupplyGold"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateCylinder("SchoolSealInner", gate.transform, new Vector3(0f, 8.12f, -0.70f), new Vector3(0.88f, 0.08f, 0.88f), mats["SchoolTrim"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateCylinder("SchoolSealOuterB", gate.transform, new Vector3(0f, 8.12f, 0.66f), new Vector3(1.15f, 0.10f, 1.15f), mats["SupplyGold"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateCylinder("SchoolSealInnerB", gate.transform, new Vector3(0f, 8.12f, 0.70f), new Vector3(0.88f, 0.08f, 0.88f), mats["SchoolTrim"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Bold, Large, Crystal-Clear Double-Sided Grand School Entrance Signage (zero back-bleed!)
            CreateWorldLabel(gate.transform, "SAN ISIDRO NATIONAL HIGH SCHOOL", new Vector3(0f, 6.56f, -0.56f), Vector3.zero, Color.white, 72);
            CreateWorldLabel(gate.transform, "PHILIPPINE DRRM MODEL CAMPUS", new Vector3(0f, 5.76f, -0.56f), Vector3.zero, new Color(1f, 0.90f, 0.34f), 44);
            CreateWorldLabel(gate.transform, "SAN ISIDRO NATIONAL HIGH SCHOOL", new Vector3(0f, 6.56f, 0.56f), new Vector3(0f, 180f, 0f), Color.white, 72);
            CreateWorldLabel(gate.transform, "PHILIPPINE DRRM MODEL CAMPUS", new Vector3(0f, 5.76f, 0.56f), new Vector3(0f, 180f, 0f), new Color(1f, 0.90f, 0.34f), 44);

            // 3. Flanking Pedestrian Entry Side-Arches ("PEDESTRIAN GATE" / "STUDENT WALKWAY")
            float[] sideMidX = { -10.15f, 10.15f };
            string[] sideLbls = { "PEDESTRIAN GATE", "STUDENT WALKWAY" };
            for (int s = 0; s < 2; s++)
            {
                CreateBox($"SideArchBeam_{s}", gate.transform, new Vector3(sideMidX[s], 4.45f, 0f), new Vector3(4.5f, 0.86f, 0.62f), mats["SchoolTrim"], false);
                CreateBox($"SideArchTrim_{s}", gate.transform, new Vector3(sideMidX[s], 4.02f, 0f), new Vector3(4.58f, 0.12f, 0.68f), mats["SupplyGold"], false);
                CreateWorldLabel(gate.transform, sideLbls[s], new Vector3(sideMidX[s], 4.46f, -0.36f), Vector3.zero, new Color(1f, 0.92f, 0.42f), 26);
                CreateWorldLabel(gate.transform, sideLbls[s], new Vector3(sideMidX[s], 4.46f, 0.36f), new Vector3(0f, 180f, 0f), new Color(1f, 0.92f, 0.42f), 26);
            }

            // 4. Open Decorative Wrought-Iron School Gate Leaves (swung wide open inward for smooth evacuation!)
            for (int g = 0; g < 2; g++)
            {
                float sign = g == 0 ? -1f : 1f;
                GameObject leaf = new GameObject($"WroughtIronGateLeaf_{g}");
                leaf.transform.SetParent(gate.transform, false);
                leaf.transform.localPosition = new Vector3(sign * 6.72f, 0f, 0.35f);
                leaf.transform.localRotation = Quaternion.Euler(0f, sign * 82f, 0f);
                CreateBox("GateFrameTop", leaf.transform, new Vector3(-sign * 2.4f, 3.15f, 0f), new Vector3(4.8f, 0.14f, 0.12f), mats["ShoeDark"], false);
                CreateBox("GateFrameMid", leaf.transform, new Vector3(-sign * 2.4f, 1.65f, 0f), new Vector3(4.8f, 0.12f, 0.10f), mats["ShoeDark"], false);
                CreateBox("GateFrameBot", leaf.transform, new Vector3(-sign * 2.4f, 0.35f, 0f), new Vector3(4.8f, 0.16f, 0.12f), mats["ShoeDark"], false);
                for (int b = 0; b < 9; b++)
                {
                    float bx = -sign * (0.35f + b * 0.52f);
                    CreateBox($"GateBar_{b}", leaf.transform, new Vector3(bx, 1.75f, 0f), new Vector3(0.07f, 2.85f, 0.07f), mats["ShoeDark"], false);
                    CreateSphere($"GateSpear_{b}", leaf.transform, new Vector3(bx, 3.30f, 0f), new Vector3(0.14f, 0.24f, 0.14f), mats["SupplyGold"], false);
                }
                CreateCylinder("GateCrestMedallion", leaf.transform, new Vector3(-sign * 2.4f, 1.95f, 0f), new Vector3(0.68f, 0.14f, 0.68f), mats["SupplyGold"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // 5. Campus Perimeter Front Brick & Steel Picket Fence extending cleanly West & East!
            for (int side = 0; side < 2; side++)
            {
                float sgn = side == 0 ? -1f : 1f;
                for (int seg = 0; seg < 4; seg++)
                {
                    float cx = sgn * (17.2f + seg * 8.6f);
                    CreateBox($"FenceWallBase_{side}_{seg}", gate.transform, new Vector3(cx, 0.58f, 0f), new Vector3(8.2f, 1.16f, 0.42f), mats["Brick"]);
                    CreateBox($"FenceWallCap_{side}_{seg}", gate.transform, new Vector3(cx, 1.20f, 0f), new Vector3(8.3f, 0.10f, 0.52f), mats["White"], false);
                    CreateBox($"FenceRailTop_{side}_{seg}", gate.transform, new Vector3(cx, 2.55f, 0f), new Vector3(8.2f, 0.09f, 0.09f), mats["SchoolTrim"], false);
                    for (int pk = -5; pk <= 5; pk++)
                        CreateBox($"FencePicket_{side}_{seg}_{pk}", gate.transform, new Vector3(cx + pk * 0.72f, 1.90f, 0f), new Vector3(0.07f, 1.35f, 0.07f), mats["ShoeDark"], false);
                    // Concrete Fence Post at outer end of each segment
                    float postX = cx + sgn * 4.25f;
                    CreateBox($"FencePost_{side}_{seg}", gate.transform, new Vector3(postX, 1.48f, 0f), new Vector3(0.55f, 2.96f, 0.55f), mats["White"]);
                    CreateBox($"FencePostCap_{side}_{seg}", gate.transform, new Vector3(postX, 3.02f, 0f), new Vector3(0.66f, 0.14f, 0.66f), mats["SchoolTrim"], false);
                }
            }

            // 6. Lush Entrance Bougainvillea Flower Planters + School Zone Zebra Crosswalk right outside Gate!
            float[] gardenX = { -16.8f, 16.8f };
            for (int gd = 0; gd < 2; gd++)
            {
                CreateBox($"EntryPlanter_{gd}", gate.transform, new Vector3(gardenX[gd], 0.34f, -1.25f), new Vector3(6.8f, 0.62f, 1.35f), mats["Brick"]);
                CreateBox($"EntryPlanterTrim_{gd}", gate.transform, new Vector3(gardenX[gd], 0.66f, -1.25f), new Vector3(6.95f, 0.08f, 1.48f), mats["White"], false);
                for (int fl = -2; fl <= 2; fl++)
                {
                    CreateSphere($"EntryShrub_{gd}_{fl}", gate.transform, new Vector3(gardenX[gd] + fl * 1.25f, 0.92f, -1.25f), new Vector3(1.12f, 0.72f, 1.02f), mats["Foliage2"], false);
                    CreateSphere($"EntryFlower_{gd}_{fl}", gate.transform, new Vector3(gardenX[gd] + fl * 1.25f, 1.22f, -1.25f), new Vector3(0.42f, 0.28f, 0.42f), (fl % 2 == 0) ? mats["FlowerPink"] : mats["SupplyGold"], false);
                }
            }

            // Crisp Pedestrian School-Zone Zebra Crosswalk & Yellow Safety Curb Strips in front of Main Gate!
            for (int z = -5; z <= 5; z++)
                CreateBox($"GateCrosswalk_{z + 5}", gate.transform, new Vector3(z * 1.25f, 0.06f, -3.2f), new Vector3(0.68f, 0.03f, 2.4f), mats["Crosswalk"], false);
            CreateBox("EntryCurb_L", gate.transform, new Vector3(-7.4f, 0.12f, -1.85f), new Vector3(1.9f, 0.22f, 2.4f), mats["SupplyGold"], false);
            CreateBox("EntryCurb_R", gate.transform, new Vector3(7.4f, 0.12f, -1.85f), new Vector3(1.9f, 0.22f, 2.4f), mats["SupplyGold"], false);
        }

        private static void BuildCampusCenterPhilippineFlagpole(Transform parent, Vector3 pos)
        {
            GameObject monument = new GameObject("Campus_Center_PhilippineFlagpole");
            monument.transform.SetParent(parent);
            monument.transform.position = pos;

            // 3-Tier Stepped Concrete & White-Trimmed Flag Ceremony Pedestal + Floral Planter Ring!
            CreateCylinder("Pedestal_Step1", monument.transform, new Vector3(0f, 0.14f, 0f), new Vector3(4.6f, 0.14f, 4.6f), mats["Sidewalk"]);
            CreateCylinder("Pedestal_Step2", monument.transform, new Vector3(0f, 0.36f, 0f), new Vector3(3.4f, 0.14f, 3.4f), mats["White"]);
            CreateCylinder("Pedestal_Step3", monument.transform, new Vector3(0f, 0.66f, 0f), new Vector3(2.2f, 0.24f, 2.2f), mats["SchoolTrim"]);
            CreateCylinder("Pedestal_Cap", monument.transform, new Vector3(0f, 0.92f, 0f), new Vector3(2.35f, 0.06f, 2.35f), mats["SupplyGold"], false);

            // 4 Lush Courtyard Planter Bushes around the Flag Pedestal Base
            Vector3[] bushOffsets = { new Vector3(-1.8f, 0.48f, -1.8f), new Vector3(1.8f, 0.48f, -1.8f), new Vector3(-1.8f, 0.48f, 1.8f), new Vector3(1.8f, 0.48f, 1.8f) };
            for (int i = 0; i < bushOffsets.Length; i++)
            {
                CreateSphere($"PedestalBush_{i}", monument.transform, bushOffsets[i], new Vector3(0.85f, 0.65f, 0.85f), mats["SafeGreen"], false);
            }

            // Tall 11.5m Gleaming Silver Campus Flagpole + Golden Finial Orb!
            CreateCylinder("Campus_Flagpole", monument.transform, new Vector3(0f, 6.25f, 0f), new Vector3(0.22f, 5.75f, 0.22f), mats["SilverMetal"]);
            CreateSphere("Flagpole_GoldFinial", monument.transform, new Vector3(0f, 12.15f, 0f), new Vector3(0.42f, 0.42f, 0.42f), mats["SupplyGold"], false);

            // Waving Pivot at the top of the pole + Proud 3.85m x 1.92m Double-Sided Authentic Philippine National Flag!
            GameObject flagPivot = new GameObject("PhilippineFlag_WavePivot");
            flagPivot.transform.SetParent(monument.transform, false);
            flagPivot.transform.localPosition = new Vector3(0.10f, 10.95f, 0f);
            CreateMeshObject("PhilippineFlag_Cloth", flagPivot.transform, doubleSidedFlagMesh, mats["PhilippineFlag"],
                Vector3.zero, new Vector3(3.85f, 1.92f, 1f), Vector3.zero, false);
            flagPivot.AddComponent<FlagWaveAnimator>();

            CreateWorldLabel(monument.transform, "REPUBLIKA NG PILIPINAS\nCAMPUS FLAGPOLE", new Vector3(0f, 1.65f, -1.35f), Vector3.zero, new Color(1f, 0.92f, 0.42f), 18);
        }

        private static void EnhanceSchoolCampusDetails(Transform parent)
        {
            GameObject campus = new GameObject("School_Campus_Enhancements");
            campus.transform.SetParent(parent, false);

            // 1. Covered Philippine School Breezeway Walkways linking Main Building to Science Wing & Library/Clinic Wing!
            float[] walkX = { -16.8f, 16.8f };
            for (int w = 0; w < 2; w++)
            {
                float wx = walkX[w];
                CreateBox($"CoveredWalkRoof_{w}", campus.transform, new Vector3(wx, 3.65f, -7.8f), new Vector3(13.6f, 0.22f, 3.4f), mats["SchoolTrim"], false);
                CreateBox($"CoveredWalkFascia_{w}", campus.transform, new Vector3(wx, 3.55f, -9.52f), new Vector3(13.65f, 0.14f, 0.08f), mats["SupplyGold"], false);
                CreateBox($"CoveredWalkSlab_{w}", campus.transform, new Vector3(wx, 0.06f, -7.8f), new Vector3(13.6f, 0.10f, 3.2f), mats["Sidewalk"], false);
                for (int p = -1; p <= 1; p++)
                {
                    float px = wx + p * 5.2f;
                    CreateCylinder($"WalkPostF_{w}_{p}", campus.transform, new Vector3(px, 1.82f, -9.25f), new Vector3(0.20f, 1.76f, 0.20f), mats["White"]);
                    CreateCylinder($"WalkPostB_{w}_{p}", campus.transform, new Vector3(px, 1.82f, -6.35f), new Vector3(0.20f, 1.76f, 0.20f), mats["White"]);
                }
            }

            // 2. Campus PA System Speaker Poles & Flag Ceremony Rostrum flanking the Center Philippine Flagpole!
            float[] paX = { -7.8f, 7.8f };
            for (int s = 0; s < 2; s++)
            {
                CreateCylinder($"PASpeakerPole_{s}", campus.transform, new Vector3(paX[s], 2.8f, -21.5f), new Vector3(0.14f, 2.8f, 0.14f), mats["SilverMetal"]);
                CreateBox($"PASpeakerBox_{s}", campus.transform, new Vector3(paX[s], 5.15f, -21.85f), new Vector3(0.56f, 0.42f, 0.48f), mats["SchoolTrim"], false);
                CreateBox($"PASpeakerGrille_{s}", campus.transform, new Vector3(paX[s], 5.15f, -22.10f), new Vector3(0.46f, 0.32f, 0.04f), mats["ShoeDark"], false);
            }
            // Flag Ceremony Conductor Podium beside Teacher Sir Reyes
            CreateBox("CeremonyPodiumBase", campus.transform, new Vector3(-4.8f, 0.58f, -23.1f), new Vector3(0.74f, 1.00f, 0.62f), mats["OakWood"]);
            CreateBox("CeremonyPodiumCrest", campus.transform, new Vector3(-4.8f, 0.68f, -23.43f), new Vector3(0.32f, 0.32f, 0.04f), mats["SupplyGold"], false);
            CreateCylinder("CeremonyMicStand", campus.transform, new Vector3(-4.8f, 1.24f, -23.05f), new Vector3(0.03f, 0.18f, 0.03f), mats["ShoeDark"], false);

            // 3. Shaded Courtyard Student Study Gazebos & Concrete Benches (clear of Flag Ceremony & Evac Lane!)
            float[] sideX = { -14.8f, 14.8f };
            float[] benchZ = { -26.5f, -32.5f };
            for (int sx = 0; sx < 2; sx++)
            {
                // One shaded student waiting shed / gazebo on each side of the courtyard
                float gx = sideX[sx];
                CreateBox($"StudentGazeboRoof_{sx}", campus.transform, new Vector3(gx, 3.15f, -29.5f), new Vector3(4.2f, 0.22f, 9.6f), mats["Roof"], false);
                CreateBox($"StudentGazeboTrim_{sx}", campus.transform, new Vector3(gx, 3.04f, -29.5f), new Vector3(4.28f, 0.10f, 9.68f), mats["White"], false);
                CreateBox($"StudentGazeboFloor_{sx}", campus.transform, new Vector3(gx, 0.07f, -29.5f), new Vector3(4.0f, 0.12f, 9.2f), mats["Sidewalk"], false);
                CreateCylinder($"GazeboPost1_{sx}", campus.transform, new Vector3(gx - 1.75f, 1.58f, -25.2f), new Vector3(0.20f, 1.52f, 0.20f), mats["White"]);
                CreateCylinder($"GazeboPost2_{sx}", campus.transform, new Vector3(gx + 1.75f, 1.58f, -25.2f), new Vector3(0.20f, 1.52f, 0.20f), mats["White"]);
                CreateCylinder($"GazeboPost3_{sx}", campus.transform, new Vector3(gx - 1.75f, 1.58f, -33.8f), new Vector3(0.20f, 1.52f, 0.20f), mats["White"]);
                CreateCylinder($"GazeboPost4_{sx}", campus.transform, new Vector3(gx + 1.75f, 1.58f, -33.8f), new Vector3(0.20f, 1.52f, 0.20f), mats["White"]);

                for (int bz = 0; bz < 2; bz++)
                {
                    // Concrete study table + 2 benches under each gazebo
                    float z = benchZ[bz];
                    CreateBox($"StudyTable_{sx}_{bz}", campus.transform, new Vector3(gx, 0.72f, z), new Vector3(1.1f, 0.10f, 2.2f), mats["White"]);
                    CreateBox($"StudyTableLeg_{sx}_{bz}", campus.transform, new Vector3(gx, 0.36f, z), new Vector3(0.45f, 0.68f, 1.4f), mats["SchoolTrim"]);
                    CreateBox($"StudyBenchL_{sx}_{bz}", campus.transform, new Vector3(gx - 1.05f, 0.44f, z), new Vector3(0.48f, 0.10f, 2.1f), mats["OakWood"]);
                    CreateBox($"StudyBenchR_{sx}_{bz}", campus.transform, new Vector3(gx + 1.05f, 0.44f, z), new Vector3(0.48f, 0.10f, 2.1f), mats["OakWood"]);
                }

                // Colorful Courtyard Flower Beds flanking the Gazebos
                CreateBox($"CampusFlowerBed_{sx}", campus.transform, new Vector3(gx, 0.28f, -23.6f), new Vector3(3.6f, 0.48f, 1.1f), mats["Brick"]);
                for (int fl = -1; fl <= 1; fl++)
                {
                    CreateSphere($"CampusBush_{sx}_{fl}", campus.transform, new Vector3(gx + fl * 1.05f, 0.72f, -23.6f), new Vector3(0.85f, 0.62f, 0.85f), mats["Foliage2"], false);
                    CreateSphere($"CampusBloom_{sx}_{fl}", campus.transform, new Vector3(gx + fl * 1.05f, 0.96f, -23.6f), new Vector3(0.34f, 0.26f, 0.34f), fl == 0 ? mats["SupplyGold"] : mats["FlowerPink"], false);
                }
            }

            // 4. Campus Security Guardhouse tucked cleanly inside West Entrance Gate (Gate 1)!
            GameObject guard = new GameObject("School_Gate1_Guardhouse");
            guard.transform.SetParent(campus.transform, false);
            guard.transform.localPosition = new Vector3(-11.2f, 0.06f, -51.6f);
            CreateBox("GuardBase", guard.transform, new Vector3(0f, 1.35f, 0f), new Vector3(3.2f, 2.7f, 2.8f), mats["White"]);
            CreateBox("GuardTrim", guard.transform, new Vector3(0f, 0.55f, 0f), new Vector3(3.26f, 1.05f, 2.86f), mats["SchoolTrim"], false);
            CreateBox("GuardRoof", guard.transform, new Vector3(0f, 2.85f, 0f), new Vector3(3.9f, 0.26f, 3.5f), mats["Roof"], false);
            CreateBox("GuardWindowF", guard.transform, new Vector3(0f, 1.82f, -1.42f), new Vector3(2.2f, 0.95f, 0.08f), mats["Glass"], false);
            CreateBox("GuardWindowSide", guard.transform, new Vector3(1.62f, 1.82f, 0f), new Vector3(0.08f, 0.95f, 1.8f), mats["Glass"], false);
            CreateBox("GuardSignBoard", guard.transform, new Vector3(0f, 2.48f, -1.46f), new Vector3(2.8f, 0.36f, 0.06f), mats["SchoolTrim"], false);
            CreateWorldLabel(guard.transform, "CAMPUS SECURITY — GATE 1", new Vector3(0f, 2.48f, -1.52f), Vector3.zero, new Color(1f, 0.92f, 0.42f), 14);
            // Open Vertical Striped Boom Barrier Arm (clear for evacuating students & emergency vehicles!)
            CreateBox("GateBoomBase", guard.transform, new Vector3(2.05f, 0.55f, -0.5f), new Vector3(0.45f, 1.1f, 0.45f), mats["SupplyGold"]);
            GameObject boomArm = CreateBox("GateBoomArmOpen", guard.transform, new Vector3(2.25f, 2.55f, -0.5f), new Vector3(0.10f, 3.4f, 0.10f), mats["HazardStripes"], false);
            boomArm.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);

            // 5. Campus DRRM Evacuation Map & Announcement Kiosk tucked cleanly inside East Entrance Gate!
            GameObject kiosk = new GameObject("School_DRRM_InfoKiosk");
            kiosk.transform.SetParent(campus.transform, false);
            kiosk.transform.localPosition = new Vector3(11.2f, 0.06f, -51.6f);
            CreateBox("KioskPostL", kiosk.transform, new Vector3(-1.8f, 1.5f, 0f), new Vector3(0.20f, 3.0f, 0.20f), mats["OakWood"]);
            CreateBox("KioskPostR", kiosk.transform, new Vector3(1.8f, 1.5f, 0f), new Vector3(0.20f, 3.0f, 0.20f), mats["OakWood"]);
            CreateBox("KioskRoof", kiosk.transform, new Vector3(0f, 3.12f, 0f), new Vector3(4.5f, 0.24f, 1.5f), mats["Roof"], false);
            CreateBox("KioskBoard", kiosk.transform, new Vector3(0f, 1.85f, 0f), new Vector3(3.4f, 1.85f, 0.14f), mats["SchoolTrim"], false);
            CreateBox("KioskMapFace", kiosk.transform, new Vector3(0f, 1.85f, -0.09f), new Vector3(3.15f, 1.55f, 0.04f), mats["White"], false);
            CreateWorldLabel(kiosk.transform, "SAN ISIDRO NATIONAL HIGH SCHOOL\nDRRM EVACUATION MAP\nASSEMBLY SAFE ZONE: CENTER COURTYARD",
                new Vector3(0f, 1.85f, -0.14f), Vector3.zero, new Color(0.06f, 0.22f, 0.46f), 14);
        }

        // =========================================================================
        // WORKING 3-STORY MALL GLASS ELEVATOR & WALKABLE EMERGENCY STAIRCASES
        // =========================================================================

        private static void BuildWorkingMallGlassElevator(Transform parent, Vector3 basePos)
        {
            GameObject root = new GameObject("Mall_Working_GlassElevator");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = basePos;

            // Full-height 3-Story Panoramic Glass Elevator Shaft Frame (4 Gold-Trimmed Steel Columns + Rear Glass!)
            float[] cx = { -1.25f, 1.25f };
            float[] cz = { -1.10f, 1.10f };
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iz = 0; iz < 2; iz++)
                    CreateBox($"ShaftRail_{ix}_{iz}", root.transform, new Vector3(cx[ix], 5.55f, cz[iz]), new Vector3(0.16f, 11.1f, 0.16f), mats["SupplyGold"], false);
            }
            CreateBox("ShaftRearGlass", root.transform, new Vector3(0f, 5.55f, -1.12f), new Vector3(2.45f, 11.0f, 0.08f), mats["Glass"], false);
            CreateBox("ShaftTopMotorBox", root.transform, new Vector3(0f, 11.15f, 0f), new Vector3(2.65f, 0.42f, 2.35f), mats["ShoeDark"], false);

            // Moving 3D Glass Elevator Cabin (rides smoothly between 1F = 0.14m, 2F = 3.94m, and 3F = 7.74m!)
            GameObject cabin = new GameObject("Elevator_GlassCabin");
            cabin.transform.SetParent(root.transform, false);
            cabin.transform.localPosition = Vector3.zero;

            CreateBox("CabinFloor", cabin.transform, new Vector3(0f, 0.06f, 0f), new Vector3(2.34f, 0.14f, 2.10f), mats["ShoeDark"]);
            CreateBox("CabinFloorGoldTrim", cabin.transform, new Vector3(0f, 0.135f, 0f), new Vector3(2.26f, 0.02f, 2.02f), mats["WallCream"], false);
            CreateBox("CabinCeiling", cabin.transform, new Vector3(0f, 2.52f, 0f), new Vector3(2.36f, 0.14f, 2.12f), mats["SilverMetal"], false);
            CreateBox("CabinCeilingLight", cabin.transform, new Vector3(0f, 2.43f, 0f), new Vector3(1.55f, 0.05f, 1.35f), mats["LampGlow"], false);
            CreateBox("CabinWall_L", cabin.transform, new Vector3(-1.14f, 1.28f, 0f), new Vector3(0.06f, 2.35f, 2.04f), mats["Glass"], false);
            CreateBox("CabinWall_R", cabin.transform, new Vector3(1.14f, 1.28f, 0f), new Vector3(0.06f, 2.35f, 2.04f), mats["Glass"], false);
            CreateBox("CabinWall_Back", cabin.transform, new Vector3(0f, 1.28f, -1.02f), new Vector3(2.28f, 2.35f, 0.06f), mats["Glass"], false);
            CreateBox("CabinHandrail", cabin.transform, new Vector3(0f, 1.02f, -0.92f), new Vector3(1.95f, 0.07f, 0.07f), mats["SupplyGold"], false);

            // Animated Sliding Glass Doors (open when stopped, slide closed while riding!)
            GameObject doorL = CreateBox("CabinDoor_L", cabin.transform, new Vector3(-1.12f, 1.28f, 1.02f), new Vector3(1.06f, 2.32f, 0.06f), mats["Glass"], false);
            GameObject doorR = CreateBox("CabinDoor_R", cabin.transform, new Vector3(1.12f, 1.28f, 1.02f), new Vector3(1.06f, 2.32f, 0.06f), mats["Glass"], false);

            TextMesh display = CreateWorldLabel(cabin.transform, "MALL GLASS ELEVATOR [1F]\n[E] RIDE UP TO 2F",
                new Vector3(0f, 2.95f, 1.18f), new Vector3(0f, 180f, 0f), new Color(0.45f, 1f, 0.72f), 19);

            // Cabin Interactable Trigger (moves smoothly with the cabin across all 3 floors!)
            BoxCollider col1F = cabin.AddComponent<BoxCollider>();
            col1F.isTrigger = true;
            col1F.center = new Vector3(0f, 1.25f, 0.45f);
            col1F.size = new Vector3(2.8f, 2.6f, 3.0f);

            WorkingMallElevator elev = cabin.AddComponent<WorkingMallElevator>();
            elev.cabinTransform = cabin.transform;
            elev.leftDoor = doorL.transform;
            elev.rightDoor = doorR.transform;
            elev.floorDisplayText = display;
            elev.floorHeights = new float[] { basePos.y, 3.94f, 7.74f };
            elev.floor1Y = basePos.y;
            elev.floor2Y = 3.94f;
            elev.rideDurationPerFloor = 2.1f;

            // Call Button Panels on Floor 1, Floor 2, AND Floor 3!
            float[] panelYs = { 1.15f, 4.95f, 8.75f };
            string[] panelLabels = { "[1F] ELEVATOR", "[2F] ELEVATOR", "[3F] ELEVATOR" };
            for (int fl = 0; fl < 3; fl++)
            {
                GameObject btn = new GameObject($"Elevator_CallButton_{fl + 1}F");
                btn.transform.SetParent(root.transform, false);
                btn.transform.localPosition = new Vector3(-1.55f, panelYs[fl], 1.25f);
                CreateBox($"Panel{fl + 1}F", btn.transform, Vector3.zero, new Vector3(0.32f, 0.65f, 0.14f), mats["ShoeDark"], false);
                CreateSphere($"BtnGlow{fl + 1}F", btn.transform, new Vector3(0f, 0.08f, 0.08f), new Vector3(0.12f, 0.12f, 0.06f), mats["SafeGreen"], false);
                CreateWorldLabel(btn.transform, panelLabels[fl], new Vector3(0f, 0.55f, 0.12f), new Vector3(0f, 180f, 0f), Color.white, 15);
                BoxCollider bc = btn.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(2.2f, 2.2f, 2.2f);
                ElevatorFloorCallButton cb = btn.AddComponent<ElevatorFloorCallButton>();
                cb.linkedElevator = elev;
                cb.floorIndex = fl;
            }
        }

        private static void BuildWalkableMallEmergencyStairs(Transform parent, Vector3 centerPos, string upLabel = "UP TO 2ND FLOOR", string downLabel = "DOWN TO 1F EXIT")
        {
            GameObject stairs = new GameObject($"Mall_Walkable_EmergencyStairs_{upLabel.Replace(" ", "")}");
            stairs.transform.SetParent(parent, false);
            stairs.transform.localPosition = centerPos;

            // Smooth invisible sloped ramp collider (climbs from +Z=3.0, Y=0 up to -Z=-3.0, Y=3.82 -> ~32.5 degrees!)
            GameObject ramp = new GameObject("Stairs_WalkableRamp");
            ramp.transform.SetParent(stairs.transform, false);
            ramp.transform.localPosition = new Vector3(0f, 1.82f, 0f);
            ramp.transform.localRotation = Quaternion.Euler(32.5f, 0f, 0f);
            BoxCollider rCol = ramp.AddComponent<BoxCollider>();
            rCol.size = new Vector3(2.15f, 0.24f, 7.15f);

            // 16 Crisp Visual Stair Steps + Green Non-Slip Nose Trim + Safety Handrails!
            const int stepCount = 16;
            for (int s = 0; s < stepCount; s++)
            {
                float t = s / (float)(stepCount - 1);
                float sz = Mathf.Lerp(2.85f, -2.85f, t);
                float sy = Mathf.Lerp(0.14f, 3.74f, t);
                CreateBox($"StairStep_{s}", stairs.transform, new Vector3(0f, sy, sz), new Vector3(2.10f, 0.22f, 0.42f), mats["Sidewalk"], false);
                CreateBox($"StairTrim_{s}", stairs.transform, new Vector3(0f, sy + 0.115f, sz + 0.18f), new Vector3(2.08f, 0.025f, 0.06f), mats["SafeGreen"], false);
            }

            // Left & Right Green-and-Gold Sloped Handrails
            GameObject railL = CreateBox("StairRail_L", stairs.transform, new Vector3(-1.08f, 2.75f, 0f), new Vector3(0.10f, 0.12f, 7.25f), mats["SafeGreen"], false);
            railL.transform.localRotation = Quaternion.Euler(32.5f, 0f, 0f);
            GameObject railR = CreateBox("StairRail_R", stairs.transform, new Vector3(1.08f, 2.75f, 0f), new Vector3(0.10f, 0.12f, 7.25f), mats["SafeGreen"], false);
            railR.transform.localRotation = Quaternion.Euler(32.5f, 0f, 0f);

            // Clear Emergency Stairs Sign at both Bottom and Top!
            CreateBox("StairSignBottom", stairs.transform, new Vector3(0f, 2.45f, 3.0f), new Vector3(2.2f, 0.62f, 0.10f), mats["SafeGreen"], false);
            CreateWorldLabel(stairs.transform, $"EMERGENCY STAIRS\n{upLabel}", new Vector3(0f, 2.46f, 3.08f), new Vector3(0f, 180f, 0f), Color.white, 15);
            CreateWorldLabel(stairs.transform, $"EMERGENCY STAIRS\n{downLabel}", new Vector3(0f, 5.45f, -2.9f), Vector3.zero, new Color(0.42f, 1f, 0.62f), 16);
        }

        // =========================================================================
        // ARCHITECTURAL MULTI-TIER SKYSCRAPER BUILDER (FOR ALL TALL BUILDINGS!)
        // =========================================================================

        private static void BuildArchitecturalSkyscraper(
            string name,
            Transform parent,
            Vector3 basePos,
            float width,
            float height,
            float depth,
            Material facadeMat,
            Material frameMat,
            Material accentMat,
            string towerTitle,
            bool includePodium,
            bool includeHelipad,
            bool includeSpire)
        {
            GameObject tower = new GameObject(name);
            tower.transform.SetParent(parent, false);
            tower.transform.localPosition = basePos;

            float mainH = height * 0.78f;
            float upperH = height * 0.22f;
            float upperW = width * 0.78f;
            float upperD = depth * 0.78f;

            // 1. Optional Grand Granite Lobby Podium & Illuminated Glass Canopy at Street Level!
            if (includePodium)
            {
                CreateBox("PodiumBase", tower.transform, new Vector3(0f, 2.4f, 0f), new Vector3(width + 1.4f, 4.8f, depth + 1.4f), mats["ShoeDark"]);
                CreateBox("PodiumTrim", tower.transform, new Vector3(0f, 4.9f, 0f), new Vector3(width + 1.8f, 0.34f, depth + 1.8f), accentMat, false);
                CreateBox("LobbyGlassDoor", tower.transform, new Vector3(0f, 2.1f, -depth * 0.5f - 0.74f), new Vector3(width * 0.36f, 3.6f, 0.14f), mats["Glass"], false);
                CreateBox("LobbyWarmGlow", tower.transform, new Vector3(0f, 2.1f, -depth * 0.5f - 0.62f), new Vector3(width * 0.32f, 3.2f, 0.06f), mats["LampGlow"], false);
                CreateBox("LobbyCanopy", tower.transform, new Vector3(0f, 4.25f, -depth * 0.5f - 2.2f), new Vector3(width * 0.48f, 0.24f, 3.2f), frameMat, false);
                CreateBox("LobbyCanopyRim", tower.transform, new Vector3(0f, 4.25f, -depth * 0.5f - 3.8f), new Vector3(width * 0.49f, 0.28f, 0.16f), accentMat, false);
            }

            // 2. Main Curtain-Wall Skyscraper Shaft (solid outer structure + crisp corner piers!)
            CreateBox("MainShaft", tower.transform, new Vector3(0f, mainH * 0.5f, 0f), new Vector3(width, mainH, depth), facadeMat);

            // Corner Structural Steel Piers running full main height
            float hw = width * 0.5f;
            float hd = depth * 0.5f;
            float[] sx = { -hw, hw };
            float[] sz = { -hd, hd };
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iz = 0; iz < 2; iz++)
                    CreateBox($"CornerPier_{ix}_{iz}", tower.transform, new Vector3(sx[ix], mainH * 0.5f, sz[iz]), new Vector3(0.95f, mainH + 0.4f, 0.95f), frameMat, false);
            }

            // 3. Horizontal Floor Slab Spandrel Bands + Glowing Lit Office Window Ribbons!
            float floorStep = 3.8f;
            int floorCount = Mathf.Max(3, Mathf.FloorToInt((mainH - 4.0f) / floorStep));
            for (int f = 1; f <= floorCount; f++)
            {
                float fy = (includePodium ? 4.8f : 0.8f) + f * floorStep;
                if (fy > mainH - 0.8f) break;

                // Architectural Floor Spandrel Ledge wrapping all 4 sides
                CreateBox($"FloorSpandrel_{f}", tower.transform, new Vector3(0f, fy, 0f), new Vector3(width + 0.42f, 0.44f, depth + 0.42f), frameMat, false);

                // Illuminated Executive Office Window Strips on alternating floors (adds unmistakable depth & skyline glow!)
                if (f % 2 == 1)
                {
                    float winY = fy - floorStep * 0.5f;
                    Material glowM = (f % 3 == 0) ? mats["LampGlow"] : mats["WaterBlue"];
                    CreateBox($"LitRibbonFront_{f}", tower.transform, new Vector3(0f, winY, -hd - 0.06f), new Vector3(width - 2.2f, 1.35f, 0.08f), glowM, false);
                    CreateBox($"LitRibbonBack_{f}", tower.transform, new Vector3(0f, winY, hd + 0.06f), new Vector3(width - 2.2f, 1.35f, 0.08f), glowM, false);
                    CreateBox($"LitRibbonLeft_{f}", tower.transform, new Vector3(-hw - 0.06f, winY, 0f), new Vector3(0.08f, 1.35f, depth - 2.2f), glowM, false);
                    CreateBox($"LitRibbonRight_{f}", tower.transform, new Vector3(hw + 0.06f, winY, 0f), new Vector3(0.08f, 1.35f, depth - 2.2f), glowM, false);
                }
            }

            // 4. Vertical Curtain-Wall Architectural Mullion Fins along Front & Side Faces!
            int finCols = 5;
            for (int fc = 1; fc < finCols; fc++)
            {
                float fx = Mathf.Lerp(-hw + 1.6f, hw - 1.6f, fc / (float)finCols);
                CreateBox($"FrontFin_{fc}", tower.transform, new Vector3(fx, mainH * 0.5f, -hd - 0.14f), new Vector3(0.24f, mainH, 0.28f), accentMat, false);
                CreateBox($"BackFin_{fc}", tower.transform, new Vector3(fx, mainH * 0.5f, hd + 0.14f), new Vector3(0.24f, mainH, 0.28f), accentMat, false);
            }

            // 5. Stepped Upper Executive Setback Tower + Illuminated Architectural Sky Crown!
            CreateBox("SetbackLedge", tower.transform, new Vector3(0f, mainH + 0.28f, 0f), new Vector3(width + 0.9f, 0.56f, depth + 0.9f), frameMat, false);
            CreateBox("SetbackGlow", tower.transform, new Vector3(0f, mainH + 0.62f, 0f), new Vector3(width + 0.6f, 0.18f, depth + 0.6f), mats["LampGlow"], false);

            float upperCenterY = mainH + upperH * 0.5f;
            CreateBox("UpperSetbackShaft", tower.transform, new Vector3(0f, upperCenterY, 0f), new Vector3(upperW, upperH, upperD), mats["Glass"], false);
            CreateBox("UpperCrownParapet", tower.transform, new Vector3(0f, height + 0.45f, 0f), new Vector3(upperW + 0.8f, 1.1f, upperD + 0.8f), frameMat, false);
            CreateBox("UpperCrownLED", tower.transform, new Vector3(0f, height + 1.05f, 0f), new Vector3(upperW + 0.5f, 0.22f, upperD + 0.5f), accentMat, false);

            // 6. Rooftop Mechanical Penthouse, Optional Helipad ("H") & Communications Aviation Spire!
            float roofY = height + 1.05f;
            CreateBox("RoofHVAC_A", tower.transform, new Vector3(-upperW * 0.24f, roofY + 0.85f, upperD * 0.22f), new Vector3(3.6f, 1.6f, 3.0f), mats["SilverMetal"], false);
            CreateBox("RoofHVAC_B", tower.transform, new Vector3(upperW * 0.24f, roofY + 0.70f, upperD * 0.22f), new Vector3(2.8f, 1.3f, 2.6f), mats["SilverMetal"], false);

            if (includeHelipad)
            {
                CreateCylinder("RoofHelipadRing", tower.transform, new Vector3(0f, roofY + 0.12f, -upperD * 0.12f), new Vector3(upperW * 0.46f, 0.14f, upperW * 0.46f), mats["ShoeDark"], false);
                CreateCylinder("RoofHelipadTrim", tower.transform, new Vector3(0f, roofY + 0.18f, -upperD * 0.12f), new Vector3(upperW * 0.42f, 0.04f, upperW * 0.42f), mats["SupplyGold"], false);
            }

            if (includeSpire)
            {
                CreateCylinder("RoofSpireBase", tower.transform, new Vector3(0f, roofY + 2.2f, upperD * 0.18f), new Vector3(0.75f, 2.2f, 0.75f), mats["SilverMetal"], false);
                CreateCylinder("RoofSpireMast", tower.transform, new Vector3(0f, roofY + 7.4f, upperD * 0.18f), new Vector3(0.22f, 5.2f, 0.22f), mats["SilverMetal"], false);
                CreateSphere("RoofAviationBeacon", tower.transform, new Vector3(0f, roofY + 12.6f, upperD * 0.18f), new Vector3(0.72f, 0.72f, 0.72f), mats["FirstAidRed"], false);
            }

            // 7. Large High-Contrast Illuminated Skyscraper Signage Band facing the Financial Avenue (-Z)
            float signY = includePodium ? 7.9f : 7.4f;
            float signW = Mathf.Min(width - 0.8f, 20.5f);
            CreateBox("TowerSignBack", tower.transform, new Vector3(0f, signY, -hd - 0.34f), new Vector3(signW, 2.05f, 0.22f), mats["TeacherUniformTrim"], false);
            CreateBox("TowerSignGoldRim", tower.transform, new Vector3(0f, signY - 1.04f, -hd - 0.36f), new Vector3(signW + 0.2f, 0.14f, 0.26f), mats["SupplyGold"], false);
            CreateWorldLabel(tower.transform, towerTitle, new Vector3(0f, signY + 0.04f, -hd - 0.52f), Vector3.zero, new Color(1f, 0.92f, 0.38f), 62);
        }

        private static void EnhanceOfficeInteriorAndPlaza(Transform office, Transform env)
        {
            // === A. CORPORATE FLOOR 18 INTERIOR ENHANCEMENTS ===
            // 1. Executive Reception Desk & Visitor Waiting Lounge (South-West corner, clear of Exit & Core Safe Spot!)
            CreateBox("ReceptionDeskBase", office, new Vector3(-6.8f, 0.56f, -5.8f), new Vector3(3.1f, 1.00f, 1.05f), mats["DarkWood"]);
            CreateBox("ReceptionDeskTop", office, new Vector3(-6.8f, 1.12f, -5.65f), new Vector3(3.2f, 0.12f, 0.52f), mats["White"], false);
            CreateBox("ReceptionGoldTrim", office, new Vector3(-6.8f, 0.58f, -5.26f), new Vector3(2.9f, 0.08f, 0.06f), mats["SupplyGold"], false);
            CreateBox("ReceptionMonitor", office, new Vector3(-7.2f, 1.38f, -5.95f), new Vector3(0.62f, 0.40f, 0.06f), mats["TVScreen"], false);
            CreateBox("ReceptionLogbook", office, new Vector3(-6.0f, 1.20f, -5.65f), new Vector3(0.42f, 0.05f, 0.30f), mats["BookBlue"], false);
            CreateWorldLabel(office, "RECEPTION • FLOOR 18", new Vector3(-6.8f, 0.84f, -5.22f), new Vector3(0f, 180f, 0f), new Color(1f, 0.92f, 0.42f), 16);

            // Sleek Waiting Lounge Sofa & Glass Coffee Table
            CreateBox("LoungeSofaSeat", office, new Vector3(-9.15f, 0.42f, -4.4f), new Vector3(0.95f, 0.46f, 2.5f), mats["Sofa"]);
            CreateBox("LoungeSofaBack", office, new Vector3(-9.55f, 0.84f, -4.4f), new Vector3(0.24f, 0.78f, 2.5f), mats["Sofa"]);
            CreateBox("LoungeCoffeeTbl", office, new Vector3(-7.95f, 0.38f, -4.2f), new Vector3(0.78f, 0.42f, 1.35f), mats["Glass"], false);
            CreateBox("LoungeMag1", office, new Vector3(-7.95f, 0.62f, -4.4f), new Vector3(0.28f, 0.03f, 0.36f), mats["ShirtCoral"], false);
            CreateBox("LoungeMag2", office, new Vector3(-7.95f, 0.62f, -3.95f), new Vector3(0.28f, 0.03f, 0.36f), mats["WaterBlue"], false);

            // 2. Corporate Print / Copy Center (South-East Corner!)
            CreateBox("OfficeCopierBody", office, new Vector3(8.75f, 0.68f, -4.8f), new Vector3(1.15f, 1.15f, 1.35f), mats["White"]);
            CreateBox("OfficeCopierLid", office, new Vector3(8.75f, 1.32f, -4.8f), new Vector3(1.05f, 0.14f, 1.25f), mats["ShoeDark"], false);
            CreateBox("OfficeCopierTray", office, new Vector3(8.05f, 0.95f, -4.8f), new Vector3(0.35f, 0.06f, 0.65f), mats["SilverMetal"], false);
            CreateBox("PaperShredder", office, new Vector3(8.85f, 0.42f, -3.55f), new Vector3(0.48f, 0.68f, 0.48f), mats["ShoeDark"]);
            CreateWorldLabel(office, "PRINT & COPY CENTER", new Vector3(8.75f, 1.85f, -4.8f), new Vector3(0f, 90f, 0f), Color.white, 15);

            // 3. Upgraded Office Pantry (Microwave, Mini-Fridge, Upper Cabinets & Mug Rack!)
            CreateBox("PantryUpperCab", office, new Vector3(-8.4f, 2.55f, 7.62f), new Vector3(2.85f, 0.95f, 0.62f), mats["OakWood"], false);
            CreateBox("PantryMicrowave", office, new Vector3(-7.75f, 1.38f, 6.90f), new Vector3(0.68f, 0.42f, 0.46f), mats["SilverMetal"], false);
            CreateBox("PantryMicrowaveDoor", office, new Vector3(-7.75f, 1.38f, 6.66f), new Vector3(0.44f, 0.28f, 0.03f), mats["ShoeDark"], false);
            CreateBox("PantryMiniFridge", office, new Vector3(-9.45f, 0.72f, 5.25f), new Vector3(0.78f, 1.25f, 0.78f), mats["SilverMetal"]);

            // 4. Executive Boardroom Conference Table Props (Conference Phone, Folders, Carafe & 2 Extra Chairs!)
            CreateCylinder("ConfPhoneBase", office, new Vector3(0.5f, 1.06f, 2.4f), new Vector3(0.38f, 0.06f, 0.38f), mats["ShoeDark"], false);
            CreateBox("ConfFolder1", office, new Vector3(-0.35f, 1.04f, 2.15f), new Vector3(0.38f, 0.04f, 0.28f), mats["ShirtBlue"], false);
            CreateBox("ConfFolder2", office, new Vector3(1.35f, 1.04f, 2.65f), new Vector3(0.38f, 0.04f, 0.28f), mats["FirstAidRed"], false);
            CreateCylinder("ConfCarafe", office, new Vector3(0.95f, 1.16f, 2.25f), new Vector3(0.16f, 0.18f, 0.16f), mats["WaterBlue"], false);
            CreateBox("ConfChair_N1", office, new Vector3(0.5f, 0.50f, 3.65f), new Vector3(0.55f, 0.88f, 0.55f), mats["ShoeDark"], false);
            CreateBox("ConfChair_S1", office, new Vector3(0.5f, 0.50f, 1.15f), new Vector3(0.55f, 0.88f, 0.55f), mats["ShoeDark"], false);

            // 5. Global Financial World Clocks on North-East Wall + Wall Fire Extinguisher & First-Aid Station!
            string[] cities = { "MANILA", "TOKYO", "LONDON", "NEW YORK" };
            for (int cl = 0; cl < 4; cl++)
            {
                float cx = 4.4f + cl * 1.35f;
                CreateCylinder($"WorldClockRim_{cl}", office, new Vector3(cx, 3.55f, 7.90f), new Vector3(0.68f, 0.07f, 0.68f), mats["ShoeDark"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                CreateCylinder($"WorldClockFace_{cl}", office, new Vector3(cx, 3.55f, 7.85f), new Vector3(0.58f, 0.05f, 0.58f), mats["White"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                CreateWorldLabel(office, cities[cl], new Vector3(cx, 3.04f, 7.86f), Vector3.zero, new Color(1f, 0.90f, 0.36f), 13);
            }
            CreateBox("OfficeFireExtCab", office, new Vector3(2.45f, 1.55f, -7.88f), new Vector3(0.54f, 0.92f, 0.22f), mats["FirstAidRed"], false);
            CreateBox("OfficeFirstAidWall", office, new Vector3(-2.45f, 1.65f, -7.88f), new Vector3(0.58f, 0.58f, 0.18f), mats["White"], false);
            CreateBox("OfficeFirstAidH", office, new Vector3(-2.45f, 1.65f, -7.78f), new Vector3(0.30f, 0.09f, 0.02f), mats["FirstAidRed"], false);
            CreateBox("OfficeFirstAidV", office, new Vector3(-2.45f, 1.65f, -7.78f), new Vector3(0.09f, 0.30f, 0.02f), mats["FirstAidRed"], false);

            // 6. Panoramic High-Rise Side Curtain Windows (West & East Walls) with Metallic Blinds & Ledges!
            for (int w = 0; w < 3; w++)
            {
                float wz = -3.6f + w * 4.0f;
                CreateBox($"OfficeSideWinW_{w}", office, new Vector3(-9.90f, 2.55f, wz), new Vector3(0.08f, 2.45f, 3.1f), mats["Glass"], false);
                CreateBox($"OfficeSideBlindW_{w}", office, new Vector3(-9.86f, 3.60f, wz), new Vector3(0.06f, 0.36f, 3.05f), mats["White"], false);
                CreateBox($"OfficeSideSillW_{w}", office, new Vector3(-9.82f, 1.30f, wz), new Vector3(0.24f, 0.10f, 3.2f), mats["OakWood"], false);
                if (w < 2)
                {
                    CreateBox($"OfficeSideWinE_{w}", office, new Vector3(9.90f, 2.55f, wz - 0.8f), new Vector3(0.08f, 2.45f, 3.1f), mats["Glass"], false);
                    CreateBox($"OfficeSideBlindE_{w}", office, new Vector3(9.86f, 3.60f, wz - 0.8f), new Vector3(0.06f, 0.36f, 3.05f), mats["White"], false);
                    CreateBox($"OfficeSideSillE_{w}", office, new Vector3(9.82f, 1.30f, wz - 0.8f), new Vector3(0.24f, 0.10f, 3.2f), mats["OakWood"], false);
                }
            }

            // 7. Glass Executive Boardroom Accent Dividers, Desk Clutter, Vending Machine, AED & Emergency Floor Guide!
            CreateBox("BoardGlassFrameL", office, new Vector3(-2.25f, 2.15f, 4.45f), new Vector3(0.10f, 4.1f, 2.45f), mats["Glass"], false);
            CreateBox("BoardGlassFrameR", office, new Vector3(3.25f, 2.15f, 4.45f), new Vector3(0.10f, 4.1f, 2.45f), mats["Glass"], false);
            CreateBox("BoardGlassTrimL", office, new Vector3(-2.25f, 1.45f, 4.45f), new Vector3(0.12f, 0.22f, 2.48f), mats["White"], false);
            CreateBox("BoardGlassTrimR", office, new Vector3(3.25f, 1.45f, 4.45f), new Vector3(0.12f, 0.22f, 2.48f), mats["White"], false);
            CreateBox("BoardHeaderBar", office, new Vector3(0.5f, 4.18f, 3.25f), new Vector3(5.6f, 0.36f, 0.14f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(office, "EXECUTIVE BOARDROOM A", new Vector3(0.5f, 4.18f, 3.16f), Vector3.zero, new Color(1f, 0.92f, 0.40f), 18);

            // Department Cubicle Signs, Desk Mugs, Desk Phones & Folders across Workstations
            string[] deptW = { "HR & ADMIN", "FINANCE", "ANALYTICS" };
            for (int c = 0; c < 3; c++)
            {
                float cz = -2.8f + c * 3.4f;
                CreateBox($"DeptSignW_{c}", office, new Vector3(-4.95f, 1.62f, cz), new Vector3(0.12f, 0.28f, 0.92f), mats["TeacherUniformTrim"], false);
                CreateWorldLabel(office, deptW[c], new Vector3(-4.86f, 1.62f, cz), new Vector3(0f, -90f, 0f), new Color(1f, 0.92f, 0.42f), 13);
                CreateCylinder($"DeskMugW_{c}", office, new Vector3(-5.38f, 0.92f, cz + 0.85f), new Vector3(0.10f, 0.08f, 0.10f), c == 1 ? mats["ShirtCoral"] : mats["White"], false);
                CreateBox($"DeskBinderW_{c}", office, new Vector3(-7.42f, 0.90f, cz + 0.78f), new Vector3(0.30f, 0.09f, 0.24f), c == 0 ? mats["BookBlue"] : mats["BookGreen"], false);
                CreateBox($"DeskPedestalW_{c}", office, new Vector3(-7.35f, 0.32f, cz + 0.72f), new Vector3(0.46f, 0.56f, 0.58f), mats["SilverMetal"], false);
            }
            string[] deptE = { "OPERATIONS", "IT SYSTEMS" };
            for (int c = 0; c < 2; c++)
            {
                float cz = -2.8f + c * 3.4f;
                CreateBox($"DeptSignE_{c}", office, new Vector3(4.95f, 1.62f, cz - 0.6f), new Vector3(0.12f, 0.28f, 0.92f), mats["TeacherUniformTrim"], false);
                CreateWorldLabel(office, deptE[c], new Vector3(4.86f, 1.62f, cz - 0.6f), new Vector3(0f, 90f, 0f), new Color(1f, 0.92f, 0.42f), 13);
                CreateCylinder($"DeskMugE_{c}", office, new Vector3(5.40f, 0.92f, cz + 0.25f), new Vector3(0.10f, 0.08f, 0.10f), mats["SupplyGold"], false);
                CreateBox($"DeskBinderE_{c}", office, new Vector3(7.38f, 0.90f, cz + 0.18f), new Vector3(0.30f, 0.09f, 0.24f), mats["BookRed"], false);
            }

            // Illuminated Office Snack & Coffee Vending Machine + Wall AED Defibrillator + Glowing Stairwell Floor Strip!
            CreateBox("OfficeVendingBody", office, new Vector3(-9.42f, 1.08f, 3.65f), new Vector3(0.86f, 1.98f, 1.18f), mats["SchoolTrim"]);
            CreateBox("OfficeVendingGlass", office, new Vector3(-8.96f, 1.24f, 3.65f), new Vector3(0.06f, 1.28f, 0.94f), mats["Glass"], false);
            for (int vr = 0; vr < 3; vr++)
                CreateBox($"VendRow_{vr}", office, new Vector3(-9.06f, 0.85f + vr * 0.36f, 3.65f), new Vector3(0.16f, 0.14f, 0.84f), vr == 1 ? mats["SupplyGold"] : mats["ShirtCoral"], false);
            CreateBox("AED_WallBox", office, new Vector3(-4.65f, 1.65f, -7.88f), new Vector3(0.52f, 0.58f, 0.18f), mats["SafeGreen"], false);
            CreateWorldLabel(office, "AED\nEMERGENCY", new Vector3(-4.65f, 1.65f, -7.76f), new Vector3(0f, 180f, 0f), Color.white, 12);
            CreateBox("FloorEvacGlowStrip", office, new Vector3(0f, 0.132f, -3.2f), new Vector3(0.24f, 0.014f, 8.8f), mats["SafeGreen"], false);
            // 2 Recessed Ceiling AC Cassette Units
            CreateBox("OfficeAC_Cassette1", office, new Vector3(-6.0f, 4.86f, 0.0f), new Vector3(1.15f, 0.08f, 1.15f), mats["White"], false);
            CreateBox("OfficeAC_Cassette2", office, new Vector3(6.0f, 4.86f, 0.0f), new Vector3(1.15f, 0.08f, 1.15f), mats["White"], false);

            // === B. MAKATI / BGC DOWNTOWN BUSINESS DISTRICT PLAZA ENHANCEMENTS ===
            // 0. ICONIC ELEVATED GLASS & GOLD PEDESTRIAN SKYBRIDGES LINKING THE SKYSCRAPERS (Y = 14.5m)!
            float[][] bridges = { new[] { -20.2f, 19.8f }, new[] { 20.7f, 20.8f } };
            for (int sb = 0; sb < bridges.Length; sb++)
            {
                float bx = bridges[sb][0];
                float bw = bridges[sb][1];
                GameObject skyBr = new GameObject($"Corporate_Skybridge_{sb}");
                skyBr.transform.SetParent(env, false);
                skyBr.transform.localPosition = new Vector3(bx, 14.5f, 2.0f);
                CreateBox("SkyBr_Floor", skyBr.transform, new Vector3(0f, 0f, 0f), new Vector3(bw, 0.42f, 4.6f), mats["SchoolTrim"], false);
                CreateBox("SkyBr_Roof", skyBr.transform, new Vector3(0f, 3.65f, 0f), new Vector3(bw, 0.36f, 4.8f), mats["SchoolTrim"], false);
                CreateBox("SkyBr_GoldTrimB", skyBr.transform, new Vector3(0f, -0.22f, -2.35f), new Vector3(bw, 0.18f, 0.16f), mats["SupplyGold"], false);
                CreateBox("SkyBr_GoldTrimT", skyBr.transform, new Vector3(0f, 3.85f, -2.35f), new Vector3(bw, 0.18f, 0.16f), mats["SupplyGold"], false);
                CreateBox("SkyBr_GlassF", skyBr.transform, new Vector3(0f, 1.82f, -2.24f), new Vector3(bw, 3.25f, 0.10f), mats["Glass"], false);
                CreateBox("SkyBr_GlassB", skyBr.transform, new Vector3(0f, 1.82f, 2.24f), new Vector3(bw, 3.25f, 0.10f), mats["Glass"], false);
                CreateBox("SkyBr_InnerGlow", skyBr.transform, new Vector3(0f, 3.38f, 0f), new Vector3(bw - 1.2f, 0.10f, 1.4f), mats["LampGlow"], false);
                for (int tr = -2; tr <= 2; tr++)
                    CreateBox($"SkyBr_Rib_{tr + 2}", skyBr.transform, new Vector3(tr * (bw * 0.21f), 1.82f, -2.30f), new Vector3(0.24f, 3.65f, 0.22f), mats["SilverMetal"], false);
            }

            // 0B. Skyline Tower VIP Forecourt Granite Apron, Illuminated Bollards & Architectural Hedge Planters!
            CreateBox("Skyline_ForecourtApron", env, new Vector3(0f, 0.055f, -14.0f), new Vector3(17.5f, 0.08f, 11.2f), mats["TeacherUniformTrim"], false);
            CreateBox("Skyline_ForecourtInner", env, new Vector3(0f, 0.065f, -14.0f), new Vector3(16.4f, 0.08f, 10.2f), mats["WallCream"], false);
            float[] bolX = { -7.2f, -3.6f, 3.6f, 7.2f };
            for (int bl = 0; bl < bolX.Length; bl++)
            {
                CreateCylinder($"ForecourtBollard_{bl}", env, new Vector3(bolX[bl], 0.45f, -19.2f), new Vector3(0.22f, 0.45f, 0.22f), mats["ShoeDark"]);
                CreateSphere($"ForecourtBollardGlow_{bl}", env, new Vector3(bolX[bl], 0.94f, -19.2f), new Vector3(0.20f, 0.14f, 0.20f), mats["LampGlow"], false);
            }
            float[] hedgeX = { -8.6f, 8.6f };
            for (int hg = 0; hg < 2; hg++)
            {
                CreateBox($"TowerPlanter_{hg}", env, new Vector3(hedgeX[hg], 0.36f, -14.8f), new Vector3(1.8f, 0.68f, 5.2f), mats["White"]);
                for (int hb = -1; hb <= 1; hb++)
                    CreateSphere($"TowerHedge_{hg}_{hb}", env, new Vector3(hedgeX[hg], 0.95f, -14.8f + hb * 1.55f), new Vector3(1.35f, 0.85f, 1.35f), mats["Foliage2"], false);
            }

            // 0C. Shaded Modern City Park Pergolas & Flower Beds flanking the Granite Park Fountain!
            float[] pergX = { -21.0f, -43.0f };
            for (int pg = 0; pg < 2; pg++)
            {
                float px = pergX[pg];
                CreateBox($"ParkPergolaRoof_{pg}", env, new Vector3(px, 3.15f, -37.2f), new Vector3(5.6f, 0.20f, 4.4f), mats["DarkWood"], false);
                CreateCylinder($"ParkPergCol1_{pg}", env, new Vector3(px - 2.4f, 1.55f, -35.4f), new Vector3(0.20f, 1.55f, 0.20f), mats["White"]);
                CreateCylinder($"ParkPergCol2_{pg}", env, new Vector3(px + 2.4f, 1.55f, -35.4f), new Vector3(0.20f, 1.55f, 0.20f), mats["White"]);
                CreateCylinder($"ParkPergCol3_{pg}", env, new Vector3(px - 2.4f, 1.55f, -39.0f), new Vector3(0.20f, 1.55f, 0.20f), mats["White"]);
                CreateCylinder($"ParkPergCol4_{pg}", env, new Vector3(px + 2.4f, 1.55f, -39.0f), new Vector3(0.20f, 1.55f, 0.20f), mats["White"]);
                CreateBox($"ParkFlowerStrip_{pg}", env, new Vector3(px, 0.24f, -34.6f), new Vector3(5.2f, 0.38f, 0.95f), mats["Brick"]);
                for (int fl = -1; fl <= 1; fl++)
                    CreateSphere($"ParkBloom_{pg}_{fl}", env, new Vector3(px + fl * 1.45f, 0.62f, -34.6f), new Vector3(0.75f, 0.45f, 0.72f), fl == 0 ? mats["SupplyGold"] : mats["FlowerPink"], false);
            }

            // 0D. 24/7 Apex Bank ATM Kiosk beside the Bus Shelter across Financial Avenue!
            GameObject atm = new GameObject("ApexBank_ATM_Kiosk");
            atm.transform.SetParent(env, false);
            atm.transform.localPosition = new Vector3(17.5f, 0.06f, -37.0f);
            CreateBox("ATMCabinet", atm.transform, new Vector3(0f, 1.25f, 0f), new Vector3(2.4f, 2.5f, 1.4f), mats["TeacherUniformTrim"]);
            CreateBox("ATMHeader", atm.transform, new Vector3(0f, 2.25f, 0.74f), new Vector3(2.2f, 0.45f, 0.08f), mats["SupplyGold"], false);
            CreateBox("ATMScreen1", atm.transform, new Vector3(-0.55f, 1.45f, 0.72f), new Vector3(0.65f, 0.55f, 0.06f), mats["WaterBlue"], false);
            CreateBox("ATMScreen2", atm.transform, new Vector3(0.55f, 1.45f, 0.72f), new Vector3(0.65f, 0.55f, 0.06f), mats["WaterBlue"], false);
            CreateWorldLabel(atm.transform, "APEX BANK 24/7 ATM", new Vector3(0f, 2.25f, 0.82f), new Vector3(0f, 180f, 0f), Color.black, 16);

            // 1. Financial Avenue Traffic Signal Poles flanking the Pedestrian Crosswalk!
            Vector3[] sigSpots = { new Vector3(-7.6f, 0f, -20.8f), new Vector3(7.6f, 0f, -35.2f) };
            for (int sg = 0; sg < sigSpots.Length; sg++)
            {
                float sigDir = sg == 0 ? 1f : -1f;
                GameObject sig = new GameObject($"AvenueTrafficSignal_{sg}");
                sig.transform.SetParent(env, false);
                sig.transform.localPosition = sigSpots[sg];
                CreateCylinder("SigPole", sig.transform, new Vector3(0f, 3.3f, 0f), new Vector3(0.20f, 3.3f, 0.20f), mats["SilverMetal"]);
                CreateBox("SigArm", sig.transform, new Vector3(sigDir * 2.2f, 6.2f, 0f), new Vector3(4.5f, 0.18f, 0.18f), mats["SilverMetal"], false);
                CreateBox("SigHead", sig.transform, new Vector3(sigDir * 3.4f, 5.75f, 0f), new Vector3(0.52f, 1.25f, 0.42f), mats["ShoeDark"], false);
                CreateSphere("SigRed", sig.transform, new Vector3(sigDir * 3.4f, 6.12f, -sigDir * 0.22f), new Vector3(0.26f, 0.26f, 0.10f), mats["EmergencyRed"], false);
                CreateSphere("SigYellow", sig.transform, new Vector3(sigDir * 3.4f, 5.75f, -sigDir * 0.22f), new Vector3(0.26f, 0.26f, 0.10f), mats["SupplyGold"], false);
                CreateSphere("SigGreen", sig.transform, new Vector3(sigDir * 3.4f, 5.38f, -sigDir * 0.22f), new Vector3(0.26f, 0.26f, 0.10f), mats["SafeGreen"], false);
            }

            // 2. Modern Tiered Granite Corporate Plaza Fountain at City Park Entrance!
            GameObject fnt = new GameObject("CityPark_PlazaFountain");
            fnt.transform.SetParent(env, false);
            fnt.transform.localPosition = new Vector3(-32f, 0.08f, -37.2f);
            CreateCylinder("FntRim", fnt.transform, new Vector3(0f, 0.42f, 0f), new Vector3(5.6f, 0.42f, 5.6f), mats["White"]);
            CreateCylinder("FntWater", fnt.transform, new Vector3(0f, 0.68f, 0f), new Vector3(5.0f, 0.16f, 5.0f), mats["WaterBlue"], false);
            CreateCylinder("FntTier1", fnt.transform, new Vector3(0f, 1.25f, 0f), new Vector3(2.2f, 0.45f, 2.2f), mats["Sidewalk"], false);
            CreateCylinder("FntTierWater", fnt.transform, new Vector3(0f, 1.65f, 0f), new Vector3(1.8f, 0.12f, 1.8f), mats["WaterBlue"], false);
            CreateCylinder("FntSpout", fnt.transform, new Vector3(0f, 2.25f, 0f), new Vector3(0.35f, 0.65f, 0.35f), mats["SupplyGold"], false);
            CreateSphere("FntSpray", fnt.transform, new Vector3(0f, 2.95f, 0f), new Vector3(0.75f, 0.55f, 0.75f), mats["WaterBlue"], false);

            // 3. BGC-Style Downtown Corner Coffee Pavilion ("SKYLINE COFFEE & BISTRO") in Open SE Plaza!
            GameObject cafe = new GameObject("Downtown_SkylineCafe_Pavilion");
            cafe.transform.SetParent(env, false);
            cafe.transform.localPosition = new Vector3(34f, 0.06f, -48f);
            CreateBox("CafePad", cafe.transform, new Vector3(0f, 0.12f, 0f), new Vector3(14.5f, 0.24f, 10.5f), mats["Sidewalk"]);
            CreateBox("CafeCore", cafe.transform, new Vector3(0f, 2.2f, -1.8f), new Vector3(11.6f, 4.1f, 5.2f), mats["DarkWood"]);
            CreateBox("CafeGlassF", cafe.transform, new Vector3(0f, 2.0f, 0.85f), new Vector3(9.8f, 2.9f, 0.12f), mats["Glass"], false);
            CreateBox("CafeCanopy", cafe.transform, new Vector3(0f, 4.35f, 0.4f), new Vector3(13.8f, 0.32f, 9.6f), mats["ShoeDark"], false);
            CreateBox("CafeGoldEdge", cafe.transform, new Vector3(0f, 4.35f, 5.22f), new Vector3(13.9f, 0.16f, 0.14f), mats["SupplyGold"], false);
            CreateBox("CafeSignPlate", cafe.transform, new Vector3(0f, 5.05f, 5.18f), new Vector3(11.4f, 1.05f, 0.18f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(cafe.transform, "SKYLINE COFFEE & BISTRO", new Vector3(0f, 5.06f, 5.32f), new Vector3(0f, 180f, 0f), new Color(1f, 0.92f, 0.38f), 36);
            // 3 Sidewalk Bistro Tables with Umbrellas outside Cafe
            Material[] cafeUmb = { mats["ShirtTeal"], mats["GoBagOrange"], mats["ShirtCoral"] };
            for (int ct = 0; ct < 3; ct++)
            {
                float tx = -4.2f + ct * 4.2f;
                CreateCylinder($"CafeTbl_{ct}", cafe.transform, new Vector3(tx, 0.92f, 3.2f), new Vector3(1.35f, 0.08f, 1.35f), mats["White"], false);
                CreateCylinder($"CafePole_{ct}", cafe.transform, new Vector3(tx, 1.55f, 3.2f), new Vector3(0.08f, 1.35f, 0.08f), mats["SilverMetal"], false);
                CreateMeshObject($"CafeUmb_{ct}", cafe.transform, treeConeMesh, cafeUmb[ct], new Vector3(tx, 2.55f, 3.2f), new Vector3(1.55f, 0.42f, 1.55f), Vector3.zero, false);
            }

            // 4. Financial District Directory Totem & Planter Boxes flanking Skyline Tower Forecourt!
            GameObject dirTotem = new GameObject("CBD_Directory_Totem");
            dirTotem.transform.SetParent(env, false);
            dirTotem.transform.localPosition = new Vector3(-9.5f, 0.06f, -18.5f);
            CreateBox("DirBase", dirTotem.transform, new Vector3(0f, 0.35f, 0f), new Vector3(2.2f, 0.70f, 0.75f), mats["ShoeDark"]);
            CreateBox("DirBody", dirTotem.transform, new Vector3(0f, 2.15f, 0f), new Vector3(1.9f, 3.1f, 0.32f), mats["TeacherUniformTrim"]);
            CreateBox("DirGoldTop", dirTotem.transform, new Vector3(0f, 3.74f, 0f), new Vector3(2.0f, 0.14f, 0.38f), mats["SupplyGold"], false);
            CreateWorldLabel(dirTotem.transform, "FINANCIAL DISTRICT\n• SKYLINE TOWER (36F)\n• APEX BANK (42F)\n• CITY PARK SAFE ZONE ->",
                new Vector3(0f, 2.20f, -0.22f), Vector3.zero, Color.white, 15);
        }

        private static void EnhanceRoadBridgeEnvironment(Transform env)
        {
            GameObject enh = new GameObject("RoadBridge_Enhancements");
            enh.transform.SetParent(env, false);

            // 1. Scenic Philippine Mountain Valley Ridges framing East & West Riverbanks!
            Vector3[] mtnPos = {
                new Vector3(-76f, -1.5f, -4f), new Vector3(-70f, -1.5f, 16f), new Vector3(-74f, -1.5f, -20f),
                new Vector3(76f, -1.5f, -2f),  new Vector3(72f, -1.5f, 18f),  new Vector3(74f, -1.5f, -18f)
            };
            Vector3[] mtnScale = {
                new Vector3(28f, 22f, 28f), new Vector3(24f, 17f, 24f), new Vector3(26f, 19f, 26f),
                new Vector3(30f, 24f, 30f), new Vector3(24f, 18f, 24f), new Vector3(26f, 20f, 26f)
            };
            for (int m = 0; m < mtnPos.Length; m++)
            {
                CreateMeshObject($"RiverValleyMountain_{m}", enh.transform, treeConeMesh,
                    m % 2 == 0 ? mats["Foliage1"] : mats["MountainRock"], mtnPos[m], mtnScale[m], Vector3.zero, false);
            }

            // 2. River Navigation Channel Buoys & Traditional Filipino Outrigger Bangka Boats!
            float[] buoyX = { -42f, -18f, 18f, 42f };
            for (int b = 0; b < buoyX.Length; b++)
            {
                float bz = (b % 2 == 0) ? -12f : 12f;
                CreateCylinder($"RiverBuoyBase_{b}", enh.transform, new Vector3(buoyX[b], -3.85f, bz), new Vector3(1.1f, 0.35f, 1.1f), b % 2 == 0 ? mats["FirstAidRed"] : mats["SafeGreen"], false);
                CreateCylinder($"RiverBuoyMast_{b}", enh.transform, new Vector3(buoyX[b], -3.05f, bz), new Vector3(0.18f, 0.75f, 0.18f), mats["White"], false);
                CreateSphere($"RiverBuoyLight_{b}", enh.transform, new Vector3(buoyX[b], -2.25f, bz), new Vector3(0.36f, 0.36f, 0.36f), mats["LampGlow"], false);
            }
            // Traditional Filipino Wooden Bangka with Bamboo Outriggers (Katig)
            GameObject bangka = new GameObject("River_Filipino_Bangka");
            bangka.transform.SetParent(enh.transform, false);
            bangka.transform.localPosition = new Vector3(-40f, -3.90f, -2f);
            CreateBox("BangkaHull", bangka.transform, Vector3.zero, new Vector3(6.2f, 0.65f, 1.25f), mats["CarRed"], false);
            CreateBox("BangkaDeck", bangka.transform, new Vector3(0f, 0.38f, 0f), new Vector3(5.6f, 0.14f, 1.12f), mats["OakWood"], false);
            CreateBox("KatigArm1", bangka.transform, new Vector3(-1.4f, 0.30f, 0f), new Vector3(0.14f, 0.12f, 4.4f), mats["OakWood"], false);
            CreateBox("KatigArm2", bangka.transform, new Vector3(1.4f, 0.30f, 0f), new Vector3(0.14f, 0.12f, 4.4f), mats["OakWood"], false);
            CreateCylinder("KatigFloatN", bangka.transform, new Vector3(0f, 0.05f, 2.2f), new Vector3(0.18f, 2.6f, 0.18f), mats["SupplyGold"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateCylinder("KatigFloatS", bangka.transform, new Vector3(0f, 0.05f, -2.2f), new Vector3(0.18f, 2.6f, 0.18f), mats["SupplyGold"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // 3. Detailed Philippine Express Passenger Bus parked safely on Northbound/Southbound Shoulder (x=+5.8, z=+43.5)!
            GameObject bus = new GameObject("Expressway_Passenger_Bus");
            bus.transform.SetParent(enh.transform, false);
            bus.transform.localPosition = new Vector3(5.8f, 0.08f, 43.5f);
            CreateBox("BusBodyLower", bus.transform, new Vector3(0f, 1.05f, 0f), new Vector3(2.55f, 1.25f, 8.8f), mats["ShirtBlue"]);
            CreateBox("BusBodyUpper", bus.transform, new Vector3(0f, 2.25f, 0f), new Vector3(2.52f, 1.15f, 8.7f), mats["White"]);
            CreateBox("BusStripeGold", bus.transform, new Vector3(0f, 1.62f, 0f), new Vector3(2.60f, 0.20f, 8.85f), mats["SupplyGold"], false);
            CreateBox("BusWindowsL", bus.transform, new Vector3(-1.28f, 2.15f, 0f), new Vector3(0.06f, 0.85f, 7.6f), mats["Glass"], false);
            CreateBox("BusWindowsR", bus.transform, new Vector3(1.28f, 2.15f, 0f), new Vector3(0.06f, 0.85f, 7.6f), mats["Glass"], false);
            CreateBox("BusWindshield", bus.transform, new Vector3(0f, 2.05f, -4.40f), new Vector3(2.25f, 1.15f, 0.08f), mats["Glass"], false);
            CreateBox("BusRoofAC", bus.transform, new Vector3(0f, 2.96f, 0.4f), new Vector3(1.65f, 0.32f, 3.2f), mats["SilverMetal"], false);
            CreateBox("BusHeadlightL", bus.transform, new Vector3(-0.88f, 0.85f, -4.42f), new Vector3(0.42f, 0.22f, 0.06f), mats["LampGlow"], false);
            CreateBox("BusHeadlightR", bus.transform, new Vector3(0.88f, 0.85f, -4.42f), new Vector3(0.42f, 0.22f, 0.06f), mats["LampGlow"], false);
            float[] wheelZ = { -2.85f, 2.75f };
            for (int w = 0; w < 2; w++)
            {
                CreateCylinder($"BusWheelL_{w}", bus.transform, new Vector3(-1.26f, 0.48f, wheelZ[w]), new Vector3(0.88f, 0.18f, 0.88f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                CreateCylinder($"BusWheelR_{w}", bus.transform, new Vector3(1.26f, 0.48f, wheelZ[w]), new Vector3(0.88f, 0.18f, 0.88f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            CreateWorldLabel(bus.transform, "SAN MIGUEL EXPRESS", new Vector3(0f, 2.72f, -4.46f), Vector3.zero, new Color(1f, 0.92f, 0.36f), 14);

            // 4. DPWH / Expressway Patrol Pickup Truck beside Toll Plaza (-15.5, 0.08, 47.0) + Cargo Truck on South Shoulder (-6.8, 0.08, -46.5)!
            GameObject patrol = new GameObject("Expressway_Patrol_Pickup");
            patrol.transform.SetParent(enh.transform, false);
            patrol.transform.localPosition = new Vector3(-15.5f, 0.08f, 47.0f);
            patrol.transform.localRotation = Quaternion.Euler(0f, 155f, 0f);
            CreateBox("PatrolCab", patrol.transform, new Vector3(0f, 1.15f, 0.7f), new Vector3(2.0f, 1.35f, 2.2f), mats["White"]);
            CreateBox("PatrolBed", patrol.transform, new Vector3(0f, 0.85f, -1.45f), new Vector3(2.0f, 0.85f, 2.2f), mats["SchoolTrim"]);
            CreateBox("PatrolStripe", patrol.transform, new Vector3(0f, 0.95f, 0f), new Vector3(2.06f, 0.22f, 4.3f), mats["SupplyGold"], false);
            CreateBox("PatrolLightBar", patrol.transform, new Vector3(0f, 1.94f, 0.7f), new Vector3(1.35f, 0.20f, 0.34f), mats["GoBagOrange"], false);
            CreateCylinder("PWheelFL", patrol.transform, new Vector3(-0.98f, 0.42f, 1.35f), new Vector3(0.76f, 0.16f, 0.76f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateCylinder("PWheelFR", patrol.transform, new Vector3(0.98f, 0.42f, 1.35f), new Vector3(0.76f, 0.16f, 0.76f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateCylinder("PWheelBL", patrol.transform, new Vector3(-0.98f, 0.42f, -1.45f), new Vector3(0.76f, 0.16f, 0.76f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateCylinder("PWheelBR", patrol.transform, new Vector3(0.98f, 0.42f, -1.45f), new Vector3(0.76f, 0.16f, 0.76f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateWorldLabel(patrol.transform, "HIGHWAY PATROL", new Vector3(0f, 2.28f, 0.7f), Vector3.zero, new Color(1f, 0.88f, 0.28f), 14, true);

            GameObject truck = new GameObject("Expressway_Cargo_Truck");
            truck.transform.SetParent(enh.transform, false);
            truck.transform.localPosition = new Vector3(-6.8f, 0.08f, -46.5f);
            CreateBox("TruckCab", truck.transform, new Vector3(0f, 1.35f, -2.6f), new Vector3(2.3f, 2.0f, 2.1f), mats["FirstAidRed"]);
            CreateBox("TruckCabWin", truck.transform, new Vector3(0f, 1.65f, -3.68f), new Vector3(1.95f, 0.82f, 0.08f), mats["Glass"], false);
            CreateBox("TruckCargoBox", truck.transform, new Vector3(0f, 1.85f, 1.25f), new Vector3(2.45f, 2.85f, 5.4f), mats["White"]);
            CreateBox("TruckCargoStripe", truck.transform, new Vector3(0f, 1.85f, 1.25f), new Vector3(2.50f, 0.36f, 5.45f), mats["SafeGreen"], false);
            CreateCylinder("TWheelFL", truck.transform, new Vector3(-1.18f, 0.48f, -2.5f), new Vector3(0.88f, 0.18f, 0.88f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateCylinder("TWheelFR", truck.transform, new Vector3(1.18f, 0.48f, -2.5f), new Vector3(0.88f, 0.18f, 0.88f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateCylinder("TWheelBL", truck.transform, new Vector3(-1.18f, 0.48f, 2.4f), new Vector3(0.88f, 0.18f, 0.88f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateCylinder("TWheelBR", truck.transform, new Vector3(1.18f, 0.48f, 2.4f), new Vector3(0.88f, 0.18f, 0.88f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // 5. Bridge Span Emergency SOS Call Boxes along Walkways + Overhead Digital VMS LED Safety Sign!
            Vector3[] sosPos = { new Vector3(-9.15f, 0.25f, 22f), new Vector3(9.15f, 0.25f, -22f) };
            for (int sb = 0; sb < sosPos.Length; sb++)
            {
                CreateBox($"SOSBoxPost_{sb}", enh.transform, sosPos[sb] + new Vector3(0f, 1.1f, 0f), new Vector3(0.42f, 2.1f, 0.42f), mats["GoBagOrange"]);
                CreateSphere($"SOSBeacon_{sb}", enh.transform, sosPos[sb] + new Vector3(0f, 2.35f, 0f), new Vector3(0.32f, 0.32f, 0.32f), mats["EmergencyBlue"], false);
                CreateWorldLabel(enh.transform, "SOS CALL BOX", sosPos[sb] + new Vector3(0f, 2.75f, 0f), Vector3.zero, new Color(0.45f, 0.92f, 1f), 14, true);
            }
            // Digital LED Variable Message Sign (VMS) Gantry at z = +44 facing Southbound motorists!
            CreateBox("VMS_PostW", enh.transform, new Vector3(-10.5f, 3.6f, 44f), new Vector3(0.48f, 7.2f, 0.48f), mats["SilverMetal"]);
            CreateBox("VMS_PostE", enh.transform, new Vector3(10.5f, 3.6f, 44f), new Vector3(0.48f, 7.2f, 0.48f), mats["SilverMetal"]);
            CreateBox("VMS_Board", enh.transform, new Vector3(0f, 6.85f, 44f), new Vector3(16.8f, 1.85f, 0.42f), mats["ShoeDark"]);
            CreateWorldLabel(enh.transform, "EXPRESSWAY DRRM ALERT: PULL OVER CLEAR OF BRIDGES IN QUAKES",
                new Vector3(0f, 6.86f, 44.28f), new Vector3(0f, 180f, 0f), new Color(1f, 0.84f, 0.18f), 28);
            CreateWorldLabel(enh.transform, "SAN MIGUEL EXPRESSWAY — BRIDGE SPEED LIMIT 60 KPH",
                new Vector3(0f, 6.86f, 43.72f), Vector3.zero, new Color(1f, 0.84f, 0.18f), 28);

            // 6. Scenic South-East Highway Overlook & Rest Stop Gazebo (x = +24, z = -44)!
            GameObject rest = new GameObject("SanMiguel_Overlook_RestStop");
            rest.transform.SetParent(enh.transform, false);
            rest.transform.localPosition = new Vector3(24f, 0.06f, -44f);
            CreateBox("RestDeck", rest.transform, new Vector3(0f, 0.14f, 0f), new Vector3(11.5f, 0.28f, 8.8f), mats["Sidewalk"]);
            CreateBox("RestRoof", rest.transform, new Vector3(0f, 3.35f, 0f), new Vector3(10.8f, 0.26f, 8.2f), mats["Roof"], false);
            CreateBox("RestFascia", rest.transform, new Vector3(0f, 3.16f, 0f), new Vector3(11.0f, 0.14f, 8.4f), mats["White"], false);
            float[] rpx = { -4.8f, 4.8f };
            float[] rpz = { -3.5f, 3.5f };
            for (int ix = 0; ix < 2; ix++)
                for (int iz = 0; iz < 2; iz++)
                    CreateCylinder($"RestCol_{ix}_{iz}", rest.transform, new Vector3(rpx[ix], 1.68f, rpz[iz]), new Vector3(0.26f, 1.62f, 0.26f), mats["OakWood"]);
            for (int pt = -1; pt <= 1; pt += 2)
            {
                CreateBox($"RestTable_{pt}", rest.transform, new Vector3(pt * 2.5f, 0.88f, 0f), new Vector3(2.4f, 0.12f, 1.15f), mats["OakWood"]);
                CreateBox($"RestBenchA_{pt}", rest.transform, new Vector3(pt * 2.5f, 0.52f, 0.92f), new Vector3(2.3f, 0.10f, 0.42f), mats["OakWood"]);
                CreateBox($"RestBenchB_{pt}", rest.transform, new Vector3(pt * 2.5f, 0.52f, -0.92f), new Vector3(2.3f, 0.10f, 0.42f), mats["OakWood"]);
            }
            CreateBox("RestSignPlate", rest.transform, new Vector3(-5.55f, 3.45f, 0f), new Vector3(0.14f, 0.95f, 7.6f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(rest.transform, "SAN MIGUEL RIVER OVERLOOK — REST STOP", new Vector3(-5.68f, 3.46f, 0f), new Vector3(0f, 90f, 0f), new Color(1f, 0.92f, 0.40f), 22);
        }

        private static void BuildCoconutPalmTree(string name, Transform parent, Vector3 pos, float height = 7.2f)
        {
            GameObject palm = new GameObject(name);
            palm.transform.SetParent(parent, false);
            palm.transform.localPosition = pos;
            float leanYaw = Mathf.Abs(name.GetHashCode() % 360);
            palm.transform.localRotation = Quaternion.Euler(0f, leanYaw, 0f);

            // Segmented gently-curved tropical coconut trunk
            int segs = 5;
            float segH = height / segs;
            float curX = 0f;
            for (int s = 0; s < segs; s++)
            {
                float t = s / (float)segs;
                float tilt = 6f + t * 10f;
                float r = Mathf.Lerp(0.32f, 0.18f, t);
                GameObject seg = CreateCylinder($"PalmTrunk_{s}", palm.transform, new Vector3(curX, (s + 0.5f) * segH, 0f), new Vector3(r, segH * 0.56f, r), mats["Trunk"], s == 0);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, -tilt);
                curX += Mathf.Sin(tilt * Mathf.Deg2Rad) * segH * 0.85f;
            }

            Vector3 crownPos = new Vector3(curX, height + 0.1f, 0f);
            // Cluster of 3 green/brown coconuts beneath the palm crown
            for (int c = 0; c < 3; c++)
            {
                float ang = c * 120f * Mathf.Deg2Rad;
                CreateSphere($"Coconut_{c}", palm.transform, crownPos + new Vector3(Mathf.Cos(ang) * 0.24f, -0.22f, Mathf.Sin(ang) * 0.24f),
                    new Vector3(0.28f, 0.30f, 0.28f), mats["DarkWood"], false);
            }
            // 6 Arching Emerald Palm Fronds!
            for (int f = 0; f < 6; f++)
            {
                float yaw = f * 60f;
                GameObject frondPivot = new GameObject($"FrondPivot_{f}");
                frondPivot.transform.SetParent(palm.transform, false);
                frondPivot.transform.localPosition = crownPos;
                frondPivot.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                GameObject leafA = CreateBox("FrondBase", frondPivot.transform, new Vector3(1.1f, 0.22f, 0f), new Vector3(2.1f, 0.10f, 0.72f), mats["Foliage2"], false);
                leafA.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
                GameObject leafB = CreateBox("FrondTip", frondPivot.transform, new Vector3(2.65f, -0.15f, 0f), new Vector3(1.6f, 0.08f, 0.52f), mats["Foliage1"], false);
                leafB.transform.localRotation = Quaternion.Euler(0f, 0f, -26f);
            }
        }

        private static void EnhanceSeasideVillageDetails(Transform cottage, Transform env)
        {
            // === A. ULTRA-DETAILED FILIPINO BEACHFRONT HOUSE INTERIOR, OCEAN DECK & VERANDA ===
            // 1. Interior Oak Baseboards, Wainscoting Trim, Ceiling Beams & Spinning Tropical Ceiling Fan!
            CreateBox("Cot_BaseN", cottage, new Vector3(0f, 0.34f, 5.92f), new Vector3(13.8f, 0.22f, 0.06f), mats["DarkWood"], false);
            CreateBox("Cot_BaseS", cottage, new Vector3(0f, 0.34f, -5.92f), new Vector3(13.8f, 0.22f, 0.06f), mats["DarkWood"], false);
            CreateBox("Cot_BaseE", cottage, new Vector3(6.92f, 0.34f, 0f), new Vector3(0.06f, 0.22f, 11.8f), mats["DarkWood"], false);
            for (int cb = -1; cb <= 1; cb++)
                CreateBox($"Cot_CeilBeam_{cb + 1}", cottage, new Vector3(cb * 3.8f, 3.65f, 0f), new Vector3(0.24f, 0.18f, 12.0f), mats["DarkWood"], false);

            // Spinning Tropical Wooden Ceiling Fan (stops on power blackout!)
            GameObject cotFan = new GameObject("Cottage_CeilingFan");
            cotFan.transform.SetParent(cottage, false);
            cotFan.transform.localPosition = new Vector3(-0.5f, 3.52f, -0.5f);
            CreateCylinder("CotFanRod", cotFan.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.07f, 0.18f, 0.07f), mats["DarkWood"], false);
            GameObject cotHub = new GameObject("CotFanBlades");
            cotHub.transform.SetParent(cotFan.transform, false);
            CreateCylinder("CotHub", cotHub.transform, Vector3.zero, new Vector3(0.32f, 0.10f, 0.32f), mats["OakWood"], false);
            CreateBox("CotBladeA", cotHub.transform, Vector3.zero, new Vector3(2.05f, 0.035f, 0.22f), mats["OakWood"], false);
            CreateBox("CotBladeB", cotHub.transform, Vector3.zero, new Vector3(0.22f, 0.035f, 2.05f), mats["OakWood"], false);
            CeilingFanSpinner cotSpin = cotFan.AddComponent<CeilingFanSpinner>();
            cotSpin.bladesHub = cotHub.transform;
            cotSpin.normalSpinSpeed = 205f;

            // Framed East Ocean-View Windows with Wooden Sills & Breezy Teal Coastal Curtains!
            float[] owZ = { -2.5f, 2.5f };
            for (int ow = 0; ow < 2; ow++)
            {
                CreateBox($"Cot_WinFrameT_{ow}", cottage, new Vector3(6.92f, 2.94f, owZ[ow]), new Vector3(0.12f, 0.10f, 3.65f), mats["OakWood"], false);
                CreateBox($"Cot_WinSill_{ow}", cottage, new Vector3(6.88f, 1.06f, owZ[ow]), new Vector3(0.22f, 0.10f, 3.72f), mats["OakWood"], false);
                CreateBox($"Cot_CurtainL_{ow}", cottage, new Vector3(6.84f, 1.98f, owZ[ow] - 1.65f), new Vector3(0.08f, 1.90f, 0.42f), mats["ShirtTeal"], false);
                CreateBox($"Cot_CurtainR_{ow}", cottage, new Vector3(6.84f, 1.98f, owZ[ow] + 1.65f), new Vector3(0.08f, 1.90f, 0.42f), mats["ShirtTeal"], false);
            }

            // 2. Cozy Coastal Living Room (Woven Rug, Sofa + Pillows, Rattan Coffee Table, Drinks, TV Console!)
            CreateBox("Cot_Rug", cottage, new Vector3(-1.8f, 0.25f, -2.6f), new Vector3(4.6f, 0.02f, 3.8f), mats["Rug"], false);
            CreateBox("Cot_SofaSeat", cottage, new Vector3(-1.8f, 0.56f, -4.85f), new Vector3(3.1f, 0.48f, 1.05f), mats["Sofa"]);
            CreateBox("Cot_SofaBack", cottage, new Vector3(-1.8f, 1.02f, -5.28f), new Vector3(3.1f, 0.85f, 0.24f), mats["Sofa"]);
            CreateBox("Cot_SofaArmL", cottage, new Vector3(-3.26f, 0.78f, -4.85f), new Vector3(0.22f, 0.56f, 1.05f), mats["Sofa"], false);
            CreateBox("Cot_SofaArmR", cottage, new Vector3(-0.34f, 0.78f, -4.85f), new Vector3(0.22f, 0.56f, 1.05f), mats["Sofa"], false);
            CreateBox("Cot_Pillow1", cottage, new Vector3(-2.6f, 0.92f, -4.82f), new Vector3(0.42f, 0.36f, 0.24f), mats["ShirtCoral"], false);
            CreateBox("Cot_Pillow2", cottage, new Vector3(-1.8f, 0.92f, -4.82f), new Vector3(0.42f, 0.36f, 0.24f), mats["WaterBlue"], false);
            CreateBox("Cot_Pillow3", cottage, new Vector3(-1.0f, 0.92f, -4.82f), new Vector3(0.42f, 0.36f, 0.24f), mats["SupplyGold"], false);
            // Rattan Coffee Table with Fresh Buko (Coconut) Drinks!
            CreateBox("Cot_CoffeeTable", cottage, new Vector3(-1.8f, 0.50f, -3.15f), new Vector3(1.85f, 0.44f, 0.95f), mats["OakWood"]);
            CreateSphere("Cot_Buko1", cottage, new Vector3(-2.15f, 0.84f, -3.15f), new Vector3(0.24f, 0.26f, 0.24f), mats["SafeGreen"], false);
            CreateSphere("Cot_Buko2", cottage, new Vector3(-1.45f, 0.84f, -3.15f), new Vector3(0.24f, 0.26f, 0.24f), mats["SafeGreen"], false);
            // TV Console under North Wall TV + Coastal Art + Woven Wardrobe Cabinet
            CreateBox("Cot_TVConsole", cottage, new Vector3(0f, 0.56f, 5.45f), new Vector3(2.4f, 0.62f, 0.75f), mats["DarkWood"]);
            CreateBox("Cot_CableBox", cottage, new Vector3(0.55f, 0.92f, 5.45f), new Vector3(0.42f, 0.09f, 0.28f), mats["ShoeDark"], false);
            CreateBox("Cot_OceanArt", cottage, new Vector3(-2.8f, 2.25f, 5.90f), new Vector3(1.85f, 1.15f, 0.08f), mats["Painting"], false);
            CreateBox("Cot_Wardrobe", cottage, new Vector3(-6.35f, 1.38f, 3.0f), new Vector3(0.88f, 2.25f, 1.85f), mats["OakWood"]);
            CreateBox("Cot_WardrobeTrim", cottage, new Vector3(-5.89f, 1.38f, 3.0f), new Vector3(0.05f, 0.42f, 0.14f), mats["SupplyGold"], false);

            // 3. Dining Table Centerpiece & Chairs around the Sturdy Cottage Table (keep underneath 100% clear for cover!)
            CreateBox("Cot_TableRunner", cottage, new Vector3(0.5f, 1.14f, 0.5f), new Vector3(2.2f, 0.02f, 0.52f), mats["ShirtTeal"], false);
            CreateCylinder("Cot_FruitBowl", cottage, new Vector3(0.5f, 1.22f, 0.5f), new Vector3(0.44f, 0.10f, 0.44f), mats["OakWood"], false);
            CreateSphere("Cot_Mango1", cottage, new Vector3(0.42f, 1.32f, 0.46f), new Vector3(0.15f, 0.13f, 0.15f), mats["SupplyGold"], false);
            CreateSphere("Cot_Mango2", cottage, new Vector3(0.60f, 1.32f, 0.54f), new Vector3(0.15f, 0.13f, 0.15f), mats["GoBagOrange"], false);
            CreateBox("Cot_ChairL", cottage, new Vector3(-1.15f, 0.62f, 0.5f), new Vector3(0.48f, 0.10f, 0.48f), mats["OakWood"], false);
            CreateBox("Cot_ChairR", cottage, new Vector3(2.15f, 0.62f, 0.5f), new Vector3(0.48f, 0.10f, 0.48f), mats["OakWood"], false);

            // 4. Complete Coastal Kitchenette (Counter, Tile Backsplash, Upper Cabinets, Stove, Rice Cooker & Fridge!)
            CreateBox("Cot_KitchenCounter", cottage, new Vector3(5.6f, 0.68f, -3.2f), new Vector3(1.6f, 0.92f, 3.4f), mats["OakWood"]);
            CreateBox("Cot_KitchenTop", cottage, new Vector3(5.6f, 1.16f, -3.2f), new Vector3(1.68f, 0.08f, 3.48f), mats["White"], false);
            CreateBox("Cot_KitchenTile", cottage, new Vector3(6.88f, 1.65f, -3.2f), new Vector3(0.06f, 0.95f, 3.4f), mats["WaterBlue"], false);
            CreateBox("Cot_KitchenUpper", cottage, new Vector3(6.48f, 2.65f, -3.2f), new Vector3(0.75f, 0.85f, 3.3f), mats["OakWood"], false);
            CreateCylinder("Cot_StoveB1", cottage, new Vector3(5.55f, 1.24f, -4.15f), new Vector3(0.32f, 0.04f, 0.32f), mats["ShoeDark"], false);
            CreateCylinder("Cot_StoveB2", cottage, new Vector3(5.55f, 1.24f, -3.62f), new Vector3(0.32f, 0.04f, 0.32f), mats["ShoeDark"], false);
            CreateCylinder("Cot_RiceCooker", cottage, new Vector3(5.55f, 1.38f, -2.95f), new Vector3(0.40f, 0.16f, 0.40f), mats["White"], false);
            CreateCylinder("Cot_WaterPitcher", cottage, new Vector3(5.45f, 1.38f, -2.15f), new Vector3(0.22f, 0.20f, 0.22f), mats["WaterBlue"], false);
            CreateBox("Cot_Fridge", cottage, new Vector3(6.15f, 1.28f, -0.55f), new Vector3(0.95f, 2.05f, 0.95f), mats["SilverMetal"]);
            CreateBox("Cot_FridgeHandle", cottage, new Vector3(5.64f, 1.55f, -0.25f), new Vector3(0.06f, 0.52f, 0.06f), mats["ShoeDark"], false);

            // 5. Beach Gear Corner (Surfboard, Red/White Lifebuoy Ring, Tsunami Evacuation Wall Map & Potted Plant!)
            GameObject surf = CreateBox("Cot_Surfboard", cottage, new Vector3(6.2f, 1.35f, 4.9f), new Vector3(0.14f, 2.15f, 0.62f), mats["ShirtYellow"], false);
            surf.transform.localRotation = Quaternion.Euler(0f, -15f, -12f);
            CreateBox("Cot_SurfStripe", cottage, new Vector3(6.16f, 1.35f, 4.9f), new Vector3(0.16f, 1.95f, 0.14f), mats["ShirtTeal"], false);
            CreateCylinder("Cot_LifebuoyOuter", cottage, new Vector3(3.15f, 2.25f, 5.88f), new Vector3(0.78f, 0.10f, 0.78f), mats["FirstAidRed"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateCylinder("Cot_LifebuoyInner", cottage, new Vector3(3.15f, 2.25f, 5.84f), new Vector3(0.42f, 0.12f, 0.42f), mats["White"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateBox("Cot_TsunamiPoster", cottage, new Vector3(-6.88f, 2.15f, -2.55f), new Vector3(0.06f, 1.05f, 1.35f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(cottage, "TSUNAMI PLAN\nRUN WEST & UP!", new Vector3(-6.80f, 2.16f, -2.55f), new Vector3(0f, -90f, 0f), new Color(1f, 0.92f, 0.36f), 14);
            CreateCylinder("Cot_PlantPot", cottage, new Vector3(-6.2f, 0.52f, -5.2f), new Vector3(0.46f, 0.28f, 0.46f), mats["Brick"], false);
            CreateSphere("Cot_PlantLeaf", cottage, new Vector3(-6.2f, 1.05f, -5.2f), new Vector3(0.78f, 0.74f, 0.78f), mats["Foliage2"], false);

            // 6. Wrap-Around Coastal Timber Porch (West Entry Veranda + East Ocean-View Sun Deck with Beach Chairs!)
            // West Entrance Veranda (keeps z in [-1.8, +1.8] wide open for instant evacuation!)
            CreateBox("Cot_WestDeck", cottage, new Vector3(-8.4f, 0.10f, 0f), new Vector3(2.8f, 0.20f, 11.8f), mats["OakWood"], false);
            CreateBox("Cot_WestRailN", cottage, new Vector3(-9.7f, 0.95f, 3.85f), new Vector3(0.14f, 0.12f, 4.1f), mats["White"], false);
            CreateBox("Cot_WestRailS", cottage, new Vector3(-9.7f, 0.95f, -3.85f), new Vector3(0.14f, 0.12f, 4.1f), mats["White"], false);
            CreateBox("Cot_PorchCanopy", cottage, new Vector3(-8.4f, 3.50f, 0f), new Vector3(3.1f, 0.22f, 12.2f), mats["Roof"], false);
            CreateBox("Cot_PorchTrim", cottage, new Vector3(-9.92f, 3.38f, 0f), new Vector3(0.10f, 0.14f, 12.25f), mats["White"], false);
            float[] wpZ = { -5.5f, -2.2f, 2.2f, 5.5f };
            for (int wp = 0; wp < wpZ.Length; wp++)
                CreateCylinder($"Cot_WestPost_{wp}", cottage, new Vector3(-9.65f, 1.78f, wpZ[wp]), new Vector3(0.22f, 1.72f, 0.22f), mats["White"]);
            CreateBox("Cot_LanternN", cottage, new Vector3(-7.32f, 2.45f, 1.85f), new Vector3(0.20f, 0.34f, 0.20f), mats["LampGlow"], false);
            CreateBox("Cot_LanternS", cottage, new Vector3(-7.32f, 2.45f, -1.85f), new Vector3(0.20f, 0.34f, 0.20f), mats["LampGlow"], false);
            CreateBox("Cot_WelcomeMat", cottage, new Vector3(-8.2f, 0.22f, 0f), new Vector3(1.1f, 0.03f, 1.9f), mats["Rug"], false);
            CreateBox("Cot_SignPlate", cottage, new Vector3(-9.98f, 3.52f, 0f), new Vector3(0.12f, 0.68f, 5.8f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(cottage, "BEACHFRONT FAMILY COTTAGE", new Vector3(-10.10f, 3.53f, 0f), new Vector3(0f, 90f, 0f), new Color(1f, 0.92f, 0.42f), 20);
            // Vibrant Coastal Bougainvillea Planters flanking the West Porch!
            for (int pl = -1; pl <= 1; pl += 2)
            {
                CreateBox($"Cot_Planter_{pl}", cottage, new Vector3(-8.8f, 0.42f, pl * 6.55f), new Vector3(2.2f, 0.56f, 0.85f), mats["Brick"]);
                CreateSphere($"Cot_PlanterLeaf_{pl}", cottage, new Vector3(-8.8f, 0.92f, pl * 6.55f), new Vector3(1.6f, 0.62f, 0.88f), mats["Foliage2"], false);
                CreateSphere($"Cot_PlanterBloom_{pl}", cottage, new Vector3(-8.8f, 1.18f, pl * 6.55f), new Vector3(0.56f, 0.32f, 0.56f), mats["FlowerPink"], false);
            }

            // Scenic East Ocean-View Sun Deck with 2 Lounge Chairs, Canopy & Outdoor Beach Shower!
            CreateBox("Cot_EastDeck", cottage, new Vector3(8.6f, 0.14f, 0f), new Vector3(3.0f, 0.26f, 11.8f), mats["OakWood"]);
            CreateBox("Cot_EastCanopy", cottage, new Vector3(8.6f, 3.50f, 0f), new Vector3(3.2f, 0.20f, 12.2f), mats["Roof"], false);
            for (int ep = 0; ep < wpZ.Length; ep++)
                CreateCylinder($"Cot_EastPost_{ep}", cottage, new Vector3(9.85f, 1.78f, wpZ[ep]), new Vector3(0.22f, 1.72f, 0.22f), mats["White"]);
            CreateBox("Cot_EastRail", cottage, new Vector3(9.85f, 0.98f, 0f), new Vector3(0.14f, 0.12f, 11.4f), mats["White"], false);
            CreateBox("Cot_DeckChair1", cottage, new Vector3(8.5f, 0.48f, -2.2f), new Vector3(1.1f, 0.32f, 1.25f), mats["ShirtTeal"], false);
            CreateBox("Cot_DeckChair2", cottage, new Vector3(8.5f, 0.48f, 2.2f), new Vector3(1.1f, 0.32f, 1.25f), mats["ShirtCoral"], false);
            CreateCylinder("Cot_DeckTable", cottage, new Vector3(8.5f, 0.62f, 0f), new Vector3(0.75f, 0.34f, 0.75f), mats["White"], false);
            CreateCylinder("Cot_BeachShowerPost", cottage, new Vector3(9.4f, 1.35f, -5.2f), new Vector3(0.10f, 1.25f, 0.10f), mats["SilverMetal"], false);

            // Neighboring Coastal Stilt Bahay Kubo Home North of Coastal_Hut_N!
            GameObject stiltHome = new GameObject("Seaside_Stilt_BahayKubo");
            stiltHome.transform.SetParent(env, false);
            stiltHome.transform.localPosition = new Vector3(14f, 0f, 38f);
            float[] stO = { -3.2f, 3.2f };
            for (int ix = 0; ix < 2; ix++)
                for (int iz = 0; iz < 2; iz++)
                    CreateCylinder($"StiltPost_{ix}_{iz}", stiltHome.transform, new Vector3(stO[ix], 0.85f, stO[iz]), new Vector3(0.28f, 0.85f, 0.28f), mats["Trunk"]);
            CreateBox("StiltDeck", stiltHome.transform, new Vector3(0f, 1.75f, 0f), new Vector3(7.6f, 0.28f, 7.6f), mats["OakWood"]);
            CreateBox("StiltCabin", stiltHome.transform, new Vector3(0.6f, 3.25f, 0f), new Vector3(5.4f, 2.8f, 6.2f), mats["WallCream"]);
            CreateBox("StiltWinW", stiltHome.transform, new Vector3(-2.14f, 3.35f, 1.4f), new Vector3(0.08f, 1.15f, 1.5f), mats["Glass"], false);
            CreateBox("StiltDoorW", stiltHome.transform, new Vector3(-2.14f, 2.95f, -1.2f), new Vector3(0.10f, 2.05f, 1.2f), mats["OakWood"], false);
            CreateMeshObject("StiltRoof", stiltHome.transform, gableRoofMesh, mats["Roof"], new Vector3(0f, 4.75f, 0f), new Vector3(8.4f, 2.4f, 8.6f), Vector3.zero, false);
            CreateBox("StiltPorchLamp", stiltHome.transform, new Vector3(-2.3f, 4.05f, -1.2f), new Vector3(0.20f, 0.26f, 0.20f), mats["LampGlow"], false);

            // === B. TROPICAL COCONUT PALM TREES, LIGHTHOUSE, NIPA BEACH KUBOS & SEASIDE MARKET ===
            GameObject coastEnh = new GameObject("Seaside_Tropical_Enhancements");
            coastEnh.transform.SetParent(env, false);

            Vector3[] palmSpots = {
                new Vector3(28f, 0f, -34f), new Vector3(31f, 0f, -22f), new Vector3(30f, 0f, -6f),
                new Vector3(30f, 0f, 8f),   new Vector3(31f, 0f, 20f),  new Vector3(28f, 0f, 34f),
                new Vector3(10f, 0f, 18f),  new Vector3(10f, 0f, -20f),
                new Vector3(-40f, 7.5f, -24f), new Vector3(-40f, 7.5f, 26f),
                new Vector3(-62f, 7.5f, -26f), new Vector3(-62f, 7.5f, 26f)
            };
            for (int pm = 0; pm < palmSpots.Length; pm++)
                BuildCoconutPalmTree($"CoconutPalm_{pm}", coastEnh.transform, palmSpots[pm], 6.4f + (pm % 3) * 1.1f);

            // 1. Iconic Red-and-White Striped Coastal Lighthouse on the North Rocky Headland!
            GameObject lh = new GameObject("Coastal_Lighthouse");
            lh.transform.SetParent(coastEnh.transform, false);
            lh.transform.localPosition = new Vector3(38f, 0f, 44f);
            CreateCylinder("LH_RockBase", lh.transform, new Vector3(0f, 0.8f, 0f), new Vector3(8.5f, 1.6f, 8.5f), mats["MountainRock"]);
            for (int band = 0; band < 6; band++)
            {
                float r = Mathf.Lerp(3.6f, 2.2f, band / 5f);
                CreateCylinder($"LH_Band_{band}", lh.transform, new Vector3(0f, 2.6f + band * 2.1f, 0f),
                    new Vector3(r, 1.08f, r), band % 2 == 0 ? mats["White"] : mats["FirstAidRed"]);
            }
            CreateCylinder("LH_Gallery", lh.transform, new Vector3(0f, 14.4f, 0f), new Vector3(3.2f, 0.28f, 3.2f), mats["ShoeDark"], false);
            CreateCylinder("LH_LanternGlass", lh.transform, new Vector3(0f, 15.6f, 0f), new Vector3(2.1f, 1.15f, 2.1f), mats["Glass"], false);
            CreateSphere("LH_BeaconCore", lh.transform, new Vector3(0f, 15.6f, 0f), new Vector3(1.15f, 1.15f, 1.15f), mats["LampGlow"], false);
            CreateMeshObject("LH_RoofCone", lh.transform, treeConeMesh, mats["FirstAidRed"], new Vector3(0f, 16.75f, 0f), new Vector3(2.6f, 1.4f, 2.6f), Vector3.zero, false);
            CreateWorldLabel(lh.transform, "CAPE SAN ISIDRO LIGHTHOUSE", new Vector3(-2.6f, 9.2f, 0f), new Vector3(0f, 90f, 0f), Color.white, 24);

            // 2. 3 Traditional Filipino Beachfront Nipa Kubo Cabanas + Beach Umbrellas & Lounge Chairs!
            float[] kuboZ = { -30f, 12f, 32f };
            for (int k = 0; k < kuboZ.Length; k++)
            {
                GameObject kb = new GameObject($"Beach_NipaKubo_{k}");
                kb.transform.SetParent(coastEnh.transform, false);
                kb.transform.localPosition = new Vector3(27.5f, 0f, kuboZ[k]);
                CreateBox("KuboDeck", kb.transform, new Vector3(0f, 0.45f, 0f), new Vector3(3.8f, 0.24f, 3.8f), mats["OakWood"]);
                float[] ko = { -1.65f, 1.65f };
                for (int ix = 0; ix < 2; ix++)
                    for (int iz = 0; iz < 2; iz++)
                        CreateCylinder($"KuboPost_{ix}_{iz}", kb.transform, new Vector3(ko[ix], 1.5f, ko[iz]), new Vector3(0.16f, 1.5f, 0.16f), mats["Trunk"]);
                CreateMeshObject("KuboThatchRoof", kb.transform, treeConeMesh, mats["Roof"], new Vector3(0f, 2.85f, 0f), new Vector3(4.8f, 1.65f, 4.8f), Vector3.zero, false);
                CreateBox("KuboTable", kb.transform, new Vector3(0f, 1.05f, 0f), new Vector3(1.5f, 0.10f, 1.2f), mats["OakWood"], false);
                // Colorful Beach Umbrella & Lounger on the Golden Sand beside each Kubo!
                CreateCylinder($"BeachUmbPole_{k}", coastEnh.transform, new Vector3(33.5f, 1.25f, kuboZ[k] + 2.5f), new Vector3(0.08f, 1.25f, 0.08f), mats["White"], false);
                CreateMeshObject($"BeachUmbTop_{k}", coastEnh.transform, treeConeMesh, k % 2 == 0 ? mats["ShirtCoral"] : mats["WaterBlue"],
                    new Vector3(33.5f, 2.25f, kuboZ[k] + 2.5f), new Vector3(2.2f, 0.48f, 2.2f), Vector3.zero, false);
                CreateBox($"BeachLounger_{k}", coastEnh.transform, new Vector3(33.5f, 0.28f, kuboZ[k] + 1.4f), new Vector3(1.9f, 0.22f, 0.78f), mats["White"], false);
            }

            // 3. Filipino Coastal Market & Sari-Sari Store ("ALING BELEN'S SEASIDE MARKET")!
            GameObject mkt = new GameObject("Seaside_FishMarket_Stall");
            mkt.transform.SetParent(coastEnh.transform, false);
            mkt.transform.localPosition = new Vector3(14f, 0f, -15.5f);
            CreateBox("MktFloor", mkt.transform, new Vector3(0f, 0.14f, 0f), new Vector3(6.8f, 0.28f, 5.4f), mats["Sidewalk"]);
            CreateBox("MktBackWall", mkt.transform, new Vector3(2.8f, 1.65f, 0f), new Vector3(0.4f, 3.0f, 5.0f), mats["WallCream"]);
            CreateBox("MktCounter", mkt.transform, new Vector3(-1.4f, 0.78f, 0f), new Vector3(1.1f, 1.05f, 4.4f), mats["OakWood"]);
            CreateBox("MktIceCooler1", mkt.transform, new Vector3(-1.4f, 1.52f, -1.2f), new Vector3(0.85f, 0.56f, 1.15f), mats["WaterBlue"], false);
            CreateBox("MktIceCooler2", mkt.transform, new Vector3(-1.4f, 1.52f, 1.1f), new Vector3(0.85f, 0.56f, 1.15f), mats["FirstAidRed"], false);
            CreateBox("MktAwning", mkt.transform, new Vector3(0f, 3.25f, 0f), new Vector3(7.4f, 0.26f, 5.8f), mats["ShirtTeal"], false);
            CreateBox("MktSignPlate", mkt.transform, new Vector3(-3.65f, 3.25f, 0f), new Vector3(0.14f, 0.72f, 5.4f), mats["TeacherUniformTrim"], false);
            CreateWorldLabel(mkt.transform, "ALING BELEN'S SEASIDE MARKET", new Vector3(-3.78f, 3.26f, 0f), new Vector3(0f, 90f, 0f), new Color(1f, 0.92f, 0.40f), 18);

            // 4. Pier Mooring Bollards, Wooden Fishing Crates & Outrigger Bamboo Katigs on Shore Boats!
            for (int pb = 38; pb <= 56; pb += 6)
            {
                CreateCylinder($"PierBollardN_{pb}", coastEnh.transform, new Vector3(pb, 1.02f, -11.55f), new Vector3(0.28f, 0.34f, 0.28f), mats["ShoeDark"], false);
                CreateCylinder($"PierBollardS_{pb}", coastEnh.transform, new Vector3(pb, 1.02f, -16.45f), new Vector3(0.28f, 0.34f, 0.28f), mats["ShoeDark"], false);
            }
            CreateBox("PierFishCrate1", coastEnh.transform, new Vector3(44f, 1.08f, -12.4f), new Vector3(0.95f, 0.65f, 0.72f), mats["OakWood"], false);
            CreateBox("PierFishCrate2", coastEnh.transform, new Vector3(45.2f, 1.08f, -12.6f), new Vector3(0.85f, 0.62f, 0.68f), mats["WaterBlue"], false);
            for (int b = 0; b < 3; b++)
            {
                float bz = 14f + b * 12f;
                CreateBox($"ShoreKatigArm1_{b}", coastEnh.transform, new Vector3(37.2f, 0.55f, bz), new Vector3(0.14f, 0.10f, 3.8f), mats["OakWood"], false);
                CreateBox($"ShoreKatigArm2_{b}", coastEnh.transform, new Vector3(38.8f, 0.55f, bz), new Vector3(0.14f, 0.10f, 3.8f), mats["OakWood"], false);
                CreateCylinder($"ShoreKatigFloatN_{b}", coastEnh.transform, new Vector3(38f, 0.28f, bz + 1.9f), new Vector3(0.16f, 2.2f, 0.16f), mats["SupplyGold"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                CreateCylinder($"ShoreKatigFloatS_{b}", coastEnh.transform, new Vector3(38f, 0.28f, bz - 1.9f), new Vector3(0.16f, 2.2f, 0.16f), mats["SupplyGold"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            // 5. Blue Tsunami Elevation Markers along the Uphill Ramp + Highland Emergency Water Tank & Scenic Viewdeck!
            Vector3[] elevPos = { new Vector3(-13f, 2.3f, 6.9f), new Vector3(-23f, 4.8f, 6.9f), new Vector3(-34f, 7.6f, 6.9f) };
            string[] elevTxt = { "ELEV +2M\nKEEP CLIMBING!", "ELEV +5M\nALMOST SAFE!", "ELEV +8M\nTSUNAMI SAFE!" };
            for (int em = 0; em < elevPos.Length; em++)
            {
                CreateBox($"ElevSignPost_{em}", coastEnh.transform, elevPos[em], new Vector3(0.16f, 1.8f, 0.16f), mats["SilverMetal"], false);
                CreateBox($"ElevSignBoard_{em}", coastEnh.transform, elevPos[em] + new Vector3(0f, 0.85f, 0f), new Vector3(0.12f, 0.85f, 2.1f), em == 2 ? mats["SafeGreen"] : mats["ShirtBlue"], false);
                CreateWorldLabel(coastEnh.transform, elevTxt[em], elevPos[em] + new Vector3(0.12f, 0.86f, 0f), new Vector3(0f, -90f, 0f), Color.white, 15);
            }
            // Highland Emergency Solar Water Tank Tower (X=-64, Y=7.5, Z=+14)
            GameObject wtank = new GameObject("Highland_Emergency_WaterTower");
            wtank.transform.SetParent(coastEnh.transform, false);
            wtank.transform.localPosition = new Vector3(-64f, 7.5f, 14f);
            float[] to = { -1.4f, 1.4f };
            for (int ix = 0; ix < 2; ix++)
                for (int iz = 0; iz < 2; iz++)
                    CreateCylinder($"TankLeg_{ix}_{iz}", wtank.transform, new Vector3(to[ix], 2.5f, to[iz]), new Vector3(0.24f, 2.5f, 0.24f), mats["SilverMetal"]);
            CreateCylinder("WaterTankDrum", wtank.transform, new Vector3(0f, 6.4f, 0f), new Vector3(3.8f, 1.8f, 3.8f), mats["WaterBlue"]);
            CreateCylinder("WaterTankBand", wtank.transform, new Vector3(0f, 6.4f, 0f), new Vector3(3.9f, 0.35f, 3.9f), mats["White"], false);
            CreateWorldLabel(wtank.transform, "HIGHLAND RESERVE WATER TANK", new Vector3(2.05f, 6.4f, 0f), new Vector3(0f, -90f, 0f), Color.white, 16);
        }
    }
}
