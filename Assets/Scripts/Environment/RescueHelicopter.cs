using UnityEngine;

namespace EarthquakeSurvival
{
    public enum HelicopterState
    {
        FlyingPatrol,
        DescendingToLand,
        LandedForRescue,
        TakingOffToSky
    }

    /// <summary>
    /// Dynamic DRRM Air Rescue Helicopter!
    /// - Smoothly flies, banks, and circles around the sky on aerial rescue patrol.
    /// - Automatically descends and lands on the ground Helipad (H) whenever the earthquake starts
    ///   OR whenever you are escorting rescued residents toward the Evacuation Center / Helipad
    ///   (or anytime you press [Y] to request an Air Rescue Landing!).
    /// - After rescuing residents on the ground (or finishing its ground standby window),
    ///   automatically spools up, lifts off vertically with rotor downwash dust, and flies back
    ///   into the sky to continue patrolling until the next rescue!
    /// </summary>
    public class RescueHelicopter : MonoBehaviour
    {
        [Header("Flight Orbit")]
        public Vector3 orbitCenter = new Vector3(0f, 18f, -22f);
        public Vector3 evacHoverCenter = new Vector3(0f, 16f, -34f);
        public float orbitRadius = 24f;
        public float orbitSpeed = 28f;
        public float cruiseAltitudeOffset = 18.0f;

        [Header("Rotor & Lighting Transforms")]
        public Transform mainRotor;
        public Transform tailRotor;
        public Light searchLight;
        public Renderer bellyBeaconRenderer;
        public float mainRotorRPM = 1180f;
        public float tailRotorRPM = 1680f;

        private HelicopterState state = HelicopterState.FlyingPatrol;
        private Vector3 helipadPos;
        private float stateProgress;
        private float descentStartRadius;
        private float descentStartAlt;
        private float landedTimer;
        private float airCooldownTimer;
        private float angle;
        private bool quakeLandingDone;

        private AudioSource rotorAudio;
        private float baseAudioVolume = 0.34f;
        private Material beaconMat;
        private SafeZoneTrigger safeZone;
        private Transform playerTransform;
        private TextMesh rescueLabel;
        private GameObject rescueRing;
        private ParticleSystem downwashDust;

        public HelicopterState State => state;

        private void Start()
        {
            rotorAudio = GetComponent<AudioSource>();
            if (rotorAudio != null)
            {
                baseAudioVolume = Mathf.Max(0.28f, rotorAudio.volume);
                rotorAudio.volume = baseAudioVolume * 0.72f;
                rotorAudio.pitch = 1.0f;
                if (!rotorAudio.isPlaying) rotorAudio.Play();
            }

            if (bellyBeaconRenderer != null)
            {
                beaconMat = bellyBeaconRenderer.material;
                beaconMat.EnableKeyword("_EMISSION");
            }

            safeZone = FindFirstObjectByType<SafeZoneTrigger>();
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;

            Vector3 zonePos = safeZone != null ? safeZone.transform.position : new Vector3(36f, 0f, -32f);
            Vector3 approxPad = zonePos + new Vector3(13.5f, 0f, 11.5f);
            float groundY = SampleHelipadGroundY(approxPad, zonePos.y);
            helipadPos = new Vector3(approxPad.x, groundY + 1.32f, approxPad.z);

            BuildHelipadMarker(new Vector3(approxPad.x, groundY + 0.04f, approxPad.z));
            BuildOverheadRescueLabel();
            BuildDownwashDust(new Vector3(approxPad.x, groundY + 0.15f, approxPad.z));

            Vector3 playerPos = playerTransform != null ? playerTransform.position : Vector3.zero;
            Vector3 townMid = Vector3.Lerp(playerPos, zonePos, 0.55f);
            orbitCenter = new Vector3(townMid.x, groundY + cruiseAltitudeOffset, townMid.z);
            evacHoverCenter = new Vector3(zonePos.x, groundY + cruiseAltitudeOffset, zonePos.z);

            angle = 30f;
            float rad = angle * Mathf.Deg2Rad;
            transform.position = orbitCenter + new Vector3(Mathf.Cos(rad) * orbitRadius, 0f, Mathf.Sin(rad) * orbitRadius);
            state = HelicopterState.FlyingPatrol;

            if (searchLight != null) searchLight.enabled = false;
        }

