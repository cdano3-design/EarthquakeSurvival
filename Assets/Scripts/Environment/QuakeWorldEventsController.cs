using System.Collections.Generic;
using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Dynamic Post-Quake World Realism Controller:
    /// 1. Spawns jagged 3D Ground Fissure Cracks outdoors when the earthquake hits!
    /// 2. Spawns 2 Burst Water Main Pipes spraying shimmering translucent URP 3D water geyser arcs!
    /// 3. Flickers nearby point/spot lights during earthquake power instability!
    /// 4. Dispatches an arriving 3D BFP Fire Truck & Rescue Ambulance convoy with flashing red/blue
    ///    lightbars that drives in and parks beside the Evacuation Safe Zone!
    /// </summary>
    public class QuakeWorldEventsController : MonoBehaviour
    {
        public static QuakeWorldEventsController Instance { get; private set; }

        private bool quakeDamageSpawned;
        private bool convoyDispatched;
        private readonly List<Light> flickerLights = new List<Light>();
        private readonly List<float> flickerBaseIntensities = new List<float>();

        private Transform fireTruckTransform;
        private Transform ambulanceTransform;
        private Vector3 fireTruckTargetPos;
        private Vector3 ambulanceTargetPos;
        private float convoyProgress;
        private readonly List<Transform> rotatingLightbars = new List<Transform>();

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            Light[] allLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < allLights.Length; i++)
            {
                if (allLights[i] != null && allLights[i].type == LightType.Point)
                {
                    flickerLights.Add(allLights[i]);
                    flickerBaseIntensities.Add(allLights[i].intensity);
                }
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            bool quakeNow = EarthquakeSimulator.Instance != null &&
                            (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);

            // Spawn ground cracks & burst water mains once shaking starts
            if (!quakeDamageSpawned && quakeNow)
            {
                quakeDamageSpawned = true;
                SpawnPostQuakeWorldDamage();
            }

            // Flicker point lights realistically during active shaking
            if (quakeNow && flickerLights.Count > 0)
            {
                for (int i = 0; i < flickerLights.Count; i++)
                {
                    if (flickerLights[i] == null) continue;
                    float noise = Mathf.PerlinNoise(Time.time * 16f + i * 3.1f, i * 1.7f);
                    flickerLights[i].intensity = noise > 0.36f ? flickerBaseIntensities[i] * (0.45f + noise * 0.7f) : 0.05f;
                }
            }

            // Dispatch Emergency Convoy once Evacuation Phase begins or a resident is rescued!
            if (!convoyDispatched && MissionManager.Instance != null &&
                MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation)
            {
                convoyDispatched = true;
                SpawnEmergencyConvoy();
            }

            // Smoothly drive convoy vehicles to their parking spots & spin lightbars!
            if (convoyDispatched && convoyProgress < 1f)
            {
                convoyProgress = Mathf.MoveTowards(convoyProgress, 1f, Time.deltaTime * 0.14f);
                float smooth = 1f - Mathf.Pow(1f - convoyProgress, 3f);
                if (fireTruckTransform != null)
                {
                    Vector3 start = fireTruckTargetPos - fireTruckTransform.forward * 28f;
                    fireTruckTransform.position = Vector3.Lerp(start, fireTruckTargetPos, smooth);
                }
                if (ambulanceTransform != null)
                {
                    Vector3 start = ambulanceTargetPos - ambulanceTransform.forward * 26f;
                    ambulanceTransform.position = Vector3.Lerp(start, ambulanceTargetPos, smooth);
                }
            }

            for (int i = 0; i < rotatingLightbars.Count; i++)
            {
                if (rotatingLightbars[i] != null)
                {
                    rotatingLightbars[i].Rotate(0f, 320f * Time.deltaTime, 0f, Space.Self);
                }
            }
        }

        private void SpawnPostQuakeWorldDamage()
        {
            SafeZoneTrigger safeZone = FindFirstObjectByType<SafeZoneTrigger>();
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            Vector3 center = safeZone != null
                ? Vector3.Lerp(pc != null ? pc.transform.position : Vector3.zero, safeZone.transform.position, 0.5f)
                : (pc != null ? pc.transform.position + new Vector3(12f, 0f, 10f) : Vector3.zero);

            Material crackMat = MakeURPMaterial(new Color(0.08f, 0.08f, 0.09f), 0f, 0.1f);
            Material pipeMat = MakeURPMaterial(new Color(0.32f, 0.42f, 0.50f), 0.7f, 0.55f);

            // 1. Spawn 5 realistic jagged ground fracture cracks along outdoor paths
            Vector3[] crackOffsets =
            {
                new Vector3(-7f, 0f, -5f),
                new Vector3(4f, 0f, -9f),
                new Vector3(-11f, 0f, 6f),
                new Vector3(8f, 0f, 4f),
                new Vector3(0f, 0f, 11f)
            };

            for (int i = 0; i < crackOffsets.Length; i++)
            {
                Vector3 pos = FindGroundPoint(center + crackOffsets[i]);
                BuildGroundCrack(pos, i * 47f + 15f, crackMat);
            }

            // 2. Spawn 2 Burst Water Main Pipes spraying shimmering translucent water arcs!
            Material waterMat = CreateTransparentWaterMaterial();
            Vector3 pipePos1 = FindGroundPoint(center + new Vector3(-9f, 0f, 2f));
            Vector3 pipePos2 = FindGroundPoint(center + new Vector3(10f, 0f, -4f));
            BuildBurstWaterPipe(pipePos1, pipeMat, waterMat, "Burst_Water_Pipe_A");
            BuildBurstWaterPipe(pipePos2, pipeMat, waterMat, "Burst_Water_Pipe_B");
        }

        private void BuildGroundCrack(Vector3 worldPos, float yaw, Material mat)
        {
            GameObject crackRoot = new GameObject("PostQuake_GroundCrack");
            crackRoot.transform.SetParent(transform, false);
            crackRoot.transform.position = worldPos + Vector3.up * 0.025f;
            crackRoot.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Main jagged fissure + 2 side branches
            MakeDecorativeBox(crackRoot.transform, new Vector3(0f, 0f, 0f), new Vector3(0f, 6f, 0f), new Vector3(0.24f, 0.02f, 3.8f), mat);
            MakeDecorativeBox(crackRoot.transform, new Vector3(0.45f, 0f, 0.9f), new Vector3(0f, 34f, 0f), new Vector3(0.15f, 0.02f, 1.9f), mat);
            MakeDecorativeBox(crackRoot.transform, new Vector3(-0.42f, 0f, -0.7f), new Vector3(0f, -28f, 0f), new Vector3(0.14f, 0.02f, 1.6f), mat);
        }

        private void BuildBurstWaterPipe(Vector3 worldPos, Material pipeMat, Material waterMat, string name)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.position = worldPos;

            // Broken pipe collar sticking out of cracked pavement
            GameObject pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Collider col = pipe.GetComponent<Collider>();
            if (col != null) Destroy(col);
            pipe.transform.SetParent(root.transform, false);
            pipe.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            pipe.transform.localRotation = Quaternion.Euler(14f, 0f, -12f);
            pipe.transform.localScale = new Vector3(0.28f, 0.26f, 0.28f);
            pipe.GetComponent<Renderer>().sharedMaterial = pipeMat;

            // Translucent URP Water Geyser Particle System
            GameObject sprayObj = new GameObject("WaterGeyser_Spray");
            sprayObj.transform.SetParent(root.transform, false);
            sprayObj.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            sprayObj.transform.localRotation = Quaternion.Euler(-82f, 0f, 0f);

            ParticleSystem ps = sprayObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.25f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 8.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.startColor = new Color(0.76f, 0.92f, 1f, 0.58f);
            main.gravityModifier = 1.45f;
            main.maxParticles = 220;

            var emission = ps.emission;
            emission.rateOverTime = 85f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.09f;

            var renderer = sprayObj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = waterMat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ps.Play();
        }

        private void SpawnEmergencyConvoy()
        {
            SafeZoneTrigger safeZone = FindFirstObjectByType<SafeZoneTrigger>();
            if (safeZone == null) return;

            Vector3 zonePos = safeZone.transform.position;
            fireTruckTargetPos = FindGroundPoint(zonePos + new Vector3(-13.5f, 0f, -7.5f));
            ambulanceTargetPos = FindGroundPoint(zonePos + new Vector3(13.5f, 0f, -7.5f));

            Material redMat = MakeURPMaterial(new Color(0.84f, 0.12f, 0.12f), 0.35f, 0.72f);
            Material whiteMat = MakeURPMaterial(new Color(0.95f, 0.96f, 0.98f), 0.15f, 0.65f);
            Material darkMat = MakeURPMaterial(new Color(0.12f, 0.13f, 0.15f), 0.25f, 0.35f);
            Material glassMat = MakeURPMaterial(new Color(0.16f, 0.28f, 0.42f), 0.4f, 0.90f);
            Material chromeMat = MakeURPMaterial(new Color(0.78f, 0.82f, 0.86f), 0.85f, 0.85f);
            Material blueGlow = MakeURPMaterial(new Color(0.18f, 0.55f, 1f), 0f, 0.9f, true);
            Material redGlow = MakeURPMaterial(new Color(1f, 0.16f, 0.16f), 0f, 0.9f, true);

            // BFP Fire Truck
            fireTruckTransform = BuildRescueVehicle("Convoy_BFP_FireTruck", fireTruckTargetPos, 28f,
                redMat, chromeMat, darkMat, glassMat, redGlow, blueGlow, true);

            // Red Cross Rescue Ambulance
            ambulanceTransform = BuildRescueVehicle("Convoy_Rescue_Ambulance", ambulanceTargetPos, -24f,
                whiteMat, redMat, darkMat, glassMat, redGlow, blueGlow, false);

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "BFP FIRE TRUCK & AMBULANCE ARRIVING!",
                    "Emergency responders have deployed to the Evacuation Center perimeter! Escort remaining residents to safety!",
                    false
                );
            }
        }

        private Transform BuildRescueVehicle(string name, Vector3 targetPos, float yaw,
            Material bodyMat, Material stripeMat, Material wheelMat, Material glassMat, Material redGlow, Material blueGlow, bool isFireTruck)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            root.transform.position = targetPos - root.transform.forward * 28f;

            float length = isFireTruck ? 6.8f : 5.4f;
            float height = isFireTruck ? 2.6f : 2.3f;

            // Main chassis & rear box
            MakeDecorativeBox(root.transform, new Vector3(0f, height * 0.5f + 0.35f, -0.5f), Vector3.zero, new Vector3(2.35f, height, length * 0.68f), bodyMat);
            // Cab
            MakeDecorativeBox(root.transform, new Vector3(0f, 1.35f, length * 0.34f), Vector3.zero, new Vector3(2.25f, 1.9f, 2.0f), bodyMat);
            // Windshield
            MakeDecorativeBox(root.transform, new Vector3(0f, 1.65f, length * 0.44f), Vector3.zero, new Vector3(2.05f, 0.85f, 0.12f), glassMat);
            // High-vis side stripe
            MakeDecorativeBox(root.transform, new Vector3(0f, 1.25f, -0.45f), Vector3.zero, new Vector3(2.40f, 0.28f, length * 0.66f), stripeMat);

            if (isFireTruck)
            {
                // Roof rescue ladder
                MakeDecorativeBox(root.transform, new Vector3(0f, height + 0.52f, -0.6f), Vector3.zero, new Vector3(0.85f, 0.22f, length * 0.72f), stripeMat);
            }

            // 4 Wheels
            float[] wx = { -1.12f, 1.12f };
            float[] wz = { -length * 0.30f, length * 0.26f };
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iz = 0; iz < 2; iz++)
                {
                    GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Collider col = w.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    w.transform.SetParent(root.transform, false);
                    w.transform.localPosition = new Vector3(wx[ix], 0.45f, wz[iz]);
                    w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    w.transform.localScale = new Vector3(0.88f, 0.22f, 0.88f);
                    w.GetComponent<Renderer>().sharedMaterial = wheelMat;
                }
            }

            // Rotating Emergency Roof Lightbar!
            GameObject barPivot = new GameObject("Lightbar_Spin");
            barPivot.transform.SetParent(root.transform, false);
            barPivot.transform.localPosition = new Vector3(0f, 2.42f, length * 0.32f);
            MakeDecorativeBox(barPivot.transform, new Vector3(-0.42f, 0f, 0f), Vector3.zero, new Vector3(0.42f, 0.20f, 0.24f), redGlow);
            MakeDecorativeBox(barPivot.transform, new Vector3(0.42f, 0f, 0f), Vector3.zero, new Vector3(0.42f, 0.20f, 0.24f), blueGlow);
            rotatingLightbars.Add(barPivot.transform);

            return root.transform;
        }

        private Vector3 FindGroundPoint(Vector3 approx)
        {
            if (Physics.Raycast(new Vector3(approx.x, approx.y + 12f, approx.z), Vector3.down, out RaycastHit hit, 25f, ~(1 << 30)))
            {
                return hit.point;
            }
            return new Vector3(approx.x, 0f, approx.z);
        }

        private void MakeDecorativeBox(Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 scale, Material mat)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Collider col = g.GetComponent<Collider>();
            if (col != null) Destroy(col);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localEulerAngles = localEuler;
            g.transform.localScale = scale;
            Renderer r = g.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        private Material MakeURPMaterial(Color col, float metallic, float smoothness, bool unlit = false)
        {
            Shader s = unlit
                ? Shader.Find("Universal Render Pipeline/Unlit")
                : Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            Material m = new Material(s);
            m.color = col;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (!unlit)
            {
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            }
            return m;
        }

        private Material CreateTransparentWaterMaterial()
        {
            Texture2D drop = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x / 31f) * 2f - 1f;
                    float dy = (y / 31f) * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    drop.SetPixel(x, y, new Color(0.86f, 0.96f, 1f, a * a));
                }
            }
            drop.Apply();

            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            Material m = new Material(s);
            Color c = new Color(0.75f, 0.92f, 1f, 0.60f);
            m.color = c;
            m.mainTexture = drop;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", drop);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }
    }
}
