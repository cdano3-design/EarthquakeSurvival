using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Detects nearby or looked-at Interactable objects and triggers them on [E].
    /// Uses both camera raycast and proximity check so interactions feel responsive and beginner-friendly.
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        [Header("Interaction Settings")]
        public Camera playerCamera;
        public float raycastRange = 4.2f;
        public float proximityRange = 2.6f;

        private Interactable currentTarget;

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
            {
                if (HUDManager.Instance != null) HUDManager.Instance.HideInteractionPrompt();
                return;
            }

            // While dribbling/holding a basketball, let InteractiveBasketball own [E] shoot & HUD prompt
            if (InteractiveBasketball.IsPlayerHoldingBall)
            {
                currentTarget = null;
                return;
            }

            currentTarget = FindBestInteractable();

            if (HUDManager.Instance != null)
            {
                if (currentTarget != null)
                {
                    HUDManager.Instance.ShowInteractionPrompt(currentTarget.GetPromptText());
                }
                else
                {
                    HUDManager.Instance.HideInteractionPrompt();
                }
            }

            if (currentTarget != null && Input.GetKeyDown(KeyCode.E))
            {
                currentTarget.Interact(gameObject);
            }
        }

        private Interactable FindBestInteractable()
        {
            // 1. Direct look raycast check
            if (playerCamera != null)
            {
                Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
                RaycastHit[] hits = Physics.RaycastAll(ray, raycastRange, ~0, QueryTriggerInteraction.Collide);
                float bestDist = float.MaxValue;
                Interactable rayBest = null;

                for (int i = 0; i < hits.Length; i++)
                {
                    Interactable item = hits[i].collider.GetComponentInParent<Interactable>();
                    if (item != null && item.CanInteract(gameObject) && hits[i].distance < bestDist)
                    {
                        bestDist = hits[i].distance;
                        rayBest = item;
                    }
                }

                if (rayBest != null) return rayBest;
            }

            // 2. Proximity sphere fallback (great for cover table, supplies, and NPCs)
            Collider[] nearby = Physics.OverlapSphere(transform.position + Vector3.up * 1.0f, proximityRange, ~0, QueryTriggerInteraction.Collide);
            Interactable closest = null;
            float closestDist = float.MaxValue;

            for (int i = 0; i < nearby.Length; i++)
            {
                Interactable item = nearby[i].GetComponentInParent<Interactable>();
                if (item != null && item.CanInteract(gameObject))
                {
                    float dist = Vector3.Distance(transform.position, item.transform.position);
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        closest = item;
                    }
                }
            }

            return closest;
        }
    }
}