        private void Update()
        {
            if (Time.timeScale <= 0.001f) return;

            if (airCooldownTimer > 0f) airCooldownTimer -= Time.deltaTime;

            CheckRescueTriggers();
            UpdateRotorsAndAudio();
            UpdateLightsAndSearchlight();
            UpdateFlightStateMachine();
        }

        private void CheckRescueTriggers()
        {
            // Optional manual radio call [Y] anytime during gameplay to summon helicopter down!
            if (GameManager.Instance != null && GameManager.Instance.IsGameplayActive && Input.GetKeyDown(KeyCode.Y))
            {
                if (state == HelicopterState.FlyingPatrol)
                {
                    BeginDescentToHelipad("AIR RESCUE REQUESTED [Y]!", "Copy that! DRRM Rescue Helicopter is descending to land on the Helipad right now!");
                    return;
                }
            }

            if (state != HelicopterState.FlyingPatrol) return;

            // Trigger 1: Earthquake starts! Immediately descend & land on campus to assist residents!
            bool quakeNow = EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsEarthquakeActive;
            if (!quakeLandingDone && quakeNow)
            {
                quakeLandingDone = true;
                BeginDescentToHelipad(
                    "DRRM RESCUE HELICOPTER LANDING!",
                    "Earthquake detected! Rescue Helicopter is descending from the sky to land on the Helipad for resident rescue!"
                );
                return;
            }

            // Trigger 2: Player is escorting rescued resident(s) and approaches the Evacuation/Helipad area!
            if (airCooldownTimer <= 0f && HasFollowingResidents(out int followingCount))
            {
                float playerDistToPad = playerTransform != null ? Vector3.Distance(playerTransform.position, helipadPos) : 999f;
                if (playerDistToPad < 34f)
                {
                    BeginDescentToHelipad(
                        "AIRLIFT RESCUE INBOUND!",
                        $"Rescue Helicopter spotted {followingCount} escorted resident(s) — descending to the Helipad for ground pickup!"
                    );
                }
            }
        }

        private void BeginDescentToHelipad(string toastTitle, string toastMsg)
        {
            state = HelicopterState.DescendingToLand;
            stateProgress = 0f;

            Vector3 flatFromPad = transform.position - helipadPos;
            flatFromPad.y = 0f;
            descentStartRadius = Mathf.Clamp(flatFromPad.magnitude, 10f, 34f);
            descentStartAlt = Mathf.Max(11f, transform.position.y - helipadPos.y);
            angle = Mathf.Atan2(flatFromPad.z, flatFromPad.x) * Mathf.Rad2Deg;

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(toastTitle, toastMsg, false);
            }
        }

        private void BeginTakeoffToSky()
        {
            state = HelicopterState.TakingOffToSky;
            stateProgress = 0f;
            airCooldownTimer = 8f;
            if (rescueRing != null) rescueRing.SetActive(false);
            if (downwashDust != null && !downwashDust.isPlaying) downwashDust.Play();
        }

        private bool HasFollowingResidents(out int count)
        {
            count = 0;
            if (MissionManager.Instance == null) return false;
            var npcs = MissionManager.Instance.rescueNPCs;
            for (int i = 0; i < npcs.Count; i++)
            {
                if (npcs[i] != null && npcs[i].State == NPCState.Following) count++;
            }
            return count > 0;
        }

