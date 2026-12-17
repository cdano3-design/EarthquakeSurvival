using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Additional Interactive Rescue Tools for the Hero DRRM Player:
    /// - [3] CO2 Fire Extinguisher: sprays a 3D white foam jet to extinguish nearby PostQuakeFireHazards!
    /// - [4] Rescue Crowbar: pries open nearby JammedDebrisDoors or helps clear RubbleTrappedNPC blocks!
    /// - [R] NDRRMC / PHIVOLCS Walkie-Talkie Dispatch: live tactical sitrep of remaining rescues, fires, weather & safe spots!
    /// </summary>
    public class EmergencyRadioSystem : MonoBehaviour
    {
        public static EmergencyRadioSystem Instance { get; private set; }

        private Transform camTransform;
        private ParticleSystem foamSprayParticles;
        private float lastExtinguishTime = -5f;
        private float lastCrowbarTime = -5f;
        private float lastRadioTime = -5f;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            Camera c = GetComponentInChildren<Camera>();
            if (c != null) camTransform = c.transform;
            CreateFoamSprayParticles();
        }

        private void CreateFoamSprayParticles()
        {
            if (camTransform == null) return;
            GameObject obj = new GameObject("CO2_Extinguisher_Foam");
            obj.SetActive(false);
            obj.transform.SetParent(camTransform, false);
            obj.transform.localPosition = new Vector3(0.24f, -0.22f, 0.45f);
            obj.transform.localRotation = Quaternion.identity;

            foamSprayParticles = obj.AddComponent<ParticleSystem>();
            var main = foamSprayParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.85f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7.5f, 11.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.48f);
            main.startColor = new Color(0.95f, 0.98f, 1f, 0.82f);

            var emission = foamSprayParticles.emission;
            emission.rateOverTime = 75f;

            var shape = foamSprayParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.08f;

            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            if (s != null)
            {
                Texture2D puff = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        float dx = (x / 31f) * 2f - 1f;
                        float dy = (y / 31f) * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        puff.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                }
                puff.Apply();

                Material m = new Material(s);
                Color fc = new Color(0.95f, 0.98f, 1f, 0.72f);
                m.color = fc;
                m.mainTexture = puff;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", fc);
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", puff);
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
                renderer.sharedMaterial = m;
            }
            obj.SetActive(true);
            foamSprayParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            {
                UseFireExtinguisher();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
            {
                UseRescueCrowbar();
            }
            else if (Input.GetKeyDown(KeyCode.R))
            {
                TriggerWalkieTalkieDispatch();
            }
        }

        public void PlayExtinguisherFoamBurst()
        {
            if (foamSprayParticles != null)
            {
                foamSprayParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                foamSprayParticles.Play();
            }
        }

        public void TriggerExtinguisherFromUI() => UseFireExtinguisher();
        public void TriggerCrowbarFromUI() => UseRescueCrowbar();

        private void UseFireExtinguisher()
        {
            if (Time.time - lastExtinguishTime < 1.1f) return;
            lastExtinguishTime = Time.time;

            if (FirstPersonToolViewmodel.Instance != null && !FirstPersonToolViewmodel.Instance.ConsumeExtinguisherSpray())
            {
                return;
            }

            PlayExtinguisherFoamBurst();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayExtinguisherSpray();

            PostQuakeFireHazard[] fires = FindObjectsByType<PostQuakeFireHazard>(FindObjectsSortMode.None);
            PostQuakeFireHazard closest = null;
            float bestDist = 7.5f;

            for (int i = 0; i < fires.Length; i++)
            {
                if (fires[i] != null && fires[i].IsActiveFire)
                {
                    float d = Vector3.Distance(transform.position, fires[i].transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        closest = fires[i];
                    }
                }
            }

            if (closest != null)
            {
                closest.ExtinguishFire();
            }
            else if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "FIRE EXTINGUISHER READY [3]",
                    "No active flames within range! Approach any burning post-quake fire and press [3] to extinguish it (+200 pts).",
                    false
                );
            }
        }

        private void UseRescueCrowbar()
        {
            if (Time.time - lastCrowbarTime < 0.9f) return;
            lastCrowbarTime = Time.time;

            if (FirstPersonToolViewmodel.Instance != null)
            {
                FirstPersonToolViewmodel.Instance.TriggerToolAction(HeldToolType.Crowbar, 0.55f, 2.2f);
            }
            if (PlayerVitalsAndTriageSystem.Instance != null)
            {
                PlayerVitalsAndTriageSystem.Instance.ShowRadialProgress("PRYING WITH RESCUE CROWBAR...", 0.55f);
            }

            // 1. Check nearby Jammed Doors first
            JammedDebrisDoor[] doors = FindObjectsByType<JammedDebrisDoor>(FindObjectsSortMode.None);
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] != null && !doors[i].IsPriedOpen &&
                    Vector3.Distance(transform.position, doors[i].transform.position) < 4.5f)
                {
                    doors[i].PryOpen();
                    return;
                }
            }

            // 2. Or assist clearing nearby RubbleTrappedNPC debris!
            RubbleTrappedNPC[] rubbles = FindObjectsByType<RubbleTrappedNPC>(FindObjectsSortMode.None);
            for (int i = 0; i < rubbles.Length; i++)
            {
                if (rubbles[i] != null && !rubbles[i].IsFreed &&
                    Vector3.Distance(transform.position, rubbles[i].transform.position) < 4.5f)
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayCrowbarPry();
                    rubbles[i].Interact(gameObject);
                    return;
                }
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlayCrowbarPry();
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "RESCUE CROWBAR READY [4]",
                    "Walk up to any warped Jammed Supply Gate or fallen Rubble pile and press [4] to pry it open!",
                    false
                );
            }
        }

        private void TriggerWalkieTalkieDispatch()
        {
            if (Time.time - lastRadioTime < 2.2f) return;
            lastRadioTime = Time.time;

            if (FirstPersonToolViewmodel.Instance != null)
            {
                FirstPersonToolViewmodel.Instance.TriggerToolAction(HeldToolType.WalkieTalkie, 0.75f, 2.4f);
            }
            if (AudioManager.Instance != null) AudioManager.Instance.PlayRadioBeep();

            int activeFires = 0;
            foreach (var f in FindObjectsByType<PostQuakeFireHazard>(FindObjectsSortMode.None))
                if (f != null && f.IsActiveFire) activeFires++;

            int jammedDoors = 0;
            foreach (var d in FindObjectsByType<JammedDebrisDoor>(FindObjectsSortMode.None))
                if (d != null && !d.IsPriedOpen) jammedDoors++;

            int trappedRubble = 0;
            foreach (var r in FindObjectsByType<RubbleTrappedNPC>(FindObjectsSortMode.None))
                if (r != null && !r.IsFreed) trappedRubble++;

            int remNPCs = MissionManager.Instance != null ? MissionManager.Instance.RemainingNPCCount : 0;
            string weather = WeatherTimeManager.DisplayName;

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "NDRRMC RADIO DISPATCH [R] — LIVE SITREP",
                    $"Copy, Responder! Weather: {weather} | Residents Left: {remNPCs} | Active Fires [3]: {activeFires} | Jammed Gates [4]: {jammedDoors} | Rubble Survivors: {trappedRubble}. Stay alert for unpredictable aftershocks!",
                    false
                );
            }
        }
    }
}
