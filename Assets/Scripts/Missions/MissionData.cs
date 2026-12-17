using System;

namespace EarthquakeSurvival
{
    public enum MissionPhase
    {
        Mission1_Preparedness = 1,
        Mission2_EarthquakeAlert = 2,
        Mission3_Evacuation = 3,
        Mission4_RescueCommunity = 4,
        Mission5_ReliefLogistics = 5,
        Mission6_HazardInspection = 6,
        AllCompleted = 7
    }

    [Serializable]
    public struct MissionInfo
    {
        public MissionPhase phase;
        public string title;
        public string description;
        public string safetyTipTitle;
        public string safetyTipBody;
    }
}
