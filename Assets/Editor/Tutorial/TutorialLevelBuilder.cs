using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static TutorialBuildKit;

/// <summary>
/// Menu commands that create the Tutorial_Level scene (once) and rebuild its rooms.
/// Create copies Pandemonium_Level (players, cameras, HUD, Wwise, RoomManager stay) and empties the arena.
/// It never overwrites an existing Tutorial_Level, so hand edits are safe.
/// </summary>
public static class TutorialLevelBuilder
{
    public const string ScenePath = "Assets/Scenes/Tutorial_Level.unity";
    const string SourcePath = "Assets/Scenes/Pandemonium_Level.unity";
    const string MenuPath = "Assets/Scenes/Intro_MainMenu.unity";

    [MenuItem("Pandemonium/Tutorial/Create Tutorial Level")]
    public static void CreateTutorialLevel()
    {
        if (System.IO.File.Exists(ScenePath))
        {
            Debug.Log("Tutorial_Level already exists. Not touching it (use Rebuild Room A to redo Room A).");
            return;
        }

        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.CopyAsset(SourcePath, ScenePath);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        RemoveOldArena();
        Level level = FindLevel();
        level.floor.ClearAllTiles();
        level.walls.ClearAllTiles();
        level.pits.ClearAllTiles();
        level.decor.ClearAllTiles();
        ClearChildren(level.walls.transform); // old wall shadow casters

        Room roomA = RenameRoom("Room 1", "Room A");
        Room roomB = RenameRoom("Room 2", "Room B");
        Room roomC = MakeRoomC(roomB);

        MakeRoot("Room A Objects");
        MakeRoot("Room B Objects");
        MakeRoot("Room C Objects");

        TutorialRoomA.Build(level, roomA);
        TutorialRoomA.BuildBStub(level, roomB);

        RoomManager manager = Object.FindAnyObjectByType<RoomManager>();
        manager.startRoom = roomA;
        Touch(manager);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Tutorial_Level created with Room A, Room B (stub) and Room C (empty).");
    }

