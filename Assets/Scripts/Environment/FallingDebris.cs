using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Physics-driven falling rubble/debris spawned in damaged structure hazard zones
    /// during evacuation. Uses Rigidbody + Collider physics.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class FallingDebris : MonoBehaviour
    {
        public float damage = 18f;
        public int pointPenalty = 35;
        public float lifetime = 3.2f;

        private float age;
        private bool hitPlayer;

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= lifetime)
            {
                Destroy(gameObject);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (hitPlayer) return;

            PlayerHealth health = collision.collider.GetComponentInParent<PlayerHealth>();
            if (health != null)
            {
                hitPlayer = true;
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.DeductScore(pointPenalty, "Hit by falling debris!");
                    ScoreManager.Instance.RecordHazardHit();
                }

                health.TakeDamage(
                    damage,
                    "You were struck by falling debris near a damaged structure.",
                    "Keep wide clearance away from cracked walls, leaning poles, and damaged buildings during evacuation!"
                );
            }
        }
    }
}