        private void UpdateRotorsAndAudio()
        {
            float rpmScale = state == HelicopterState.LandedForRescue ? 0.45f : 1.0f;

            if (mainRotor != null)
            {
                mainRotor.Rotate(Vector3.up, mainRotorRPM * rpmScale * Time.deltaTime, Space.Self);
            }
            if (tailRotor != null)
            {
                tailRotor.Rotate(Vector3.right, tailRotorRPM * rpmScale * Time.deltaTime, Space.Self);
            }

            if (rotorAudio != null)
            {
                float targetVol = state == HelicopterState.LandedForRescue ? baseAudioVolume * 0.42f : baseAudioVolume;
                float targetPitch = state == HelicopterState.LandedForRescue ? 0.72f : 1.05f;
                rotorAudio.volume = Mathf.Lerp(rotorAudio.volume, targetVol, Time.deltaTime * 2.2f);
                rotorAudio.pitch = Mathf.Lerp(rotorAudio.pitch, targetPitch, Time.deltaTime * 2.2f);
            }
        }

        private void UpdateLightsAndSearchlight()
        {
            bool rescueOp = state != HelicopterState.FlyingPatrol;

            if (beaconMat != null)
            {
                float pulse = rescueOp
                    ? (Mathf.Sin(Time.time * 10f) > 0.05f ? 3.5f : 0.25f)
                    : (Mathf.Sin(Time.time * 3.5f) > 0.25f ? 2.4f : 0.25f);
                beaconMat.SetColor("_EmissionColor", new Color(1f, 0.12f, 0.08f) * pulse);
            }

            if (searchLight != null)
            {
                searchLight.enabled = rescueOp || WeatherTimeManager.IsNightOrStorm;
                if (searchLight.enabled)
                {
                    if (state == HelicopterState.DescendingToLand || state == HelicopterState.TakingOffToSky)
                    {
                        searchLight.transform.localRotation = Quaternion.Euler(76f, 0f, 0f);
                    }
                    else if (state == HelicopterState.LandedForRescue)
                    {
                        float sweepY = Mathf.Sin(Time.time * 0.9f) * 28f;
                        searchLight.transform.localRotation = Quaternion.Euler(26f, sweepY, 0f);
                    }
                    else
                    {
                        searchLight.transform.localRotation = Quaternion.Euler(64f, Mathf.Sin(Time.time * 1.2f) * 24f, 0f);
                    }
                }
            }

            if (rescueLabel != null)
            {
                rescueLabel.gameObject.SetActive(rescueOp);
                if (Camera.main != null)
                {
                    rescueLabel.transform.LookAt(Camera.main.transform);
                    rescueLabel.transform.Rotate(0f, 180f, 0f);
                }
            }
        }

