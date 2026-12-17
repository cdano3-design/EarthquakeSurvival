using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Per-Location PHIVOLCS & NDRRMC 5-Question Certification Quiz presented after each of the 6 levels:
    /// House, School, Mall, Office / Tall Building, Road / Bridge, and Seaside (Tsunami).
    /// Supports BOTH mouse clicks AND keyboard shortcuts ([1]/[2]/[3] or [A]/[B]/[C], plus [Enter]/[Space]/[E]).
    /// </summary>
    public class DRRMQuizUI : MonoBehaviour
    {
        public static DRRMQuizUI Instance { get; private set; }

        private struct QuizQuestion
        {
            public string prompt;
            public string[] choices;
            public int correctIndex;
            public string explanation;
        }

        [Header("UI References")]
        public GameObject quizPanel;
        public Text progressText;
        public Image progressFillBar;
        public Text scoreBadgeText;
        public Text questionText;
        public Button[] choiceButtons;
        public Text[] choiceLabels;
        public Image[] choiceBackgrounds;
        public Image feedbackBackground;
        public Text feedbackText;
        public Button nextButton;
        public Text nextButtonLabel;

        private QuizQuestion[] questions;
        private string activeLocationTag = "HOUSE";
        private int currentIndex;
        private int correctCount;
        private bool answeredCurrent;
        private bool quizOpen;

        private readonly Color defaultChoiceColor = new Color(0.14f, 0.24f, 0.36f, 0.96f);
        private readonly Color correctColor = new Color(0.12f, 0.62f, 0.34f, 0.98f);
        private readonly Color wrongColor = new Color(0.72f, 0.18f, 0.18f, 0.98f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeQuestionsForCurrentLocation();
        }

        private void Start()
        {
            if (quizPanel != null) quizPanel.SetActive(false);

            if (choiceButtons != null)
            {
                for (int i = 0; i < choiceButtons.Length; i++)
                {
                    int captured = i;
                    if (choiceButtons[i] != null)
                    {
                        choiceButtons[i].onClick.AddListener(() => OnChoiceSelected(captured));
                    }
                }
            }

            if (nextButton != null)
            {
                nextButton.onClick.AddListener(OnNextClicked);
            }
        }

        private void Update()
        {
            if (!quizOpen) return;

            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;

            if (!answeredCurrent)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1) || Input.GetKeyDown(KeyCode.A))
                    OnChoiceSelected(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2) || Input.GetKeyDown(KeyCode.B))
                    OnChoiceSelected(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3) || Input.GetKeyDown(KeyCode.C))
                    OnChoiceSelected(2);
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E))
                    OnNextClicked();
            }
        }

        private void InitializeQuestionsForCurrentLocation()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            LocationInfo loc = LevelManager.GetBySceneName(sceneName);
            activeLocationTag = loc.shortTag;

            switch (sceneName)
            {
                case "Level_School":
                    questions = GetSchoolQuestions();
                    break;
                case "Level_Mall":
                    questions = GetMallQuestions();
                    break;
                case "Level_Office":
                    questions = GetOfficeQuestions();
                    break;
                case "Level_RoadBridge":
                    questions = GetRoadBridgeQuestions();
                    break;
                case "Level_Seaside":
                    questions = GetSeasideTsunamiQuestions();
                    break;
                default:
                    questions = GetHouseQuestions();
                    break;
            }
        }

        private QuizQuestion[] GetHouseQuestions() => new[]
        {
            new QuizQuestion
            {
                prompt = "1. [NDRRMC PREPAREDNESS] How many days of clean water, food, and medicine should your family Emergency Go-Bag hold?",
                choices = new[]
                {
                    "[1] A) At least 3 days (72 hours) of water, ready-to-eat food, flashlight, whistle & first-aid",
                    "[2] B) Only 2 hours of snacks until traffic resumes",
                    "[3] C) Only cash and phone chargers without water or bandages"
                },
                correctIndex = 0,
                explanation = "NDRRMC Tip: Always prepare a 72-hour (3-day) Go-Bag with drinking water, non-perishable food, flashlight, whistle, and first-aid kit!"
            },
            new QuizQuestion
            {
                prompt = "2. [PHIVOLCS RESPONSE] Shaking violently starts inside your house and lights cut out. What should you do IMMEDIATELY?",
                choices = new[]
                {
                    "[1] A) Rush outside through the front door while walls are shaking",
                    "[2] B) DUCK, COVER, AND HOLD under a sturdy dining table (or interior load-bearing wall) and use a flashlight",
                    "[3] C) Light a match or candle to check for fallen items"
                },
                correctIndex = 1,
                explanation = "PHIVOLCS Tip: Immediately perform DUCK, COVER, AND HOLD indoors! Rushing out risks falling glass/debris, and open flames ignite gas leaks!"
            },
            new QuizQuestion
            {
                prompt = "3. [NDRRMC FIRE SAFETY] Before leaving your house once shaking stops, what kitchen/utility step prevents post-quake fires?",
                choices = new[]
                {
                    "[1] A) Turn off the main LPG gas valve and electrical circuit breaker if safe",
                    "[2] B) Test the stove burner with a lighter to see if gas still flows",
                    "[3] C) Leave the breaker and appliances on so lights return automatically"
                },
                correctIndex = 0,
                explanation = "NDRRMC Tip: Shutting off the main gas valve and circuit breaker prevents deadly secondary fires from ruptured pipes or shorted wires."
            },
            new QuizQuestion
            {
                prompt = "4. [PHIVOLCS LANDSLIDE & COASTAL SAFETY] Your barangay borders steep mountains and the sea. After a strong quake, what must you avoid?",
                choices = new[]
                {
                    "[1] A) Open evacuation fields far from buildings and trees",
                    "[2] B) Steep landslide-prone slopes, low shorelines, downed power lines, and cracked walls",
                    "[3] C) Marked barangay evacuation routes"
                },
                correctIndex = 1,
                explanation = "PHIVOLCS Tip: Strong earthquakes trigger landslides on steep ridges and tsunamis along coasts — always stay clear of slopes, shores, and live wires."
            },
            new QuizQuestion
            {
                prompt = "5. [NDRRMC COMMUNITY RESCUE] Why should you blow 3 sharp blasts on a rescue whistle if searching for or trapped under rubble?",
                choices = new[]
                {
                    "[1] A) Whistle blasts carry much farther than shouting and conserve oxygen/energy",
                    "[2] B) To scare away aftershocks from hitting the barangay",
                    "[3] C) Shouting continuously is always safer than using a whistle"
                },
                correctIndex = 0,
                explanation = "NDRRMC Tip: Three whistle blasts are the universal distress signal — loud, clear through concrete debris, and prevents inhaling dust from shouting!"
            }
        };

        private QuizQuestion[] GetSchoolQuestions() => new[]
        {
            new QuizQuestion
            {
                prompt = "1. [PHIVOLCS SCHOOL DRILL] The classroom begins shaking during class. Where is the safest immediate Safe Spot?",
                choices = new[]
                {
                    "[1] A) Under your sturdy student desk or teacher's desk, gripping the legs away from windows",
                    "[2] B) Standing beside the tall metal lockers and classroom glass windows",
                    "[3] C) Running immediately into the crowded hallway while shaking continues"
                },
                correctIndex = 0,
                explanation = "PHIVOLCS Tip: During school drills, immediately DUCK under a sturdy desk, COVER your head/neck, and HOLD the desk legs until shaking stops!"
            },
            new QuizQuestion
            {
                prompt = "2. [NDRRMC CAMPUS EVACUATION] After shaking stops, how should students and teachers leave a multi-story school building?",
                choices = new[]
                {
                    "[1] A) Ride the school elevator to get downstairs faster",
                    "[2] B) Walk briskly and calmly in line using the STAIRS, protecting heads with bags/arms to the open courtyard",
                    "[3] C) Go back inside to retrieve books and laptops first"
                },
                correctIndex = 1,
                explanation = "NDRRMC Tip: NEVER use elevators after an earthquake! Evacuate calmly via stairs following the 'Don't Run, Don't Push, Don't Talk, Don't Return' rule."
            },
            new QuizQuestion
            {
                prompt = "3. [PHIVOLCS SCHOOL HAZARD] A Science Lab chemical spill is leaking outside the laboratory wing. What should you do?",
                choices = new[]
                {
                    "[1] A) Walk through the puddle quickly to take a shortcut",
                    "[2] B) Stay well upwind, keep clear of toxic fumes, and alert DRRM/school officers immediately",
                    "[3] C) Pour drinking water directly on unknown lab chemicals"
                },
                correctIndex = 1,
                explanation = "NDRRMC Tip: Broken lab glassware can mix hazardous chemicals — stay upwind, avoid fumes, and report spills to trained responders."
            },
            new QuizQuestion
            {
                prompt = "4. [PHIVOLCS AFTERSHOCKS] A sudden unpredictable aftershock hits while walking across campus. What should you do?",
                choices = new[]
                {
                    "[1] A) Sprint straight under the concrete overhang of the cracked Science Wing",
                    "[2] B) Immediately DROP, COVER, AND HOLD ON in open ground away from buildings and poles",
                    "[3] C) Stand still beside a leaning electric pole"
                },
                correctIndex = 1,
                explanation = "PHIVOLCS Tip: Unpredictable aftershocks can collapse weakened structures — drop low immediately in clear open space!"
            },
            new QuizQuestion
            {
                prompt = "5. [NDRRMC INCLUSIVE RESCUE] A younger kindergartner freezes in fear and a classmate twists an ankle. What is the right action?",
                choices = new[]
                {
                    "[1] A) Carry or assist injured/frightened classmates safely to the Courtyard Evacuation Center",
                    "[2] B) Leave them near the playground until the next school day",
                    "[3] C) Tell them to wait inside the damaged classroom"
                },
                correctIndex = 0,
                explanation = "NDRRMC Tip: Always assist vulnerable people — children, injured classmates, and elderly — to reach the official assembly safe zone."
            }
        };

        private QuizQuestion[] GetMallQuestions() => new[]
        {
            new QuizQuestion
            {
                prompt = "1. [PHIVOLCS MALL SAFETY] An earthquake hits while you are inside a shopping mall atrium. Where should you take cover?",
                choices = new[]
                {
                    "[1] A) Directly under the center glass skylight so you can see the sky",
                    "[2] B) Beside a reinforced concrete pillar or under a heavy food court table away from glass & shelves",
                    "[3] C) Right in front of tall glass boutique display windows"
                },
                correctIndex = 1,
                explanation = "PHIVOLCS Tip: Mall skylights, chandeliers, display glass, and tall retail racks shatter/topple — shelter beside a structural column or heavy table!"
            },
            new QuizQuestion
            {
                prompt = "2. [NDRRMC MALL EVACUATION] Once shaking stops inside the mall, which exit path must you NEVER use?",
                choices = new[]
                {
                    "[1] A) Green illuminated Fire Exit doors leading to the open parking lot",
                    "[2] B) Mall glass elevators and stopped crowded escalators",
                    "[3] C) Wide ground-level emergency corridors guided by mall marshals"
                },
                correctIndex = 1,
                explanation = "NDRRMC Tip: Never use mall elevators (entrapment risk) or rush onto stopped escalators (severe stampede/trip hazard) — always use Fire Exits!"
            },
            new QuizQuestion
            {
                prompt = "3. [PHIVOLCS CROWD SAFETY] A panicking shopper starts sprinting back toward a cracked glass mall entrance. What should you do?",
                choices = new[]
                {
                    "[1] A) Calmly intercept and redirect them toward the open Parking Lot Evacuation Zone",
                    "[2] B) Follow them back into the mall to grab shopping bags",
                    "[3] C) Ignore them because glass never falls after shaking stops"
                },
                correctIndex = 0,
                explanation = "PHIVOLCS Tip: Panic causes avoidable injuries! Calmly guide panicked people away from shattering glass entrances into open assembly areas."
            },
            new QuizQuestion
            {
                prompt = "4. [NDRRMC PARKING LOT SAFETY] After reaching the outdoor mall parking lot, where is the safest place to assemble?",
                choices = new[]
                {
                    "[1] A) Right beneath the cracked concrete mall awning and light poles",
                    "[2] B) In the designated open assembly zone far from concrete canopies, billboards, and live wires",
                    "[3] C) Parked tightly inside a multi-level concrete parking garage"
                },
                correctIndex = 1,
                explanation = "NDRRMC Tip: Keep clear of overhanging canopies, mall billboards, and utility poles — assemble in wide open parking lots."
            },
            new QuizQuestion
            {
                prompt = "5. [NDRRMC FIRST AID] Broken storefront glass cuts your arm and causes bleeding during evacuation. What should you do?",
                choices = new[]
                {
                    "[1] A) Ignore the bleeding until all missions are over",
                    "[2] B) Apply a sterile bandage [H] right away or seek help from the Evacuation Center paramedic",
                    "[3] C) Rub concrete dust on the wound"
                },
                correctIndex = 1,
                explanation = "NDRRMC Tip: Control bleeding promptly with clean sterile dressings from your First-Aid Kit and report to medical responders!"
            }
        };

        private QuizQuestion[] GetOfficeQuestions() => new[]
        {
            new QuizQuestion
            {
                prompt = "1. [PHIVOLCS HIGH-RISE SAFETY] You are inside a 32-floor office tower when violent shaking starts. What is the safest immediate cover?",
                choices = new[]
                {
                    "[1] A) Under a heavy executive conference desk or against the reinforced interior stairwell core wall",
                    "[2] B) Right against the floor-to-ceiling exterior glass curtain wall",
                    "[3] C) Inside the data center beside tall unsecured server racks"
                },
                correctIndex = 0,
                explanation = "PHIVOLCS Tip: Heavy desks and reinforced interior stairwell core walls protect you from falling ceiling grids, glass walls, and arcing server racks!"
            },
            new QuizQuestion
            {
                prompt = "2. [NDRRMC HIGH-RISE EVACUATION] Shaking stops and the fire alarm rings on your office floor. How do you exit the skyscraper?",
                choices = new[]
                {
                    "[1] A) Press the High-Rise Elevator button to descend 32 floors quickly",
                    "[2] B) Use the marked Emergency Fire Stairwell calmly in single file",
                    "[3] C) Try to pry open a stuck elevator door"
                },
                correctIndex = 1,
                explanation = "NDRRMC Tip: NEVER use elevators in tall buildings after an earthquake — power outages, misaligned shafts, and aftershocks can trap you!"
            },
            new QuizQuestion
            {
                prompt = "3. [PHIVOLCS DOWNTOWN HAZARD] Why is the sidewalk directly outside a tall glass office tower extremely dangerous after a quake?",
                choices = new[]
                {
                    "[1] A) Cracked curtain-wall glass panes and facade cladding can rain down from upper floors even after shaking stops",
                    "[2] B) Only because traffic lights turn yellow",
                    "[3] C) Tall glass towers never lose glass during aftershocks"
                },
                correctIndex = 0,
                explanation = "PHIVOLCS Tip: Falling glass from skyscrapers is a leading cause of urban earthquake deaths — move quickly away from towers into an open park!"
            },
            new QuizQuestion
            {
                prompt = "4. [NDRRMC OFFICE ELECTRICAL HAZARD] Sparks are arcing from a toppled server rack in the office. What is the safe response?",
                choices = new[]
                {
                    "[1] A) Stay clear of arcing electrical equipment and keep away from metal puddles",
                    "[2] B) Pull the live power cables out with bare hands",
                    "[3] C) Throw bottled drinking water onto the sparking server rack"
                },
                correctIndex = 0,
                explanation = "NDRRMC Tip: Never touch arcing equipment or pour water on electrical fires — stay clear and alert building engineers/firefighters!"
            },
            new QuizQuestion
            {
                prompt = "5. [PHIVOLCS POWER BLACKOUT] The office loses electricity mid-earthquake. What light source should you use?",
                choices = new[]
                {
                    "[1] A) Battery-powered Emergency Flashlight [F] or phone light",
                    "[2] B) Matches or lighters",
                    "[3] C) Paper torches"
                },
                correctIndex = 0,
                explanation = "PHIVOLCS Tip: Always use battery-powered flashlights during blackouts — open flames can trigger explosions if gas lines ruptured!"
            }
        };

        private QuizQuestion[] GetRoadBridgeQuestions() => new[]
        {
            new QuizQuestion
            {
                prompt = "1. [PHIVOLCS DRIVING SAFETY] An earthquake hits while you are driving toward a river bridge. What is the safest immediate action?",
                choices = new[]
                {
                    "[1] A) Speed up to race across the shaking suspension bridge",
                    "[2] B) Pull over smoothly clear of bridges, overpasses, and power lines, set the handbrake, and stay inside your car",
                    "[3] C) Stop directly underneath a concrete highway overpass"
                },
                correctIndex = 1,
                explanation = "PHIVOLCS Tip: Pull over in a clear open shoulder away from bridges, overpasses, and wires, engage the handbrake, and stay low until shaking stops!"
            },
            new QuizQuestion
            {
                prompt = "2. [NDRRMC BRIDGE HAZARD] After shaking stops, you spot a wide buckled bridge expansion gap across the highway lane. What should you do?",
                choices = new[]
                {
                    "[1] A) Walk straight across the jagged concrete gap",
                    "[2] B) Detour safely around fissures along the intact side walkway and mark the hazard with warning cones",
                    "[3] C) Stand on the cracked joint to take photos"
                },
                correctIndex = 1,
                explanation = "NDRRMC Tip: Never cross buckled highway joints or unstable piers — detour carefully and warn approaching emergency vehicles!"
            },
            new QuizQuestion
            {
                prompt = "3. [PHIVOLCS LIVE WIRES] A highway utility pole topples and sparking power lines hang across the shoulder. How far away should you stay?",
                choices = new[]
                {
                    "[1] A) Stay well clear (at least 10 meters) and treat EVERY downed wire as live and lethal",
                    "[2] B) Step right over the wire carefully if it isn't smoking",
                    "[3] C) Move the wire aside with a metal car jack"
                },
                correctIndex = 0,
                explanation = "PHIVOLCS & NDRRMC Tip: Always assume downed wires are energized — keep far away, warn others, and wait for electric utility crews!"
            },
            new QuizQuestion
            {
                prompt = "4. [NDRRMC OVERHEAD HAZARDS] Why must pedestrians and drivers avoid lingering under highway gantries and suspension towers during aftershocks?",
                choices = new[]
                {
                    "[1] A) Unpredictable aftershocks can shake loose heavy highway signs, concrete spalling, and steel bolts",
                    "[2] B) Only because of highway toll fees",
                    "[3] C) Overhead steel gantries never drop items during quakes"
                },
                correctIndex = 0,
                explanation = "NDRRMC Tip: Overhead signs, streetlights, and bridge towers shed heavy debris during quakes and aftershocks — move to open flat land!"
            },
            new QuizQuestion
            {
                prompt = "5. [NDRRMC ROADWAY RESCUE] An injured motorist cannot walk off the damaged bridge. What should you do?",
                choices = new[]
                {
                    "[1] A) Carry or support them carefully off the bridge span to the Highway Staging Safe Zone",
                    "[2] B) Leave them beside the swaying bridge tower",
                    "[3] C) Drive a car through the cracked lanes to pick them up"
                },
                correctIndex = 0,
                explanation = "NDRRMC Tip: Help injured motorists and children move promptly off damaged bridges on foot to open emergency staging areas!"
            }
        };

        private QuizQuestion[] GetSeasideTsunamiQuestions() => new[]
        {
            new QuizQuestion
            {
                prompt = "1. [PHIVOLCS TSUNAMI WARNING] What are the THREE NATURAL SIGNS of an approaching local tsunami (SHAKE, DROP, ROAR)?",
                choices = new[]
                {
                    "[1] A) Strong coastal earthquake (SHAKE), sudden receding/unusual sea level drop (DROP), and loud ocean roar (ROAR)",
                    "[2] B) Calm sunny weather with no shaking at all",
                    "[3] C) Only a text message arriving 2 hours later"
                },
                correctIndex = 0,
                explanation = "PHIVOLCS Official Rule: SHAKE (strong quake), DROP (unusual receding sea), ROAR (loud ocean sound) = EVACUATE IMMEDIATELY to High Ground!"
            },
            new QuizQuestion
            {
                prompt = "2. [PHIVOLCS TSUNAMI ACTION] Strong shaking just stopped at your beachfront cottage. What must you do NEXT?",
                choices = new[]
                {
                    "[1] A) Walk onto the wooden pier to film the receding ocean",
                    "[2] B) IMMEDIATELY evacuate inland and UPHILL to High Ground without waiting for an official alert",
                    "[3] C) Stay on the sandy beach for 20 minutes to pack heavy luggage"
                },
                correctIndex = 1,
                explanation = "PHIVOLCS Tip: Local tsunamis in the Philippines can strike in just 2–5 minutes! Never wait or watch the beach — sprint to High Ground immediately!"
            },
            new QuizQuestion
            {
                prompt = "3. [NDRRMC TSUNAMI SAFETY] The first tsunami wave recedes. Is it safe to run back down to the coastal village?",
                choices = new[]
                {
                    "[1] A) Yes, a tsunami is always just one small wave",
                    "[2] B) NO! Tsunamis arrive as a series of destructive waves over hours — stay on High Ground until PHIVOLCS/NDRRMC issues All-Clear!",
                    "[3] C) Yes, as soon as the beach sand looks dry"
                },
                correctIndex = 1,
                explanation = "PHIVOLCS & NDRRMC Tip: Later tsunami waves are often LARGER than the first! Stay on High Ground until authorities officially cancel the warning."
            },
            new QuizQuestion
            {
                prompt = "4. [NDRRMC COASTAL HAZARDS] Why is walking through tsunami floodwater near fallen coastal power poles doubly deadly?",
                choices = new[]
                {
                    "[1] A) Saltwater conducts electricity from downed live wires AND hides fast currents & sharp debris",
                    "[2] B) It only makes your shoes wet",
                    "[3] C) Seawater automatically turns off broken electric poles"
                },
                correctIndex = 0,
                explanation = "NDRRMC Tip: Floodwater + downed power lines = lethal electrocution hazard, plus hidden debris and strong undertow!"
            },
            new QuizQuestion
            {
                prompt = "5. [PHIVOLCS HIGHLAND EVACUATION] Panicking tourists start running back toward the beach for their bags. What should you do?",
                choices = new[]
                {
                    "[1] A) Stop them calmly, remind them lives matter more than belongings, and direct them UP the Tsunami Ramp to High Ground!",
                    "[2] B) Help them run back onto the wooden pier",
                    "[3] C) Tell them to wait inside a wooden beach hut"
                },
                correctIndex = 0,
                explanation = "PHIVOLCS Tip: Belongings can be replaced — lives cannot! Guide everyone immediately uphill to elevated Tsunami Safe Zones!"
            }
        };

        public void StartQuiz()
        {
            InitializeQuestionsForCurrentLocation();
            quizOpen = true;
            currentIndex = 0;
            correctCount = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (quizPanel != null) quizPanel.SetActive(true);
            LoadCurrentQuestion();
        }

        private void LoadCurrentQuestion()
        {
            answeredCurrent = false;
            QuizQuestion q = questions[currentIndex];

            if (progressText != null)
                progressText.text = $"PHIVOLCS & NDRRMC CERTIFICATION QUIZ ({activeLocationTag})  —  QUESTION {currentIndex + 1} OF {questions.Length}";
            if (progressFillBar != null)
                progressFillBar.fillAmount = (currentIndex + 1) / (float)Mathf.Max(1, questions.Length);
            if (scoreBadgeText != null)
                scoreBadgeText.text = $"SCORE: {correctCount} / {questions.Length} CORRECT";
            if (questionText != null)
                questionText.text = q.prompt;
            if (feedbackBackground != null)
                feedbackBackground.color = new Color(0.08f, 0.16f, 0.26f, 0.96f);
            if (feedbackText != null)
            {
                feedbackText.text = "Select the safest PHIVOLCS / NDRRMC answer below (Click or press [1], [2], [3] for +75 pts each):";
                feedbackText.color = new Color(0.84f, 0.93f, 1f);
            }

            for (int i = 0; i < choiceButtons.Length && i < q.choices.Length; i++)
            {
                if (choiceLabels[i] != null) choiceLabels[i].text = q.choices[i];
                if (choiceBackgrounds[i] != null) choiceBackgrounds[i].color = defaultChoiceColor;
                if (choiceButtons[i] != null) choiceButtons[i].interactable = true;
            }

            if (nextButton != null) nextButton.gameObject.SetActive(false);
        }

        private void OnChoiceSelected(int index)
        {
            if (answeredCurrent) return;
            answeredCurrent = true;

            QuizQuestion q = questions[currentIndex];
            bool isRight = index == q.correctIndex;

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                if (choiceButtons[i] != null) choiceButtons[i].interactable = false;
                if (choiceBackgrounds[i] != null)
                {
                    if (i == q.correctIndex) choiceBackgrounds[i].color = correctColor;
                    else if (i == index) choiceBackgrounds[i].color = wrongColor;
                }
            }

            if (isRight)
            {
                correctCount++;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayQuizCorrect();
                if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(75, "PHIVOLCS/NDRRMC Quiz Correct!");
                if (scoreBadgeText != null) scoreBadgeText.text = $"SCORE: {correctCount} / {questions.Length} CORRECT";
                if (feedbackBackground != null) feedbackBackground.color = new Color(0.07f, 0.28f, 0.16f, 0.98f);
                if (feedbackText != null)
                {
                    feedbackText.text = $"✓ CORRECT!  {q.explanation}";
                    feedbackText.color = new Color(0.55f, 1f, 0.72f);
                }
            }
            else
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayHazardWarning();
                if (feedbackBackground != null) feedbackBackground.color = new Color(0.32f, 0.12f, 0.08f, 0.98f);
                if (feedbackText != null)
                {
                    feedbackText.text = $"✗ NOT QUITE — {q.explanation}";
                    feedbackText.color = new Color(1f, 0.84f, 0.45f);
                }
            }

            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(true);
                if (nextButtonLabel != null)
                {
                    nextButtonLabel.text = currentIndex >= questions.Length - 1
                        ? "VIEW RESULTS & DO's/DON'Ts  [ENTER]"
                        : "NEXT QUESTION ->  [ENTER]";
                }
            }
        }

        private void OnNextClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();

            currentIndex++;
            if (currentIndex >= questions.Length)
            {
                quizOpen = false;
                if (quizPanel != null) quizPanel.SetActive(false);
                if (ScoreManager.Instance != null) ScoreManager.Instance.RecordQuizResult(correctCount, questions.Length);
                if (GameManager.Instance != null) GameManager.Instance.TriggerVictory();
            }
            else
            {
                LoadCurrentQuestion();
            }
        }
    }
}
