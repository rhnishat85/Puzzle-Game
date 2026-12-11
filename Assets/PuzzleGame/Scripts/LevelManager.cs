using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The heart of the game: builds each level from LevelData, tracks keys / coins / pushes / time,
// handles win / lose / restart, and draws the on-screen UI.
// Setup: put this on one empty GameObject in the scene and press Play.
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Tooltip("Level to start on (0 = Level 1). Handy for testing.")]
    public int startLevel = 0;
    public bool showTitleScreen = true;

    public enum GameState { Title, Playing, Dead, LevelComplete, GameComplete }

    public GameState State { get; private set; }
    public int LevelIndex { get; private set; }
    public int Keys { get; private set; }
    public int CoinsCollected { get; private set; }
    public int CoinsTotal { get; private set; }
    public int Pushes { get; private set; }
    public float LevelTime { get; private set; }
    public PlayerController Player { get; private set; }

    public static bool CanControl => Instance != null && Instance.State == GameState.Playing;

    // ---------- Colors ----------
    static readonly Color SkyColor        = Hex("CFE2F0");
    static readonly Color GroundColor     = Hex("9C8B72");
    static readonly Color SandA           = Hex("D9C9AA");
    static readonly Color SandB           = Hex("CBB994");
    static readonly Color StoneA          = Hex("CDBB9B");
    static readonly Color StoneB          = Hex("B3A080");
    static readonly Color RockA           = Hex("BFB29C");
    static readonly Color RockB           = Hex("A39783");
    static readonly Color PlayerColor     = Hex("4AA8F0");
    static readonly Color PlayerDark      = Hex("2F86CF");
    static readonly Color FeetColor       = Hex("F4B731");
    static readonly Color BlushColor      = Hex("FF8FA3");
    static readonly Color WoodColor       = Hex("B9783A");
    static readonly Color WoodDark        = Hex("7A4A22");
    static readonly Color HazardYellow    = Hex("F7C531");
    static readonly Color IronColor       = Hex("3D4150");
    static readonly Color MetalColor      = Hex("6B7080");
    static readonly Color GateAccent      = Hex("FF8A3D");
    static readonly Color GoldColor       = Hex("FFC93C");
    static readonly Color GuardColor      = Hex("F0475A");
    static readonly Color SpikeColor      = Hex("D7DBE4");
    static readonly Color GoalColor       = Hex("5BF08F");
    static readonly Color DarkColor       = Hex("1E2233");
    static readonly Color TextDark        = Hex("2B2D42");
    static readonly Color[] PortalColors  = { Hex("B45CFF"), Hex("3CC8FF"), Hex("FF5CC8") };

    static Color Hex(string hex)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + hex, out c);
        return c;
    }

    // ---------- Level state ----------
    string[] map;
    int width, height;
    Transform levelRoot;
    readonly List<PushBox> boxes = new List<PushBox>();
    readonly List<PressurePlate> plates = new List<PressurePlate>();
    readonly List<Door> plateDoors = new List<Door>();
    readonly Dictionary<Vector2Int, Door> doorsByCell = new Dictionary<Vector2Int, Door>();
    bool allPlatesWerePressed;

    float totalTime;
    int totalPushes;
    int deaths;
    float deadTimer;
    string deathReason = "";
    string flashText = "";
    float flashTimer;
    float bannerTimer;
    int bannerShownForLevel = -1;
    CameraFollow camFollow;

    // Confetti for the victory screen (drawn with the UI).
    struct ConfettiPiece { public Vector2 pos, vel; public float size, rot, spin; public Color color; }
    readonly List<ConfettiPiece> confetti = new List<ConfettiPiece>();
    static readonly Color[] ConfettiColors = { Hex("FF5C7A"), Hex("FFC93C"), Hex("4AA8F0"), Hex("5BF08F"), Hex("B45CFF") };

    // ================= Setup =================

    void Awake()
    {
        Instance = this;
        SetupCameraAndLighting();
    }

    void Start()
    {
        LevelIndex = Mathf.Clamp(startLevel, 0, LevelData.Levels.Length - 1);
        BuildLevel();
        State = showTitleScreen ? GameState.Title : GameState.Playing;
    }

    void SetupCameraAndLighting()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SkyColor;
        camFollow = cam.GetComponent<CameraFollow>();
        if (camFollow == null) camFollow = cam.gameObject.AddComponent<CameraFollow>();

        Light sun = null;
#if UNITY_2023_1_OR_NEWER
        var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
        var lights = FindObjectsOfType<Light>();
