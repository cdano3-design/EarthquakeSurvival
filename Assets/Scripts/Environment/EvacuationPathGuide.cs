using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Animated 3D Glowing Ground Evacuation Path Guide toggled via [N] (enabled by default).
    /// Dynamically steers the responder with scrolling glowing chevrons toward the smartest priority:
    /// 1. Nearest Cover Table during an active Earthquake / Aftershock!
    /// 2. Nearest Emergency Supply during Mission 1 (Prepare)!
    /// 3. Nearest Evacuation Safe Zone whenever carrying or escorting rescued residents (or during Evacuation)!
    /// 4. Nearest Unrescued Community Resident or Active Fire Hazard!
    /// </summary>
    public class EvacuationPathGuide : MonoBehaviour
    {
        public static EvacuationPathGuide Instance { get; private set; }

        public bool isGuideEnabled = true;

        private Transform playerTransform;
        private LineRenderer pathLine;
        private Material pathMat;
        private Texture2D chevronTex;
        private GameObject targetRing;
        private Renderer targetRingRenderer;
        private float scrollOffset;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
            BuildPathVisuals();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (Input.GetKeyDown(KeyCode.N))
            {
                isGuideEnabled = !isGuideEnabled;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        isGuideEnabled ? "3D EVACUATION GUIDE [N]: ON" : "3D EVACUATION GUIDE [N]: OFF",
                        isGuideEnabled
                            ? "Follow the glowing animated ground chevrons to the nearest Safe Cover, Survivor, or Evacuation Center!"
                            : "3D ground path hidden — press [N] anytime to turn it back on.",
                        false
                    );
                }
            }

            if (pathLine == null || playerTransform == null) return;

            if (!isGuideEnabled)
            {
                pathLine.enabled = false;
                if (targetRing != null) targetRing.SetActive(false);
                return;
            }

            if (TryFindBestTarget(out Vector3 targetPos, out Color guideColor))
            {
                pathLine.enabled = true;
                UpdatePathGeometry(playerTransform.position, targetPos, guideColor);
            }
            else
            {
                pathLine.enabled = false;
                if (targetRing != null) targetRing.SetActive(false);
            }
        }

        private bool TryFindBestTarget(out Vector3 targetPos, out Color guideColor)
        {
            targetPos = Vector3.zero;
            guideColor = new Color(0.18f, 0.95f, 0.56f, 0.85f);
            Vector3 p = playerTransform.position;

            // Priority 1: Active Earthquake / Aftershock -> Guide to nearest Cover Table!
            bool quakeNow = EarthquakeSimulator.Instance != null &&
                            (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);
            if (quakeNow)
            {
                CoverTable[] tables = FindObjectsByType<CoverTable>(FindObjectsSortMode.None);
                float best = float.MaxValue;
                CoverTable nearest = null;
                for (int i = 0; i < tables.Length; i++)
                {
                    if (tables[i] == null) continue;
                    float d = Vector3.Distance(p, tables[i].transform.position);
                    if (d < best)
                    {
                        best = d;
                        nearest = tables[i];
                    }
                }
                if (nearest != null && best > 2.2f)
                {
                    targetPos = nearest.transform.position;
                    guideColor = new Color(0.15f, 0.92f, 1.0f, 0.92f);
                    return true;
                }
                return false;
            }

            // Priority 2: Mission 1 -> Nearest uncollected supply
            if (MissionManager.Instance != null && MissionManager.Instance.CurrentMission == MissionPhase.Mission1_Preparedness)
            {
                EmergencySupplyItem[] supplies = FindObjectsByType<EmergencySupplyItem>(FindObjectsSortMode.None);
                float best = float.MaxValue;
                Transform nearest = null;
                for (int i = 0; i < supplies.Length; i++)
                {
                    if (supplies[i] == null || !supplies[i].gameObject.activeInHierarchy || !supplies[i].CanInteract(playerTransform.gameObject)) continue;
                    float d = Vector3.Distance(p, supplies[i].transform.position);
                    if (d < best)
                    {
                        best = d;
                        nearest = supplies[i].transform;
                    }
                }
                if (nearest != null)
                {
                    targetPos = nearest.position;
                    guideColor = new Color(1.0f, 0.82f, 0.20f, 0.90f);
                    return true;
                }
            }

            // Priority 3: Escorting or Carrying someone -> Straight to Safe Zone!
            bool escorting = PlayerCarrySystem.Instance != null && PlayerCarrySystem.Instance.IsCarrying;
            if (!escorting)
            {
                RescueNPC[] npcs = FindObjectsByType<RescueNPC>(FindObjectsSortMode.None);
                for (int i = 0; i < npcs.Length; i++)
                {
                    if (npcs[i] != null && npcs[i].State == NPCState.Following)
                    {
                        escorting = true;
                        break;
                    }
                }
            }

            SafeZoneTrigger safeZone = FindFirstObjectByType<SafeZoneTrigger>();
            if (escorting && safeZone != null && !safeZone.IsPlayerInside)
            {
                targetPos = safeZone.transform.position;
                guideColor = new Color(0.18f, 0.98f, 0.52f, 0.92f);
                return true;
            }

            // Priority 4: Unrescued Residents
            RescueNPC[] allNpcs = FindObjectsByType<RescueNPC>(FindObjectsSortMode.None);
            float bestNpcDist = float.MaxValue;
            RescueNPC nearestNpc = null;
            for (int i = 0; i < allNpcs.Length; i++)
            {
                if (allNpcs[i] != null && allNpcs[i].State == NPCState.Waiting)
                {
                    float d = Vector3.Distance(p, allNpcs[i].transform.position);
                    if (d < bestNpcDist)
                    {
                        bestNpcDist = d;
                        nearestNpc = allNpcs[i];
                    }
                }
            }
            if (nearestNpc != null && MissionManager.Instance != null &&
                MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation)
            {
                targetPos = nearestNpc.transform.position;
                guideColor = new Color(1.0f, 0.72f, 0.16f, 0.90f);
                return true;
            }

            // Fallback: Evacuation Safe Zone
            if (safeZone != null && !safeZone.IsPlayerInside)
            {
                targetPos = safeZone.transform.position;
                guideColor = new Color(0.20f, 0.96f, 0.56f, 0.88f);
                return true;
            }

            return false;
        }

        private void UpdatePathGeometry(Vector3 start, Vector3 end, Color guideColor)
        {
            const int segments = 16;
            pathLine.positionCount = segments;

            float groundY = Mathf.Min(start.y, end.y) + 0.14f;
            Vector3 flatStart = new Vector3(start.x, start.y + 0.16f, start.z);
            Vector3 flatEnd = new Vector3(end.x, end.y + 0.16f, end.z);
            float dist = Vector3.Distance(flatStart, flatEnd);

            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                Vector3 pt = Vector3.Lerp(flatStart, flatEnd, t);
                // Smooth terrain-hugging raycast so guide floats cleanly above floor/roads/ramps
                if (Physics.Raycast(new Vector3(pt.x, pt.y + 3.5f, pt.z), Vector3.down, out RaycastHit hit, 8f, ~(1 << 30)))
                {
                    pt.y = hit.point.y + 0.14f;
                }
                else
                {
                    pt.y = Mathf.Lerp(start.y + 0.14f, groundY, t);
                }
                pathLine.SetPosition(i, pt);
            }

            scrollOffset -= Time.deltaTime * 2.4f;
            if (pathMat != null)
            {
                pathMat.color = guideColor;
                if (pathMat.HasProperty("_BaseColor")) pathMat.SetColor("_BaseColor", guideColor);
                Vector2 tiling = new Vector2(Mathf.Max(2f, dist * 0.55f), 1f);
                Vector2 offset = new Vector2(scrollOffset, 0f);
                pathMat.mainTextureScale = tiling;
                pathMat.mainTextureOffset = offset;
                if (pathMat.HasProperty("_BaseMap"))
                {
                    pathMat.SetTextureScale("_BaseMap", tiling);
                    pathMat.SetTextureOffset("_BaseMap", offset);
                }
            }

            if (targetRing != null)
            {
                targetRing.SetActive(dist > 2.4f);
                Vector3 lastPt = pathLine.GetPosition(segments - 1);
                targetRing.transform.position = lastPt + Vector3.up * 0.12f;
                float pulse = 1.1f + Mathf.Sin(Time.time * 5f) * 0.18f;
                targetRing.transform.localScale = new Vector3(pulse, 0.04f, pulse);
                if (targetRingRenderer != null)
                {
                    Color ringCol = new Color(guideColor.r, guideColor.g, guideColor.b, 0.65f);
                    targetRingRenderer.material.color = ringCol;
                    if (targetRingRenderer.material.HasProperty("_BaseColor"))
                        targetRingRenderer.material.SetColor("_BaseColor", ringCol);
                }
            }
        }

        private void BuildPathVisuals()
        {
            GameObject lineObj = new GameObject("Evacuation_3D_PathGuide");
            lineObj.transform.SetParent(transform, false);

            pathLine = lineObj.AddComponent<LineRenderer>();
            pathLine.useWorldSpace = true;
            pathLine.alignment = LineAlignment.TransformZ;
            lineObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            pathLine.startWidth = 0.52f;
            pathLine.endWidth = 0.52f;
            pathLine.textureMode = LineTextureMode.Tile;
            pathLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pathLine.receiveShadows = false;

            // Procedural bright glowing chevron arrow texture
            chevronTex = new Texture2D(64, 32, TextureFormat.RGBA32, false);
            chevronTex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 32; y++)
            {
                float ny = Mathf.Abs((y / 31f) * 2f - 1f); // 0 at center, 1 at edge
                for (int x = 0; x < 64; x++)
                {
                    float nx = x / 63f; // 0..1 forward along path
                    float chevronCenter = 0.62f - ny * 0.42f;
                    float distFromChevron = Mathf.Abs(nx - chevronCenter);
                    float a = Mathf.Clamp01(1f - (distFromChevron / 0.14f));
                    a *= Mathf.Clamp01(1f - Mathf.Pow(ny, 3f));
                    chevronTex.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.88f));
                }
            }
            chevronTex.Apply();

            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            pathMat = new Material(s);
            pathMat.mainTexture = chevronTex;
            if (pathMat.HasProperty("_BaseMap")) pathMat.SetTexture("_BaseMap", chevronTex);
            if (pathMat.HasProperty("_Surface")) pathMat.SetFloat("_Surface", 1f);
            if (pathMat.HasProperty("_Blend")) pathMat.SetFloat("_Blend", 0f);
            if (pathMat.HasProperty("_SrcBlend")) pathMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (pathMat.HasProperty("_DstBlend")) pathMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (pathMat.HasProperty("_ZWrite")) pathMat.SetFloat("_ZWrite", 0f);
            pathMat.SetOverrideTag("RenderType", "Transparent");
            pathMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            pathMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            pathLine.sharedMaterial = pathMat;

            // Pulsing destination disc ring
            targetRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            targetRing.name = "EvacPath_TargetRing";
            Collider col = targetRing.GetComponent<Collider>();
            if (col != null) Destroy(col);
            targetRing.transform.SetParent(transform, false);
            targetRingRenderer = targetRing.GetComponent<Renderer>();
            if (targetRingRenderer != null)
            {
                Material ringMat = new Material(s);
                if (ringMat.HasProperty("_Surface")) ringMat.SetFloat("_Surface", 1f);
                if (ringMat.HasProperty("_SrcBlend")) ringMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (ringMat.HasProperty("_DstBlend")) ringMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (ringMat.HasProperty("_ZWrite")) ringMat.SetFloat("_ZWrite", 0f);
                ringMat.SetOverrideTag("RenderType", "Transparent");
                ringMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                ringMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                targetRingRenderer.sharedMaterial = ringMat;
                targetRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            targetRing.SetActive(false);
        }
    }
}
