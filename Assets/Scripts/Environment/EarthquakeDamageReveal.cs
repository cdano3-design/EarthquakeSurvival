using System.Collections.Generic;
using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Hides post-earthquake damage visuals, rubble, buckled road/bridge cracks, fallen wires,
    /// hazard rings, dust plumes, and triggers during Mission 1 (before the earthquake begins),
    /// then reveals them cleanly the instant the earthquake starts!
    /// </summary>
    public class EarthquakeDamageReveal : MonoBehaviour
    {
        [Tooltip("If true, waits until Mission 3 (after main quake ends) instead of revealing when Mission 2 quake starts.")]
        public bool revealAfterMainQuake;

        private readonly List<GameObject> hiddenChildren = new List<GameObject>();
        private readonly List<Collider> hiddenSelfColliders = new List<Collider>();
        private readonly List<Renderer> hiddenSelfRenderers = new List<Renderer>();
        private bool isHidden;
        private bool isRevealed;

        private void Awake()
        {
            // Keep visible in MainMenu diorama preview (where there is no EarthquakeSimulator).
            if (FindFirstObjectByType<EarthquakeSimulator>() == null)
            {
                isRevealed = true;
                enabled = false;
                return;
            }

            HideNow();
        }

        private void HideNow()
        {
            if (isHidden) return;
            isHidden = true;

            for (int i = 0; i < transform.childCount; i++)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (child.activeSelf)
                {
                    hiddenChildren.Add(child);
                    child.SetActive(false);
                }
            }

            Collider[] cols = GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && cols[i].enabled)
                {
                    hiddenSelfColliders.Add(cols[i]);
                    cols[i].enabled = false;
                }
            }

            Renderer[] rends = GetComponents<Renderer>();
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] != null && rends[i].enabled)
                {
                    hiddenSelfRenderers.Add(rends[i]);
                    rends[i].enabled = false;
                }
            }
        }

        private void Update()
        {
            if (isRevealed) return;
            if (EarthquakeSimulator.Instance == null) return;

            bool shouldReveal = revealAfterMainQuake
                ? (EarthquakeSimulator.Instance.HasEarthquakeStarted &&
                   MissionManager.Instance != null &&
                   MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation)
                : EarthquakeSimulator.Instance.HasEarthquakeStarted;

            if (shouldReveal)
            {
                RevealNow();
            }
        }

        private void RevealNow()
        {
            if (isRevealed) return;
            isRevealed = true;

            for (int i = 0; i < hiddenChildren.Count; i++)
            {
                if (hiddenChildren[i] != null) hiddenChildren[i].SetActive(true);
            }
            for (int i = 0; i < hiddenSelfColliders.Count; i++)
            {
                if (hiddenSelfColliders[i] != null) hiddenSelfColliders[i].enabled = true;
            }
            for (int i = 0; i < hiddenSelfRenderers.Count; i++)
            {
                if (hiddenSelfRenderers[i] != null) hiddenSelfRenderers[i].enabled = true;
            }

            ParticleSystem[] particles = GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
            {
                if (particles[i] != null && particles[i].main.playOnAwake)
                {
                    particles[i].Play();
                }
            }

            enabled = false;
        }
    }
}
