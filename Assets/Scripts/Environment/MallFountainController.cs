using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Creates a sleek, shimmering translucent URP 3D water jet arc for indoor Mall Atrium fountains.
    /// Automatically pauses cleanly if the mall suffers a power outage during the earthquake!
    /// </summary>
    public class MallFountainController : MonoBehaviour
    {
        private ParticleSystem waterJets;

        private void Start()
        {
            BuildWaterJets();
        }

        private void Update()
        {
            if (waterJets == null) return;
            bool powerOut = EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsPowerOutageActive;
            if (powerOut && waterJets.isPlaying)
            {
                waterJets.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            else if (!powerOut && !waterJets.isPlaying)
            {
                waterJets.Play();
            }
        }

        private void BuildWaterJets()
        {
            GameObject jetObj = new GameObject("Fountain_WaterJets");
            jetObj.transform.SetParent(transform, false);
            jetObj.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            jetObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            waterJets = jetObj.AddComponent<ParticleSystem>();
            waterJets.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = waterJets.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.82f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new Color(0.75f, 0.94f, 1f, 0.62f);
            main.gravityModifier = 0.95f;
            main.maxParticles = 120;

            var em = waterJets.emission;
            em.rateOverTime = 55f;

            var shape = waterJets.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 20f;
            shape.radius = 0.12f;

            var rend = jetObj.GetComponent<ParticleSystemRenderer>();
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            if (s != null)
            {
                Texture2D drop = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        float dx = (x / 31f) * 2f - 1f;
                        float dy = (y / 31f) * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        drop.SetPixel(x, y, new Color(0.85f, 0.96f, 1f, a * a));
                    }
                }
                drop.Apply();

                Material m = new Material(s);
                Color wc = new Color(0.76f, 0.94f, 1f, 0.62f);
                m.color = wc;
                m.mainTexture = drop;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", wc);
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
                rend.sharedMaterial = m;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            waterJets.Play();
        }
    }
}
