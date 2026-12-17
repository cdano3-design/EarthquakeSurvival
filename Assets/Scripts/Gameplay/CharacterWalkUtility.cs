using System.Collections.Generic;
using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Shared realistic humanoid walking, anti-climb grounding, obstacle-steering,
    /// and multi-NPC squad formation system used by RescueNPC, CommunityCitizenNPC,
    /// RubbleTrappedNPC, PanickingNPC, and PlayerAvatarAnimator!
    /// Prevents characters from EVER climbing onto tables/cars/roofs/other NPCs or floating above ground!
    /// </summary>
    public static class CharacterWalkUtility
    {
        private static readonly string[] NonWalkableNameHints =
        {
            "car", "truck", "ambulance", "vehicle", "bus", "jeep",
            "roof", "ceiling", "canopy", "awning", "overhang",
            "table", "desk", "bench", "chair", "couch", "bed", "shelf", "cabinet",
            "wall", "fence", "gate", "pillar", "column", "pole", "post", "lamp", "sign",
            "tree", "trunk", "bush", "foliage", "leaves",
            "rubble", "debris", "crate", "box", "barrier", "cone", "hydrant", "trash"
        };

        /// <summary>
        /// Finds the true walkable ground height beneath candidatePos.
        /// - Ignores triggers, players, NPCs, vehicles, furniture, walls, roofs, and trees.
        /// - Allows stepping UP at most +0.45m (curbs, stairs, tsunami ramps) so NPCs NEVER climb onto cars/tables/roofs!
        /// - Allows stepping DOWN freely with smooth gravity so NO character ever stays stuck floating above!
        /// </summary>
        public static float SampleSafeGroundY(Vector3 candidatePos, float currentY, Transform selfRoot, float dt)
        {
            // Raycast from waist-low (+0.52m above feet) down 28m so overhead ceilings/roofs are NEVER hit
            Vector3 origin = new Vector3(candidatePos.x, currentY + 0.52f, candidatePos.z);
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 28f, ~(1 << 30), QueryTriggerInteraction.Ignore);

            float bestY = float.NegativeInfinity;
            bool found = false;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit h = hits[i];
                if (h.collider == null) continue;
                if (h.normal.y < 0.62f) continue;

                // Never step UP more than 0.45m in one step (prevents climbing onto cars/tables/walls!)
                if (h.point.y > currentY + 0.45f) continue;

                if (!IsValidWalkableCollider(h.collider, selfRoot)) continue;

                if (h.point.y > bestY)
                {
                    bestY = h.point.y;
                    found = true;
                }
            }

            if (!found)
            {
                // Fallback: if character somehow spawned/ended up high in air above ground, cast from high up ignoring roofs
                Vector3 fallOrigin = new Vector3(candidatePos.x, currentY + 0.25f, candidatePos.z);
                RaycastHit[] downHits = Physics.RaycastAll(fallOrigin, Vector3.down, 40f, ~(1 << 30), QueryTriggerInteraction.Ignore);
                float lowestValid = float.MaxValue;
                for (int i = 0; i < downHits.Length; i++)
                {
                    if (downHits[i].collider == null || downHits[i].normal.y < 0.62f) continue;
                    if (!IsValidWalkableCollider(downHits[i].collider, selfRoot)) continue;
                    if (downHits[i].point.y < lowestValid)
                    {
                        lowestValid = downHits[i].point.y;
                        found = true;
                    }
                }
                if (found) bestY = lowestValid;
            }

            if (!found) return currentY;

            // Smooth step-up for ramps/stairs, responsive gravity drop if ever above ground!
            float dy = bestY - currentY;
            if (dy < -0.15f)
            {
                return Mathf.MoveTowards(currentY, bestY, Mathf.Max(10f, Mathf.Abs(dy) * 7f) * dt);
            }
            return Mathf.Lerp(currentY, bestY, Mathf.Clamp01(dt * 16f));
        }

        private static bool IsValidWalkableCollider(Collider col, Transform selfRoot)
        {
            if (col == null) return false;
            Transform t = col.transform;
            if (selfRoot != null && (t == selfRoot || t.IsChildOf(selfRoot))) return false;

            // Reject players, NPCs, vehicles, falling props, and cover tables
            if (col.GetComponentInParent<PlayerController>() != null) return false;
            if (col.GetComponentInParent<RescueNPC>() != null) return false;
            if (col.GetComponentInParent<CommunityCitizenNPC>() != null) return false;
            if (col.GetComponentInParent<PanickingNPC>() != null) return false;
            if (col.GetComponentInParent<RubbleTrappedNPC>() != null) return false;
            if (col.GetComponentInParent<CoverTable>() != null) return false;
            if (col.GetComponentInParent<TrafficVehicle>() != null) return false;
            if (col.GetComponentInParent<ShakeableObject>() != null) return false;
            if (col.GetComponentInParent<IndoorFallingProp>() != null) return false;
            if (col.GetComponentInParent<FallingDebris>() != null) return false;

            string lowerName = t.name.ToLowerInvariant();
            for (int i = 0; i < NonWalkableNameHints.Length; i++)
            {
                if (lowerName.Contains(NonWalkableNameHints[i])) return false;
            }
            return true;
        }

        /// <summary>
        /// Steers smoothly around walls, cars, benches, trees, and pillars using forward fan feeler rays!
        /// </summary>
        public static Vector3 ComputeSteeredDirection(Vector3 currentPos, Vector3 desiredDir, Transform selfRoot, float lookAhead = 1.65f)
        {
            desiredDir.y = 0f;
            if (desiredDir.sqrMagnitude < 0.0001f) return Vector3.forward;
            desiredDir.Normalize();

            Vector3 rayOrigin = currentPos + Vector3.up * 0.85f;
            if (!HasBlockingObstacle(rayOrigin, desiredDir, lookAhead, selfRoot))
            {
                return desiredDir;
            }

            float[] testAngles = { 30f, -30f, 60f, -60f, 92f, -92f };
            for (int i = 0; i < testAngles.Length; i++)
            {
                Vector3 candidate = Quaternion.Euler(0f, testAngles[i], 0f) * desiredDir;
                if (!HasBlockingObstacle(rayOrigin, candidate, lookAhead * 0.92f, selfRoot))
                {
                    return candidate.normalized;
                }
            }

            return desiredDir;
        }

        private static bool HasBlockingObstacle(Vector3 origin, Vector3 dir, float dist, Transform selfRoot)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, dir, dist, ~(1 << 30), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null) continue;
                if (selfRoot != null && (c.transform == selfRoot || c.transform.IsChildOf(selfRoot))) continue;
                if (c.GetComponentInParent<PlayerController>() != null) continue;
                if (c.GetComponentInParent<RescueNPC>() != null) continue;
                if (c.GetComponentInParent<CommunityCitizenNPC>() != null) continue;
                // Ignore gentle upward ramps/stairs
                if (hits[i].normal.y > 0.55f) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Computes an organized staggered evacuation-squad formation target behind the player
        /// plus soft separation from other walking NPCs so rescued characters NEVER stack on each other!
        /// </summary>
        public static Vector3 ComputeSquadFollowTarget(RescueNPC self, Transform player, List<RescueNPC> allNpcs)
        {
            if (player == null) return self.transform.position;

            int slotIndex = 0;
            if (allNpcs != null)
            {
                for (int i = 0; i < allNpcs.Count; i++)
                {
                    RescueNPC other = allNpcs[i];
                    if (other == null || other.State != NPCState.Following) continue;
                    if (other == self) break;
                    slotIndex++;
                }
            }

            // Staggered 2-column evacuation line right behind the player!
            int row = slotIndex / 2;
            float sideSign = (slotIndex % 2 == 0) ? -1f : 1f;
            float backDist = 1.85f + row * 1.45f;
            float sideDist = 0.95f + (row % 2) * 0.25f;

            Vector3 forward = player.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            Vector3 target = player.position - forward * backDist + right * (sideSign * sideDist);

            // Soft separation from other following NPCs so nobody clips or crowds together
            if (allNpcs != null)
            {
                Vector3 repel = Vector3.zero;
                for (int i = 0; i < allNpcs.Count; i++)
                {
                    RescueNPC other = allNpcs[i];
                    if (other == null || other == self || other.State != NPCState.Following) continue;
                    Vector3 away = self.transform.position - other.transform.position;
                    away.y = 0f;
                    float d = away.magnitude;
                    if (d > 0.01f && d < 1.25f)
                    {
                        repel += away.normalized * ((1.25f - d) * 1.15f);
                    }
                }
                target += repel;
            }

            return target;
        }

        /// <summary>
        /// Applies a fluid, lifelike biomechanical humanoid walk/jog stride:
        /// - Double-frequency natural hip bounce + subtle pelvic sway
        /// - Opposite torso counter-twist & speed-proportional forward lean
        /// - Natural thigh swing + lifted-foot knee bend (KneePivot)
        /// - Counter-swinging arms with dynamic elbow bend (ElbowPivot)
        /// - Stabilized head looking cleanly forward!
        /// </summary>
        public static void ApplyRealisticWalkPose(
            ref float walkCycle,
            float currentSpeed,
            float dt,
            Vector3 baseBodyLocalPos,
            Transform bodyRoot,
            Transform head,
            Transform leftLeg,
            Transform rightLeg,
            Transform leftKnee,
            Transform rightKnee,
            Transform leftArm,
            Transform rightArm,
            Transform leftElbow,
            Transform rightElbow)
        {
            float speedNorm = Mathf.Clamp01(currentSpeed / 8.5f);
            bool jogging = currentSpeed > 6.2f;
            float cadence = Mathf.Lerp(6.8f, 12.6f, speedNorm);
            walkCycle += dt * cadence;

            float sin = Mathf.Sin(walkCycle);
            float cos = Mathf.Cos(walkCycle);

            // Leg hip swing & realistic trailing/leading knee flexion
            float maxLegSwing = Mathf.Lerp(26f, 46f, speedNorm);
            float lThigh = sin * maxLegSwing;
            float rThigh = -sin * maxLegSwing;

            // Knee bends smoothly during swing-through phase (when leg lifts forward)
            float lKnee = Mathf.Clamp01((-sin * 0.7f + Mathf.Max(0f, -cos) * 0.65f)) * (jogging ? 62f : 46f);
            float rKnee = Mathf.Clamp01((sin * 0.7f + Mathf.Max(0f, cos) * 0.65f)) * (jogging ? 62f : 46f);

            // Counter-swinging arms with athletic elbow bend
            float maxArmSwing = Mathf.Lerp(22f, 44f, speedNorm);
            float lArmPitch = -sin * maxArmSwing;
            float rArmPitch = sin * maxArmSwing;
            float baseElbow = jogging ? -58f : -26f;
            float lElbowPitch = baseElbow - Mathf.Max(0f, -sin) * (jogging ? 24f : 14f);
            float rElbowPitch = baseElbow - Mathf.Max(0f, sin) * (jogging ? 24f : 14f);

            // Natural double-frequency vertical stride bob + subtle hip sway & counter-twist!
            if (bodyRoot != null)
            {
                float verticalBob = Mathf.Abs(cos) * Mathf.Lerp(0.032f, 0.068f, speedNorm);
                float sideSway = sin * Mathf.Lerp(0.015f, 0.026f, speedNorm);
                bodyRoot.localPosition = baseBodyLocalPos + new Vector3(sideSway, verticalBob, 0f);

                float forwardLean = Mathf.Lerp(4f, 11f, speedNorm);
                float torsoTwist = -sin * Mathf.Lerp(4.5f, 8.5f, speedNorm);
                float torsoRoll = -sin * Mathf.Lerp(1.5f, 3.0f, speedNorm);
                bodyRoot.localRotation = Quaternion.Slerp(
                    bodyRoot.localRotation,
                    Quaternion.Euler(forwardLean, torsoTwist, torsoRoll),
                    dt * 12f
                );
            }

            if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.Euler(lThigh, 0f, 0f), dt * 16f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.Euler(rThigh, 0f, 0f), dt * 16f);
            if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, Quaternion.Euler(lKnee, 0f, 0f), dt * 16f);
            if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, Quaternion.Euler(rKnee, 0f, 0f), dt * 16f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(lArmPitch, 0f, 7f), dt * 16f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(rArmPitch, 0f, -7f), dt * 16f);
            if (leftElbow != null) leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Euler(lElbowPitch, 0f, 0f), dt * 16f);
            if (rightElbow != null) rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(rElbowPitch, 0f, 0f), dt * 16f);

            // Stabilize head upright against torso twist & lean
            if (head != null)
            {
                float headCounterYaw = sin * Mathf.Lerp(3f, 6f, speedNorm);
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-4f, headCounterYaw, 0f), dt * 10f);
            }
        }

        /// <summary>
        /// Returns true whenever either the Main Earthquake OR any Aftershock is currently active!
        /// </summary>
        public static bool IsEarthquakeOrAftershockActive(out bool isAftershock)
        {
            isAftershock = false;
            if (EarthquakeSimulator.Instance == null) return false;
            if (EarthquakeSimulator.Instance.IsEarthquakeActive) return true;
            if (EarthquakeSimulator.Instance.IsAftershockActive)
            {
                isAftershock = true;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Applies an unmistakable, geometrically accurate PHIVOLCS "DROP, COVER, AND HOLD ON" kneeling posture:
        /// - Knees rest cleanly on the ground (zero floor sinking!) with shins folded backward
        /// - Torso pitched low forward to reduce target profile under desks/tables or in open ground
        /// - Both upper arms raised & forearms clasped directly over the back of the head and neck
        /// - Head tucked down with subtle earthquake-tremor body shake while holding on!
        /// </summary>
        public static void ApplyDropCoverHoldPose(
            float crouchBlend,
            bool isActivelyShaking,
            float phaseSeed,
            Vector3 baseBodyLocalPos,
            Transform bodyRoot,
            Transform head,
            Transform leftLeg,
            Transform rightLeg,
            Transform leftKnee,
            Transform rightKnee,
            Transform leftArm,
            Transform rightArm,
            Transform leftElbow,
            Transform rightElbow,
            float dt)
        {
            float b = Mathf.Clamp01(crouchBlend);
            float slerpRate = Mathf.Clamp01(dt * 14f);

            if (bodyRoot != null)
            {
                float trembleX = isActivelyShaking ? Mathf.Sin(Time.time * 28f + phaseSeed) * 0.024f * b : 0f;
                float trembleZ = isActivelyShaking ? Mathf.Cos(Time.time * 22f + phaseSeed) * 0.015f * b : 0f;
                Vector3 dropOffset = new Vector3(trembleX, Mathf.Lerp(0f, -0.04f, b), Mathf.Lerp(0f, -0.32f, b) + trembleZ);
                bodyRoot.localPosition = baseBodyLocalPos + dropOffset;
                bodyRoot.localRotation = Quaternion.Slerp(bodyRoot.localRotation, Quaternion.Euler(Mathf.Lerp(0f, 58f, b), 0f, 0f), slerpRate);
            }

            // Kneeling legs: thighs angle straight down to floor (58 - 76 = -18 deg -> knees touch ground cleanly!), shins fold back along floor!
            Quaternion thighKneel = Quaternion.Euler(-76f, 0f, 0f);
            Quaternion shinFold = Quaternion.Euler(102f, 0f, 0f);
            // Both arms raised & elbows folded tightly behind the head and neck!
            Quaternion upperArmL = Quaternion.Euler(-152f, 16f, 18f);
            Quaternion upperArmR = Quaternion.Euler(-152f, -16f, -18f);
            Quaternion elbowCoverL = Quaternion.Euler(-75f, 0f, -44f);
            Quaternion elbowCoverR = Quaternion.Euler(-75f, 0f, 44f);
            Quaternion headTuck = Quaternion.Euler(32f, 0f, 0f);

            if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.Slerp(Quaternion.identity, thighKneel, b), slerpRate);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.Slerp(Quaternion.identity, thighKneel, b), slerpRate);
            if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, Quaternion.Slerp(Quaternion.identity, shinFold, b), slerpRate);
            if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, Quaternion.Slerp(Quaternion.identity, shinFold, b), slerpRate);
            if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Slerp(Quaternion.identity, upperArmL, b), slerpRate);
            if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Slerp(Quaternion.identity, upperArmR, b), slerpRate);
            if (leftElbow != null) leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Slerp(Quaternion.identity, elbowCoverL, b), slerpRate);
            if (rightElbow != null) rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Slerp(Quaternion.identity, elbowCoverR, b), slerpRate);
            if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Slerp(Quaternion.identity, headTuck, b), slerpRate);
        }

        /// <summary>
        /// Applies the respectful Philippine National Anthem ("Lupang Hinirang") Flag Ceremony salute posture:
        /// - Upright posture at attention facing the Philippine Flag
        /// - Legs straight together and left arm neatly straight at the side
        /// - Right arm raised and folded across the chest with the right hand resting squarely over the heart!
        /// </summary>
        public static void ApplyNationalAnthemSalutePose(
            float phaseSeed,
            Vector3 baseBodyLocalPos,
            Transform bodyRoot,
            Transform head,
            Transform leftLeg,
            Transform rightLeg,
            Transform leftKnee,
            Transform rightKnee,
            Transform leftArm,
            Transform rightArm,
            Transform leftElbow,
            Transform rightElbow,
            float dt)
        {
            float slerpRate = Mathf.Clamp01(dt * 9f);
            float breatheY = Mathf.Sin(Time.time * 1.9f + phaseSeed) * 0.010f;

            if (bodyRoot != null)
            {
                bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, baseBodyLocalPos + new Vector3(0f, breatheY, 0f), slerpRate);
                bodyRoot.localRotation = Quaternion.Slerp(bodyRoot.localRotation, Quaternion.identity, slerpRate);
            }

            Quaternion zero = Quaternion.identity;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, zero, slerpRate);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, zero, slerpRate);
            if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, zero, slerpRate);
            if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, zero, slerpRate);

            // Left arm neatly straight at attention along the left side
            if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(0f, 0f, -4f), slerpRate);
            if (leftElbow != null) leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Euler(-6f, 0f, 0f), slerpRate);

            // Right arm raised & forearm folded cleanly across the front of the chest — right hand over the heart!
            if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-52f, -14f, -10f), slerpRate);
            if (rightElbow != null) rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(0f, 32f, -84f), slerpRate);

            // Head upright, gazing respectfully slightly upward at the Philippine Flag
            if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-4f, 0f, 0f), slerpRate);
        }
    }
}
