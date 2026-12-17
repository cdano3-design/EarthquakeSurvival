using UnityEngine;
using UnityEngine.SceneManagement;

namespace EarthquakeSurvival
{
    public struct LocationInfo
    {
        public int index;
        public string sceneName;
        public string displayName;
        public string shortTag;
        public string subtitle;
        public string hazardsSummary;
        public string safeSpotsSummary;
        public string description;
        public Color accentColor;
    }

    /// <summary>
    /// Central registry of all 6 playable Earthquake Survival Locations / Levels,
    /// each with its own distinct HAZARDS and SAFE SPOTS.
    /// </summary>
    public static class LevelManager
    {
        public static readonly LocationInfo[] Locations =
        {
            new LocationInfo
            {
                index = 0,
                sceneName = "EarthquakeSurvival",
                displayName = "LEVEL 1: HOUSE & BARANGAY",
                shortTag = "HOUSE",
                subtitle = "Family Home & Neighborhood Evacuation",
                hazardsSummary = "HAZARDS: Gas Stove Leak • Falling Ceiling/TV/Shelf • Shattering Windows • Landslide Ridge",
                safeSpotsSummary = "SAFE SPOTS: Sturdy Dining Table • Interior Load-Bearing Hallway Wall • Barangay Center",
                description = "Drop under your heavy dining table or interior hallway wall, shut off the kitchen gas/breaker, and evacuate to the Barangay Center.",
                accentColor = new Color(0.18f, 0.72f, 0.42f)
            },
            new LocationInfo
            {
                index = 1,
                sceneName = "Level_School",
                displayName = "LEVEL 2: SCHOOL CAMPUS",
                shortTag = "SCHOOL",
                subtitle = "Classroom Quake Drill & Courtyard Rescue",
                hazardsSummary = "HAZARDS: Science Lab Chemical Spill • Tipping Lockers • Falling Lights • School Elevator",
                safeSpotsSummary = "SAFE SPOTS: Sturdy Student Desk • Heavy Teacher's Desk • Open School Courtyard",
                description = "Perform the school Drop-Cover-Hold drill under desks, avoid the Science Lab chemical spill & tipping lockers, and assemble in the open courtyard.",
                accentColor = new Color(0.22f, 0.56f, 0.88f)
            },
            new LocationInfo
            {
                index = 2,
                sceneName = "Level_Mall",
                displayName = "LEVEL 3: SHOPPING MALL",
                shortTag = "MALL",
                subtitle = "Glass Atrium, Storefronts & Parking Lot Assembly",
                hazardsSummary = "HAZARDS: Shattering Atrium Skylight • Stopped Escalator/Elevator • Falling Retail Shelves",
                safeSpotsSummary = "SAFE SPOTS: Reinforced Concrete Atrium Pillar • Heavy Food Court Table • Open Parking Lot",
                description = "Get out from under the shattering glass skylight! Shelter beside a reinforced pillar or food court table, skip escalators/elevators, and exit to the parking lot.",
                accentColor = new Color(0.84f, 0.48f, 0.16f)
            },
            new LocationInfo
            {
                index = 3,
                sceneName = "Level_Office",
                displayName = "LEVEL 4: OFFICE / TALL BUILDING",
                shortTag = "OFFICE",
                subtitle = "High-Rise Tower Floor & Street Plaza Evacuation",
                hazardsSummary = "HAZARDS: Falling Skyscraper Curtain Glass • Arcing Server Racks • Filing Cabinets • Tower Elevators",
                safeSpotsSummary = "SAFE SPOTS: Steel Conference Desk • Reinforced Stairwell Core Wall • Open City Park",
                description = "Take cover under the conference desk or interior stairwell core away from shattering glass walls & arcing servers, then evacuate via stairs to City Park.",
                accentColor = new Color(0.46f, 0.38f, 0.82f)
            },
            new LocationInfo
            {
                index = 4,
                sceneName = "Level_RoadBridge",
                displayName = "LEVEL 5: ROAD / BRIDGE",
                shortTag = "BRIDGE",
                subtitle = "Highway Overpass & River Bridge Emergency",
                hazardsSummary = "HAZARDS: Collapsing Overhead Gantry • Buckled Bridge Expansion Gap • Swaying Live Highway Wires",
                safeSpotsSummary = "SAFE SPOTS: Open Clear Highway Shoulder • Inside Pulled-Over Vehicle • South Staging Plaza",
                description = "Pull over clear of bridge towers & power lines (stay inside your vehicle or crouch on the open shoulder), avoid buckled bridge gaps, and cross safely.",
                accentColor = new Color(0.76f, 0.60f, 0.16f)
            },
            new LocationInfo
            {
                index = 5,
                sceneName = "Level_Seaside",
                displayName = "LEVEL 6: SEASIDE (TSUNAMI)",
                shortTag = "SEASIDE",
                subtitle = "Coastal Quake & Rising Tsunami Highland Escape",
                hazardsSummary = "HAZARDS: Rising Tsunami Wave Surge • Collapsing Pier Undertow • Cliff Rockfall • Wet Live Wires",
                safeSpotsSummary = "SAFE SPOTS: Sturdy Cottage Table (Quake) • Highland Tsunami Safe Zone (+7.5m High Ground)",
                description = "Drop under the cottage table during the quake, then immediately outrun the rising tsunami wave UP the concrete evacuation ramp to +7.5m High Ground!",
                accentColor = new Color(0.10f, 0.64f, 0.78f)
            }
        };

        public static int SelectedLevelIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("DRRM_SelectedLevel", 0), 0, Locations.Length - 1);
            set
            {
                PlayerPrefs.SetInt("DRRM_SelectedLevel", Mathf.Clamp(value, 0, Locations.Length - 1));
                PlayerPrefs.Save();
            }
        }

        public static LocationInfo CurrentSelected => Locations[SelectedLevelIndex];

        public static LocationInfo GetBySceneName(string sceneName)
        {
            for (int i = 0; i < Locations.Length; i++)
            {
                if (Locations[i].sceneName == sceneName) return Locations[i];
            }
            return Locations[0];
        }

        public static int GetIndexBySceneName(string sceneName)
        {
            for (int i = 0; i < Locations.Length; i++)
            {
                if (Locations[i].sceneName == sceneName) return i;
            }
            return 0;
        }

        public static bool HasNextLocation(string currentSceneName)
        {
            int idx = GetIndexBySceneName(currentSceneName);
            return idx >= 0 && idx < Locations.Length - 1;
        }

        public static LocationInfo GetNextLocation(string currentSceneName)
        {
            int idx = GetIndexBySceneName(currentSceneName);
            int next = Mathf.Clamp(idx + 1, 0, Locations.Length - 1);
            return Locations[next];
        }

        public static void LoadLocation(int index)
        {
            SelectedLevelIndex = index;
            Time.timeScale = 1f;
            SceneManager.LoadScene(Locations[SelectedLevelIndex].sceneName);
        }

        public static void LoadNextLocation(string currentSceneName)
        {
            int nextIdx = GetIndexBySceneName(currentSceneName) + 1;
            if (nextIdx < Locations.Length)
            {
                LoadLocation(nextIdx);
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("MainMenu");
            }
        }
    }
}
