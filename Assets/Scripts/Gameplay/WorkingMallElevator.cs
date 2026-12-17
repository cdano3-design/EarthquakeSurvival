using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Working 3-Story Panoramic Glass Mall Elevator (1F <-> 2F <-> 3F)!
    /// - During normal/calm operation, press [E] on Floor 1, Floor 2, or Floor 3 to call or smoothly ride
    ///   inside the 3D Glass Elevator Cabin across all 3 Mall Floors (1F -> 2F -> 3F -> 1F)!
    /// - During an active Earthquake, Aftershock, or Power Outage, enforces authentic PHIVOLCS safety:
    ///   alarms and locks elevator travel (directing the player to use the Green Emergency Stairs!).
    /// </summary>
    public class WorkingMallElevator : Interactable
    {
        [Header("Elevator Shaft & Cabin")]
        public Transform cabinTransform;
        public Transform leftDoor;
        public Transform rightDoor;
        public TextMesh floorDisplayText;
        public float[] floorHeights = new float[] { 0.14f, 3.94f, 7.74f };
        public float floor1Y = 0.14f;
        public float floor2Y = 3.94f;
        public float rideDurationPerFloor = 2.1f;

        private int currentFloorIndex = 0; // 0 = 1F, 1 = 2F, 2 = 3F
        private int targetFloorIndex = 0;
        private bool isMoving;
        private float moveTimer;
        private float activeRideDuration = 2.1f;
        private float startY;
        private float targetY;
        private Transform ridingPlayer;
        private CharacterController ridingCC;
        private Vector3 riderLocalOffset;
        private float lastWarningTime = -10f;

        public bool IsMoving => isMoving;
        public int CurrentFloorIndex => currentFloorIndex;
        public int FloorCount => (floorHeights != null && floorHeights.Length > 0) ? floorHeights.Length : 2;

        private void Start()
        {
            if (floorHeights == null || floorHeights.Length == 0)
            {
                floorHeights = new float[] { floor1Y, floor2Y };
            }

            currentFloorIndex = 0;
            targetFloorIndex = 0;
            if (cabinTransform != null)
            {
                Vector3 p = cabinTransform.position;
                p.y = floorHeights[0];
                cabinTransform.position = p;
            }
            UpdatePromptAndDisplay();
        }

        private void Update()
        {
            UpdateDoorAnimation();

            if (!isMoving || cabinTransform == null) return;

            moveTimer += Time.deltaTime;
            float t = Mathf.Clamp01(moveTimer / Mathf.Max(0.6f, activeRideDuration));
            // Smooth ease-in-out elevator acceleration & soft stop!
            float smooth = t * t * (3f - 2f * t);
            float newY = Mathf.Lerp(startY, targetY, smooth);

            Vector3 cabPos = cabinTransform.position;
            float deltaY = newY - cabPos.y;
            cabPos.y = newY;
            cabinTransform.position = cabPos;

            // Smoothly carry the player inside the moving panoramic glass elevator cabin!
            if (ridingPlayer != null)
            {
                if (ridingCC != null)
                {
                    ridingCC.enabled = false;
                    ridingPlayer.position = new Vector3(cabPos.x + riderLocalOffset.x, newY + 0.08f, cabPos.z + riderLocalOffset.z);
                    ridingCC.enabled = true;
                }
                else
                {
                    ridingPlayer.position += new Vector3(0f, deltaY, 0f);
                }
            }

            if (floorDisplayText != null)
            {
                string arrow = targetY > startY ? "▲ GOING UP" : "▼ GOING DOWN";
                floorDisplayText.text = $"GLASS ELEVATOR\n[{arrow} TO {targetFloorIndex + 1}F]";
                floorDisplayText.color = new Color(0.42f, 0.96f, 1f);
            }

            if (t >= 1f)
            {
                isMoving = false;
                currentFloorIndex = targetFloorIndex;

                if (ridingPlayer != null)
                {
                    if (ridingCC != null) ridingCC.enabled = true;
                    ridingPlayer = null;
                    ridingCC = null;
                }

                if (AudioManager.Instance != null) AudioManager.Instance.PlayRadioBeep();
                UpdatePromptAndDisplay();

                if (HUDManager.Instance != null)
                {
                    string floorName = GetFloorDisplayName(currentFloorIndex);
                    string safetyReminder = currentFloorIndex == 0
                        ? "Arrived at Ground Floor Atrium! Follow the green EXIT signs during any evacuation."
                        : $"Welcome to Level {currentFloorIndex + 1}! Remember: if an earthquake starts while upstairs, NEVER take the elevator — use the Green Emergency Stairs!";
                    HUDManager.Instance.ShowSafetyTip($"ELEVATOR ARRIVED: {floorName}", safetyReminder, false);
                }
            }
        }

        private void UpdateDoorAnimation()
        {
            if (leftDoor == null || rightDoor == null) return;
            float openOffset = isMoving ? 0.56f : 1.18f;
            Vector3 lp = leftDoor.localPosition;
            Vector3 rp = rightDoor.localPosition;
            lp.x = Mathf.Lerp(lp.x, -openOffset, Time.deltaTime * 6f);
            rp.x = Mathf.Lerp(rp.x, openOffset, Time.deltaTime * 6f);
            leftDoor.localPosition = lp;
            rightDoor.localPosition = rp;
        }

        public override bool CanInteract(GameObject interactor)
        {
            return !isMoving && base.CanInteract(interactor);
        }

        public int GetNearestFloorIndex(float y)
        {
            int bestIdx = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < floorHeights.Length; i++)
            {
                float d = Mathf.Abs(y - floorHeights[i]);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        public int GetNextFloorIndex(int fromFloor)
        {
            return (fromFloor + 1) % FloorCount;
        }

        public string GetPromptForFloor(int callerFloorIndex)
        {
            if (IsEarthquakeUnsafe())
                return "[E] Mall Glass Elevator (UNSAFE DURING EARTHQUAKE!)";

            if (callerFloorIndex != currentFloorIndex)
            {
                return $"[E] Call Glass Elevator to {GetOrdinalFloor(callerFloorIndex)} (Currently at {currentFloorIndex + 1}F)";
            }

            int nextIdx = GetNextFloorIndex(currentFloorIndex);
            string dir = nextIdx > currentFloorIndex ? "UP" : "DOWN";
            return $"[E] Ride Glass Elevator {dir} to {GetOrdinalFloor(nextIdx)} ({GetShortFloorZone(nextIdx)})";
        }

        public override string GetPromptText()
        {
            return GetPromptForFloor(currentFloorIndex);
        }

        public override void Interact(GameObject interactor)
        {
            if (isMoving || cabinTransform == null) return;

            // PHIVOLCS / NDRRMC Safety Enforcement: NEVER use elevators during an earthquake or power outage!
            if (IsEarthquakeUnsafe())
            {
                if (Time.time - lastWarningTime < 2.5f) return;
                lastWarningTime = Time.time;

                if (AudioManager.Instance != null) AudioManager.Instance.PlayHazardWarning();
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.RecordElevatorMistake();
                    ScoreManager.Instance.DeductScore(50, "PHIVOLCS Violation: Attempted to use Mall Elevator during Earthquake!");
                }
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "DANGER — ELEVATOR LOCKED BY EARTHQUAKE!",
                        "PHIVOLCS RULE: NEVER use elevators during an earthquake or power outage — power cuts can trap you inside the shaft! Use the Green EMERGENCY STAIRS instead!",
                        true
                    );
                }
                return;
            }

            int playerFloor = interactor != null ? GetNearestFloorIndex(interactor.transform.position.y) : currentFloorIndex;

            if (playerFloor != currentFloorIndex)
            {
                // Call the glass elevator cabin smoothly to the player's current floor first!
                StartCabinMove(playerFloor, null);
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        $"ELEVATOR CALLED TO {GetOrdinalFloor(playerFloor).ToUpper()}!",
                        $"Glass Elevator is moving from {currentFloorIndex + 1}F to {playerFloor + 1}F — press [E] once it arrives to ride!",
                        false
                    );
                }
                return;
            }

            // Board the player smoothly inside the glass cabin and ride to the next floor (1F -> 2F -> 3F -> 1F)!
            int destFloor = GetNextFloorIndex(currentFloorIndex);
            StartCabinMove(destFloor, interactor != null ? interactor.transform : null);
        }

        private void StartCabinMove(int destFloorIdx, Transform rider)
        {
            destFloorIdx = Mathf.Clamp(destFloorIdx, 0, floorHeights.Length - 1);
            isMoving = true;
            moveTimer = 0f;
            targetFloorIndex = destFloorIdx;
            startY = cabinTransform.position.y;
            targetY = floorHeights[destFloorIdx];

            int floorDelta = Mathf.Max(1, Mathf.Abs(destFloorIdx - currentFloorIndex));
            activeRideDuration = floorDelta == 1 ? rideDurationPerFloor : rideDurationPerFloor * 1.65f;

            ridingPlayer = rider;
            ridingCC = rider != null ? rider.GetComponent<CharacterController>() : null;

            if (ridingPlayer != null)
            {
                riderLocalOffset = new Vector3(0f, 0f, 0.10f);
                if (ridingCC != null)
                {
                    ridingCC.enabled = false;
                    ridingPlayer.position = new Vector3(cabinTransform.position.x, cabinTransform.position.y + 0.08f, cabinTransform.position.z + 0.10f);
                    ridingCC.enabled = true;
                }
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
        }

        private bool IsEarthquakeUnsafe()
        {
            if (EarthquakeSimulator.Instance == null) return false;
            return EarthquakeSimulator.Instance.IsEarthquakeActive ||
                   EarthquakeSimulator.Instance.IsAftershockActive ||
                   EarthquakeSimulator.Instance.IsPowerOutageActive;
        }

        private void UpdatePromptAndDisplay()
        {
            int nextIdx = GetNextFloorIndex(currentFloorIndex);
            string dir = nextIdx > currentFloorIndex ? "UP" : "DOWN";
            promptMessage = $"Ride Glass Elevator {dir} to {GetOrdinalFloor(nextIdx)}";
            if (floorDisplayText != null)
            {
                floorDisplayText.text = $"MALL GLASS ELEVATOR [{currentFloorIndex + 1}F]\n[E] RIDE {dir} TO {nextIdx + 1}F";
                floorDisplayText.color = new Color(0.45f, 1f, 0.72f);
            }
        }

        private static string GetOrdinalFloor(int idx)
        {
            if (idx == 0) return "1st Floor";
            if (idx == 1) return "2nd Floor";
            return "3rd Floor";
        }

        private static string GetShortFloorZone(int idx)
        {
            if (idx == 0) return "Atrium & Food Court";
            if (idx == 1) return "Cinema & Shops";
            return "Sky Garden & VIP IMAX";
        }

        private static string GetFloorDisplayName(int idx)
        {
            if (idx == 0) return "1ST FLOOR — GRAND ATRIUM & FOOD COURT";
            if (idx == 1) return "2ND FLOOR — CINEMA, SPORTS & LOUNGE";
            return "3RD FLOOR — SKY GARDEN, VIP IMAX & OBSERVATION DECK";
        }
    }

    /// <summary>
    /// Floor Call Button placed on Floor 1, Floor 2, and Floor 3 Elevator Landings so the player can
    /// smoothly call or ride the WorkingMallElevator from any floor!
    /// </summary>
    public class ElevatorFloorCallButton : Interactable
    {
        public WorkingMallElevator linkedElevator;
        public int floorIndex = 1;

        public override bool CanInteract(GameObject interactor)
        {
            return linkedElevator != null && linkedElevator.CanInteract(interactor);
        }

        public override string GetPromptText()
        {
            if (linkedElevator == null) return "[E] Elevator";
            return linkedElevator.GetPromptForFloor(floorIndex);
        }

        public override void Interact(GameObject interactor)
        {
            if (linkedElevator != null) linkedElevator.Interact(interactor);
        }
    }
}
