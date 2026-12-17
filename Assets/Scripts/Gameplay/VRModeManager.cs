using UnityEngine;

namespace EarthquakeSurvival
{
    public enum VRDisplayMode
    {
        Standard = 0,
        VRVisor = 1,
        VRStereoSBS = 2
    }

    /// <summary>
    /// Persistent VR Immersion Mode setting (toggleable on Main Menu OR anytime in-game with [B]):
    /// - Standard: Normal 1st/3rd-person view
    /// - VR Visor: Wide 82° VR FOV, Headset Visor Frame, Head-Bob & full 6-DOF Realistic Earthquake Feeling
    /// - VR Stereo (SBS 3D): True Dual-Camera Stereoscopic Side-by-Side 3D (64mm IPD) + 6-DOF Earthquake Immersion!
    /// </summary>
    public static class VRModeManager
    {
        private const string PrefKey = "DRRM_VRDisplayMode";

        public static VRDisplayMode CurrentMode
        {
            get => (VRDisplayMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 2);
            set
            {
                PlayerPrefs.SetInt(PrefKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static bool IsVRActive => CurrentMode != VRDisplayMode.Standard;
        public static bool IsStereoSBS => CurrentMode == VRDisplayMode.VRStereoSBS;

        public static void CycleMode()
        {
            CurrentMode = (VRDisplayMode)(((int)CurrentMode + 1) % 3);
        }

        public static string DisplayName => CurrentMode switch
        {
            VRDisplayMode.VRVisor => "VR VISOR (6-DOF QUAKE FEEL)",
            VRDisplayMode.VRStereoSBS => "VR STEREO 3D (SBS HEADSET)",
            _ => "OFF (STANDARD 3D)"
        };

        public static string ShortHUDLabel => CurrentMode switch
        {
            VRDisplayMode.VRVisor => "[B] VR VISOR: ON (6-DOF)",
            VRDisplayMode.VRStereoSBS => "[B] VR STEREO SBS: ON",
            _ => "[B] VR MODE: OFF"
        };

        public static Color ButtonColor => CurrentMode switch
        {
            VRDisplayMode.VRVisor => new Color(0.10f, 0.56f, 0.72f),
            VRDisplayMode.VRStereoSBS => new Color(0.56f, 0.22f, 0.78f),
            _ => new Color(0.24f, 0.34f, 0.44f)
        };
    }
}
