using UnityEngine;

/// <summary>All menus and the HUD, drawn with IMGUI (works with any render pipeline / input setup).</summary>
public partial class GameManager
{
    GUIStyle sBody, sCenter, sBig, sTitle, sSmall, sBtn;
    float uiScale = 1f;

    static Texture2D Tex(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    void EnsureStyles()
    {
        if (sBody != null) return;
        sBody = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, alignment = TextAnchor.UpperLeft };
        sCenter = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        sBig = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        sTitle = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        sSmall = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleLeft };
        sBtn = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        var n = Tex(new Color(0.10f, 0.45f, 0.55f));
        var h = Tex(new Color(0.15f, 0.60f, 0.70f));
        var a = Tex(new Color(0.05f, 0.30f, 0.40f));
        sBtn.normal.background = n; sBtn.focused.background = n;
        sBtn.hover.background = h; sBtn.active.background = a;
        sBtn.normal.textColor = Color.white; sBtn.hover.textColor = Color.white;
        sBtn.active.textColor = Color.white; sBtn.focused.textColor = Color.white;
    }

    // ---- drawing helpers ----
    void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    void Txt(Rect r, string s, GUIStyle st, Color c)
    {
        GUI.contentColor = new Color(0f, 0f, 0f, c.a * 0.8f);
        GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), s, st);
        GUI.contentColor = c;
        GUI.Label(r, s, st);
        GUI.contentColor = Color.white;
    }

    bool Btn(Rect r, string s)
    {
        bool clicked = GUI.Button(r, s, sBtn);
        if (clicked) PlaySfx(cClick, 0.6f);
        return clicked;
    }

    void WorldLabel(Vector3 w, string text, Color c, float W)
    {
        Vector3 sp = cam.WorldToScreenPoint(w);
        if (sp.z <= 0f) return;
        float x = sp.x / uiScale, y = (Screen.height - sp.y) / uiScale;
        Txt(new Rect(x - 150f, y - 14f, 300f, 28f), text, sCenter, c);
    }

    // =====================================================================
    void OnGUI()
    {
        EnsureStyles();
        uiScale = Screen.height / 720f;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
        float W = Screen.width / uiScale, H = 720f;

        switch (state)
        {
            case GameState.Menu: DrawMenu(W, H); break;
            case GameState.Instructions: DrawInstructions(W, H); break;
            case GameState.Prepare:
            case GameState.Quake:
            case GameState.Evacuate: DrawHUD(W, H); break;
            case GameState.Paused: DrawHUD(W, H); DrawPause(W, H); break;
            case GameState.Victory:
            case GameState.GameOver: DrawEnd(W, H); break;
        }
    }

    // ---------------- MAIN MENU ----------------
    void DrawMenu(float W, float H)
    {
        Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.45f));
        Txt(new Rect(0, 90, W, 80), "LINDOL", sTitle, new Color(1f, 0.85f, 0.2f));
        Txt(new Rect(0, 160, W, 50), "EARTHQUAKE SURVIVAL", sBig, Color.white);
        Txt(new Rect(0, 210, W, 36), "DRRM 3D Simulation Game  |  IT316 Final Project", sCenter, new Color(0.8f, 0.9f, 1f));

        float bx = W / 2f - 160f;
        if (Btn(new Rect(bx, 300, 320, 60), "PLAY")) StartGame();
        if (Btn(new Rect(bx, 375, 320, 60), "HOW TO PLAY")) state = GameState.Instructions;
        if (Btn(new Rect(bx, 450, 320, 60), "QUIT"))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        Txt(new Rect(0, H - 50, W, 30), "Be prepared. Be alert. Stay safe.", sCenter, new Color(1f, 1f, 1f, 0.7f));
    }

    // ---------------- INSTRUCTIONS ----------------
    void DrawInstructions(float W, float H)
    {
        Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.8f));
        float pw = Mathf.Min(W - 80f, 1000f);
        float px = (W - pw) / 2f;
        Txt(new Rect(0, 20, W, 50), "HOW TO PLAY", sBig, new Color(1f, 0.85f, 0.2f));

        string left =
            "OBJECTIVE\n" +
            "Survive a strong earthquake and reach the ASSEMBLY AREA (green beacon) alive.\n\n" +
            "PHASE 1 - BEFORE (Prepare)\n" +
            "- Collect the 6 GO-BAG items (floating boxes).\n" +
            "- SECURE the Bookshelf, TV Cabinet and Refrigerator.\n" +
            "- Press [E] near an item to use it.\n\n" +
            "PHASE 2 - DURING (Earthquake)\n" +
            "- DROP, COVER, and HOLD ON: get under a sturdy table or desk and HOLD [C].\n" +
            "- Stay away from windows and unsecured furniture.";
        string right =
            "PHASE 3 - AFTER (Evacuate)\n" +
            "- Leave through the front door (green mat).\n" +
            "- AFTERSHOCK! Hold [C] again to drop and cover.\n" +
            "- Avoid FIRE and DOWNED POWER LINES.\n" +
            "- Reach the Assembly Area.\n\n" +
            "CONTROLS\n" +
            "[W A S D] Move     [Mouse] Look\n" +
            "[Shift] Sprint     [C / Ctrl] Crouch (hold)\n" +
            "[E] Interact       [H] Use First Aid Kit\n" +
            "[Esc / P] Pause\n\n" +
            "TIP: Crouching under a table = no damage.\nCrouching in the open = half damage.";
        GUI.Label(new Rect(px, 80, pw / 2f - 10f, 520), left, sBody);
        GUI.Label(new Rect(px + pw / 2f + 10f, 80, pw / 2f - 10f, 520), right, sBody);

        if (Btn(new Rect(W / 2f - 130f, H - 90f, 260, 55), "BACK")) state = GameState.Menu;
    }

    // ---------------- HUD ----------------
    void DrawHUD(float W, float H)
    {
        // hurt flash + quake vignette
        if (player.hurtFlash > 0f) Fill(new Rect(0, 0, W, H), new Color(1f, 0f, 0f, player.hurtFlash * 0.35f));
        if (player.shake > 0.05f)
        {
            float a = player.shake * 0.18f;
            Fill(new Rect(0, 0, W, 40), new Color(0.3f, 0f, 0f, a));
            Fill(new Rect(0, H - 40, W, 40), new Color(0.3f, 0f, 0f, a));
        }

        // crosshair
        Fill(new Rect(W / 2f - 3f, H / 2f - 3f, 6f, 6f), new Color(1f, 1f, 1f, 0.8f));

        // health bar
        float hp = Mathf.Clamp01(player.health / player.maxHealth);
        Fill(new Rect(20, 20, 300, 28), new Color(0f, 0f, 0f, 0.6f));
        Fill(new Rect(23, 23, 294f * hp, 22), Color.Lerp(new Color(0.9f, 0.15f, 0.15f), new Color(0.2f, 0.85f, 0.3f), hp));
        Txt(new Rect(23, 21, 294, 26), "HEALTH  " + Mathf.CeilToInt(player.health), sSmall, Color.white);
        if (hasMedkit && !medkitUsed)
            Txt(new Rect(20, 52, 320, 24), "[H] First Aid Kit ready (+40 HP)", sSmall, new Color(1f, 0.6f, 0.6f));

        // phase + objective (top center)
        string phase = "", obj = "";
        Color pc = Color.white;
        switch (state)
        {
            case GameState.Prepare:
                phase = "PHASE 1: PREPARE   " + FormatTime(prepTimer);
                obj = "Collect the Go-Bag items and secure heavy furniture. The quake can strike any moment!";
                pc = new Color(0.5f, 0.9f, 1f); break;
            case GameState.Quake:
                phase = "PHASE 2: EARTHQUAKE!";
                obj = "DROP - COVER - HOLD ON: get under a table and HOLD [C]";
                pc = new Color(1f, 0.4f, 0.3f); break;
            case GameState.Evacuate:
                float d = Dist2D(player.transform.position, AssemblyPos);
                phase = "PHASE 3: EVACUATE   " + Mathf.CeilToInt(d) + " m";
                obj = "Go to the ASSEMBLY AREA (green beacon). Avoid fire and power lines!";
                pc = new Color(1f, 0.85f, 0.3f); break;
            default:
                phase = "PAUSED"; break;
        }
        Txt(new Rect(0, 14, W, 40), phase, sBig, pc);
        Txt(new Rect(W / 2f - 450f, 54, 900, 30), obj, sCenter, new Color(1f, 1f, 1f, 0.9f));

        // checklist (right)
        float cx = W - 270f;
        Fill(new Rect(cx - 10, 20, 260, 250), new Color(0f, 0f, 0f, 0.5f));
        string list = "GO-BAG  " + collected + "/" + pickups.Count + "\n";
        foreach (var p in pickups) list += (p.taken ? "[X] " : "[   ] ") + p.name + "\n";
        list += "\nSECURED  " + securedCount + "/" + secs.Count + "\n";
        foreach (var s in secs) list += (s.secured ? "[X] " : "[   ] ") + s.name + "\n";
        GUI.Label(new Rect(cx, 24, 240, 250), list, sBody);

        // status chip during quake / aftershock
        if (state == GameState.Quake || aftershockActive)
        {
            string st; Color sc;
            if (player.covering) { st = "COVERED - HOLD ON!"; sc = new Color(0.3f, 1f, 0.4f); }
            else if (player.crouching) { st = "CROUCHING - find a table!"; sc = new Color(1f, 0.9f, 0.3f); }
            else { st = "EXPOSED - DROP! Hold [C]"; sc = new Color(1f, 0.3f, 0.3f); }
            Txt(new Rect(0, H - 150, W, 40), st, sBig, sc);
        }

        // world labels
        if (state != GameState.Paused)
        {
            Vector3 pp = player.transform.position;
            foreach (var p in pickups)
                if (!p.taken && Dist2D(pp, p.t.position) < 12f)
                    WorldLabel(p.t.position + Vector3.up * 0.5f, p.name, new Color(1f, 1f, 0.6f), W);
            if (state == GameState.Prepare)
                foreach (var s in secs)
                    if (!s.secured && Dist2D(pp, s.basePoint) < 10f)
                        WorldLabel(s.t.position + Vector3.up * (s.height * 0.5f + 0.4f), "! Unsecured " + s.name, new Color(1f, 0.6f, 0.2f), W);
            if (state == GameState.Evacuate)
            {
                WorldLabel(AssemblyPos + Vector3.up * 9f, "ASSEMBLY AREA", new Color(0.4f, 1f, 0.5f), W);
                foreach (var h in hazards)
                    if (Dist2D(pp, h.b.center) < 25f)
                        WorldLabel(h.b.center + Vector3.up * 1.5f, "DANGER: " + h.label, new Color(1f, 0.35f, 0.25f), W);
                WorldLabel(new Vector3(4f, 3.2f, -5f), "EXIT", new Color(0.4f, 1f, 0.5f), W);
            }
        }

        // interaction prompt
        if (prompt != "") Txt(new Rect(0, H - 110, W, 40), prompt, sCenter, Color.white);

        // big message
        if (msgT > 0f && msg != "")
        {
            float a = Mathf.Clamp01(msgT / 0.8f);
            Fill(new Rect(W / 2f - 460f, 110, 920, 100), new Color(0f, 0f, 0f, 0.45f * a));
            Txt(new Rect(W / 2f - 440f, 112, 880, 96), msg, sCenter, new Color(1f, 1f, 1f, a));
        }
    }

    string FormatTime(float t)
    {
        t = Mathf.Max(0f, t);
        int m = (int)(t / 60f), s = (int)(t % 60f);
        return m.ToString("00") + ":" + s.ToString("00");
    }

    // ---------------- PAUSE ----------------
    void DrawPause(float W, float H)
    {
        Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.65f));
        Txt(new Rect(0, 150, W, 70), "PAUSED", sTitle, Color.white);
        float bx = W / 2f - 160f;
        if (Btn(new Rect(bx, 270, 320, 60), "RESUME")) Resume();
        if (Btn(new Rect(bx, 345, 320, 60), "RESTART")) StartGame();
        if (Btn(new Rect(bx, 420, 320, 60), "MAIN MENU")) ToMenu();
    }

    // ---------------- VICTORY / GAME OVER ----------------
    void DrawEnd(float W, float H)
    {
        Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.7f));
        if (won)
        {
            Txt(new Rect(0, 40, W, 70), "YOU SURVIVED!", sTitle, new Color(0.4f, 1f, 0.5f));
            string st = stars >= 3 ? "***  DISASTER-READY HERO  ***" : (stars == 2 ? "**  PREPARED CITIZEN  **" : "*  SURVIVOR  *");
            Txt(new Rect(0, 115, W, 40), st, sBig, new Color(1f, 0.85f, 0.2f));
            string stats =
                "Score: " + score + "\n" +
                "Go-Bag items: " + collected + "/" + pickups.Count + "     Furniture secured: " + securedCount + "/" + secs.Count + "\n" +
                "Time under cover: " + coverTime.ToString("0.0") + " s     Health left: " + Mathf.CeilToInt(player.health);
            Txt(new Rect(W / 2f - 450f, 170, 900, 110), stats, sCenter, Color.white);
        }
        else
        {
            Txt(new Rect(0, 40, W, 70), "GAME OVER", sTitle, new Color(1f, 0.35f, 0.3f));
            Txt(new Rect(W / 2f - 450f, 125, 900, 110), "What went wrong:\n" + endReason, sCenter, Color.white);
        }

        Fill(new Rect(W / 2f - 460f, 300, 920, 120), new Color(0.1f, 0.3f, 0.4f, 0.8f));
        Txt(new Rect(W / 2f - 440f, 305, 880, 110), "SAFETY TIP\n" + endTip, sCenter, new Color(0.9f, 1f, 1f));

        float bx = W / 2f - 160f;
        if (Btn(new Rect(bx, 460, 320, 60), won ? "PLAY AGAIN" : "TRY AGAIN")) StartGame();
        if (Btn(new Rect(bx, 535, 320, 60), "MAIN MENU")) ToMenu();
    }
}
