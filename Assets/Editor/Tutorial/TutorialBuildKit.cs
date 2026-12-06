using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Tilemaps;

/// <summary>
/// Shared helpers for building the tutorial rooms from code: painting a room from a text map,
/// placing prefabs on grid squares (prefab links are kept), setting label text and wiring
/// UnityEvents with persistent listeners (so the wiring is saved in the scene like Inspector wiring).
/// </summary>
public static class TutorialBuildKit
{
    public const string PrefabFolder = "Assets/Prefabs/Tutorial/";
    public const int RoomHeight = 32;

    // The scene's grid + tilemaps + the tiles we paint with.
    public class Level
    {
        public Grid grid;
        public Tilemap floor, walls, pits, decor;
        public TileBase floorTile, wallTile, pitTile;
        public TileBase[] decorTiles;
        public GameObject wallShadowPrefab;
    }

    // ---------------------------------------------------------------- level lookup
    public static Level FindLevel()
    {
        Level level = new Level();
        GameObject gridObject = GameObject.Find("Grid");
        level.grid = gridObject.GetComponent<Grid>();
        level.floor = gridObject.transform.Find("Floor").GetComponent<Tilemap>();
        level.walls = gridObject.transform.Find("Walls").GetComponent<Tilemap>();
        level.pits = gridObject.transform.Find("Pits").GetComponent<Tilemap>();

        // Optional decoration layer: no collider, drawn just above the floor.
        Transform decor = gridObject.transform.Find("Decor");
        if (decor == null)
        {
            GameObject d = new GameObject("Decor", typeof(Tilemap), typeof(TilemapRenderer));
            d.transform.SetParent(gridObject.transform, false);
            d.layer = level.floor.gameObject.layer;
            d.transform.SetSiblingIndex(level.floor.transform.GetSiblingIndex() + 1);
            TilemapRenderer floorRenderer = level.floor.GetComponent<TilemapRenderer>();
            TilemapRenderer decorRenderer = d.GetComponent<TilemapRenderer>();
            decorRenderer.sortingLayerID = floorRenderer.sortingLayerID;
            decorRenderer.sortingOrder = floorRenderer.sortingOrder + 1; // above floor; pits never overlap decor
            decor = d.transform;
        }
        level.decor = decor.GetComponent<Tilemap>();

        level.floorTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Art/Placeholder/FloorTile.asset");
        level.wallTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Art/Placeholder/WallTile.asset");
        level.pitTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Art/Tiles/PitRuleTile.asset");
        string[] decorNames = { "Nether_Bones", "Nether_SkullsBones", "Nether_Cracked", "Nether_Normal2" };
        level.decorTiles = new TileBase[decorNames.Length];
        for (int i = 0; i < decorNames.Length; i++)
            level.decorTiles[i] = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Art/Tiles/Tile Assets/" + decorNames[i] + ".asset");
        level.wallShadowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Placeholder/WallShadow.prefab");
        return level;
    }

    public static Vector3 CellCenter(Level level, int x, int y)
    {
        return level.grid.GetCellCenterWorld(new Vector3Int(x, y, 0));
    }

    // ---------------------------------------------------------------- text map
    // Draw into a canvas with rectangles, then turn it into rows for PaintRoom.
    public class MapCanvas
    {
        readonly int x0, y0, width, height;
        readonly char[,] cells;

        public MapCanvas(int x0, int y0, int width, int height, char fill)
        {
            this.x0 = x0; this.y0 = y0; this.width = width; this.height = height;
            cells = new char[width, height];
            Fill(x0, y0, x0 + width - 1, y0 + height - 1, fill);
        }

        // Inclusive absolute coordinates.
        public void Fill(int xa, int ya, int xb, int yb, char ch)
        {
            for (int x = xa; x <= xb; x++)
                for (int y = ya; y <= yb; y++)
                    Set(x, y, ch);
        }

        public void Set(int x, int y, char ch)
        {
            cells[x - x0, y - y0] = ch;
        }

        // Top row = highest y.
        public string[] ToRows()
        {
            string[] rows = new string[height];
            for (int row = 0; row < height; row++)
            {
                int y = y0 + height - 1 - row;
                char[] line = new char[width];
                for (int x = 0; x < width; x++) line[x] = cells[x, y - y0];
                rows[row] = new string(line);
            }
            return rows;
        }
    }

