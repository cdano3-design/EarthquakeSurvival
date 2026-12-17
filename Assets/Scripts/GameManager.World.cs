using UnityEngine;

/// <summary>Builds the whole 3D level from primitives (house, furniture, yard, hazards, assembly area).</summary>
public partial class GameManager
{
    Shader shader;
    readonly System.Collections.Generic.Dictionary<Color, Material> mats = new System.Collections.Generic.Dictionary<Color, Material>();

    // ---------------- helpers ----------------
    Material Mat(Color c)
    {
        Material m;
        if (mats.TryGetValue(c, out m) && m != null) return m;
        if (shader == null)
        {
            // take the shader of Unity's default material => works in Built-in, URP and HDRP
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shader = tmp.GetComponent<Renderer>().sharedMaterial.shader;
            DestroyImmediate(tmp);
        }
        m = new Material(shader);
        m.color = c;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
        mats[c] = m;
        return m;
    }

    GameObject Prim(PrimitiveType t, string n, Vector3 pos, Vector3 scale, Color c, bool collide, Transform parent = null)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = n;
        g.transform.SetParent(parent != null ? parent : worldRoot.transform, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = Mat(c);
        if (!collide)
        {
            var col = g.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
        return g;
    }

    GameObject Box(string n, Vector3 pos, Vector3 size, Color c, bool collide = true)
    {
        return Prim(PrimitiveType.Cube, n, pos, size, c, collide);
    }

    void AddPickup(string n, string tip, Vector3 pos, Color c)
    {
        var g = Box(n, pos, new Vector3(0.4f, 0.4f, 0.4f), c, false);
        pickups.Add(new Pickup { name = n, tip = tip, t = g.transform, basePos = pos });
    }

    void AddSecurable(string n, Vector3 pos, Vector3 size, Color c, Vector3 dir)
    {
        var g = Box(n, pos, size, c);
        var s = new Securable
        {
            name = n, t = g.transform, rend = g.GetComponent<Renderer>(), orig = c,
            dir = dir.normalized, basePoint = new Vector3(pos.x, 0.05f, pos.z), height = size.y
        };
        secs.Add(s);
    }

    void AddTable(string n, float x, float z, float w, float d, Color top)
    {
        const float h = 1.1f;
        Box(n + " Top", new Vector3(x, h, z), new Vector3(w, 0.1f, d), top);
        Color leg = new Color(0.35f, 0.22f, 0.12f);
        float lx = w * 0.5f - 0.08f, lz = d * 0.5f - 0.08f;
        Box(n + " Leg", new Vector3(x - lx, h * 0.5f, z - lz), new Vector3(0.1f, h, 0.1f), leg, false);
        Box(n + " Leg", new Vector3(x + lx, h * 0.5f, z - lz), new Vector3(0.1f, h, 0.1f), leg, false);
        Box(n + " Leg", new Vector3(x - lx, h * 0.5f, z + lz), new Vector3(0.1f, h, 0.1f), leg, false);
        Box(n + " Leg", new Vector3(x + lx, h * 0.5f, z + lz), new Vector3(0.1f, h, 0.1f), leg, false);
        covers.Add(new Bounds(new Vector3(x, 0.5f, z), new Vector3(w - 0.1f, 1f, d - 0.1f)));
    }

    void AddFire(float x, float z)
    {
        var grp = new GameObject("Fire");
        grp.transform.SetParent(worldRoot.transform, false);
        grp.transform.position = new Vector3(x, 0f, z);
        var a = Prim(PrimitiveType.Sphere, "f1", new Vector3(x, 0.7f, z), Vector3.one * 1.7f, new Color(1f, 0.45f, 0.05f), false, grp.transform);
        var b = Prim(PrimitiveType.Sphere, "f2", new Vector3(x + 0.4f, 0.5f, z + 0.3f), Vector3.one * 1.1f, new Color(0.9f, 0.1f, 0.05f), false, grp.transform);
        var c = Prim(PrimitiveType.Sphere, "f3", new Vector3(x - 0.2f, 1.3f, z), Vector3.one * 0.9f, new Color(1f, 0.85f, 0.1f), false, grp.transform);
        hazards.Add(new Hazard
        {
            type = HazardType.Fire, label = "FIRE", vis = grp.transform,
            b = new Bounds(new Vector3(x, 1f, z), new Vector3(4.4f, 3f, 4.4f)),
            rends = new[] { a.GetComponent<Renderer>(), b.GetComponent<Renderer>(), c.GetComponent<Renderer>() }
        });
    }

    void AddWire(float cx, float z, float len)
    {
        var grp = new GameObject("PowerLine");
        grp.transform.SetParent(worldRoot.transform, false);
        grp.transform.position = new Vector3(cx, 0f, z);
        Prim(PrimitiveType.Cube, "wire", new Vector3(cx, 0.15f, z), new Vector3(len, 0.12f, 0.12f), new Color(0.08f, 0.08f, 0.08f), false, grp.transform);
        var sp = Prim(PrimitiveType.Sphere, "spark", new Vector3(cx, 0.45f, z), Vector3.one * 0.5f, new Color(1f, 1f, 0.2f), false, grp.transform);
        var sp2 = Prim(PrimitiveType.Sphere, "spark", new Vector3(cx + len * 0.25f, 0.4f, z), Vector3.one * 0.4f, new Color(1f, 0.9f, 0.2f), false, grp.transform);
        // fallen pole
        Prim(PrimitiveType.Cylinder, "pole", new Vector3(cx - len * 0.5f, 0.25f, z), new Vector3(0.35f, 2.5f, 0.35f), new Color(0.35f, 0.25f, 0.15f), false, grp.transform)
            .transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        hazards.Add(new Hazard
        {
            type = HazardType.Wire, label = "DOWNED POWER LINE", vis = grp.transform,
            b = new Bounds(new Vector3(cx, 1f, z), new Vector3(len + 0.6f, 3f, 1.6f)),
            rends = new[] { sp.GetComponent<Renderer>(), sp2.GetComponent<Renderer>() }
        });
    }

    // ---------------- level ----------------
    void BuildWorld()
    {
        if (worldRoot != null) Destroy(worldRoot);
        worldRoot = new GameObject("World");
        pickups.Clear(); secs.Clear(); covers.Clear(); windows.Clear(); hazards.Clear(); houseLights.Clear();

        // light
        var sun = new GameObject("Sun");
        sun.transform.SetParent(worldRoot.transform, false);
        var sl = sun.AddComponent<Light>();
        sl.type = LightType.Directional;
        sl.intensity = 1.1f;
        sl.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);

        Color grass = new Color(0.30f, 0.55f, 0.25f);
        Color wall = new Color(0.93f, 0.88f, 0.76f);
        Color floor = new Color(0.58f, 0.40f, 0.26f);
        Color roof = new Color(0.80f, 0.78f, 0.75f);
        Color wood = new Color(0.50f, 0.33f, 0.18f);

        // ground + floor + ceiling
        Box("Ground", new Vector3(0f, -0.05f, -20f), new Vector3(140f, 0.1f, 140f), grass);
        Box("Floor", new Vector3(0f, 0f, 0f), new Vector3(16f, 0.1f, 10f), floor);
        Box("Ceiling", new Vector3(0f, 3.1f, 0f), new Vector3(16.6f, 0.2f, 10.6f), roof);

        // exterior walls (door gap on south wall, x = 3..5)
        Box("Wall N", new Vector3(0f, 1.55f, 5f), new Vector3(16.3f, 3f, 0.3f), wall);
        Box("Wall W", new Vector3(-8f, 1.55f, 0f), new Vector3(0.3f, 3f, 10f), wall);
        Box("Wall E", new Vector3(8f, 1.55f, 0f), new Vector3(0.3f, 3f, 10f), wall);
        Box("Wall S1", new Vector3(-2.5f, 1.55f, -5f), new Vector3(11f, 3f, 0.3f), wall);
        Box("Wall S2", new Vector3(6.5f, 1.55f, -5f), new Vector3(3f, 3f, 0.3f), wall);
        Box("Door Lintel", new Vector3(4f, 2.8f, -5f), new Vector3(2f, 0.5f, 0.3f), wall);
        Box("Door Frame", new Vector3(4f, 0.06f, -5f), new Vector3(2f, 0.04f, 0.5f), new Color(0.2f, 0.7f, 0.3f), false); // green exit mat

        // interior wall (doorway z = -1..1)
        Box("Inner Wall 1", new Vector3(0f, 1.55f, -3f), new Vector3(0.2f, 3f, 4f), wall);
        Box("Inner Wall 2", new Vector3(0f, 1.55f, 3f), new Vector3(0.2f, 3f, 4f), wall);
        Box("Inner Lintel", new Vector3(0f, 2.8f, 0f), new Vector3(0.2f, 0.5f, 2f), wall);

        // windows (glass panes on the north wall) + danger zones
        Color glass = new Color(0.6f, 0.82f, 0.95f);
        Box("Window", new Vector3(-4f, 1.7f, 4.82f), new Vector3(2.2f, 1.2f, 0.05f), glass, false);
        Box("Window", new Vector3(4f, 1.7f, 4.82f), new Vector3(2.2f, 1.2f, 0.05f), glass, false);
        windows.Add(new Bounds(new Vector3(-4f, 1f, 4f), new Vector3(3.4f, 3f, 2.2f)));
        windows.Add(new Bounds(new Vector3(4f, 1f, 4f), new Vector3(3.4f, 3f, 2.2f)));

        // ceiling lights
        AddHouseLight(new Vector3(-4f, 2.7f, 0f));
        AddHouseLight(new Vector3(4f, 2.7f, 0f));

        // ---- West room (dining / kitchen / bedroom) ----
        AddTable("Dining Table", -4f, 2.2f, 2.4f, 1.3f, wood);
        AddTable("Kitchen Table", -3.5f, -2.6f, 2.0f, 1.2f, new Color(0.6f, 0.45f, 0.3f));
        Box("Bed", new Vector3(-6.3f, 0.35f, -3.7f), new Vector3(2f, 0.5f, 1.6f), new Color(0.35f, 0.45f, 0.75f));
        Box("Chair", new Vector3(-5.8f, 0.3f, 2.2f), new Vector3(0.5f, 0.5f, 0.5f), new Color(0.4f, 0.25f, 0.15f));
        Box("Chair", new Vector3(-2.2f, 0.3f, 2.2f), new Vector3(0.5f, 0.5f, 0.5f), new Color(0.4f, 0.25f, 0.15f));
        AddSecurable("Bookshelf", new Vector3(-7.6f, 1.15f, 0.2f), new Vector3(0.5f, 2.2f, 2f), new Color(0.45f, 0.28f, 0.15f), Vector3.right);

        // ---- East room (living room / office) ----
        AddTable("Desk", 5.2f, -2.2f, 1.9f, 1.2f, new Color(0.55f, 0.4f, 0.25f));
        Box("Sofa", new Vector3(3.2f, 0.45f, 0.4f), new Vector3(2.4f, 0.9f, 1f), new Color(0.65f, 0.25f, 0.25f));
        AddSecurable("TV Cabinet", new Vector3(3.2f, 0.65f, 4.5f), new Vector3(2f, 1.2f, 0.5f), new Color(0.2f, 0.2f, 0.25f), Vector3.back);
        AddSecurable("Refrigerator", new Vector3(7.4f, 1f, -3.6f), new Vector3(0.8f, 2f, 0.8f), new Color(0.85f, 0.88f, 0.9f), Vector3.left);

        // ---- Go-Bag items ----
        AddPickup("Flashlight", "light for power outages.", new Vector3(-6.8f, 1f, 3.8f), new Color(1f, 0.85f, 0.2f));
        AddPickup("Water", "keep at least 3 liters per person per day.", new Vector3(-1.5f, 1f, -3.9f), new Color(0.3f, 0.6f, 1f));
        AddPickup("First Aid Kit", "press [H] later to heal 40 HP.", new Vector3(-6.5f, 1f, -1.8f), new Color(1f, 0.25f, 0.25f));
        AddPickup("Whistle", "blow it to signal rescuers if trapped.", new Vector3(6.6f, 1f, 3.6f), new Color(0.9f, 0.9f, 0.9f));
        AddPickup("Radio", "listen to PHIVOLCS / NDRRMC advisories.", new Vector3(1.4f, 1f, 3.6f), new Color(0.3f, 0.3f, 0.3f));
        AddPickup("Canned Food", "ready-to-eat food for 72 hours.", new Vector3(6.6f, 1f, -0.2f), new Color(0.9f, 0.6f, 0.2f));

        // ---- Outside ----
        Box("Pavement", new Vector3(4f, 0.02f, -23f), new Vector3(3.2f, 0.04f, 36f), new Color(0.6f, 0.6f, 0.6f), false);

        // invisible boundary walls
        MakeBoundary(new Vector3(0f, 2f, 13f), new Vector3(70f, 4f, 1f));
        MakeBoundary(new Vector3(0f, 2f, -52f), new Vector3(70f, 4f, 1f));
        MakeBoundary(new Vector3(-32f, 2f, -20f), new Vector3(1f, 4f, 70f));
        MakeBoundary(new Vector3(32f, 2f, -20f), new Vector3(1f, 4f, 70f));

        // trees
        var rnd = new System.Random(7);
        for (int i = 0; i < 45; i++)
        {
            float x = (float)(rnd.NextDouble() * 56 - 28);
            float z = (float)(rnd.NextDouble() * 60 - 50);
            if (x > -10f && x < 10f && z > -7f) continue;                 // keep house area clear
            if (x > 0.5f && x < 8f) continue;                              // keep the evacuation path clear
            if (Dist2D(new Vector3(x, 0, z), AssemblyPos) < 8f) continue;
            Prim(PrimitiveType.Cylinder, "Trunk", new Vector3(x, 1.2f, z), new Vector3(0.45f, 1.2f, 0.45f), new Color(0.4f, 0.27f, 0.15f), true);
            Prim(PrimitiveType.Sphere, "Leaves", new Vector3(x, 3.6f, z), new Vector3(3.2f, 3.2f, 3.2f), new Color(0.15f, 0.45f, 0.18f), false);
        }

        // neighbour houses (background)
        Box("Neighbour House", new Vector3(-20f, 2.2f, -18f), new Vector3(8f, 4.4f, 8f), new Color(0.85f, 0.7f, 0.6f));
        Box("Neighbour House", new Vector3(21f, 2.2f, -24f), new Vector3(9f, 4.4f, 7f), new Color(0.7f, 0.8f, 0.85f));
        Box("Neighbour House", new Vector3(-21f, 2.2f, -36f), new Vector3(7f, 4.4f, 9f), new Color(0.9f, 0.85f, 0.6f));

        // ---- Hazards along the evacuation route ----
        AddFire(2.0f, -12f);
        AddWire(6.0f, -18f, 10f);
        AddFire(-1.0f, -31f);
        AddFire(9.0f, -33f);
        AddWire(-2.0f, -35f, 8f);
        // collapsed wall rubble (solid)
        var rr = new System.Random(11);
        for (int i = 0; i < 6; i++)
        {
            var g = Box("Rubble", new Vector3(4f + (float)(rr.NextDouble() * 5 - 2.5), 0.4f + i * 0.05f, -26f + (float)(rr.NextDouble() * 1.6 - 0.8)),
                        new Vector3(1.6f, 0.9f, 1.2f), new Color(0.5f, 0.5f, 0.48f));
            g.transform.rotation = Quaternion.Euler(0f, (float)(rr.NextDouble() * 60), (float)(rr.NextDouble() * 20 - 10));
        }

        // ---- Assembly area ----
        Prim(PrimitiveType.Cylinder, "Assembly Area", new Vector3(AssemblyPos.x, 0.03f, AssemblyPos.z), new Vector3(AssemblyRadius * 2f, 0.02f, AssemblyRadius * 2f), new Color(0.2f, 0.75f, 0.3f), false);
        Prim(PrimitiveType.Cylinder, "Flag Pole", new Vector3(AssemblyPos.x, 4f, AssemblyPos.z), new Vector3(0.12f, 4f, 0.12f), new Color(0.9f, 0.9f, 0.9f), false);
        Box("Flag", new Vector3(AssemblyPos.x + 1f, 7f, AssemblyPos.z), new Vector3(2f, 1.2f, 0.05f), new Color(0.1f, 0.8f, 0.3f), false);
        Prim(PrimitiveType.Cylinder, "Beacon", new Vector3(AssemblyPos.x, 20f, AssemblyPos.z), new Vector3(0.3f, 20f, 0.3f), new Color(0.3f, 1f, 0.4f), false);
    }