#endif
        foreach (var l in lights)
            if (l.type == LightType.Directional) { sun = l; break; }
        if (sun == null)
        {
            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        sun.transform.rotation = Quaternion.Euler(55f, -40f, 0f);
        sun.color = new Color(1f, 0.95f, 0.86f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.55f;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("D8E6F5");
        RenderSettings.ambientEquatorColor = Hex("B8AE9C");
        RenderSettings.ambientGroundColor = Hex("6E6452");
        QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, 80f);
    }

    // ================= Game loop =================

    void Update()
    {
        if (flashTimer > 0f) flashTimer -= Time.deltaTime;
        if (bannerTimer > 0f && State == GameState.Playing) bannerTimer -= Time.deltaTime;
        UpdateConfetti();

        switch (State)
        {
            case GameState.Title:
                if (PuzzleInput.ConfirmPressed()) State = GameState.Playing;
                break;

            case GameState.Playing:
                LevelTime += Time.deltaTime;
                if (PuzzleInput.RestartPressed()) { BuildLevel(); break; }
                UpdatePlates();
                break;

            case GameState.Dead:
                deadTimer -= Time.deltaTime;
                if (deadTimer <= 0f) { BuildLevel(); State = GameState.Playing; }
                break;

            case GameState.LevelComplete:
                if (PuzzleInput.ConfirmPressed()) { LevelIndex++; BuildLevel(); State = GameState.Playing; }
                else if (PuzzleInput.RestartPressed()) { BuildLevel(); State = GameState.Playing; }
                break;

            case GameState.GameComplete:
                if (PuzzleInput.ConfirmPressed())
                {
                    LevelIndex = 0; totalTime = 0f; totalPushes = 0; deaths = 0;
                    BuildLevel();
                    State = GameState.Playing;
                }
                break;
        }
    }

    void UpdatePlates()
    {
        if (plates.Count == 0) return;

        bool all = true;
        foreach (var plate in plates)
        {
            bool pressed = false;
            foreach (var box in boxes)
                if (box.Cell == plate.Cell && !box.IsMoving) { pressed = true; break; }
            plate.SetPressed(pressed);
            if (!pressed) all = false;
        }

        foreach (var door in plateDoors)
        {
            if (all) door.Open();
            else if (!IsCellOccupied(door.Cell)) door.Close();
        }

        if (all && !allPlatesWerePressed)
            Flash(plates.Count > 1 ? "All switches activated! The gate is open." : "Switch activated! The gate is open.");
        allPlatesWerePressed = all;
    }

    // ================= Called by other scripts =================

    public static Vector3 CellToWorld(Vector2Int cell, float y)
    {
        return new Vector3(cell.x, y, -cell.y);
    }

    public static Vector2Int WorldToCell(Vector3 p)
    {
        return new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(-p.z));
    }

    public bool PlayerWithin(Vector3 point, float radius)
    {
        if (Player == null || Player.IsDead) return false;
        Vector3 d = Player.transform.position - point;
        d.y = 0f;
        return d.sqrMagnitude < radius * radius;
    }

    public bool IsBlockedForBox(Vector2Int cell)
    {
        char ch = CharAt(cell);
        if (ch == '#' || ch == ' ' || ch == 'R' || ch == 'K' || ch == 'C' || ch == 'G' || ch == 'O') return true;

        Door door;
        if (doorsByCell.TryGetValue(cell, out door) && !door.IsOpen) return true;

        foreach (var box in boxes)
            if (box.Cell == cell) return true;
        return false;
    }

    public void CountPush()
    {
        Pushes++;
    }

    public void AddKey()
    {
        Keys++;
        Flash("You got a key!");
    }

    public bool UseKey()
    {
        if (Keys <= 0) return false;
        Keys--;
        return true;
    }

    public void CollectCoin()
    {
        CoinsCollected++;
        Flash("Coin " + CoinsCollected + "/" + CoinsTotal);
    }

    public void KillPlayer(string reason)
    {
        if (State != GameState.Playing) return;
        State = GameState.Dead;
        deaths++;
        deadTimer = 1.3f;
        deathReason = reason;
        if (Player != null) Player.Die();
    }

    public void CompleteLevel()
    {
        if (State != GameState.Playing) return;
        totalTime += LevelTime;
        totalPushes += Pushes;
        State = LevelIndex >= LevelData.Levels.Length - 1 ? GameState.GameComplete : GameState.LevelComplete;
        if (Player != null) Player.Celebrate();
        SpawnConfetti();
    }

    public void Flash(string text)
    {
        flashText = text;
        flashTimer = 2f;
    }

    // ================= Level building =================

    char CharAt(Vector2Int cell)
    {
        if (map == null || cell.y < 0 || cell.y >= map.Length) return ' ';
        string row = map[cell.y];
        if (cell.x < 0 || cell.x >= row.Length) return ' ';
        return row[cell.x];
    }

    bool IsSolid(Vector2Int cell)
    {
        char ch = CharAt(cell);
        return ch == '#' || ch == ' ' || ch == 'R';
    }

    bool IsWalkable(Vector2Int cell)
    {
        char ch = CharAt(cell);
        return ch != '#' && ch != ' ';
    }

    bool IsCellOccupied(Vector2Int cell)
    {
        foreach (var box in boxes)
            if (box.Cell == cell) return true;
        return Player != null && WorldToCell(Player.transform.position) == cell;
    }

    void BuildLevel()
    {
        if (levelRoot != null) Destroy(levelRoot.gameObject);
        boxes.Clear();
        plates.Clear();
        plateDoors.Clear();
        doorsByCell.Clear();
        confetti.Clear();
        Keys = 0;
        CoinsCollected = 0;
        CoinsTotal = 0;
        Pushes = 0;
        LevelTime = 0f;
        flashTimer = 0f;
        allPlatesWerePressed = false;
        Player = null;

        if (bannerShownForLevel != LevelIndex)
        {
            bannerTimer = 2.5f;
            bannerShownForLevel = LevelIndex;
        }

        map = LevelData.Levels[LevelIndex].map;
        height = map.Length;
        width = 0;
        foreach (var row in map) width = Mathf.Max(width, row.Length);

        levelRoot = new GameObject("Level " + (LevelIndex + 1)).transform;
        Vector3 center = new Vector3((width - 1) * 0.5f, 0f, -(height - 1) * 0.5f);

        var portals = new List<Portal>();
        Vector2Int playerCell = new Vector2Int(1, 1);

        for (int r = 0; r < height; r++)
        {
            for (int c = 0; c < map[r].Length; c++)
            {
                var cell = new Vector2Int(c, r);
                char ch = map[r][c];
                if (ch == ' ') continue;
                if (ch == '#') { BuildWall(cell); continue; }

                BuildFloor(cell);
                switch (ch)
                {
                    case 'P': playerCell = cell; break;
                    case 'R': BuildRock(cell); break;
                    case 'B': BuildCrate(cell); break;
                    case '_': BuildPlate(cell); break;
                    case 'D': BuildGate(cell); break;
                    case 'L': BuildLockedDoor(cell); break;
                    case 'K': BuildKey(cell); break;
                    case 'C': BuildCoin(cell); break;
                    case 'G': BuildGoal(cell); break;
                    case 'H': BuildGuard(cell, true, 2.5f); break;
                    case 'V': BuildGuard(cell, false, 2.5f); break;
                    case 'h': BuildGuard(cell, true, 4f); break;
                    case 'v': BuildGuard(cell, false, 4f); break;
                    case 'S': BuildSpikes(cell); break;
                    case 'O': portals.Add(BuildPortal(cell, PortalColors[(portals.Count / 2) % PortalColors.Length])); break;
                }
            }
        }

        for (int i = 0; i + 1 < portals.Count; i += 2)
        {
            portals[i].Partner = portals[i + 1];
            portals[i + 1].Partner = portals[i];
        }

        BuildPlayer(playerCell);
        camFollow.Setup(center, new Vector2(width, height), Player.transform, true);
    }

    // Same "random" look every time for the same tile.
    System.Random Rng(Vector2Int cell)
    {
        return new System.Random(cell.x * 73856093 ^ cell.y * 19349663 ^ (LevelIndex + 1) * 83492791);
    }

    static float Range(System.Random rng, float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    // Makes a primitive shape. Decorations get no collider.
    GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale,
        Color color, float glow = 0f, bool keepCollider = false)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        if (!keepCollider) DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = MaterialCache.Get(color, glow);
        return g;
    }

    GameObject CellRoot(string name, Vector2Int cell, float y)
    {
        var g = new GameObject(name);
        g.transform.SetParent(levelRoot, false);
        g.transform.position = CellToWorld(cell, y);
        return g;
    }

    Light AddPointLight(Transform parent, Vector3 localPos, Color color, float range, float intensity)
    {
        var go = new GameObject("Glow");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        return light;
    }

    // Stone brick wall: 2 rows of bricks, each row turned the other way, with small color changes.
    void BuildWall(Vector2Int cell)
    {
        var go = CellRoot("Wall", cell, 0f);
        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.55f, 0f);
        col.size = new Vector3(1f, 1.1f, 1f);

        // Walls that sit between the camera and the floor are built low, so they never hide
        // switches, coins or the player. The collider stays full height.
        bool low = IsWalkable(cell + Vector2Int.right) || IsWalkable(cell + new Vector2Int(0, -1));
        int layers = low ? 1 : 2;
        float brickH = low ? 0.34f : 0.52f;

        var rng = Rng(cell);
        for (int layer = 0; layer < layers; layer++)
        {
            float y = brickH * 0.5f + 0.02f + layer * 0.55f;
            bool alongX = (layer + cell.x + cell.y) % 2 == 0;
            for (int i = 0; i < 2; i++)
            {
                float off = i == 0 ? -0.25f : 0.25f;
                Vector3 pos = alongX ? new Vector3(off, y, 0f) : new Vector3(0f, y, off);
                Vector3 size = alongX ? new Vector3(0.47f, brickH, 0.98f) : new Vector3(0.98f, brickH, 0.47f);
                size.y += Range(rng, -0.03f, 0.03f);
                Color c = Color.Lerp(StoneA, StoneB, (float)rng.NextDouble());
                var brick = Prim(PrimitiveType.Cube, "Brick", go.transform, pos, size, c);
                brick.transform.localRotation = Quaternion.Euler(0f, Range(rng, -2f, 2f), 0f);
            }
        }
    }

    void BuildFloor(Vector2Int cell)
    {
        var rng = Rng(cell);
        Color c = Color.Lerp(SandA, SandB, (float)rng.NextDouble());
        Prim(PrimitiveType.Cube, "Floor", levelRoot, CellToWorld(cell, -0.05f), new Vector3(0.95f, 0.1f, 0.95f), c);
        // Grout between tiles
        Prim(PrimitiveType.Cube, "Grout", levelRoot, CellToWorld(cell, -0.12f), new Vector3(1.02f, 0.1f, 1.02f), GroundColor);

        // Sometimes a small pebble for detail
        if (rng.NextDouble() < 0.12)
        {
            var pebble = Prim(PrimitiveType.Cube, "Pebble", levelRoot,
                CellToWorld(cell, 0.02f) + new Vector3(Range(rng, -0.35f, 0.35f), 0f, Range(rng, -0.35f, 0.35f)),
                new Vector3(0.09f, 0.05f, 0.07f), StoneB);
            pebble.transform.rotation = Quaternion.Euler(0f, Range(rng, 0f, 90f), 0f);
        }
    }

    void BuildRock(Vector2Int cell)
    {
        var go = CellRoot("Rock", cell, 0f);
        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.45f, 0f);
        col.size = new Vector3(0.95f, 0.9f, 0.95f);

        var rng = Rng(cell);
        var a = Prim(PrimitiveType.Cube, "Stone", go.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.78f, 0.6f, 0.74f), Color.Lerp(RockA, RockB, (float)rng.NextDouble()));
        a.transform.localRotation = Quaternion.Euler(Range(rng, -4f, 4f), Range(rng, 0f, 90f), Range(rng, -4f, 4f));
        var b = Prim(PrimitiveType.Cube, "Stone", go.transform, new Vector3(Range(rng, -0.06f, 0.06f), 0.72f, Range(rng, -0.06f, 0.06f)), new Vector3(0.55f, 0.34f, 0.5f), Color.Lerp(RockA, RockB, (float)rng.NextDouble()));
        b.transform.localRotation = Quaternion.Euler(Range(rng, -8f, 8f), Range(rng, 0f, 90f), Range(rng, -8f, 8f));
        var c = Prim(PrimitiveType.Cube, "Stone", go.transform, new Vector3(0.3f, 0.12f, -0.3f), new Vector3(0.28f, 0.24f, 0.28f), RockB);
        c.transform.localRotation = Quaternion.Euler(0f, Range(rng, 0f, 90f), 0f);
    }

    void BuildPlayer(Vector2Int cell)
    {
        var go = CellRoot("Player", cell, 0.4f);
        go.AddComponent<SphereCollider>().radius = 0.38f;
        go.AddComponent<Rigidbody>();

        var visual = new GameObject("Visual").transform;
        visual.SetParent(go.transform, false);

        Prim(PrimitiveType.Cube, "Body", visual, new Vector3(0f, 0.08f, 0f), new Vector3(0.72f, 0.66f, 0.68f), PlayerColor);
        Prim(PrimitiveType.Cube, "Top", visual, new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.04f, 0.58f), Hex("7CC4F7"));
        for (int side = -1; side <= 1; side += 2)
        {
            Prim(PrimitiveType.Cube, "Eye", visual, new Vector3(0.14f * side, 0.18f, 0.345f), new Vector3(0.11f, 0.17f, 0.02f), Color.white);
            Prim(PrimitiveType.Cube, "Pupil", visual, new Vector3(0.14f * side, 0.16f, 0.355f), new Vector3(0.07f, 0.11f, 0.02f), DarkColor);
            Prim(PrimitiveType.Cube, "Blush", visual, new Vector3(0.25f * side, 0.05f, 0.345f), new Vector3(0.1f, 0.05f, 0.02f), BlushColor);
        }
        Prim(PrimitiveType.Cube, "Mouth", visual, new Vector3(0f, 0.04f, 0.345f), new Vector3(0.1f, 0.03f, 0.02f), DarkColor);

        var footL = Prim(PrimitiveType.Cube, "FootL", visual, new Vector3(-0.17f, -0.33f, 0.03f), new Vector3(0.18f, 0.12f, 0.26f), FeetColor).transform;
        var footR = Prim(PrimitiveType.Cube, "FootR", visual, new Vector3(0.17f, -0.33f, 0.03f), new Vector3(0.18f, 0.12f, 0.26f), FeetColor).transform;

        var armL = new GameObject("ArmL").transform;
        armL.SetParent(visual, false);
        armL.localPosition = new Vector3(-0.38f, 0.1f, 0f);
        Prim(PrimitiveType.Cube, "Arm", armL, new Vector3(0f, -0.12f, 0f), new Vector3(0.09f, 0.24f, 0.12f), PlayerDark);

        var armR = new GameObject("ArmR").transform;
        armR.SetParent(visual, false);
        armR.localPosition = new Vector3(0.38f, 0.1f, 0f);
        Prim(PrimitiveType.Cube, "Arm", armR, new Vector3(0f, -0.12f, 0f), new Vector3(0.09f, 0.24f, 0.12f), PlayerDark);

        Player = go.AddComponent<PlayerController>();
        Player.Init(visual, footL, footR, armL, armR);
    }

    void BuildCrate(Vector2Int cell)
    {
        var go = CellRoot("Crate", cell, 0.45f);
        go.AddComponent<BoxCollider>().size = Vector3.one * 0.9f;
        go.AddComponent<Rigidbody>();
        var t = go.transform;

        Prim(PrimitiveType.Cube, "Body", t, Vector3.zero, Vector3.one * 0.86f, WoodColor);
        Prim(PrimitiveType.Cube, "RimTop", t, new Vector3(0f, 0.4f, 0f), new Vector3(0.92f, 0.1f, 0.92f), WoodDark);
        Prim(PrimitiveType.Cube, "RimBottom", t, new Vector3(0f, -0.4f, 0f), new Vector3(0.92f, 0.1f, 0.92f), WoodDark);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Prim(PrimitiveType.Cube, "Post", t, new Vector3(0.41f * x, 0f, 0.41f * z), new Vector3(0.11f, 0.9f, 0.11f), WoodDark);

        // Diagonal planks on all four sides
        for (int side = -1; side <= 1; side += 2)
        {
            var bz = Prim(PrimitiveType.Cube, "Brace", t, new Vector3(0f, 0f, 0.44f * side), new Vector3(1.0f, 0.1f, 0.02f), WoodDark);
            bz.transform.localRotation = Quaternion.Euler(0f, 0f, 45f * side);
            var bx = Prim(PrimitiveType.Cube, "Brace", t, new Vector3(0.44f * side, 0f, 0f), new Vector3(0.02f, 0.1f, 1.0f), WoodDark);
            bx.transform.localRotation = Quaternion.Euler(45f * side, 0f, 0f);
        }

        // Yellow/black hazard label on top
        Prim(PrimitiveType.Cube, "Label", t, new Vector3(0f, 0.435f, 0f), new Vector3(0.46f, 0.02f, 0.2f), HazardYellow);
        for (int i = -1; i <= 1; i++)
        {
            var stripe = Prim(PrimitiveType.Cube, "Stripe", t, new Vector3(0.13f * i, 0.445f, 0f), new Vector3(0.05f, 0.02f, 0.2f), DarkColor);
            stripe.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
        }

        var box = go.AddComponent<PushBox>();
        box.Init(cell);
        boxes.Add(box);
    }

    void BuildPlate(Vector2Int cell)
    {
        var go = CellRoot("Switch", cell, 0f);
        Prim(PrimitiveType.Cube, "Base", go.transform, new Vector3(0f, 0.015f, 0f), new Vector3(0.86f, 0.03f, 0.86f), MetalColor);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Prim(PrimitiveType.Cube, "Bolt", go.transform, new Vector3(0.35f * x, 0.035f, 0.35f * z), new Vector3(0.06f, 0.02f, 0.06f), DarkColor);

        var top = new GameObject("Top").transform;
        top.SetParent(go.transform, false);
        var pad = Prim(PrimitiveType.Cylinder, "Pad", top, new Vector3(0f, 0.04f, 0f), new Vector3(0.64f, 0.015f, 0.64f), Color.red);
        var ring = Prim(PrimitiveType.Cylinder, "Ring", top, new Vector3(0f, 0.05f, 0f), new Vector3(0.44f, 0.015f, 0.44f), Color.white);
        Prim(PrimitiveType.Cylinder, "Center", top, new Vector3(0f, 0.06f, 0f), new Vector3(0.2f, 0.015f, 0.2f), MetalColor);
        var glow = AddPointLight(go.transform, new Vector3(0f, 0.6f, 0f), Color.red, 1.8f, 1.2f);

        var plate = go.AddComponent<PressurePlate>();
        plate.Init(cell, top, pad.GetComponent<Renderer>(), ring.GetComponent<Renderer>(), glow);
        plates.Add(plate);
    }

    // Iron gate between two walls. Opens when all switches are pressed.
    void BuildGate(Vector2Int cell)
    {
        var go = CellRoot("Gate", cell, 0.55f);
        go.AddComponent<BoxCollider>().size = new Vector3(1f, 1.1f, 1f);

        // The bars go across the opening, so check where the walls are.
        bool across = IsSolid(cell + Vector2Int.left) || IsSolid(cell + Vector2Int.right);
        Vector3 axis = across ? Vector3.right : Vector3.forward;
        Vector3 bar = across ? new Vector3(0.08f, 1.05f, 0.08f) : new Vector3(0.08f, 1.05f, 0.08f);
        for (int i = -2; i <= 2; i++)
            Prim(PrimitiveType.Cube, "Bar", go.transform, axis * (0.19f * i), bar, IronColor);
        Vector3 rail = across ? new Vector3(0.98f, 0.08f, 0.12f) : new Vector3(0.12f, 0.08f, 0.98f);
        Prim(PrimitiveType.Cube, "Rail", go.transform, new Vector3(0f, -0.25f, 0f), rail, IronColor);
        Prim(PrimitiveType.Cube, "Rail", go.transform, new Vector3(0f, 0.2f, 0f), rail, IronColor);
        Vector3 cap = across ? new Vector3(1f, 0.1f, 0.18f) : new Vector3(0.18f, 0.1f, 1f);
        Prim(PrimitiveType.Cube, "Cap", go.transform, new Vector3(0f, 0.5f, 0f), cap, GateAccent, 0.5f);

        var door = go.AddComponent<Door>();
        door.Init(Door.DoorType.Plate, cell);
        doorsByCell[cell] = door;
        plateDoors.Add(door);
    }

    // Wooden door with a gold lock. Opens with a key.
    void BuildLockedDoor(Vector2Int cell)
    {
        var go = CellRoot("LockedDoor", cell, 0.55f);
        go.AddComponent<BoxCollider>().size = new Vector3(1f, 1.1f, 1f);

        bool across = IsSolid(cell + Vector2Int.left) || IsSolid(cell + Vector2Int.right);
        Vector3 slab = across ? new Vector3(0.98f, 1.08f, 0.3f) : new Vector3(0.3f, 1.08f, 0.98f);
        Vector3 band = across ? new Vector3(1f, 0.08f, 0.33f) : new Vector3(0.33f, 0.08f, 1f);
        Vector3 lockSize = across ? new Vector3(0.2f, 0.24f, 0.4f) : new Vector3(0.4f, 0.24f, 0.2f);

        Prim(PrimitiveType.Cube, "Slab", go.transform, Vector3.zero, slab, WoodColor);
        Prim(PrimitiveType.Cube, "Band", go.transform, new Vector3(0f, 0.32f, 0f), band, IronColor);
        Prim(PrimitiveType.Cube, "Band", go.transform, new Vector3(0f, -0.32f, 0f), band, IronColor);
        Prim(PrimitiveType.Cube, "Lock", go.transform, new Vector3(0f, 0.02f, 0f), lockSize, GoldColor, 0.5f);

        var door = go.AddComponent<Door>();
        door.Init(Door.DoorType.Locked, cell);
        doorsByCell[cell] = door;
    }

    void BuildKey(Vector2Int cell)
    {
        var go = CellRoot("Key", cell, 0.5f);
        var ringObj = Prim(PrimitiveType.Cylinder, "Ring", go.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.3f, 0.03f, 0.3f), GoldColor, 0.6f);
        ringObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Prim(PrimitiveType.Cube, "Shaft", go.transform, new Vector3(0f, -0.1f, 0f), new Vector3(0.08f, 0.36f, 0.06f), GoldColor, 0.6f);
        Prim(PrimitiveType.Cube, "Tooth", go.transform, new Vector3(0.08f, -0.2f, 0f), new Vector3(0.12f, 0.06f, 0.06f), GoldColor, 0.6f);
        Prim(PrimitiveType.Cube, "Tooth", go.transform, new Vector3(0.07f, -0.08f, 0f), new Vector3(0.1f, 0.05f, 0.06f), GoldColor, 0.6f);
        AddPointLight(go.transform, Vector3.zero, GoldColor, 1.5f, 1f);
        go.AddComponent<KeyPickup>();
    }

    void BuildCoin(Vector2Int cell)
    {
        var go = CellRoot("Coin", cell, 0.45f);
        var disc = Prim(PrimitiveType.Cylinder, "Disc", go.transform, Vector3.zero, new Vector3(0.4f, 0.03f, 0.4f), GoldColor, 0.8f);
        disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var inner = Prim(PrimitiveType.Cylinder, "Inner", go.transform, Vector3.zero, new Vector3(0.26f, 0.035f, 0.26f), Hex("FFE58A"), 0.8f);
        inner.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.AddComponent<Coin>();
        CoinsTotal++;
    }

    // Stone arch with a glowing green portal inside.
    void BuildGoal(Vector2Int cell)
    {
        var go = CellRoot("ExitArch", cell, 0f);
        var t = go.transform;

        Prim(PrimitiveType.Cube, "Pad", t, new Vector3(0f, 0.02f, 0f), new Vector3(0.9f, 0.04f, 0.9f), GoalColor, 0.5f);
        for (int side = -1; side <= 1; side += 2)
        {
            Prim(PrimitiveType.Cube, "Pillar", t, new Vector3(0.42f * side, 0.62f, 0f), new Vector3(0.2f, 1.24f, 0.34f), StoneA);
            Prim(PrimitiveType.Cube, "PillarBase", t, new Vector3(0.42f * side, 0.08f, 0f), new Vector3(0.26f, 0.16f, 0.4f), StoneB);
        }
        Prim(PrimitiveType.Cube, "Lintel", t, new Vector3(0f, 1.32f, 0f), new Vector3(1.1f, 0.22f, 0.38f), StoneB);
        Prim(PrimitiveType.Cube, "Keystone", t, new Vector3(0f, 1.42f, 0f), new Vector3(0.24f, 0.3f, 0.42f), GoldColor, 0.4f);
        var glow = Prim(PrimitiveType.Cube, "Portal", t, new Vector3(0f, 0.62f, 0f), new Vector3(0.62f, 1.2f, 0.06f), GoalColor, 1.4f);

        AddPointLight(t, new Vector3(0f, 0.8f, 0f), GoalColor, 3f, 2f);
        go.AddComponent<Goal>().Init(glow.transform);
    }

    void BuildGuard(Vector2Int cell, bool horizontal, float speed)
    {
        Vector2Int dir = horizontal ? new Vector2Int(1, 0) : new Vector2Int(0, 1);
        Vector2Int min = cell, max = cell;
        while (IsOpenForGuard(min - dir)) min -= dir;
        while (IsOpenForGuard(max + dir)) max += dir;

        var go = CellRoot("Guard", cell, 0.36f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(go.transform, false);
        Prim(PrimitiveType.Cube, "Body", visual, Vector3.zero, new Vector3(0.68f, 0.64f, 0.68f), GuardColor, 0.2f);
        Prim(PrimitiveType.Cube, "Top", visual, new Vector3(0f, 0.33f, 0f), new Vector3(0.5f, 0.04f, 0.5f), Hex("FF8090"), 0.2f);
        for (int side = -1; side <= 1; side += 2)
        {
            Prim(PrimitiveType.Cube, "Eye", visual, new Vector3(0.14f * side, 0.08f, 0.345f), new Vector3(0.15f, 0.12f, 0.02f), Color.white);
            Prim(PrimitiveType.Cube, "Pupil", visual, new Vector3(0.14f * side, 0.07f, 0.36f), new Vector3(0.07f, 0.07f, 0.02f), DarkColor);
            var brow = Prim(PrimitiveType.Cube, "Brow", visual, new Vector3(0.14f * side, 0.19f, 0.36f), new Vector3(0.2f, 0.04f, 0.02f), DarkColor);
            brow.transform.localRotation = Quaternion.Euler(0f, 0f, -20f * side);
            var horn = Prim(PrimitiveType.Cube, "Horn", visual, new Vector3(0.22f * side, 0.4f, 0f), new Vector3(0.08f, 0.16f, 0.08f), Hex("FFE0E4"));
            horn.transform.localRotation = Quaternion.Euler(0f, 0f, -20f * side);
        }

        go.AddComponent<Guard>().Init(CellToWorld(min, 0.36f), CellToWorld(max, 0.36f), CellToWorld(cell, 0.36f), speed, visual);
    }

    bool IsOpenForGuard(Vector2Int cell)
    {
        char ch = CharAt(cell);
        return ch != '#' && ch != ' ' && ch != 'R' && ch != 'D' && ch != 'L';
    }

    void BuildSpikes(Vector2Int cell)
    {
        var go = CellRoot("Spikes", cell, 0f);
        Prim(PrimitiveType.Cube, "Base", go.transform, new Vector3(0f, 0.015f, 0f), new Vector3(0.86f, 0.03f, 0.86f), MetalColor);
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
                Prim(PrimitiveType.Cube, "Hole", go.transform, new Vector3(0.24f * x, 0.032f, 0.24f * z), new Vector3(0.12f, 0.01f, 0.12f), DarkColor);

        var group = new GameObject("SpikeGroup").transform;
        group.SetParent(go.transform, false);
        group.localPosition = new Vector3(0f, -0.3f, 0f);
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                var spike = Prim(PrimitiveType.Cube, "Spike", group, new Vector3(0.24f * x, 0f, 0.24f * z), new Vector3(0.1f, 0.5f, 0.1f), SpikeColor);
                spike.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            }

        // Each row is a bit later than the one above, so the spikes move like a wave.
        go.AddComponent<SpikeTrap>().Init(group, -cell.y * 0.35f);
    }

    Portal BuildPortal(Vector2Int cell, Color color)
    {
        var go = CellRoot("Portal", cell, 0f);
        Prim(PrimitiveType.Cylinder, "Rim", go.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.9f, 0.02f, 0.9f), MetalColor);
        Prim(PrimitiveType.Cylinder, "Ring", go.transform, new Vector3(0f, 0.035f, 0f), new Vector3(0.76f, 0.02f, 0.76f), color, 0.9f);
        Prim(PrimitiveType.Cylinder, "Core", go.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.5f, 0.02f, 0.5f), Color.Lerp(color, Color.white, 0.5f), 1.1f);
        var swirl = new GameObject("Swirl").transform;
        swirl.SetParent(go.transform, false);
        Prim(PrimitiveType.Cube, "Arm", swirl, new Vector3(0f, 0.08f, 0f), new Vector3(0.6f, 0.02f, 0.07f), color, 1.3f);
        Prim(PrimitiveType.Cube, "Arm", swirl, new Vector3(0f, 0.08f, 0f), new Vector3(0.07f, 0.02f, 0.6f), color, 1.3f);
        AddPointLight(go.transform, new Vector3(0f, 0.8f, 0f), color, 2.5f, 1.5f);

        var portal = go.AddComponent<Portal>();
        portal.Init(swirl);
        return portal;
    }

    // ================= Confetti =================

    void SpawnConfetti()
    {
        confetti.Clear();
        for (int i = 0; i < 140; i++)
        {
            var p = new ConfettiPiece();
            p.pos = new Vector2(Random.Range(0f, Screen.width), Random.Range(-Screen.height * 0.6f, -10f));
            p.vel = new Vector2(Random.Range(-60f, 60f), Random.Range(120f, 320f));
            p.size = Random.Range(6f, 14f) * Screen.height / 720f;
            p.rot = Random.Range(0f, 360f);
            p.spin = Random.Range(-360f, 360f);
            p.color = ConfettiColors[Random.Range(0, ConfettiColors.Length)];
            confetti.Add(p);
        }
    }

    void UpdateConfetti()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < confetti.Count; i++)
        {
            var p = confetti[i];
            p.pos += p.vel * dt;
            p.pos.x += Mathf.Sin(Time.time * 3f + i) * 40f * dt;
            p.rot += p.spin * dt;
            if (p.pos.y > Screen.height + 20f) p.pos.y = -20f; // loop while the victory screen is up
            confetti[i] = p;
        }
    }

    // ================= UI =================

    void OnGUI()
    {
        float s = Screen.height / 720f;

        if (State == GameState.Title)
        {
            DrawTitle(s);
            return;
        }

        DrawHud(s);

        if (State == GameState.Playing && bannerTimer > 0f)
        {
            float a = Mathf.Clamp01(bannerTimer / 0.6f);
            ShadowLabel(new Rect(0, Screen.height * 0.3f, Screen.width, 80 * s), "LEVEL " + (LevelIndex + 1).ToString("00"),
                MakeStyle(64, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(TextDark.r, TextDark.g, TextDark.b, a), s), true);
            ShadowLabel(new Rect(0, Screen.height * 0.3f + 75 * s, Screen.width, 50 * s), LevelData.Levels[LevelIndex].name,
                MakeStyle(32, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.18f, 0.53f, 0.81f, a), s), true);
        }

        if (State == GameState.Playing && flashTimer > 0f)
        {
            float a = Mathf.Clamp01(flashTimer / 0.4f);
            var st = MakeStyle(24, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(TextDark.r, TextDark.g, TextDark.b, a), s);
            float w = st.CalcSize(new GUIContent(flashText)).x + 50 * s;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.84f, w, 46 * s);
            Card(r, s, a);
            GUI.Label(r, flashText, st);
        }

        if (State == GameState.Dead)
        {
            FillRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.85f, 0.1f, 0.15f, 0.3f * Mathf.Clamp01(deadTimer / 1.3f)));
            var r = new Rect((Screen.width - 520 * s) * 0.5f, Screen.height * 0.36f, 520 * s, 140 * s);
            Card(r, s, 1f);
            GUI.Label(new Rect(r.x, r.y + 15 * s, r.width, 70 * s), "OUCH!",
                MakeStyle(56, FontStyle.Bold, TextAnchor.MiddleCenter, GuardColor, s));
            GUI.Label(new Rect(r.x, r.y + 82 * s, r.width, 40 * s), deathReason + " Try again!",
                MakeStyle(24, FontStyle.Normal, TextAnchor.MiddleCenter, TextDark, s));
        }

        if (State == GameState.LevelComplete || State == GameState.GameComplete)
        {
            foreach (var p in confetti)
            {
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(p.rot, p.pos);
                FillRect(new Rect(p.pos.x - p.size * 0.5f, p.pos.y - p.size * 0.25f, p.size, p.size * 0.5f), p.color);
                GUI.matrix = m;
            }
        }

        if (State == GameState.LevelComplete)
        {
            string coins = CoinsTotal > 0 ? "      Coins: " + CoinsCollected + "/" + CoinsTotal : "";
            DrawCenterPanel(s, "LEVEL COMPLETE!", "Pushes: " + Pushes + "      Time: " + LevelTime.ToString("0.0") + "s" + coins,
                "Press ENTER for Next Level   |   R to Replay");
        }

        if (State == GameState.GameComplete)
        {
            DrawCenterPanel(s, "YOU WIN!",
                "All " + LevelData.Levels.Length + " levels cleared!\nTotal pushes: " + totalPushes + "    Time: " + totalTime.ToString("0.0") + "s    Deaths: " + deaths,
                "Press ENTER to Play Again");
        }
    }

    void DrawTitle(float s)
    {
        FillRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.9f, 0.94f, 0.98f, 0.72f));
        var r = new Rect((Screen.width - 820 * s) * 0.5f, Screen.height * 0.16f, 820 * s, 460 * s);
        Card(r, s, 1f);

        GUI.Label(new Rect(r.x, r.y + 30 * s, r.width, 110 * s), "BOX QUEST",
            MakeStyle(96, FontStyle.Bold, TextAnchor.MiddleCenter, Hex("2F86CF"), s));
        GUI.Label(new Rect(r.x, r.y + 135 * s, r.width, 40 * s), "A 3D Puzzle Adventure",
            MakeStyle(30, FontStyle.Bold, TextAnchor.MiddleCenter, TextDark, s));
        GUI.Label(new Rect(r.x + 30 * s, r.y + 200 * s, r.width - 60 * s, 70 * s),
            "Push crates onto switches  •  Collect keys  •  Dodge guards and spikes  •  Jump through portals",
            MakeStyle(22, FontStyle.Normal, TextAnchor.MiddleCenter, Hex("5A5E78"), s));
        GUI.Label(new Rect(r.x, r.y + 285 * s, r.width, 40 * s),
            "WASD / Arrow Keys = Move        R = Restart Level",
            MakeStyle(22, FontStyle.Bold, TextAnchor.MiddleCenter, Hex("5A5E78"), s));

        float blink = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
        GUI.Label(new Rect(r.x, r.y + 360 * s, r.width, 60 * s), "Press ENTER to Start",
            MakeStyle(36, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.15f, 0.65f, 0.35f, blink), s));
    }

    void DrawHud(float s)
    {
        var info = LevelData.Levels[LevelIndex];

        string top = "LEVEL " + (LevelIndex + 1).ToString("00") + "  |  PUSHES: " + Pushes.ToString("00") + "  |  KEYS: " + Keys;
        if (CoinsTotal > 0) top += "  |  COINS: " + CoinsCollected + "/" + CoinsTotal;
        var topStyle = MakeStyle(20, FontStyle.Bold, TextAnchor.MiddleCenter, TextDark, s);
        topStyle.wordWrap = false;
        float w = topStyle.CalcSize(new GUIContent(top)).x + 40 * s;
        var r1 = new Rect(16 * s, 16 * s, w, 44 * s);
        Card(r1, s, 1f);
        GUI.Label(r1, top, topStyle);

        var hintStyle = MakeStyle(17, FontStyle.Normal, TextAnchor.MiddleLeft, Hex("4A4E68"), s);
        var r2 = new Rect(16 * s, 68 * s, 470 * s, 58 * s);
        Card(r2, s, 0.9f);
        GUI.Label(new Rect(r2.x + 14 * s, r2.y, r2.width - 24 * s, r2.height), info.name + ": " + info.hint, hintStyle);

        var help = new Rect(Screen.width - 300 * s, 16 * s, 284 * s, 44 * s);
        Card(help, s, 1f);
        GUI.Label(help, "WASD / Arrows: Move     R: Restart",
            MakeStyle(16, FontStyle.Bold, TextAnchor.MiddleCenter, TextDark, s));
    }

    void DrawCenterPanel(float s, string title, string body, string footer)
    {
        var rect = new Rect((Screen.width - 680 * s) * 0.5f, Screen.height * 0.5f, 680 * s, 250 * s);
        Card(rect, s, 1f);

        // Corner brackets like a picture frame
        float b = 34 * s, th = 4 * s, pad = 12 * s;
        Color bc = Hex("9AA7B8");
        FillRect(new Rect(rect.x - pad, rect.y - pad, b, th), bc);
        FillRect(new Rect(rect.x - pad, rect.y - pad, th, b), bc);
        FillRect(new Rect(rect.xMax + pad - b, rect.y - pad, b, th), bc);
        FillRect(new Rect(rect.xMax + pad - th, rect.y - pad, th, b), bc);
        FillRect(new Rect(rect.x - pad, rect.yMax + pad - th, b, th), bc);
        FillRect(new Rect(rect.x - pad, rect.yMax + pad - b, th, b), bc);
        FillRect(new Rect(rect.xMax + pad - b, rect.yMax + pad - th, b, th), bc);
        FillRect(new Rect(rect.xMax + pad - th, rect.yMax + pad - b, th, b), bc);

        GUI.Label(new Rect(rect.x, rect.y + 20 * s, rect.width, 80 * s), title,
            MakeStyle(58, FontStyle.Bold, TextAnchor.MiddleCenter, TextDark, s));
        GUI.Label(new Rect(rect.x, rect.y + 100 * s, rect.width, 80 * s), body,
            MakeStyle(24, FontStyle.Bold, TextAnchor.MiddleCenter, Hex("3A3E58"), s));
        float blink = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
        GUI.Label(new Rect(rect.x, rect.y + 190 * s, rect.width, 40 * s), footer,
            MakeStyle(22, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.23f, 0.25f, 0.35f, blink), s));
    }

    // Light rounded-looking card: soft shadow, border, white fill.
    static void Card(Rect r, float s, float alpha)
    {
        float o = 4 * s;
        FillRect(new Rect(r.x + o, r.y + o, r.width, r.height), new Color(0.2f, 0.25f, 0.35f, 0.18f * alpha));
        FillRect(new Rect(r.x - 2 * s, r.y - 2 * s, r.width + 4 * s, r.height + 4 * s), new Color(0.6f, 0.67f, 0.76f, alpha));
        FillRect(r, new Color(0.97f, 0.98f, 1f, 0.96f * alpha));
    }

    static GUIStyle MakeStyle(int size, FontStyle fontStyle, TextAnchor anchor, Color color, float s)
    {
        var st = new GUIStyle(GUI.skin.label);
        st.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s));
        st.fontStyle = fontStyle;
        st.alignment = anchor;
        st.wordWrap = true;
        st.normal.textColor = color;
        return st;
    }

    static void ShadowLabel(Rect r, string text, GUIStyle style, bool lightShadow)
    {
        var shadow = new GUIStyle(style);
        shadow.normal.textColor = lightShadow
            ? new Color(1f, 1f, 1f, style.normal.textColor.a * 0.9f)
            : new Color(0f, 0f, 0f, style.normal.textColor.a * 0.6f);
        GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), text, shadow);
        GUI.Label(r, text, style);
    }

    static void FillRect(Rect r, Color color)
    {
        var old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
