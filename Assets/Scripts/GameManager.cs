using System.Collections.Generic;
using UnityEngine;

public enum GameState { Menu, Instructions, Prepare, Quake, Evacuate, Paused, Victory, GameOver }

/// <summary>
/// Game flow for "Earthquake Survival" (DRRM theme).
///   Phase 1  BEFORE : collect Go-Bag items + secure heavy furniture
///   Phase 2  DURING : Drop, Cover, Hold On  (hold C under a sturdy table)
///   Phase 3  AFTER  : evacuate to the assembly area, survive the aftershock, avoid fire and power lines
/// Split in 3 files: GameManager.cs (flow), GameManager.World.cs (3D level), GameManager.UI.cs (menus/HUD).
/// </summary>
public partial class GameManager : MonoBehaviour
{
    public static GameManager I;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (I == null) new GameObject("GameManager").AddComponent<GameManager>();
    }

    // ---------------- data types ----------------
    class Pickup
    {
        public string name, tip;
        public Transform t;
        public bool taken;
        public Vector3 basePos;
    }

    class Securable
    {
        public string name;
        public Transform t;
        public Renderer rend;
        public Color orig;
        public bool secured, hit;
        public Vector3 dir, basePoint;
        public float height, topple = -1f, angle;
    }

    enum HazardType { Fire, Wire }

    class Hazard
    {
        public HazardType type;
        public Bounds b;
        public Transform vis;
        public Renderer[] rends;
        public string label;
    }

    // ---------------- constants ----------------
    const float PrepTime = 120f;
    const float QuakeDur = 18f;
    const float AftershockDur = 6f;
    static readonly Vector3 AssemblyPos = new Vector3(4f, 0f, -40f);
    const float AssemblyRadius = 5f;

    // ---------------- state ----------------
    GameState state = GameState.Menu, prevState = GameState.Menu;
    PlayerController player;
    Camera cam;
    GameObject worldRoot;

    readonly List<Pickup> pickups = new List<Pickup>();
    readonly List<Securable> secs = new List<Securable>();
    readonly List<Bounds> covers = new List<Bounds>();
    readonly List<Bounds> windows = new List<Bounds>();
    readonly List<Hazard> hazards = new List<Hazard>();
    readonly List<Light> houseLights = new List<Light>();

    AudioSource sfx, rumbleSrc, ambientSrc;
    AudioClip cPick, cHit, cRumble, cAlert, cWin, cLose, cClick, cWind, cSecure;

    float prepTimer, quakeT, evacT, spawnT, asT, asDmgT, quakeDelay;
    bool readyCountdown, toppled, glassHit, aftershockDone, aftershockActive;
    bool hasMedkit, medkitUsed;
    int collected, securedCount, savedByCover;
    float coverTime;

    // end-of-game results
    bool won;
    string endReason = "";
    int score, stars;
    string endTip = "";

    // messages / prompts
    string msg = "";
    float msgT, msgDur;
    string prompt = "";

    static readonly string[] Tips =
    {
        "DROP, COVER, and HOLD ON. Get under a sturdy table and protect your head and neck until the shaking stops.",
        "Stay away from windows, glass, and heavy furniture that can fall or topple over.",
        "Anchor tall furniture like bookshelves, cabinets, and TVs to the wall BEFORE an earthquake happens.",
        "Prepare a Go-Bag: water, food, first aid kit, flashlight, whistle, and a battery-powered radio.",
        "Expect aftershocks. Drop, Cover, and Hold On again whenever the ground shakes.",
        "After the shaking stops, evacuate calmly to an open area, away from buildings, trees, and power lines.",
        "Never go near downed power lines. Treat every wire as live.",
        "Do not use elevators during or after an earthquake. Use the stairs.",
        "Know your barangay's evacuation center and assembly area. Practice earthquake drills regularly.",
        "The Philippines sits on the Pacific Ring of Fire. Follow PHIVOLCS and NDRRMC for official advisories."
    };

    // =====================================================================
    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        BuildAudio();
        BuildPlayer();
        BuildWorld();
        ToMenu();
    }

    void BuildAudio()
    {
        cPick = AudioSynth.Arpeggio("pick", new[] { 660f, 880f, 1100f }, 0.07f, 0.6f);
        cSecure = AudioSynth.Arpeggio("secure", new[] { 440f, 550f, 660f }, 0.09f, 0.6f);
        cHit = AudioSynth.Thud("hit");
        cRumble = AudioSynth.Rumble("rumble", 2f);
        cAlert = AudioSynth.Alert("alert");
        cWin = AudioSynth.Arpeggio("win", new[] { 523f, 659f, 784f, 1046f, 784f, 1046f }, 0.16f, 0.7f);
        cLose = AudioSynth.Arpeggio("lose", new[] { 392f, 330f, 262f, 196f }, 0.28f, 0.7f);
        cClick = AudioSynth.Click("click");
        cWind = AudioSynth.Wind("wind", 4f);

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.spatialBlend = 0f;
        rumbleSrc = gameObject.AddComponent<AudioSource>();
        rumbleSrc.clip = cRumble; rumbleSrc.loop = true; rumbleSrc.volume = 0f; rumbleSrc.spatialBlend = 0f;
        ambientSrc = gameObject.AddComponent<AudioSource>();
        ambientSrc.clip = cWind; ambientSrc.loop = true; ambientSrc.volume = 0.25f; ambientSrc.spatialBlend = 0f;
        ambientSrc.Play();
    }

    void BuildPlayer()
    {
        // switch off any default camera / listener / light that the scene may already contain
        foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);

        var go = new GameObject("Player");
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f; cc.slopeLimit = 50f;

        var head = new GameObject("Head").transform;
        head.SetParent(go.transform, false);
        cam = head.gameObject.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 300f;
        cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.75f, 0.93f);
        head.gameObject.AddComponent<AudioListener>();
        head.gameObject.tag = "MainCamera";

        player = go.AddComponent<PlayerController>();
        player.cc = cc; player.head = head; player.cam = cam;
    }

    // =====================================================================
    //  STATE CHANGES
    // =====================================================================
    void SetCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void ToMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        rumbleSrc.volume = 0f;
        BuildWorld();
        player.canControl = false;
        player.cc.enabled = false;
        player.shake = 0f;
        state = GameState.Menu;
        SetCursor(false);
    }

    void StartGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        BuildWorld();

        collected = 0; securedCount = 0; savedByCover = 0; coverTime = 0f;
        hasMedkit = false; medkitUsed = false;
        quakeT = 0f; evacT = 0f; spawnT = 0f; asT = 0f; asDmgT = 0f;
        readyCountdown = false; toppled = false; glassHit = false;
        aftershockDone = false; aftershockActive = false;
        prepTimer = PrepTime;
        won = false; endReason = ""; score = 0; stars = 0;
        rumbleSrc.volume = 0f;

        player.Spawn(new Vector3(-3f, 0.1f, 0f), 90f);
        state = GameState.Prepare;
        SetCursor(true);
        Say("PREPARE! Collect the 6 GO-BAG items and SECURE the 3 heavy furniture. An earthquake can strike at any moment!", 7f);
        PlaySfx(cAlert, 0.6f);
    }

    void Pause()
    {
        prevState = state;
        state = GameState.Paused;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        SetCursor(false);
    }

    void Resume()
    {
        state = prevState;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SetCursor(true);
    }

    void EndGame(bool win, string reason)
    {
        won = win;
        endReason = reason;
        endTip = Tips[Random.Range(0, Tips.Length)];
        rumbleSrc.volume = 0f;
        player.shake = 0f;
        player.canControl = false;
        aftershockActive = false;

        if (win)
        {
            int cb = Mathf.Min(500, Mathf.RoundToInt(coverTime * 40f));
            int tb = Mathf.RoundToInt(Mathf.Max(0f, prepTimer) * 2f) + Mathf.RoundToInt(Mathf.Max(0f, 150f - evacT) * 3f);
            score = collected * 100 + securedCount * 150 + cb + Mathf.RoundToInt(player.health * 3f) + tb;
            stars = score >= 1900 ? 3 : (score >= 1200 ? 2 : 1);
            PlaySfx(cWin, 0.8f);
        }
        else
        {
            score = 0; stars = 0;
            PlaySfx(cLose, 0.8f);
        }
        state = won ? GameState.Victory : GameState.GameOver;
        SetCursor(false);
    }

    // =====================================================================
    //  UPDATE
    // =====================================================================
    void Update()
    {
        if (state == GameState.Menu || state == GameState.Instructions)
        {
            OrbitCamera();
            AnimateWorld();
            return;
        }

        if (state == GameState.Paused)
        {
            if (GInput.Pause()) Resume();
            return;
        }

        if (state == GameState.Victory || state == GameState.GameOver)
        {
            AnimateWorld();
            return;
        }

        // ---- playing states ----
        if (GInput.Pause()) { Pause(); return; }

        Vector3 pp = player.transform.position;
        player.inCoverZone = InCover(pp);
        player.covering = player.crouching && player.inCoverZone;
        if (player.hurtFlash > 0f) player.hurtFlash = Mathf.Max(0f, player.hurtFlash - Time.deltaTime * 1.5f);
        if (msgT > 0f) msgT -= Time.deltaTime;

        AnimateWorld();

        prompt = "";
        switch (state)
        {
            case GameState.Prepare: UpdatePrepare(pp); break;
            case GameState.Quake: UpdateQuake(pp); break;
            case GameState.Evacuate: UpdateEvacuate(pp); break;
        }

        if (hasMedkit && !medkitUsed && player.health < player.maxHealth && GInput.Heal() && state != GameState.Quake)
        {
            medkitUsed = true;
            player.Heal(40f);
            PlaySfx(cSecure, 0.7f);
            Say("You used the First Aid Kit. +40 health.", 3f);
        }

        if (player.health <= 0f && (state == GameState.Prepare || state == GameState.Quake || state == GameState.Evacuate))
            EndGame(false, player.lastReason);
    }

    // ---------------- PHASE 1 : PREPARE ----------------
    void UpdatePrepare(Vector3 pp)
    {
        prepTimer -= Time.deltaTime;
        UpdateInteract(pp, true);

        if (!readyCountdown && collected == pickups.Count && securedCount == secs.Count)
        {
            readyCountdown = true;
            quakeDelay = Random.Range(4f, 8f);
            Say("Great job! Everything is ready. Stay alert near a sturdy table...", 4f);
        }
        if (readyCountdown)
        {
            quakeDelay -= Time.deltaTime;
            if (quakeDelay <= 0f) StartQuake();
        }
        if (prepTimer <= 0f) StartQuake();
    }

    // ---------------- PHASE 2 : EARTHQUAKE ----------------
    void StartQuake()
    {
        state = GameState.Quake;
        quakeT = 0f; spawnT = 1.5f; toppled = false; glassHit = false;
        rumbleSrc.volume = 0f;
        rumbleSrc.Play();
        PlaySfx(cAlert, 0.7f);
        Say("EARTHQUAKE!  DROP - COVER - HOLD ON!\nGet under a sturdy table and HOLD [C]. Stay away from windows!", 6f);
    }

    void UpdateQuake(Vector3 pp)
    {
        quakeT += Time.deltaTime;
        float inten = Mathf.Clamp01(quakeT / 2f) * Mathf.Clamp01((QuakeDur - quakeT) / 3f);
        player.shake = inten;
        rumbleSrc.volume = inten;
        if (player.covering) coverTime += Time.deltaTime;

        // flickering lights
        foreach (var l in houseLights) l.intensity = Random.Range(0.2f, 1.4f);

        // falling debris
        spawnT -= Time.deltaTime;
        if (spawnT <= 0f && quakeT < QuakeDur - 2f)
        {
            spawnT = Random.Range(0.5f, 0.9f);
            SpawnDebris(pp);
        }

        // unsecured furniture topples
        if (!toppled && quakeT > 3f)
        {
            toppled = true;
            foreach (var s in secs) if (!s.secured) { s.topple = 0f; }
        }

        // glass window shatters
        if (!glassHit && quakeT > 2.5f)
        {
            foreach (var w in windows)
            {
                if (InBoundsXZ(w, pp))
                {
                    glassHit = true;
                    player.Damage(20f, "Shattered window glass hit you. Stay AWAY from windows during an earthquake!", true);
                    PlaySfx(cHit, 0.9f);
                    Say("Glass shattered! Stay away from windows.", 3f);
                    break;
                }
            }
        }

        if (quakeT >= QuakeDur)
        {
            state = GameState.Evacuate;
            player.shake = 0f;
            rumbleSrc.Stop();
            evacT = 0f;
            foreach (var l in houseLights) l.intensity = 1f;
            PlaySfx(cAlert, 0.6f);
            Say("The shaking stopped. Expect AFTERSHOCKS!\nEvacuate through the DOOR to the ASSEMBLY AREA (green beacon).", 7f);
        }
    }

    void SpawnDebris(Vector3 pp)
    {
        Vector3 target;
        if (Random.value < 0.6f)
        {
            Vector2 r = Random.insideUnitCircle * 1.6f;
            target = new Vector3(pp.x + r.x, 0f, pp.z + r.y);
        }
        else
        {
            target = new Vector3(Random.Range(-7f, 7f), 0f, Random.Range(-4f, 4f));
        }
        target.x = Mathf.Clamp(target.x, -7.4f, 7.4f);
        target.z = Mathf.Clamp(target.z, -4.4f, 4.4f);

        bool onTable = InCover(target);
        float sz = Random.Range(0.3f, 0.6f);
        var g = Prim(PrimitiveType.Cube, "Debris", new Vector3(target.x, 2.9f, target.z), new Vector3(sz, sz * 0.7f, sz),
                     new Color(0.55f, 0.55f, 0.5f), false);
        var fd = g.AddComponent<FallingDebris>();
        fd.landY = onTable ? 1.25f : 0.2f;
        fd.onLand = OnDebrisLand;
    }

    void OnDebrisLand(FallingDebris d)
    {
        PlaySfx(cHit, 0.5f);
        if (state != GameState.Quake || d.landY > 1f) return;
        Vector3 pp = player.transform.position;
        if (Dist2D(pp, d.transform.position) < 1.0f)
        {
            if (player.covering)
            {
                savedByCover++;
                Say("The table protected you! That is why we DROP, COVER, and HOLD ON.", 3f);
            }
            else
            {
                player.Damage(16f, "Struck by falling debris. You should have taken COVER under a sturdy table!", true);
            }
        }
    }

    // ---------------- PHASE 3 : EVACUATE ----------------
    void UpdateEvacuate(Vector3 pp)
    {
        evacT += Time.deltaTime;
        UpdateInteract(pp, false);

        // hazards
        foreach (var h in hazards)
        {
            if (pp.y < 2.5f && InBoundsXZ(h.b, pp))
            {
                if (h.type == HazardType.Fire)
                    player.Damage(14f * Time.deltaTime, "You walked into the fire. Avoid fire and smoke during evacuation!", false);
                else
                    player.Damage(30f * Time.deltaTime, "You touched a DOWNED POWER LINE. Always treat fallen wires as live!", false);
            }
        }

        // aftershock trigger
        if (!aftershockDone && pp.z < -11f)
        {
            aftershockDone = true;
            aftershockActive = true;
            asT = 0f; asDmgT = 0.8f;
            rumbleSrc.Play();
            PlaySfx(cAlert, 0.7f);
            Say("AFTERSHOCK!  DROP and COVER - hold [C] until it stops!", 5f);
        }

        if (aftershockActive)
        {
            asT += Time.deltaTime;
            float inten = Mathf.Clamp01(asT / 1f) * Mathf.Clamp01((AftershockDur - asT) / 1.5f) * 0.8f;
            player.shake = inten;
            rumbleSrc.volume = inten;
            if (!player.crouching)
            {
                asDmgT -= Time.deltaTime;
                if (asDmgT <= 0f)
                {
                    asDmgT = 1.2f;
                    player.Damage(9f, "Hurt by falling debris in the aftershock. DROP and COVER again whenever the ground shakes!", false);
                    PlaySfx(cHit, 0.6f);
                }
            }
            if (asT >= AftershockDur)
            {
                aftershockActive = false;
                player.shake = 0f;
                rumbleSrc.Stop();
                Say("The aftershock is over. Keep going to the ASSEMBLY AREA!", 4f);
            }
        }

        // reached the assembly area?
        if (!aftershockActive && Dist2D(pp, AssemblyPos) < AssemblyRadius)
            EndGame(true, "You reached the Assembly Area safely!");
    }

    // ---------------- interaction ----------------
    void UpdateInteract(Vector3 pp, bool allowSecure)
    {
        Pickup bp = null; Securable bs = null;
        float best = 2.2f;
        foreach (var p in pickups)
        {
            if (p.taken) continue;
            float d = Dist2D(pp, p.t.position);
            if (d < best) { best = d; bp = p; bs = null; }
        }
        if (allowSecure)
        {
            foreach (var s in secs)
            {
                if (s.secured) continue;
                float d = Dist2D(pp, s.basePoint) - 0.6f;
                if (d < best) { best = d; bs = s; bp = null; }
            }
        }
        if (bp != null)
        {
            prompt = "[E]  Pick up " + bp.name;
            if (GInput.Interact()) Collect(bp);
        }
        else if (bs != null)
        {
            prompt = "[E]  Secure the " + bs.name + " (anchor it to the wall)";
            if (GInput.Interact()) Secure(bs);
        }
    }

    void Collect(Pickup p)
    {
        p.taken = true;
        p.t.gameObject.SetActive(false);
        collected++;
        if (p.name == "First Aid Kit") hasMedkit = true;
        PlaySfx(cPick, 0.8f);
        Say("Go-Bag: " + p.name + " - " + p.tip, 4f);
    }

    void Secure(Securable s)
    {
        s.secured = true;
        securedCount++;
        s.rend.material.color = Color.Lerp(s.orig, new Color(0.2f, 0.9f, 0.3f), 0.5f);
        PlaySfx(cSecure, 0.8f);
        Say("Secured the " + s.name + "! Anchoring heavy furniture prevents it from toppling.", 4f);
    }

    // ---------------- helpers ----------------
    void Say(string text, float dur) { msg = text; msgT = dur; msgDur = dur; }

    void PlaySfx(AudioClip c, float vol) { if (c != null) sfx.PlayOneShot(c, vol); }

    static float Dist2D(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static bool InBoundsXZ(Bounds b, Vector3 p)
    {
        return Mathf.Abs(p.x - b.center.x) <= b.extents.x && Mathf.Abs(p.z - b.center.z) <= b.extents.z;
    }

    bool InCover(Vector3 p)
    {
        foreach (var b in covers) if (InBoundsXZ(b, p)) return true;
        return false;
    }

    void OrbitCamera()
    {
        float a = Time.time * 0.1f;
        Vector3 c = new Vector3(0f, 0f, -16f);
        Vector3 pos = c + new Vector3(Mathf.Sin(a) * 38f, 20f, Mathf.Cos(a) * 38f);
        player.transform.position = pos;
        player.head.rotation = Quaternion.LookRotation((c + Vector3.up * 1f) - pos);
    }
}
