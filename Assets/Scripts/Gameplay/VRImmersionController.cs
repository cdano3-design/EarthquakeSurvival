using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Realistic VR Immersion & 6-DOF Earthquake Feeling Controller!
    /// Toggleable anytime via [B] key or Main Menu VR Mode button:
    /// - VR VISOR: Wide 82° VR FOV, curved VR headset peripheral visor frame, natural head-bob/banking,
    ///   comfort snap-turns ([Left]/[Right] arrows), and full 6-DOF P-Wave/S-Wave rotational horizon roll,
    ///   vertical floor-drop jolts, and standing balance-loss stagger during earthquakes!
    /// - VR STEREO (SBS 3D): Real Dual-Camera Side-by-Side 3D with 64mm IPD Left & Right Eye VR Cameras!
    /// </summary>
    public class VRImmersionController : MonoBehaviour
    {
        public static VRImmersionController Instance { get; private set; }

        [Header("VR Optical Settings")]
        public float standardFOV = 65f;
        public float vrFOV = 82f;
        public float interpupillaryDistance = 0.064f; // Real human 64mm stereo IPD!
        public float snapTurnAngle = 30f;

        private PlayerController playerController;
        private Camera mainCamera;
        private Camera vrLeftEyeCam;
        private Camera vrRightEyeCam;
        private float headBobPhase;
        private float currentRoll;
        private float currentPitchTilt;
        private Vector3 currentStumbleVelocity;

        public Vector3 CurrentStumbleVelocity => currentStumbleVelocity;

        private void Awake()
        {
            Instance = this;
            playerController = GetComponent<PlayerController>();
        }

        private void Start()
        {
            mainCamera = GetComponentInChildren<Camera>();
            CreateStereoEyeCameras();
            ApplyVRMode(false);
        }

        private void CreateStereoEyeCameras()
        {
            if (mainCamera == null) return;

            vrLeftEyeCam = CreateEyeCamera("VR_LeftEye_Camera", -interpupillaryDistance * 0.5f, new Rect(0f, 0f, 0.5f, 1f));
            vrRightEyeCam = CreateEyeCamera("VR_RightEye_Camera", interpupillaryDistance * 0.5f, new Rect(0.5f, 0f, 0.5f, 1f));
        }

        private Camera CreateEyeCamera(string camName, float localOffsetX, Rect viewportRect)
        {
            GameObject eyeObj = new GameObject(camName);
            eyeObj.transform.SetParent(mainCamera.transform, false);
            eyeObj.transform.localPosition = new Vector3(localOffsetX, 0f, 0f);
            eyeObj.transform.localRotation = Quaternion.identity;

            Camera eyeCam = eyeObj.AddComponent<Camera>();
            eyeCam.fieldOfView = vrFOV;
            eyeCam.nearClipPlane = 0.10f;
            eyeCam.farClipPlane = mainCamera.farClipPlane;
            eyeCam.clearFlags = CameraClearFlags.Skybox;
            eyeCam.cullingMask = mainCamera.cullingMask;
            eyeCam.rect = viewportRect;
            eyeCam.depth = mainCamera.depth + 1f;
            eyeObj.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            eyeObj.SetActive(false);
            return eyeCam;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            // Toggle VR Mode anytime with [B]
            if (Input.GetKeyDown(KeyCode.B))
            {
                VRModeManager.CycleMode();
                ApplyVRMode(true);
            }

            // VR Comfort Snap-Turn with Left / Right Arrow keys when VR Mode is active
            if (VRModeManager.IsVRActive && playerController != null)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow))
                {
                    transform.Rotate(Vector3.up, -snapTurnAngle);
                }
                else if (Input.GetKeyDown(KeyCode.RightArrow))
                {
                    transform.Rotate(Vector3.up, snapTurnAngle);
                }
            }

            Update6DOFEarthquakeAndHeadMotion();
        }

        public void ApplyVRMode(bool showNotification)
        {
            VRDisplayMode mode = VRModeManager.CurrentMode;
            bool vrOn = VRModeManager.IsVRActive;
            bool stereoOn = VRModeManager.IsStereoSBS;

            // Force First-Person when entering VR Mode for maximum physical presence!
            if (vrOn && playerController != null && playerController.IsThirdPerson)
            {
                playerController.ForceFirstPerson();
            }

            if (mainCamera != null)
            {
                mainCamera.fieldOfView = vrOn ? vrFOV : standardFOV;
                // In Stereo SBS mode, Left & Right eye cameras render the split screen; disable mainCam rendering cleanly
                mainCamera.enabled = !stereoOn;
            }

            if (vrLeftEyeCam != null) vrLeftEyeCam.gameObject.SetActive(stereoOn);
            if (vrRightEyeCam != null) vrRightEyeCam.gameObject.SetActive(stereoOn);

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.UpdateVRModeOverlay(mode);
                if (showNotification)
                {
                    string tip = mode == VRDisplayMode.VRVisor
                        ? "VR VISOR ACTIVE! Wide 82° FOV + full 6-DOF P-Wave/S-Wave horizon roll, vertical jolts & standing stumble! Press [C] to Drop-Cover-Hold, [Left/Right] for snap-turn, [B] to cycle!"
                        : mode == VRDisplayMode.VRStereoSBS
                            ? "VR STEREO 3D (SBS) ACTIVE! True dual-eye 64mm IPD stereoscopic rendering for VR headsets & viewers! Press [B] anytime to return to Standard 3D."
                            : "Standard 3D Camera Mode restored. Press [B] anytime to enable VR Immersion Mode!";
                    HUDManager.Instance.ShowSafetyTip($"VR MODE: {VRModeManager.DisplayName}", tip, false);
                }
            }
        }

        private void Update6DOFEarthquakeAndHeadMotion()
        {
            if (playerController == null) return;

            bool vrOn = VRModeManager.IsVRActive;
            bool quakeActive = EarthquakeSimulator.Instance != null &&
                               (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);
            float quakeIntensity = quakeActive ? EarthquakeSimulator.Instance.CurrentIntensity : 0f;
            bool covered = playerController.IsTakingCover;

            float targetRoll = 0f;
            float targetPitchTilt = 0f;
            Vector3 bobOffset = Vector3.zero;
            currentStumbleVelocity = Vector3.zero;

            // 1. Natural VR Head-Bob & Strafe Banking while moving
            if (vrOn && !covered && playerController.IsGrounded && playerController.CurrentHorizontalSpeed > 0.3f)
            {
                float spd = playerController.CurrentHorizontalSpeed;
                headBobPhase += Time.deltaTime * (spd * 1.85f);
                bobOffset = new Vector3(
                    Mathf.Cos(headBobPhase * 0.5f) * 0.028f,
                    Mathf.Abs(Mathf.Sin(headBobPhase)) * (spd > 6.5f ? 0.068f : 0.042f),
                    0f
                );
                float strafe = Input.GetAxisRaw("Horizontal");
                targetRoll += -strafe * 1.8f;
            }

            // 2. ULTRA-REALISTIC 6-DOF EARTHQUAKE FEELING (P-Wave vertical jolt + S-Wave rolling horizon + standing stumble!)
            if (quakeActive && quakeIntensity > 0.02f)
            {
                float vrBoost = vrOn ? 1.85f : 0.70f;
                float coverDamp = covered ? 0.38f : 1.0f;
                float scale = quakeIntensity * vrBoost * coverDamp;

                // S-Wave rolling side-to-side horizon tilt + pitch surge
                float rollWave = (Mathf.PerlinNoise(Time.time * 4.2f, 2.7f) - 0.5f) * 2f * 4.8f * scale;
                float pitchWave = (Mathf.PerlinNoise(8.1f, Time.time * 5.0f) - 0.5f) * 2f * 3.4f * scale;
                // Sudden high-frequency P-Wave vertical floor jolt!
                float pWaveJolt = Mathf.Sin(Time.time * 31f) * 0.06f * scale;

                targetRoll += rollWave;
                targetPitchTilt += pitchWave;
                bobOffset.y += pWaveJolt;

                // Realistic Standing Balance Loss / Stagger when trying to walk upright during a violent quake!
                if (!covered && quakeIntensity > 0.35f)
                {
                    float stumblePower = (vrOn ? 2.4f : 1.15f) * quakeIntensity;
                    float sx = (Mathf.PerlinNoise(Time.time * 2.8f, 11.4f) - 0.5f) * 2f * stumblePower;
                    float sz = (Mathf.PerlinNoise(19.2f, Time.time * 2.8f) - 0.5f) * 2f * stumblePower;
                    currentStumbleVelocity = new Vector3(sx, 0f, sz);
                }
            }

            currentRoll = Mathf.Lerp(currentRoll, targetRoll, Time.deltaTime * 11f);
            currentPitchTilt = Mathf.Lerp(currentPitchTilt, targetPitchTilt, Time.deltaTime * 11f);

            playerController.SetVRHeadMotion(new Vector3(currentPitchTilt, 0f, currentRoll), bobOffset);
        }
    }
}