        private void UpdateFlightStateMachine()
        {
            if (state == HelicopterState.FlyingPatrol)
            {
                // Graceful figure-8 / wide banked sky patrol clearly turning around the campus sky!
                angle += orbitSpeed * Time.deltaTime;
                float rad = angle * Mathf.Deg2Rad;
                float bob = Mathf.Sin(Time.time * 1.15f) * 1.5f;
                Vector3 nextPos = orbitCenter + new Vector3(
                    Mathf.Cos(rad) * orbitRadius,
                    bob,
                    Mathf.Sin(rad) * (orbitRadius * 0.85f)
                );

                Vector3 vel = nextPos - transform.position;
                Vector3 flatVel = new Vector3(vel.x, 0f, vel.z);
                if (flatVel.sqrMagnitude > 0.0004f)
                {
                    Quaternion look = Quaternion.LookRotation(flatVel.normalized, Vector3.up);
                    // Realistic forward pitch (nose slightly down for forward thrust) + smooth inward bank!
                    Quaternion aero = look * Quaternion.Euler(8f, 0f, 18f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, aero, Time.deltaTime * 3.8f);
                }
                transform.position = nextPos;
                return;
            }

            if (state == HelicopterState.DescendingToLand)
            {
                // Smooth 9.5-second spiral approach straight onto the Helipad!
                stateProgress = Mathf.MoveTowards(stateProgress, 1f, Time.deltaTime / 9.5f);
                float smooth = stateProgress * stateProgress * (3f - 2f * stateProgress);

                float spiralT = Mathf.Clamp01(smooth / 0.70f);
                float curRadius = Mathf.Lerp(descentStartRadius, 0f, spiralT);
                float curAlt = Mathf.Lerp(descentStartAlt, 0f, smooth);
                angle += Mathf.Lerp(45f, 8f, spiralT) * Time.deltaTime;

                float rad = angle * Mathf.Deg2Rad;
                Vector3 nextPos = helipadPos + new Vector3(Mathf.Cos(rad) * curRadius, curAlt, Mathf.Sin(rad) * curRadius);

                Vector3 flatMove = nextPos - transform.position;
                flatMove.y = 0f;
                if (flatMove.sqrMagnitude > 0.001f && spiralT < 0.86f)
                {
                    Quaternion look = Quaternion.LookRotation(flatMove.normalized, Vector3.up);
                    float bank = Mathf.Lerp(15f, 0f, spiralT);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look * Quaternion.Euler(4f, 0f, bank), Time.deltaTime * 3.2f);
                }
                else
                {
                    Vector3 faceZone = safeZone != null ? (safeZone.transform.position - helipadPos) : Vector3.forward;
                    faceZone.y = 0f;
                    Quaternion landRot = faceZone.sqrMagnitude > 0.01f
                        ? Quaternion.LookRotation(faceZone.normalized, Vector3.up)
                        : Quaternion.Euler(0f, -35f, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, landRot, Time.deltaTime * 3.8f);
                }

                transform.position = nextPos;

                if (downwashDust != null && curAlt < 7.5f && !downwashDust.isPlaying)
                {
                    downwashDust.Play();
                }

                if (rescueLabel != null)
                {
                    rescueLabel.text = "DRRM AIR RESCUE HELICOPTER\n[LANDING ON GROUND FOR RESCUE...]";
                    rescueLabel.color = new Color(1f, 0.88f, 0.30f);
                }

                if (stateProgress >= 1f)
                {
                    transform.position = helipadPos;
                    state = HelicopterState.LandedForRescue;
                    landedTimer = 0f;
                    if (downwashDust != null) downwashDust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    if (rescueRing != null) rescueRing.SetActive(true);
                    if (rescueLabel != null)
                    {
                        rescueLabel.text = "DRRM AIR RESCUE HELICOPTER\n[LANDED — BRING RESIDENTS HERE TO RESCUE!]";
                        rescueLabel.color = new Color(0.35f, 1f, 0.58f);
                    }
                }
                return;
            }

            if (state == HelicopterState.LandedForRescue)
            {
                landedTimer += Time.deltaTime;

                // Actively rescue any following resident escorted near the landed helicopter!
                bool rescuedSomeoneJustNow = false;
                if (MissionManager.Instance != null)
                {
                    var npcs = MissionManager.Instance.rescueNPCs;
                    for (int i = 0; i < npcs.Count; i++)
                    {
                        RescueNPC npc = npcs[i];
                        if (npc != null && npc.State == NPCState.Following)
                        {
                            float d = Vector3.Distance(npc.transform.position, helipadPos);
                            if (d < 11.5f)
                            {
                                Vector3 boardSlot = helipadPos + new Vector3(Random.Range(-3.2f, 3.2f), -1.2f, Random.Range(-3.2f, 3.2f));
                                boardSlot.y = CharacterWalkUtility.SampleSafeGroundY(boardSlot, helipadPos.y - 1.2f, npc.transform, 1f);
                                npc.MarkRescued(boardSlot);
                                rescuedSomeoneJustNow = true;
                            }
                        }
                    }
                }

                if (rescuedSomeoneJustNow && HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "AIR RESCUE PICKUP COMPLETE!",
                        "Residents safely boarded at the Rescue Helipad! The helicopter will fly back into the sky once clear (press [Y] anytime to recall it)!",
                        false
                    );
                }

