using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// 3D Post-Quake Fire & Flame Hazard (secondary earthquake fire from ruptured gas/electrical lines!).
    /// Ignites once Mission 3 begins with flickering light, flame particles & rising dark smoke.
    /// Extinguish using [3] Fire Extinguisher CO2 spray (or [E] nearby) for +200 pts & Firefighter Badge!
    /// </summary>
    public class PostQuakeFireHazard : Interactable
    {
        [Header("Fire Settings")]
        public string fireLocationName = "Post-Quake Gas Fire";
        public GameObject fireVisualRoot;
        public Light fireFlickerLight;
        public ParticleSystem flameParticles;
        public ParticleSystem smokeParticles;
        public TextMesh statusLabel;
        public int extinguishBonus = 200;

        private bool isExtinguished;
        private bool isIgnited;
        private float lastBurnTime = -5f;

        public bool IsActiveFire => isIgnited && !isExtinguished;

        private void Start()
        {
            promptMessage = $"[3] or [E] Extinguish {fireLocationName} (Fire Extinguisher)";
            SetFireVisible(false);
        }

        private void Update()
        {
            if (isExtinguished) return;

            bool shouldIgnite = MissionManager.Instance != null &&
                                MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation;
            if (shouldIgnite && !isIgnited)
            {
                isIgnited = true;
                SetFireVisible(true);
            }

            if (isIgnited && fireFlickerLight != null)
            {
                fireFlickerLight.intensity = 4.5f + Mathf.PerlinNoise(Time.time * 16f, transform.position.x) * 3.8f;
            }
        }

        private void SetFireVisible(bool visible)
        {
            if (fireVisualRoot != null) fireVisualRoot.SetActive(visible);
            if (fireFlickerLight != null) fireFlickerLight.enabled = visible;
            if (statusLabel != null) statusLabel.gameObject.SetActive(visible);
            if (flameParticles != null)
            {
                if (visible) flameParticles.Play();
                else flameParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (smokeParticles != null)
            {
                if (visible) smokeParticles.Play();
                else smokeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (!IsActiveFire) return false;
            return base.CanInteract(interactor);
        }

        public override string GetPromptText()
        {
            return $"[E] or [3] Spray Fire Extinguisher on {fireLocationName} (+{extinguishBonus} pts)";
        }

        public override void Interact(GameObject interactor)
        {
            ExtinguishFire();
        }

        public bool ExtinguishFire()
        {
            if (!IsActiveFire) return false;
            isExtinguished = true;
            SetFireVisible(false);

            if (EmergencyRadioSystem.Instance != null) EmergencyRadioSystem.Instance.PlayExtinguisherFoamBurst();
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayExtinguisherSpray();
                AudioManager.Instance.PlayMissionComplete();
            }
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(extinguishBonus, $"Extinguished {fireLocationName}!");
            }
            AchievementManager.Unlock(AchievementId.FirefighterHero);

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    $"FIRE EXTINGUISHED — {fireLocationName.ToUpper()}!",
                    "BFP & NDRRMC Tip: Remembering PASS (Pull, Aim, Squeeze, Sweep) stops small post-quake fires before they spread!",
                    false
                );
            }
            return true;
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsActiveFire) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            PlayerHealth ph = other.GetComponentInParent<PlayerHealth>();
            if (ph == null || Time.time - lastBurnTime < 1.8f) return;
            lastBurnTime = Time.time;

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.DeductScore(25, "Stepped into Post-Quake Fire!");
                ScoreManager.Instance.RecordHazardHit();
            }
            ph.TakeDamage(
                16f,
                $"You walked directly into the {fireLocationName} and suffered severe burns!",
                "NDRRMC Fire Rule: Never walk through post-quake flames! Press [3] or [E] from a safe distance to spray your CO2 Fire Extinguisher!"
            );
        }
    }
}