    void AddHouseLight(Vector3 pos)
    {
        var g = new GameObject("House Light");
        g.transform.SetParent(worldRoot.transform, false);
        g.transform.position = pos;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 12f;
        l.intensity = 1f;
        houseLights.Add(l);
        Box("Lamp", pos + Vector3.up * 0.3f, new Vector3(0.5f, 0.1f, 0.5f), new Color(1f, 1f, 0.85f), false);
    }

    void MakeBoundary(Vector3 pos, Vector3 size)
    {
        var g = Box("Boundary", pos, size, Color.white);
        Destroy(g.GetComponent<MeshRenderer>());
    }

    // ---------------- per-frame world animation ----------------
    void AnimateWorld()
    {
        float t = Time.time;

        foreach (var p in pickups)
        {
            if (p.taken) continue;
            p.t.position = p.basePos + Vector3.up * (Mathf.Sin(t * 2.5f + p.basePos.x) * 0.1f);
            p.t.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        }

        int i = 0;
        foreach (var h in hazards)
        {
            i++;
            if (h.type == HazardType.Fire)
            {
                float s = 1f + 0.12f * Mathf.Sin(t * 12f + i);
                h.vis.localScale = new Vector3(s, 1f + 0.2f * Mathf.Sin(t * 9f + i * 2f), s);
            }
            else
            {
                foreach (var r in h.rends) r.enabled = Random.value > 0.5f;
            }
        }

        // toppling furniture
        foreach (var s in secs)
        {
            if (s.topple < 0f || s.angle >= 80f) continue;
            float da = Mathf.Min(80f - s.angle, 110f * Time.deltaTime);
            Vector3 axis = Vector3.Cross(Vector3.up, s.dir);
            s.t.RotateAround(s.basePoint, axis, da);
            s.angle += da;
            if (!s.hit && s.angle >= 40f)
            {
                s.hit = true;
                PlaySfx(cHit, 1f);
                if (state == GameState.Quake)
                {
                    Vector3 pp = player.transform.position;
                    Vector3 to = new Vector3(pp.x - s.basePoint.x, 0f, pp.z - s.basePoint.z);
                    float d = to.magnitude;
                    if (d < s.height + 0.3f && Vector3.Dot(to.normalized, s.dir) > 0.3f)
                    {
                        if (player.covering) { savedByCover++; Say("The table saved you from the falling " + s.name + "!", 3f); }
                        else player.Damage(25f, "The unsecured " + s.name + " toppled over you. Anchor heavy furniture BEFORE an earthquake!", true);
                    }
                    else
                    {
                        Say("The unsecured " + s.name + " toppled over! Anchor heavy furniture next time.", 3f);
                    }
                }
            }
        }
    }
}