                // Stay landed while shaking is active OR while player is actively bringing followers close!
                bool quakeNow = EarthquakeSimulator.Instance != null &&
                                (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);
                bool followersComing = HasFollowingResidents(out _);
                float playerDist = playerTransform != null ? Vector3.Distance(playerTransform.position, helipadPos) : 999f;

                // Once quake ends & no followers are immediately arriving nearby (after 11s on ground), take off and resume sky patrol!
                if (!quakeNow && landedTimer >= 11f && (!followersComing || playerDist > 26f))
                {
                    BeginTakeoffToSky();
                }
                return;
            }

            if (state == HelicopterState.TakingOffToSky)
            {
                // Smooth 6.5-second vertical liftoff & climb back into sky patrol!
                stateProgress = Mathf.MoveTowards(stateProgress, 1f, Time.deltaTime / 6.5f);
                float smooth = stateProgress * stateProgress * (3f - 2f * stateProgress);

                Vector3 climbTop = helipadPos + new Vector3(0f, cruiseAltitudeOffset, 0f);
                Vector3 rejoinPoint = orbitCenter + new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * orbitRadius, 0f, Mathf.Sin(angle * Mathf.Deg2Rad) * (orbitRadius * 0.85f));

                Vector3 nextPos = stateProgress < 0.45f
                    ? Vector3.Lerp(helipadPos, climbTop, Mathf.Clamp01(smooth / 0.45f))
                    : Vector3.Lerp(climbTop, rejoinPoint, Mathf.Clamp01((smooth - 0.45f) / 0.55f));

                Vector3 flatVel = nextPos - transform.position;
                flatVel.y = 0f;
                if (flatVel.sqrMagnitude > 0.001f && stateProgress >= 0.42f)
                {
                    Quaternion look = Quaternion.LookRotation(flatVel.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look * Quaternion.Euler(9f, 0f, 10f), Time.deltaTime * 2.6f);
                }
                else
                {
                    Quaternion hoverSway = Quaternion.Euler(Mathf.Sin(Time.time * 2.4f) * 2.5f, transform.eulerAngles.y, Mathf.Cos(Time.time * 2.0f) * 2.5f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, hoverSway, Time.deltaTime * 2.5f);
                }

                transform.position = nextPos;

                if (downwashDust != null && (nextPos.y - helipadPos.y) > 7.5f && downwashDust.isPlaying)
                {
                    downwashDust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }

                if (rescueLabel != null)
                {
                    rescueLabel.text = "DRRM AIR RESCUE HELICOPTER\n[TAKING OFF — RESUMING SKY PATROL!]";
                    rescueLabel.color = new Color(0.45f, 0.92f, 1f);
                }

                if (stateProgress >= 1f)
                {
                    state = HelicopterState.FlyingPatrol;
                }
            }
        }

        private float SampleHelipadGroundY(Vector3 pos, float fallbackY)
        {
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(pos.x, fallbackY + 12f, pos.z), Vector3.down, 28f, ~(1 << 30), QueryTriggerInteraction.Ignore);
            float best = fallbackY;
            float minDist = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null || hits[i].normal.y < 0.7f) continue;
                float d = Mathf.Abs(hits[i].point.y - fallbackY);
                if (d < minDist)
                {
                    minDist = d;
                    best = hits[i].point.y;
                }
            }
            return best;
        }

        private void BuildDownwashDust(Vector3 padPos)
        {
            GameObject obj = new GameObject("Heli_Downwash_Dust");
            obj.transform.position = padPos;
            downwashDust = obj.AddComponent<ParticleSystem>();
            downwashDust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = downwashDust.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            main.startColor = new Color(0.84f, 0.80f, 0.72f, 0.35f);
            main.maxParticles = 140;

            var em = downwashDust.emission;
            em.rateOverTime = 55f;

            var shape = downwashDust.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 2.6f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var rend = obj.GetComponent<ParticleSystemRenderer>();
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            if (s != null)
            {
                Texture2D puff = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        float dx = (x / 31f) * 2f - 1f;
                        float dy = (y / 31f) * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        puff.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                }
                puff.Apply();

                Material m = new Material(s);
                Color dc = new Color(0.85f, 0.82f, 0.76f, 0.38f);
                m.color = dc;
                m.mainTexture = puff;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", dc);
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", puff);
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
                if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 0f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                rend.sharedMaterial = m;
            }
            downwashDust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void BuildOverheadRescueLabel()
        {
            GameObject lblObj = new GameObject("Heli_Rescue_Label");
            lblObj.transform.SetParent(transform, false);
            lblObj.transform.localPosition = new Vector3(0f, 3.4f, 0f);
            rescueLabel = lblObj.AddComponent<TextMesh>();
            rescueLabel.text = "DRRM AIR RESCUE HELICOPTER";
            Font boldFont = Resources.Load<Font>("Fonts/UI_SegoeBold");
            if (boldFont != null)
            {
                rescueLabel.font = boldFont;
                MeshRenderer mr = lblObj.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = boldFont.material;
            }
            rescueLabel.fontSize = 108;
            rescueLabel.characterSize = 0.047f;
            rescueLabel.anchor = TextAnchor.MiddleCenter;
            rescueLabel.alignment = TextAlignment.Center;
            rescueLabel.fontStyle = boldFont != null ? FontStyle.Normal : FontStyle.Bold;
            rescueLabel.color = new Color(0.35f, 1f, 0.58f);
            lblObj.SetActive(false);
        }

        private void BuildHelipadMarker(Vector3 padPos)
        {
            GameObject pad = new GameObject("DRRM_Rescue_Helipad");
            pad.transform.position = padPos;

            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");

            Material concreteMat = MakePadMat(s, new Color(0.24f, 0.27f, 0.31f));
            Material yellowMat = MakePadMat(s, new Color(0.98f, 0.80f, 0.14f));
            Material whiteMat = MakePadMat(s, new Color(0.95f, 0.97f, 1f));
            Material greenGlowMat = MakePadMat(s, new Color(0.22f, 0.96f, 0.52f));
            greenGlowMat.EnableKeyword("_EMISSION");
            greenGlowMat.SetColor("_EmissionColor", new Color(0.20f, 0.95f, 0.48f) * 1.6f);

            MakePadPart(PrimitiveType.Cylinder, pad.transform, Vector3.zero, new Vector3(9.4f, 0.08f, 9.4f), concreteMat);
            MakePadPart(PrimitiveType.Cylinder, pad.transform, new Vector3(0f, 0.045f, 0f), new Vector3(8.5f, 0.02f, 8.5f), yellowMat);
            MakePadPart(PrimitiveType.Cylinder, pad.transform, new Vector3(0f, 0.055f, 0f), new Vector3(7.6f, 0.02f, 7.6f), concreteMat);

            MakePadPart(PrimitiveType.Cube, pad.transform, new Vector3(-1.35f, 0.075f, 0f), new Vector3(0.55f, 0.03f, 4.2f), whiteMat);
            MakePadPart(PrimitiveType.Cube, pad.transform, new Vector3(1.35f, 0.075f, 0f), new Vector3(0.55f, 0.03f, 4.2f), whiteMat);
            MakePadPart(PrimitiveType.Cube, pad.transform, new Vector3(0f, 0.075f, 0f), new Vector3(2.8f, 0.03f, 0.55f), whiteMat);

            rescueRing = MakePadPart(PrimitiveType.Cylinder, pad.transform, new Vector3(0f, 0.03f, 0f), new Vector3(10.6f, 0.03f, 10.6f), greenGlowMat);
            rescueRing.SetActive(false);
        }

        private GameObject MakePadPart(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            Collider c = g.GetComponent<Collider>();
            if (c != null) Destroy(c);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            Renderer r = g.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return g;
        }

        private Material MakePadMat(Shader s, Color col)
        {
            Material m = new Material(s);
            m.color = col;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            return m;
        }
    }
}
