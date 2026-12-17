using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Conducts the morning Philippine National Anthem ("Lupang Hinirang") Flag Ceremony
    /// inside Level_School during Mission 1 (Preparedness) BEFORE the earthquake strikes:
    /// - Plays the instrumental "Lupang Hinirang" over the school PA system (muting ambient BGM cleanly)
    /// - Signals all classroom & campus students/teachers to stand at attention facing the Philippine Flag
    ///   with their right hand placed respectfully over their heart
    /// - Immediately stops the anthem and releases everyone into Drop, Cover, and Hold On when the earthquake begins!
    /// </summary>
    public class SchoolFlagCeremonyController : MonoBehaviour
    {
        public static SchoolFlagCeremonyController Instance { get; private set; }

        [Header("Philippine National Anthem Audio")]
        public AudioClip anthemClip;
        [Range(0f, 1f)] public float anthemVolume = 0.76f;

        [Header("Philippine Flag Positions")]
        public Vector3 classroomFlagPos = new Vector3(-7.75f, 0.12f, 5.45f);
        public Vector3 courtyardFlagPos = new Vector3(0f, 0.08f, -21.5f);

        private AudioSource anthemSource;
        private bool ceremonyActive = true;
        private bool anthemStarted;
        private bool bannerShown;

        public static bool IsFlagCeremonyActive => Instance != null && Instance.ceremonyActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ceremonyActive = true;

            anthemSource = gameObject.AddComponent<AudioSource>();
            anthemSource.playOnAwake = false;
            anthemSource.loop = true;
            anthemSource.spatialBlend = 0f;
            anthemSource.volume = anthemVolume;
            anthemSource.clip = anthemClip;
        }

        private void OnDestroy()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetBGMOverrideMuted(false);
            }
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!ceremonyActive) return;

            bool quakeStarted = EarthquakeSimulator.Instance != null &&
                                (EarthquakeSimulator.Instance.HasEarthquakeStarted || EarthquakeSimulator.Instance.IsAnyShakingActive);
            bool pastPrepMission = MissionManager.Instance != null &&
                                   MissionManager.Instance.CurrentMission > MissionPhase.Mission1_Preparedness;

            if (quakeStarted || pastPrepMission)
            {
                StopCeremonyForEmergency();
                return;
            }

            bool gameplayActive = GameManager.Instance == null || GameManager.Instance.IsGameplayActive;
            if (!gameplayActive)
            {
                if (anthemSource != null && anthemSource.isPlaying)
                {
                    anthemSource.Pause();
                }
                return;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetBGMOverrideMuted(true);
            }

            if (anthemSource != null && anthemClip != null)
            {
                if (anthemSource.clip != anthemClip) anthemSource.clip = anthemClip;
                anthemSource.volume = anthemVolume;
                if (!anthemStarted)
                {
                    anthemSource.Play();
                    anthemStarted = true;
                }
                else if (!anthemSource.isPlaying)
                {
                    anthemSource.UnPause();
                }
            }

            if (!bannerShown && HUDManager.Instance != null && Time.timeSinceLevelLoad > 1.2f)
            {
                bannerShown = true;
                HUDManager.Instance.ShowSafetyTip(
                    "MORNING FLAG CEREMONY — LUPANG HINIRANG",
                    "The Philippine National Anthem is playing! Students stand at attention facing the flag with their right hand over their heart. Gather your 4 emergency supplies quietly!",
                    false
                );
            }
        }

        public void StopCeremonyForEmergency()
        {
            if (!ceremonyActive) return;
            ceremonyActive = false;

            if (anthemSource != null && anthemSource.isPlaying)
            {
                anthemSource.Stop();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetBGMOverrideMuted(false);
            }
        }

        /// <summary>
        /// Indoor Room 204 students face the classroom Philippine Flag stand;
        /// outdoor courtyard & campus students face the grand center campus Philippine Flagpole!
        /// </summary>
        public Vector3 GetNearestFlagTarget(Vector3 npcWorldPos)
        {
            bool insideClassroom = npcWorldPos.z > -6.5f && npcWorldPos.z < 9.5f && Mathf.Abs(npcWorldPos.x) < 10.5f;
            return insideClassroom ? classroomFlagPos : courtyardFlagPos;
        }
    }
}