    [MenuItem("Pandemonium/Tutorial/Rebuild Room A (overwrites Room A)")]
    public static void RebuildRoomA()
    {
        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            Debug.LogWarning("Open Tutorial_Level first.");
            return;
        }
        Level level = FindLevel();
        Room roomA = FindRoom("Room A");
        TutorialRoomA.Build(level, roomA);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Room A rebuilt.");
    }

    [MenuItem("Pandemonium/Tutorial/Check Room A Routes")]
    public static void CheckRoomA()
    {
        TutorialRouteChecker rc = TutorialRoomA.CheckRoutes(FindLevel());
        Debug.Log("Room A route check: " + rc.failures + " failure(s)\n" + string.Join("\n", rc.lines));
    }

    [MenuItem("Pandemonium/Tutorial/Rebuild Room B (overwrites Room B)")]
    public static void RebuildRoomB()
    {
        if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogWarning("Open Tutorial_Level first."); return; }
        TutorialRoomB.Build(FindLevel(), FindRoom("Room B"));
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Room B rebuilt.");
    }

    [MenuItem("Pandemonium/Tutorial/Rebuild Room C (overwrites Room C)")]
    public static void RebuildRoomC()
    {
        if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogWarning("Open Tutorial_Level first."); return; }
        TutorialRoomC.Build(FindLevel(), FindRoom("Room C"));
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Room C rebuilt.");
    }

    [MenuItem("Pandemonium/Tutorial/Check Room B Routes")]
    public static void CheckRoomB()
    {
        TutorialRouteChecker rc = TutorialRoomB.CheckRoutes(FindLevel());
        Debug.Log("Room B route check: " + rc.failures + " failure(s)\n" + string.Join("\n", rc.lines));
    }

    [MenuItem("Pandemonium/Tutorial/Check Room C Routes")]
    public static void CheckRoomC()
    {
        TutorialRouteChecker rc = TutorialRoomC.CheckRoutes(FindLevel());
        Debug.Log("Room C route check: " + rc.failures + " failure(s)\n" + string.Join("\n", rc.lines));
    }

    // Every torch starts unlit and only the fairy lights it: swaps old Torch_Lit instances for Torch instances
    // (same parent, position, name, label slot), sets isLit = false and the unlit sprite, and gives the label its job.
    [MenuItem("Pandemonium/Tutorial/Make All Torches Unlit In Open Scene")]
    public static void MakeTorchesUnlit()
    {
        GameObject torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "Torch.prefab");
        int replaced = 0, fixedCount = 0;
        foreach (Torch old in Object.FindObjectsByType<Torch>(FindObjectsInactive.Include))
        {
            Torch torch = old;
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(old.gameObject);
            if (source != null && source.name == "Torch_Lit")
            {
                if (old.onLit.GetPersistentEventCount() > 0) Debug.LogWarning("Torch " + old.name + " had onLit listeners; they are not copied.", old);
                GameObject fresh = (GameObject)PrefabUtility.InstantiatePrefab(torchPrefab, old.transform.parent);
                fresh.transform.position = old.transform.position;
                fresh.transform.SetSiblingIndex(old.transform.GetSiblingIndex());
                fresh.name = old.name;
                torch = fresh.GetComponent<Torch>();
                Object.DestroyImmediate(old.gameObject);
                replaced++;
            }
            torch.isLit = false;
            SpriteRenderer sr = torch.GetComponent<SpriteRenderer>();
            if (sr != null && torch.unlitSprite != null) sr.sprite = torch.unlitSprite;
            SetLabel(torch.gameObject, TorchLabel);
            Touch(torch);
            if (sr != null) Touch(sr);
            fixedCount++;
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Torches: " + fixedCount + " set unlit, " + replaced + " Torch_Lit instances replaced in " + SceneManager.GetActiveScene().name);
    }

    // Adds the Wizard demo torch + signs to an existing Room A without rebuilding it (skips if already there).
    [MenuItem("Pandemonium/Tutorial/Add Wizard Torch Demo To Room A")]
    public static void AddWizardDemoToRoomA()
    {
        Transform root = GameObject.Find("Room A Objects").transform;
        if (root.Find("Torch_Wizard_Demo") != null) { Debug.Log("Wizard demo already there."); return; }
        TutorialRoomA.AddWizardDemo(FindLevel(), root);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    // Bat prefab = stationary bat that still attacks the fairy (a Patrol mover with no points).
    // Imp prefab = wanders in a small area (radius 2) and is not killed by arrows (only the Paladin defeats it).
    [MenuItem("Pandemonium/Tutorial/Update Bat + Imp Prefabs")]
    public static void UpdateEnemyPrefabs()
    {
        GameObject bat = PrefabUtility.LoadPrefabContents(PrefabFolder + "Bat.prefab");
        EnemyMover batMover = bat.GetComponent<EnemyMover>() != null ? bat.GetComponent<EnemyMover>() : bat.AddComponent<EnemyMover>();
        batMover.mode = EnemyMover.Mode.Patrol;
        batMover.patrolPoints = new Transform[0];
        PrefabUtility.SaveAsPrefabAsset(bat, PrefabFolder + "Bat.prefab");
        PrefabUtility.UnloadPrefabContents(bat);

        GameObject imp = PrefabUtility.LoadPrefabContents(PrefabFolder + "Imp.prefab");
        imp.GetComponent<Monster>().arrowCanDefeat = false;
        EnemyMover impMover = imp.GetComponent<EnemyMover>();
        impMover.mode = EnemyMover.Mode.Wander;
        impMover.wanderRadius = 2;
        PrefabUtility.SaveAsPrefabAsset(imp, PrefabFolder + "Imp.prefab");
        PrefabUtility.UnloadPrefabContents(imp);
    }

    // In the open scene: stationary (flying, mover-less) bats get a Patrol mover with no points; imps (ground
    // movers) wander with radius 2 and are not arrow-defeatable; patrol points are named "Patrol Point 1..N".
    [MenuItem("Pandemonium/Tutorial/Fix Bats + Imps In Open Scene")]
    public static void FixEnemiesInOpenScene()
    {
        int bats = 0, imps = 0;
        foreach (Monster m in Object.FindObjectsByType<Monster>(FindObjectsInactive.Include))
        {
            EnemyMover mover = m.GetComponent<EnemyMover>();
            if (m.isFlying && mover == null)
            {
                mover = m.gameObject.AddComponent<EnemyMover>();
                mover.mode = EnemyMover.Mode.Patrol;
                Touch(mover);
                bats++;
            }
            else if (!m.isFlying && mover != null)
            {
                mover.mode = EnemyMover.Mode.Wander;
                mover.wanderRadius = 2;
                m.arrowCanDefeat = false;
                Touch(mover);
                Touch(m);
                imps++;
            }
        }
        foreach (EnemyMover em in Object.FindObjectsByType<EnemyMover>(FindObjectsInactive.Include))
        {
            if (em.patrolPoints == null) continue;
            for (int i = 0; i < em.patrolPoints.Length; i++)
                if (em.patrolPoints[i] != null) em.patrolPoints[i].name = "Patrol Point " + (i + 1);
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Enemies: " + bats + " stationary bats got a mover, " + imps + " imps set to wander radius 2 in " + SceneManager.GetActiveScene().name);
    }

    // Moves Room A's bonus area to the new layout in the existing scene (no rebuild): bigger platform, bat loop
    // around the chest and key, Ranger square at the loop's west end facing east.
    [MenuItem("Pandemonium/Tutorial/Patch Room A Bonus Area")]
    public static void PatchRoomABonusArea()
    {
        Level level = FindLevel();
        Transform root = GameObject.Find("Room A Objects").transform;
        for (int x = 90; x <= 93; x++)
            for (int y = 2; y <= 9; y++)
            {
                level.walls.SetTile(Cell(x, y), null);
                level.floor.SetTile(Cell(x, y), level.floorTile);
            }
        RebuildWallShadows(level, 85, 100);

        MoveTo(level, root, "Chest_Bonus", 96, 6);
        MoveTo(level, root, "EventSquare_Bonus", 91, 4);
        MoveTo(level, root, "Trigger_BonusChest", 92, 6);
        MoveTo(level, root, "Bat_Bonus", 95, 4);
        EnemyMover bat = root.Find("Bat_Bonus").GetComponent<EnemyMover>();
        Vector2Int[] points = { new Vector2Int(95, 4), new Vector2Int(109, 4), new Vector2Int(109, 8), new Vector2Int(95, 8) };
        for (int i = 0; i < points.Length && i < bat.patrolPoints.Length; i++)
        {
            Vector3 p = CellCenter(level, points[i].x, points[i].y);
            p.z = bat.patrolPoints[i].position.z;
            bat.patrolPoints[i].position = p;
            bat.patrolPoints[i].name = "Patrol Point " + (i + 1);
        }
        Touch(bat);
        if (root.Find("Sign_Bonus_Ranger") == null)
            Place(level, "Sign", 91, 3, root, "Darcy: shoot the bat from here. Then the chest is safe.", "Sign_Bonus_Ranger");
        DialogueTrigger dialogue = root.Find("Dialogue_BonusChest").GetComponent<DialogueTrigger>();
        dialogue.lines[0].text = "Svetlana: That bat guards the chest. Darcy, shoot it from the marked square, and keep the fairy away until it's gone.";
        Touch(dialogue);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    [MenuItem("Pandemonium/Tutorial/Patch Room B + C Bonus Chests")]
    public static void PatchRoomsBCBonus()
    {
        Level level = FindLevel();
        TutorialRoomB.PatchBonus(level);
        TutorialRoomC.PatchBonus(level);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Room B + C bonus chests patched in place.");
    }

    // One-off: replaces the thousands of single-square shadow casters with merged rectangles, in place, per room range.
    [MenuItem("Pandemonium/Tutorial/Merge Wall Shadow Casters (all rooms)")]
    public static void MergeWallShadows()
    {
        Level level = FindLevel();
        int before = level.walls.transform.childCount;
        RebuildWallShadows(level, TutorialRoomA.XMin, TutorialRoomA.XMax, true);
        RebuildWallShadows(level, TutorialRoomB.XMin, TutorialRoomB.XMax, true);
        RebuildWallShadows(level, TutorialRoomC.XMin, TutorialRoomC.XMax, true);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Wall shadow casters: " + before + " -> " + level.walls.transform.childCount);
    }

    static void MoveTo(Level level, Transform root, string name, int x, int y)
    {
        Transform t = root.Find(name);
        Vector3 p = CellCenter(level, x, y);
        p.z = t.position.z;
        t.position = p;
        Touch(t);
    }

    // Main menu's Play button -> Tutorial_Level, and the build order Menu, Tutorial, Pandemonium.
    [MenuItem("Pandemonium/Tutorial/Wire Menu And Build Settings")]
    public static void WireMenuAndBuildSettings()
    {
        string returnTo = SceneManager.GetActiveScene().path;
        EditorSceneManager.SaveOpenScenes();

        EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        MainMenu menu = Object.FindAnyObjectByType<MainMenu>();
        menu.gameScene = "Tutorial_Level";
        Touch(menu);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        string[] first = { MenuPath, ScenePath, SourcePath };
        foreach (string p in first) scenes.Add(new EditorBuildSettingsScene(p, true));
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (System.Array.IndexOf(first, s.path) < 0) scenes.Add(s);
        }
        EditorBuildSettings.scenes = scenes.ToArray();

        if (!string.IsNullOrEmpty(returnTo) && returnTo != MenuPath) EditorSceneManager.OpenScene(returnTo, OpenSceneMode.Single);
        Debug.Log("Menu Play -> Tutorial_Level; build settings updated.");
    }

    // ---------------------------------------------------------------- helpers
    static void RemoveOldArena()
    {
        string[] roots = { "Gallery Objects", "Escape Objects", "Signs" };
        foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (System.Array.IndexOf(roots, go.name) >= 0) Object.DestroyImmediate(go);
        }
        foreach (RoomEntrance entrance in Object.FindObjectsByType<RoomEntrance>())
            Object.DestroyImmediate(entrance.gameObject);
        // The old Room 2 had a sign in it.
        GameObject oldSign = GameObject.Find("Sign_Room2");
        if (oldSign != null) Object.DestroyImmediate(oldSign);
    }

    static Room FindRoom(string name)
    {
        foreach (Room r in Object.FindObjectsByType<Room>())
            if (r.name == name) return r;
        return null;
    }

    static Room RenameRoom(string oldName, string newName)
    {
        Room room = FindRoom(oldName);
        room.name = newName;
        room.roomName = newName;
        room.entrances = new List<RoomEntrance>();
        Transform bounds = room.transform.Find(oldName + " Bounds");
        if (bounds != null) bounds.name = newName + " Bounds";
        if (room.roomCamera != null) room.roomCamera.name = newName + " Camera";
        Touch(room);
        return room;
    }

    // Room C = copy of Room B, its camera and its confiner bounds, shifted +120 in x (bounds x 240..360, y 0..32).
    static Room MakeRoomC(Room roomB)
    {
        GameObject roomObject = Object.Instantiate(roomB.gameObject);
        roomObject.name = "Room C";
        Room roomC = roomObject.GetComponent<Room>();
        roomC.roomName = "Room C";
        roomC.entrances = new List<RoomEntrance>();

        Transform boundsTransform = roomObject.transform.Find("Room B Bounds");
        boundsTransform.name = "Room C Bounds";
        PolygonCollider2D bounds = boundsTransform.GetComponent<PolygonCollider2D>();
        bounds.SetPath(0, new[] { new Vector2(240, 0), new Vector2(360, 0), new Vector2(360, 32), new Vector2(240, 32) });

        GameObject cameraObject = Object.Instantiate(roomB.roomCamera.gameObject);
        cameraObject.name = "Room C Camera";
        CinemachineConfiner2D confiner = cameraObject.GetComponent<CinemachineConfiner2D>();
        confiner.BoundingShape2D = bounds;
        confiner.InvalidateBoundingShapeCache();
        roomC.roomCamera = cameraObject.GetComponent<CinemachineCamera>();
        Touch(roomC);
        return roomC;
    }
}
