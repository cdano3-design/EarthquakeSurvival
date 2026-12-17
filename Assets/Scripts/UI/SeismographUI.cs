using UnityEngine;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Live animated Richter Scale Seismograph instrument on the HUD.
    /// Displays 16 scrolling seismic waveform bars and live climbing Magnitude (M 0.0 -> 7.6)
    /// whenever an earthquake or aftershock is active.
    /// </summary>
    public class SeismographUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public Text magnitudeText;
        public Text statusLabelText;
        public RectTransform[] waveBars;
        public Image[] waveBarImages;
        public float maxBarHeight = 56f;

        private float[] samples;
        private float sampleTimer;

        private void Awake()
        {
            int count = waveBars != null ? waveBars.Length : 16;
            samples = new float[Mathf.Max(1, count)];
        }

        private void Start()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void Update()
        {
            if (EarthquakeSimulator.Instance == null || panelRoot == null) return;

            bool active = EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive;
            panelRoot.SetActive(active);
            if (!active) return;

            float intensity = EarthquakeSimulator.Instance.CurrentIntensity;
            bool isAftershock = EarthquakeSimulator.Instance.IsAftershockActive;
            float peakMag = EarthquakeSimulator.Instance.CurrentPeakMagnitude;
            float mag = Mathf.Clamp(intensity * peakMag, 0.4f, peakMag);

            if (magnitudeText != null)
            {
                magnitudeText.text = $"M {mag:0.0}";
                magnitudeText.color = mag >= 6.2f
                    ? new Color(1f, 0.28f, 0.24f)
                    : new Color(1f, 0.78f, 0.22f);
            }

            if (statusLabelText != null)
            {
                statusLabelText.text = isAftershock
                    ? (EarthquakeSimulator.Instance.IsStrongAftershock ? "STRONG AFTERSHOCK!" : "SUDDEN AFTERSHOCK")
                    : (mag >= 6.8f ? "SEISMOGRAPH — MAJOR QUAKE!" : "SEISMOGRAPH — STRONG SHAKING");
            }

            sampleTimer += Time.unscaledDeltaTime;
            if (sampleTimer >= 0.055f)
            {
                sampleTimer = 0f;
                for (int i = 0; i < samples.Length - 1; i++)
                {
                    samples[i] = samples[i + 1];
                }
                float spike = Mathf.Clamp01(intensity * Random.Range(0.45f, 1.15f));
                samples[samples.Length - 1] = spike;

                for (int i = 0; i < waveBars.Length && i < samples.Length; i++)
                {
                    if (waveBars[i] != null)
                    {
                        float h = Mathf.Max(4f, samples[i] * maxBarHeight);
                        waveBars[i].sizeDelta = new Vector2(waveBars[i].sizeDelta.x, h);
                    }
                    if (waveBarImages != null && i < waveBarImages.Length && waveBarImages[i] != null)
                    {
                        waveBarImages[i].color = Color.Lerp(
                            new Color(0.25f, 0.92f, 0.52f),
                            new Color(1f, 0.24f, 0.20f),
                            samples[i]
                        );
                    }
                }
            }
        }
    }
}
