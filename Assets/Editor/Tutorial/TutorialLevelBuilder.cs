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