    // Legend: '#' wall, '.' floor, '_' pit (floor painted under it too), ' ' nothing.
    public static void PaintRoom(Level level, string[] rows, int x0, int yTop)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            for (int j = 0; j < rows[i].Length; j++)
            {
                Vector3Int cell = new Vector3Int(x0 + j, yTop - i, 0);
                switch (rows[i][j])
                {
                    case '#': level.walls.SetTile(cell, level.wallTile); break;
                    case '.': level.floor.SetTile(cell, level.floorTile); break;
                    case '_':
                        level.floor.SetTile(cell, level.floorTile);
                        level.pits.SetTile(cell, level.pitTile);
                        break;
                }
            }
        }
    }

    // Empties every tilemap (and the wall shadows) for columns xMin..xMax.
    public static void ClearTiles(Level level, int xMin, int xMax)
    {
        for (int x = xMin; x <= xMax; x++)
        {
            for (int y = 0; y < RoomHeight; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                level.floor.SetTile(cell, null);
                level.walls.SetTile(cell, null);
                level.pits.SetTile(cell, null);
                level.decor.SetTile(cell, null);
            }
        }
        DestroyShadows(level, xMin, xMax);
    }

    static void DestroyShadows(Level level, int xMin, int xMax)
    {
        Transform parent = level.walls.transform;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            int cx = Mathf.FloorToInt(child.position.x);
            if (cx >= xMin && cx <= xMax) Object.DestroyImmediate(child.gameObject);
        }
    }

    // One shadow caster per wall that touches open floor (the Walls tilemap merges them into one shadow).
    public static void RebuildWallShadows(Level level, int xMin, int xMax)
    {
        DestroyShadows(level, xMin, xMax);
        for (int x = xMin; x <= xMax; x++)
        {
            for (int y = 0; y < RoomHeight; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                if (!level.walls.HasTile(cell) || !TouchesOpenCell(level, cell)) continue;
                GameObject shadow = (GameObject)PrefabUtility.InstantiatePrefab(level.wallShadowPrefab, level.walls.transform);
                shadow.transform.position = CellCenter(level, x, y);
            }
        }
    }

    static bool TouchesOpenCell(Level level, Vector3Int cell)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                Vector3Int n = new Vector3Int(cell.x + dx, cell.y + dy, 0);
                if (level.floor.HasTile(n) && !level.walls.HasTile(n)) return true;
            }
        }
        return false;
    }

    // A few bones/cracks on the floor for variety (never on pits). Same seed = same result.
    public static void PaintDecor(Level level, int xMin, int xMax, int seed, float chance)
    {
        System.Random random = new System.Random(seed);
        for (int x = xMin; x <= xMax; x++)
        {
            for (int y = 0; y < RoomHeight; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                if (!level.floor.HasTile(cell) || level.walls.HasTile(cell) || level.pits.HasTile(cell)) continue;
                if (random.NextDouble() > chance) continue;
                level.decor.SetTile(cell, level.decorTiles[random.Next(level.decorTiles.Length)]);
            }
        }
    }

    // ---------------------------------------------------------------- objects
    // Marks a changed component so the change is saved (also as a prefab-instance override).
    public static void Touch(Object o)
    {
        EditorUtility.SetDirty(o);
        if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }

    public static GameObject Place(Level level, string prefabName, int x, int y, Transform parent, string label = null, string objectName = null)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + prefabName + ".prefab");
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        Vector3 position = CellCenter(level, x, y);
        position.z = asset.transform.position.z;
        go.transform.position = position;
        go.name = objectName != null ? objectName : prefabName + "_" + x + "_" + y;
        if (label != null) SetLabel(go, label);
        return go;
    }

    public static T Place<T>(Level level, string prefabName, int x, int y, Transform parent, string label = null, string objectName = null) where T : Component
    {
        return Place(level, prefabName, x, y, parent, label, objectName).GetComponent<T>();
    }

    public static void SetLabel(GameObject go, string text)
    {
        Transform label = go.transform.Find("Label");
        if (label == null) return;
        TMP_Text tmp = label.GetComponent<TMP_Text>();
        if (tmp == null) return;
        tmp.text = text;
        Touch(tmp);
    }

    // The enemy flies/walks the loop through these squares (child Transforms, so they can be dragged by hand).
    public static void SetPatrol(Level level, EnemyMover mover, params Vector2Int[] cells)
    {
        Transform[] points = new Transform[cells.Length];
        for (int i = 0; i < cells.Length; i++)
        {
            GameObject point = new GameObject("PatrolPoint_" + i);
            point.transform.SetParent(mover.transform, false);
            point.transform.position = CellCenter(level, cells[i].x, cells[i].y);
            points[i] = point.transform;
        }
        mover.mode = EnemyMover.Mode.Patrol;
        mover.patrolPoints = points;
        Touch(mover);
    }

    public static Transform MakeRoot(string name)
    {
        GameObject existing = GameObject.Find(name);
        if (existing != null) return existing.transform;
        return new GameObject(name).transform;
    }

    // Removes everything under a root (used before rebuilding a room).
    public static void ClearChildren(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.GetChild(i).gameObject);
    }

    // ---------------------------------------------------------------- event wiring
    public static void Wire(Object owner, UnityEvent ev, UnityAction call)
    {
        UnityEventTools.AddPersistentListener(ev, call);
        Touch(owner);
    }

    public static void WireFloat(Object owner, UnityEvent ev, UnityAction<float> call, float argument)
    {
        UnityEventTools.AddFloatPersistentListener(ev, call, argument);
        Touch(owner);
    }

    public static void WireInt(Object owner, UnityEvent ev, UnityAction<int> call, int argument)
    {
        UnityEventTools.AddIntPersistentListener(ev, call, argument);
        Touch(owner);
    }

    // Counter input: the source is passed along so one source can never count twice (PuzzleCounter.AddOnce).
    public static void WireCounter(Object source, UnityEvent ev, PuzzleCounter counter)
    {
        UnityEventTools.AddObjectPersistentListener<Object>(ev, counter.AddOnce, source);
        Touch(source);
    }

    // ---------------------------------------------------------------- small shared builders (x offset = room's first column)
    public static void PlaceTorches(Level level, Transform root, int ox, params int[] xy)
    {
        for (int i = 0; i + 1 < xy.Length; i += 2)
            Place(level, "Torch_Lit", ox + xy[i], xy[i + 1], root, "Torch");
    }

    public static void PlaceSign(Level level, Transform root, int ox, int x, int y, string text)
    {
        Place(level, "Sign", ox + x, y, root, text);
    }

    public static SpeechBubble PaladinBubble()
    {
        return GameObject.Find("Players/Paladin").GetComponent<SpeechBubble>();
    }

    // A DialogueTrigger (one line, voice event left empty) that the Paladin's speech bubble speaks.
    public static DialogueTrigger PlaceDialogue(Level level, Transform root, int ox, string name, int x, int y, string text)
    {
        DialogueTrigger trigger = Place<DialogueTrigger>(level, "DialogueTrigger", ox + x, y, root, null, name);
        trigger.speaker = PaladinBubble();
        SpeechBubble.DialogueLine line = new SpeechBubble.DialogueLine();
        line.text = text;
        trigger.lines = new[] { line };
        trigger.onlyOnce = true;
        Touch(trigger);
        return trigger;
    }

    // A one-time trigger square that plays a dialogue when someone steps on it.
    public static void PlaceDialogueSquare(Level level, Transform root, int ox, string name, int x, int y, DialogueTrigger dialogue)
    {
        TriggerSquare square = Place<TriggerSquare>(level, "TriggerSquare", ox + x, y, root, null, name);
        square.onlyOnce = true;
        Touch(square);
        Wire(square, square.onTriggered, dialogue.Trigger);
    }

    // Seconds a character needs for one step (the slowest player), read from the scene.
    public static float PlayerStepTime()
    {
        float slowest = 0f;
        foreach (PlayerMover mover in Object.FindObjectsByType<PlayerMover>())
            slowest = Mathf.Max(slowest, mover.stepTime);
        return slowest;
    }

    public static Vector3Int Cell(int x, int y) { return new Vector3Int(x, y, 0); }
}
