using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Trigger zone covering the open Evacuation Center Safe Area.
    /// Uses BOTH trigger callbacks AND direct bounds/distance checks so every
    /// following RescueNPC is guaranteed to be registered as Rescued the instant they arrive!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SafeZoneTrigger : MonoBehaviour
    {
        [Header("Assembly Slots for Rescued NPCs")]
        public Transform[] npcAssemblyPoints;
        public float rescueCheckRadius = 12.5f;

        private Collider zoneCollider;
        private int nextSlotIndex;
        private bool playerInside;

        public bool IsPlayerInside => playerInside;

        private void Awake()
        {
            zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null) zoneCollider.isTrigger = true;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;
            if (MissionManager.Instance == null) return;

            // Direct rock-solid check for Player inside Safe Zone
            if (MissionManager.Instance.playerTransform != null)
            {
                bool nowInside = IsPointInsideSafeZone(MissionManager.Instance.playerTransform.position);
                playerInside = nowInside;
                if (nowInside)
                {
                    // Immediately deliver any carried NPC safely into the Evacuation Center!
                    if (PlayerCarrySystem.Instance != null && PlayerCarrySystem.Instance.IsCarrying)
                    {
                        PlayerCarrySystem.Instance.DeliverCarriedNPCToSafeZone(GetNextAssemblyPosition());
                    }
                    MissionManager.Instance.OnPlayerInsideSafeZone();
                }
            }

            // Direct rock-solid check for every Following RescueNPC arriving at Safe Zone!
            var npcs = MissionManager.Instance.rescueNPCs;
            for (int i = 0; i < npcs.Count; i++)
            {
                RescueNPC npc = npcs[i];
                if (npc != null && npc.State == NPCState.Following)
                {
                    // Rescue as soon as the NPC enters the Safe Zone OR when the Player is inside the Safe Zone with them nearby!
                    bool npcInZone = IsPointInsideSafeZone(npc.transform.position);
                    bool nearPlayerInZone = playerInside &&
                        MissionManager.Instance.playerTransform != null &&
                        Vector3.Distance(npc.transform.position, MissionManager.Instance.playerTransform.position) < 9f;

                    if (npcInZone || nearPlayerInZone)
                    {
                        Vector3 slotPos = GetNextAssemblyPosition();
                        npc.MarkRescued(slotPos);
                    }
                }
            }
        }

        public bool IsPointInsideSafeZone(Vector3 worldPos)
        {
            if (zoneCollider != null)
            {
                Bounds b = zoneCollider.bounds;
                if (worldPos.x >= b.min.x - 1f && worldPos.x <= b.max.x + 1f &&
                    worldPos.z >= b.min.z - 1f && worldPos.z <= b.max.z + 1f)
                {
                    return true;
                }
            }

            Vector2 flatA = new Vector2(worldPos.x, worldPos.z);
            Vector2 flatB = new Vector2(transform.position.x, transform.position.z);
            return Vector2.Distance(flatA, flatB) <= rescueCheckRadius;
        }

        private void OnTriggerEnter(Collider other) => CheckCollider(other);
        private void OnTriggerStay(Collider other) => CheckCollider(other);

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() != null)
            {
                playerInside = false;
            }
        }

        private void CheckCollider(Collider other)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                playerInside = true;
                if (MissionManager.Instance != null)
                {
                    MissionManager.Instance.OnPlayerInsideSafeZone();
                }
            }

            RescueNPC npc = other.GetComponentInParent<RescueNPC>();
            if (npc != null && npc.State == NPCState.Following)
            {
                Vector3 slotPos = GetNextAssemblyPosition();
                npc.MarkRescued(slotPos);
            }
        }

        private Vector3 GetNextAssemblyPosition()
        {
            if (npcAssemblyPoints != null && npcAssemblyPoints.Length > 0)
            {
                Transform slot = npcAssemblyPoints[nextSlotIndex % npcAssemblyPoints.Length];
                nextSlotIndex++;
                if (slot != null) return slot.position;
            }

            float angle = nextSlotIndex * 1.1f;
            nextSlotIndex++;
            return transform.position + new Vector3(Mathf.Cos(angle) * 3.5f, 0f, Mathf.Sin(angle) * 3.5f);
        }
    }
}
