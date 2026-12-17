using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Books, ceiling panels, hanging lamps, flatscreen TVs, lockers, highway signs, and unsecured shelves
    /// that stay intact until the earthquake strikes, then detach/topple with RANDOMIZED timing,
    /// randomized impulse/torque physics, and real impact risk if the player is not under cover!
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class IndoorFallingProp : MonoBehaviour
    {
        [Header("Trigger Timing & Randomness")]
        public float fallDelaySeconds = 1.5f;
        public Vector3 tumbleImpulse = new Vector3(1.8f, 0.5f, 0.6f);
        public float torqueStrength = 4.5f;
        public float impactDamage = 12f;

        private Rigidbody rb;
        private bool hasFallen;
        private bool released;
        private bool playedImpactSound;
        private bool hitPlayer;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = true;
        }

        public void TriggerFall()
        {
            if (hasFallen) return;
            hasFallen = true;

            // Randomize fall timing every single playthrough so players cannot memorize the exact drop order!
            float diffScale = DifficultyManager.FallingIntervalMultiplier;
            float randomizedDelay = Mathf.Clamp(
                fallDelaySeconds * Random.Range(0.35f, 1.75f) * diffScale + Random.Range(0.05f, 1.4f),
                0.30f,
                Mathf.Max(3.5f, DifficultyManager.MainQuakeDuration - 2.0f)
            );
            Invoke(nameof(ReleaseProp), randomizedDelay);
        }

        private void ReleaseProp()
        {
            if (rb == null) return;
            // Never release a falling prop unless the earthquake has actually started!
            if (EarthquakeSimulator.Instance == null || !EarthquakeSimulator.Instance.HasEarthquakeStarted) return;
            released = true;

            // Stop scripted ShakeableObject transform overwrite so real physics takes over cleanly!
            ShakeableObject sh = GetComponent<ShakeableObject>();
            if (sh != null) sh.enabled = false;

            rb.isKinematic = false;
            Vector3 randomPush = tumbleImpulse * Random.Range(0.65f, 1.45f) + new Vector3(
                Random.Range(-1.1f, 1.1f),
                Random.Range(-0.4f, 0.5f),
                Random.Range(-1.1f, 1.1f)
            );
            rb.AddForce(randomPush, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * (torqueStrength * Random.Range(0.7f, 1.5f)), ForceMode.Impulse);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!released) return;

            if (!playedImpactSound && collision.relativeVelocity.magnitude > 1.1f)
            {
                playedImpactSound = true;
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayDebrisCrash();
                }
            }

            // If an exposed player gets hit directly by a falling prop while it's moving fast!
            if (!hitPlayer && collision.relativeVelocity.magnitude > 2.2f)
            {
                PlayerHealth ph = collision.collider.GetComponentInParent<PlayerHealth>();
                if (ph != null && !ph.IsProtected)
                {
                    hitPlayer = true;
                    if (ScoreManager.Instance != null)
                    {
                        ScoreManager.Instance.DeductScore(20, "Struck by falling object!");
                        ScoreManager.Instance.RecordHazardHit();
                    }
                    ph.TakeDamage(
                        impactDamage,
                        "You were hit by a falling object during earthquake shaking.",
                        "Falling ceilings, lamps, shelves, and TVs drop unpredictably — DROP, COVER & HOLD ON in a Safe Spot!"
                    );
                }
            }
        }
    }
}
