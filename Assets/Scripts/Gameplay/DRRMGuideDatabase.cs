using UnityEngine.SceneManagement;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Official PHIVOLCS & NDRRMC "DO's and DON'Ts" Reference Guide tailored per location,
    /// displayed clearly after both WINNING (Victory Screen) and DYING (Game Over Screen).
    /// </summary>
    public static class DRRMGuideDatabase
    {
        public static string GetDosAndDontsForActiveScene()
        {
            return GetDosAndDonts(SceneManager.GetActiveScene().name);
        }

        public static string GetDosAndDonts(string sceneName)
        {
            switch (sceneName)
            {
                case "Level_School":
                    return
                        "PHIVOLCS & NDRRMC — SCHOOL DO's:\n" +
                        "  [DO] DUCK, COVER & HOLD immediately under sturdy student or teacher desks.\n" +
                        "  [DO] Use STAIRS calmly in line to reach the open School Courtyard.\n" +
                        "  [DO] Stay upwind of Science Lab chemical spills & assist injured classmates.\n\n" +
                        "PHIVOLCS & NDRRMC — SCHOOL DON'Ts:\n" +
                        "  [DON'T] Run outside while shaking — falling glass & masonry kill.\n" +
                        "  [DON'T] Use the school elevator or stand near tall lockers/windows.\n" +
                        "  [DON'T] Go back inside classrooms for bags before All-Clear.";

                case "Level_Mall":
                    return
                        "PHIVOLCS & NDRRMC — SHOPPING MALL DO's:\n" +
                        "  [DO] Shelter beside a reinforced concrete pillar or heavy food court table.\n" +
                        "  [DO] Evacuate via green FIRE EXITS to the open Parking Lot assembly.\n" +
                        "  [DO] Calm panicked shoppers and carry lost children or elderly safely.\n\n" +
                        "PHIVOLCS & NDRRMC — SHOPPING MALL DON'Ts:\n" +
                        "  [DON'T] Stand under glass skylights, chandeliers, or tall display shelves.\n" +
                        "  [DON'T] Use glass elevators or crowd onto stopped escalators.\n" +
                        "  [DON'T] Linger under cracked concrete mall awnings or billboards.";

                case "Level_Office":
                    return
                        "PHIVOLCS & NDRRMC — OFFICE / HIGH-RISE DO's:\n" +
                        "  [DO] Drop under heavy steel desks or against the concrete stairwell core.\n" +
                        "  [DO] Descend calmly via the Emergency Stairwell to the open City Park.\n" +
                        "  [DO] Use battery Flashlights [F] during blackouts & watch for aftershocks.\n\n" +
                        "PHIVOLCS & NDRRMC — OFFICE / HIGH-RISE DON'Ts:\n" +
                        "  [DON'T] Ever use high-rise elevators during or after an earthquake.\n" +
                        "  [DON'T] Stand near glass curtain walls, skyscraper sidewalks, or arcing servers.\n" +
                        "  [DON'T] Light matches or candles during a building power outage.";

                case "Level_RoadBridge":
                    return
                        "PHIVOLCS & NDRRMC — ROAD / BRIDGE DO's:\n" +
                        "  [DO] Pull over clear of bridges/overpasses/wires, set handbrake & stay low.\n" +
                        "  [DO] Cross damaged bridges carefully on intact walkways to open ground.\n" +
                        "  [DO] Stay 10m+ away from downed power lines and mark buckled road gaps.\n\n" +
                        "PHIVOLCS & NDRRMC — ROAD / BRIDGE DON'Ts:\n" +
                        "  [DON'T] Stop under bridges, highway gantries, or swaying steel towers.\n" +
                        "  [DON'T] Walk across buckled expansion joints or touch hanging wires.\n" +
                        "  [DON'T] Race vehicles across a bridge during shaking or aftershocks.";

                case "Level_Seaside":
                    return
                        "PHIVOLCS & NDRRMC — SEASIDE & TSUNAMI DO's:\n" +
                        "  [DO] Know SHAKE-DROP-ROAR: strong quake + receding sea + roar = TSUNAMI!\n" +
                        "  [DO] Sprint IMMEDIATELY uphill/inland to High Ground (+7.5m Safe Zone).\n" +
                        "  [DO] Stay on High Ground until official PHIVOLCS/NDRRMC All-Clear!\n\n" +
                        "PHIVOLCS & NDRRMC — SEASIDE & TSUNAMI DON'Ts:\n" +
                        "  [DON'T] Go to the beach or wooden pier to watch incoming tsunami waves.\n" +
                        "  [DON'T] Run back down for belongings — tsunamis strike in multiple waves!\n" +
                        "  [DON'T] Step into tsunami floodwater near downed electric poles.";

                default:
                    return
                        "PHIVOLCS & NDRRMC — HOME & BARANGAY DO's:\n" +
                        "  [DO] Pack a 72-hour Go-Bag (Water, Food, First-Aid, Flashlight, Whistle).\n" +
                        "  [DO] DUCK, COVER & HOLD immediately under a sturdy table or interior wall.\n" +
                        "  [DO] Shut off main Gas & Breaker when safe, then evacuate to open ground.\n\n" +
                        "PHIVOLCS & NDRRMC — HOME & BARANGAY DON'Ts:\n" +
                        "  [DON'T] Rush outside during shaking — falling glass & roofs are lethal.\n" +
                        "  [DON'T] Use elevators, candles/open flames, or re-enter cracked homes.\n" +
                        "  [DON'T] Ignore unpredictable aftershocks, landslides, or downed wires.";
            }
        }
    }
}
