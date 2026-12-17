using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Allows the player to physically pick up and carry vulnerable NPCs (injured elderly
    /// or frightened young children) to the Evacuation Safe Zone. Press [G] anytime to set them down gently.
    /// </summary>
    public class PlayerCarrySystem : MonoBehaviour
    {
        public static PlayerCarrySystem Instance { get; private set; }

        [Header("Carry Anchor")]
        public Transform carryAnchor;
        public float carrySpeedMultiplier = 0.85f;

        private RescueNPC carriedNPC;

        public bool IsCarrying => carriedNPC != null;
        public RescueNPC CarriedNPC => carriedNPC;
        public float SpeedMultiplier => IsCarrying ? carrySpeedMultiplier : 1.0f;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (carriedNPC != null && Input.GetKeyDown(KeyCode.G))
            {
                DropCarriedNPC();
            }
        }

        public bool PickUpNPC(RescueNPC npc)
        {
            if (npc == null) return false;
            if (carriedNPC != null)
            {
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "ALREADY CARRYING SOMEONE",
                        $"Deliver {carriedNPC.npcName} to the Evacuation Safe Zone first (or press [G] to set them down gently)!",
                        false
                    );
                }
                return false;
            }

            carriedNPC = npc;
            npc.OnPickedUpByPlayer(carryAnchor != null ? carryAnchor : transform);

            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.UpdateCarryStatus(true, npc.npcName);
                HUDManager.Instance.ShowSafetyTip(
                    $"CARRYING {npc.npcName.ToUpper()} TO SAFETY!",
                    $"{npc.rescueDialogue} Walk carefully past hazards to the Evacuation Safe Zone! (Press [G] to set down if an aftershock hits.)",
                    false
                );
            }
            return true;
        }

        public void DropCarriedNPC()
        {
            if (carriedNPC == null) return;
            Vector3 dropPos = transform.position + transform.forward * 1.35f;
            dropPos.y = CharacterWalkUtility.SampleSafeGroundY(dropPos, transform.position.y, transform, 1f);
            carriedNPC.OnSetDownByPlayer(dropPos);
            carriedNPC = null;

            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (HUDManager.Instance != null) HUDManager.Instance.UpdateCarryStatus(false, "");
        }

        public void DeliverCarriedNPCToSafeZone(Vector3 assemblyPos)
        {
            if (carriedNPC == null) return;
            RescueNPC delivered = carriedNPC;
            carriedNPC = null;

            delivered.OnSetDownByPlayer(assemblyPos);
            delivered.MarkRescued(assemblyPos);

            if (AudioManager.Instance != null) AudioManager.Instance.PlayVoiceCarryThanks();
            if (HUDManager.Instance != null) HUDManager.Instance.UpdateCarryStatus(false, "");
        }
    }
}
