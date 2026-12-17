using System.Collections;
using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Live Dynamic Weather & Time-of-Day Controller!
    /// Press [T] anytime in-game (or pick on Main Menu) to switch between Sunny Day,
    /// Golden Sunset, Night Emergency (dramatic [F] Flashlight gameplay!), and Typhoon Night Storm
    /// with 3D falling rain particles following the player, lightning sky flashes & thunder!
    /// </summary>
    public class DynamicWeatherController : MonoBehaviour
    {
        public static DynamicWeatherController Instance { get; private set; }

        private Light mainSunLight;
        private Transform playerTransform;
        private ParticleSystem rainParticles;
        private float baseSunIntensity = 1.35f;
        private Color baseSunColor = new Color(1f, 0.96f, 0.88f);
        private float nextLightningTimer = 8f;
        private bool lightningFlashing;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    mainSunLight = lights[i];
                    break;
                }
            }

            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;

            CreateRainSystem();
            ApplyWeatherMode(false);
        }

        private void CreateRainSystem()
        {
            GameObject rainObj = new GameObject("Dynamic_Storm_Rain");
            rainObj.transform.SetParent(transform, false);
            rainParticles = rainObj.AddComponent<ParticleSystem>();
            rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = rainParticles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.25f, 1.55f);
            main.startSpeed = 0f; // VelocityOverLifetime drives crisp slanted downward rainfall!
            main.startSize = new ParticleSystem.MinMaxCurve(0.032f, 0.058f);
            main.startColor = new Color(0.76f, 0.88f, 1.0f, 0.46f);
            main.maxParticles = 2400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = rainParticles.emission;
            emission.rateOverTime = 850f;

            // Wide horizontal sky canopy overhead (44m x 44m) — never a vertical wall!
            var shape = rainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 1.5f, 44f);
            shape.rotation = Vector3.zero;

            // Realistic slanted storm rain falling swiftly downward with subtle wind drift
            var vel = rainParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(1.8f, 3.0f);
            vel.y = new ParticleSystem.MinMaxCurve(-25f, -21f);
            vel.z = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);

            // Real 3D World Collision so rain STOPS on building roofs & ceilings (never rains indoors!)
            var col = rainParticles.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.bounce = 0f;
            col.dampen = 1f;
            col.lifetimeLoss = 1.0f; // Raindrop disappears cleanly on roof/ground impact
            col.collidesWith = ~(1 << 30);
            col.quality = ParticleSystemCollisionQuality.Medium;

            var renderer = rainObj.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.042f;
            renderer.lengthScale = 2.6f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = CreateTransparentRainMaterial();

            rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private Material CreateTransparentRainMaterial()
        {
            // Generate a sleek soft-edged raindrop streak texture (alpha fades smoothly to 0 at all edges)
            Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 32; y++)
            {
                float ny = (y / 31f) * 2f - 1f; // -1..1 vertically
                float yFade = Mathf.Clamp01(1f - ny * ny);
                for (int x = 0; x < 32; x++)
                {
                    float nx = (x / 31f) * 2f - 1f; // -1..1 horizontally
                    float xFade = Mathf.Clamp01(1f - nx * nx);
                    float a = Mathf.Pow(xFade * yFade, 1.6f);
                    tex.SetPixel(x, y, new Color(0.86f, 0.94f, 1f, a));
                }
            }
            tex.Apply();

            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            Material m = new Material(s);
            m.name = "Runtime_StormRain_Mat";

            Color col = new Color(0.78f, 0.88f, 1f, 0.50f);
            m.color = col;
            m.mainTexture = tex;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // Transparent!
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);     // Alpha blend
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

        private void UpdateRainPosition()
        {
            if (rainParticles == null) return;
            Vector3 anchor = Vector3.zero;
            if (playerTransform != null)
            {
                anchor = playerTransform.position;
            }
            else if (Camera.main != null)
            {
                anchor = Camera.main.transform.position;
            }
            rainParticles.transform.position = new Vector3(anchor.x, anchor.y + 22f, anchor.z);
        }

        private void Update()
        {
            // Keep storm rain volume centered above the player even during opening flyover
            if (rainParticles != null && WeatherTimeManager.IsStorm)
            {
                UpdateRainPosition();
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (Input.GetKeyDown(KeyCode.T))
            {
                WeatherTimeManager.CycleMode();
                ApplyWeatherMode(true);
            }

            if (rainParticles != null && WeatherTimeManager.IsStorm)
            {
                nextLightningTimer -= Time.deltaTime;
                if (nextLightningTimer <= 0f && !lightningFlashing)
                {
                    nextLightningTimer = Random.Range(9f, 19f);
                    StartCoroutine(LightningFlashRoutine());
                }
            }
        }

        public void ApplyWeatherMode(bool showToast)
        {
            WeatherTimeMode mode = WeatherTimeManager.CurrentMode;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            Camera[] cams = FindObjectsByType<Camera>(FindObjectsSortMode.None);

            switch (mode)
            {
                case WeatherTimeMode.GoldenSunset:
                    baseSunIntensity = 1.05f;
                    baseSunColor = new Color(1.0f, 0.64f, 0.32f);
                    if (mainSunLight != null)
                    {
                        mainSunLight.transform.rotation = Quaternion.Euler(18f, -55f, 0f);
                        mainSunLight.intensity = baseSunIntensity;
                        mainSunLight.color = baseSunColor;
                    }
                    RenderSettings.ambientSkyColor = new Color(0.76f, 0.50f, 0.36f);
                    RenderSettings.ambientEquatorColor = new Color(0.56f, 0.42f, 0.34f);
                    RenderSettings.ambientGroundColor = new Color(0.28f, 0.24f, 0.22f);
                    RenderSettings.fogColor = new Color(0.86f, 0.58f, 0.38f);
                    RenderSettings.fogDensity = 0.0042f;
                    SetCameraSkyTint(cams, new Color(0.88f, 0.56f, 0.34f), false);
                    break;

                case WeatherTimeMode.NightEmergency:
                    baseSunIntensity = 0.24f;
                    baseSunColor = new Color(0.45f, 0.60f, 0.92f);
                    if (mainSunLight != null)
                    {
                        mainSunLight.transform.rotation = Quaternion.Euler(38f, 140f, 0f);
                        mainSunLight.intensity = baseSunIntensity;
                        mainSunLight.color = baseSunColor;
                    }
                    RenderSettings.ambientSkyColor = new Color(0.10f, 0.14f, 0.26f);
                    RenderSettings.ambientEquatorColor = new Color(0.08f, 0.11f, 0.20f);
                    RenderSettings.ambientGroundColor = new Color(0.05f, 0.06f, 0.10f);
                    RenderSettings.fogColor = new Color(0.05f, 0.08f, 0.15f);
                    RenderSettings.fogDensity = 0.0068f;
                    SetCameraSkyTint(cams, new Color(0.04f, 0.07f, 0.14f), true);
                    break;

                case WeatherTimeMode.TyphoonStorm:
                    baseSunIntensity = 0.18f;
                    baseSunColor = new Color(0.52f, 0.62f, 0.78f);
                    if (mainSunLight != null)
                    {
                        mainSunLight.transform.rotation = Quaternion.Euler(42f, 120f, 0f);
                        mainSunLight.intensity = baseSunIntensity;
                        mainSunLight.color = baseSunColor;
                    }
                    RenderSettings.ambientSkyColor = new Color(0.12f, 0.16f, 0.22f);
                    RenderSettings.ambientEquatorColor = new Color(0.10f, 0.13f, 0.18f);
                    RenderSettings.ambientGroundColor = new Color(0.06f, 0.07f, 0.10f);
                    RenderSettings.fogColor = new Color(0.08f, 0.11f, 0.16f);
                    RenderSettings.fogDensity = 0.0095f;
                    SetCameraSkyTint(cams, new Color(0.06f, 0.09f, 0.14f), true);
                    break;

                default: // Sunny Day
                    baseSunIntensity = 1.38f;
                    baseSunColor = new Color(1f, 0.96f, 0.88f);
                    if (mainSunLight != null)
                    {
                        mainSunLight.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
                        mainSunLight.intensity = baseSunIntensity;
                        mainSunLight.color = baseSunColor;
                    }
                    RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.95f);
                    RenderSettings.ambientEquatorColor = new Color(0.52f, 0.56f, 0.58f);
                    RenderSettings.ambientGroundColor = new Color(0.30f, 0.34f, 0.26f);
                    RenderSettings.fogColor = new Color(0.76f, 0.85f, 0.94f);
                    RenderSettings.fogDensity = 0.0022f;
                    SetCameraSkyTint(cams, new Color(0.52f, 0.74f, 0.94f), false);
                    break;
            }

            bool isStorm = mode == WeatherTimeMode.TyphoonStorm;
            if (rainParticles != null)
            {
                if (isStorm)
                {
                    UpdateRainPosition();
                    rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    rainParticles.Simulate(0.75f, true, true);
                    rainParticles.Play();
                }
                else
                {
                    rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetStormRainLoop(isStorm);
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.UpdateWeatherBadge(WeatherTimeManager.ShortHUDLabel);
                if (showToast)
                {
                    string msg = isStorm
                        ? "TYPHOON STORM ACTIVE! Heavy rain, gusting winds & lightning — press [F] for your Flashlight and watch for downed live wires in wet streets!"
                        : mode == WeatherTimeMode.NightEmergency
                            ? "NIGHT EMERGENCY MODE! Press [F] to light dark corridors and follow glowing evacuation beacons!"
                            : $"Weather & Time changed to {WeatherTimeManager.DisplayName}! Press [T] anytime to cycle.";
                    HUDManager.Instance.ShowSafetyTip($"WEATHER ADVISORY: {WeatherTimeManager.DisplayName}", msg, isStorm);
                }
            }
        }

        private void SetCameraSkyTint(Camera[] cams, Color bgColor, bool useSolidNightSky)
        {
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] == null || cams[i].name.Contains("Minimap")) continue;
                cams[i].clearFlags = useSolidNightSky ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
                cams[i].backgroundColor = bgColor;
            }
        }

        private IEnumerator LightningFlashRoutine()
        {
            lightningFlashing = true;
            if (mainSunLight != null)
            {
                mainSunLight.color = new Color(0.84f, 0.92f, 1f);
                mainSunLight.intensity = 2.6f;
                yield return new WaitForSeconds(0.08f);
                mainSunLight.intensity = baseSunIntensity;
                yield return new WaitForSeconds(0.06f);
                mainSunLight.intensity = 2.1f;
                yield return new WaitForSeconds(0.10f);
                mainSunLight.intensity = baseSunIntensity;
                mainSunLight.color = baseSunColor;
            }

            yield return new WaitForSeconds(Random.Range(0.35f, 0.95f));
            if (AudioManager.Instance != null) AudioManager.Instance.PlayThunderClap();
            lightningFlashing = false;
        }
    }
}
