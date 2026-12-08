using System.Collections.Generic;
using UnityEngine;
using static TutorialBuildKit;

/// <summary>
/// Room C (x 240..359): the harder finale. Coordinates below are LOCAL (0..119); X0 turns them into scene columns.
/// Flow: twin plates (two boulders) -> Gate C1 -> dark gauntlet (patrol bats, 2 torches, Key C on a ledge) -> Gate C2
/// -> relay hall (Wizard's timed button opens Gate C3, Rogue unlocks Lock C) -> final hall (imp, devils, target behind a
/// hidden wall) -> Gate C4 -> final Stairs that load Pandemonium_Level.
/// </summary>
public static class TutorialRoomC
{
    public const int X0 = 240;
    public const int XMin = 240, XMax = 359;
    public const float GateC3Seconds = 6f;

    static readonly Vector3Int Start = new Vector3Int(X0 + 1, 16, 0); // the Stairs entrance square

    static void Fill(MapCanvas m, int x1, int y1, int x2, int y2, char ch) { m.Fill(X0 + x1, y1, X0 + x2, y2, ch); }
    static Vector3Int V(int x, int y) { return new Vector3Int(X0 + x, y, 0); }

    // ---------------------------------------------------------------- map
    static string[] MakeMap()
    {
        MapCanvas m = new MapCanvas(X0, 0, 120, 32, '#');

        Fill(m, 0, 16, 0, 16, '.');            // passage from Room B
        Fill(m, 1, 10, 8, 22, '.');            // entry hall (stairs at 1,16)
        Fill(m, 9, 13, 15, 13, '.');           // boulder lane 1 (boulder 9,13 -> plate 15,13)
        Fill(m, 9, 19, 15, 19, '.');           // boulder lane 2 (boulder 9,19 -> plate 15,19)
        Fill(m, 9, 16, 17, 16, '.');           // corridor with Gate C1 (12,16)

        // Dark gauntlet: a 3-wide walkway between two pits; ledges beyond the pits hold torches and the key.
        Fill(m, 18, 15, 60, 17, '.');
        Fill(m, 18, 18, 60, 19, '_');
        Fill(m, 18, 13, 60, 14, '_');
        Fill(m, 18, 20, 60, 21, '.');
        Fill(m, 18, 11, 60, 12, '.');

        Fill(m, 61, 16, 62, 16, '.');          // Gate C2 (61,16)
        Fill(m, 63, 10, 76, 22, '.');          // relay hall
        Fill(m, 69, 23, 69, 25, '.');          // bonus vault: hidden wall (69,23), then (69,24), key room (68..70,25)
        Fill(m, 68, 25, 68, 25, '.');
        Fill(m, 70, 25, 70, 25, '.');
        Fill(m, 77, 16, 82, 16, '.');          // Gate C3 (77,16), Lock C (79,16), devil (81,16)
        Fill(m, 83, 9, 104, 23, '.');          // final hall
        Fill(m, 95, 24, 95, 25, '.');          // hidden wall (95,24) + target (95,25)
        Fill(m, 105, 16, 113, 16, '.');        // Gate C4 (105,16), devil (108,16), Stairs (113,16)
        return m.ToRows();
    }

    // ---------------------------------------------------------------- build
    public static void Build(Level level, Room roomC)
    {
        ClearTiles(level, XMin, XMax);
        Transform root = MakeRoot("Room C Objects");
        ClearChildren(root);

        PaintRoom(level, MakeMap(), X0, 31);
        PaintDecor(level, XMin, XMax, 9876, 0.03f);
        RebuildWallShadows(level, XMin, XMax);
        BuildObjects(level, roomC, root);
    }

    static T P<T>(Level level, Transform root, string prefab, int x, int y, string label, string name) where T : Component
    {
        return Place<T>(level, prefab, X0 + x, y, root, label, name);
    }

    static void BuildObjects(Level level, Room roomC, Transform root)
    {
        // ---------------- entrance (the way back is Room B's "Entrance_B_back" on the shared wall)
        RoomEntrance stairsIn = P<RoomEntrance>(level, root, "Stairs", 1, 16, "Stairs from Room B", "Entrance_C_in");
        stairsIn.room = roomC;
        Touch(stairsIn);
        roomC.entrances = new List<RoomEntrance> { stairsIn };
        Touch(roomC);
        DialogueTrigger entryDialogue = PlaceDialogue(level, root, X0, "Dialogue_C_Entry", 3, 14,
            "Svetlana: Last stretch. Stay together and keep your timing sharp.");
        PlaceDialogueSquare(level, root, X0, "Trigger_C_Entry", 2, 16, entryDialogue);

        // ---------------- step 1: twin plates
        PuzzleCounter plateCounter = P<PuzzleCounter>(level, root, "PuzzleCounter", 6, 16, null, "PlateCounter");
        plateCounter.required = 2;
        Touch(plateCounter);
        Door gateC1 = P<Door>(level, root, "Gate", 12, 16, "Gate", "Gate_C1");
        Wire(plateCounter, plateCounter.onComplete, gateC1.Open);
        Wire(plateCounter, plateCounter.onUncomplete, gateC1.Close);
        int[] laneY = { 13, 19 };
        for (int i = 0; i < 2; i++)
        {
            int y = laneY[i];
            Boulder boulder = P<Boulder>(level, root, "Boulder", 9, y, "Boulder", "Boulder_C" + (i + 1));
            PressurePlate plate = P<PressurePlate>(level, root, "PressurePlate", 15, y, "Pressure plate", "Plate_C" + (i + 1));
            plate.countsPlayers = false;   // only a boulder counts
            plate.countsBoulders = true;
            Touch(plate);
            Wire(plate, plate.onPressed, plateCounter.Add);
            Wire(plate, plate.onReleased, plateCounter.Remove);
            // Reset square in a quiet corner of the hall, so a jammed boulder can always be rolled back.
            TriggerSquare reset = P<TriggerSquare>(level, root, "TriggerSquare", 3, y == 13 ? 11 : 21, null, "Trigger_C_Reset" + (i + 1));
            reset.resetBoulder = boulder;
            Touch(reset);
        }
        PlaceSign(level, root, X0, 5, 14, "Svetlana: push each boulder east onto its plate. The gate needs both");
        PlaceSign(level, root, X0, 4, 11, "Stepping on this square rolls a boulder back to its start");
        PlaceTorches(level, root, X0, 8, 12, 8, 14, 8, 18, 8, 20, 15, 12, 15, 14, 15, 18, 15, 20, 11, 15, 11, 17);

        // ---------------- step 2: dark gauntlet
        EventSquare square1 = P<EventSquare>(level, root, "EventSquare", 24, 16, "Shooting square", "EventSquare_C_Bat1");
        square1.isMarked = true;
        Touch(square1);
        EventSquare square2 = P<EventSquare>(level, root, "EventSquare", 40, 16, "Shooting square", "EventSquare_C_Bat2");
        square2.isMarked = true;
        Touch(square2);
        // Each bat flies a straight line across the walkway (over the pits and ledges).
        EnemyMover bat1 = P<EnemyMover>(level, root, "PatrolBat", 30, 12, "Bat", "Bat_C1");
        SetPatrol(level, bat1, new Vector2Int(X0 + 30, 12), new Vector2Int(X0 + 30, 20));
        EnemyMover bat2 = P<EnemyMover>(level, root, "PatrolBat", 46, 12, "Bat", "Bat_C2");
        SetPatrol(level, bat2, new Vector2Int(X0 + 46, 12), new Vector2Int(X0 + 46, 20));

        PuzzleCounter torchCounter = P<PuzzleCounter>(level, root, "PuzzleCounter", 20, 16, null, "TorchCounter_C");
        torchCounter.required = 2;
        Touch(torchCounter);
        Door gateC2 = P<Door>(level, root, "Gate", 61, 16, "Gate", "Gate_C2");
        Wire(torchCounter, torchCounter.onComplete, gateC2.Open);
        Torch t1 = P<Torch>(level, root, "Torch", 36, 20, TorchLabel, "Torch_C1");
        Torch t2 = P<Torch>(level, root, "Torch", 52, 12, TorchLabel, "Torch_C2");
        WireCounter(t1, t1.onLit, torchCounter);
        WireCounter(t2, t2.onLit, torchCounter);
        Pickup keyC = P<Pickup>(level, root, "Key", 40, 12, "Key C", "Key_C");
        keyC.itemName = "C";
        Touch(keyC);
        PlaceSign(level, root, X0, 19, 17, "Darcy: step onto the swirls walking east to shoot a bat as it crosses. Bats kill the fairy");
        PlaceSign(level, root, X0, 56, 15, "Fungle: light both torches with the fairy (Right) and fetch the key (Left) when the bats are gone");
        PlaceTorches(level, root, X0, 18, 15, 18, 17, 24, 15, 40, 15, 60, 15, 60, 17);

        // ---------------- step 3: timed relay
        MagicButton button = P<MagicButton>(level, root, "MagicButton", 76, 13, "Magic button (opens the gate for 6 seconds)", "Button_C");
        button.staysActive = false;
        button.activeSeconds = GateC3Seconds;
        Touch(button);
        Door gateC3 = P<Door>(level, root, "Gate", 77, 16, "Gate", "Gate_C3");
        WireFloat(button, button.onActivated, gateC3.OpenFor, GateC3Seconds);
        Lock lockC = P<Lock>(level, root, "Lock", 79, 16, "Locked door (Key C)", "Lock_C");
        lockC.keyName = "C";
        Touch(lockC);
        P<Monster>(level, root, "Devil", 81, 16, "Devil", "Devil_C1");
        PlaceSign(level, root, X0, 74, 14, "Fungle: stand on the button. Valefar: wait by the gate with the key, then run through to the lock");
        PlaceTorches(level, root, X0, 75, 12, 76, 15, 76, 17, 77, 15, 77, 17, 78, 15, 78, 17, 82, 15);

        // ---------------- step 4: final hall
        EnemyMover imp = P<EnemyMover>(level, root, "Imp", 92, 16, "Imp", "Imp_C");
        imp.mode = EnemyMover.Mode.Wander;
        imp.wanderRadius = 2;
        Touch(imp);
        imp.GetComponent<Monster>().arrowCanDefeat = false; // only the Paladin defeats the imp
        Touch(imp.GetComponent<Monster>());
        HiddenWall hidden = P<HiddenWall>(level, root, "HiddenWall", 95, 24, "Odd wall", "HiddenWall_C");
        GameObject shadow = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(level.wallShadowPrefab, level.walls.transform);
        shadow.name = "Hidden Wall Shadow (" + hidden.name + ")";
        shadow.transform.position = CellCenter(level, X0 + 95, 24);
        hidden.shadowCaster = shadow.GetComponent<UnityEngine.Rendering.Universal.ShadowCaster2D>();
        Touch(hidden);
        ShootingTarget target = P<ShootingTarget>(level, root, "Target", 95, 25, "Target", "Target_C");
        EventSquare targetSquare = P<EventSquare>(level, root, "EventSquare", 95, 20, "Shooting square", "EventSquare_C_Target");
        targetSquare.isMarked = true;
        Touch(targetSquare);
        Door gateC4 = P<Door>(level, root, "Gate", 105, 16, "Gate", "Gate_C4");
        Wire(target, target.onHit, gateC4.Open);
        P<Monster>(level, root, "Devil", 108, 16, "Devil", "Devil_C2");
        RoomEntrance finalStairs = P<RoomEntrance>(level, root, "Stairs", 113, 16, "Stairs: the way out", "Stairs_C_Final");
        finalStairs.loadSceneName = "Pandemonium_Level";
        Touch(finalStairs);
        PlaceSign(level, root, X0, 94, 22, "Fungle: walk into the odd wall. Darcy: walk north onto the swirl to shoot what is behind it");
        PlaceSign(level, root, X0, 100, 15, "Svetlana: two devils and an imp. Lure the imp, then clear the way");
        PlaceTorches(level, root, X0, 94, 23, 96, 23, 95, 19, 94, 20, 96, 20, 104, 15, 104, 17, 112, 15, 112, 17, 84, 15, 84, 17);

        AddBonusObjects(level, root);
    }

    // ---------------------------------------------------------------- bonus (never required)
    // A second odd wall in the relay hall hides a vault with the BonusC key. The Wizard bumps it open (same trick as the
    // final hall), anyone grabs the key and walks it to the Rogue, who opens the chest in the hall.
    static HiddenWall PlaceHiddenWall(Level level, Transform root, int x, int y, string name)
    {
        HiddenWall hidden = P<HiddenWall>(level, root, "HiddenWall", x, y, "Odd wall", name);
        GameObject shadow = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(level.wallShadowPrefab, level.walls.transform);
        shadow.name = "Hidden Wall Shadow (" + name + ")";
        shadow.transform.position = CellCenter(level, X0 + x, y);
        hidden.shadowCaster = shadow.GetComponent<UnityEngine.Rendering.Universal.ShadowCaster2D>();
        Touch(hidden);
        return hidden;
    }

    static void AddBonusObjects(Level level, Transform root)
    {
        PlaceHiddenWall(level, root, 69, 23, "HiddenWall_CBonus");
        Pickup key = P<Pickup>(level, root, "Key", 69, 25, "Bonus key", "Key_BonusC");
        key.itemName = "BonusC";
        Touch(key);
        Chest chest = P<Chest>(level, root, "Chest", 66, 21, "Locked chest", "Chest_BonusC");
        chest.needsKey = true;
        chest.keyName = "BonusC";
        chest.goldInside = 50;
        Touch(chest);
        PlaceSign(level, root, X0, 67, 21, "Bonus chest: needs the BonusC key. Fungle: another odd wall hides it. Walk into it");
    }

    // Edits an already built Room C in place (no rebuild).
    public static void PatchBonus(Level level)
    {
        Transform root = MakeRoot("Room C Objects");
        if (root.Find("Key_BonusC") != null) return;
        int[] cells = { 69, 23, 69, 24, 69, 25, 68, 25, 70, 25 };
        for (int i = 0; i < cells.Length; i += 2)
        {
            level.walls.SetTile(Cell(X0 + cells[i], cells[i + 1]), null);
            level.floor.SetTile(Cell(X0 + cells[i], cells[i + 1]), level.floorTile);
        }
        RebuildWallShadows(level, XMin, XMax, true);
        AddBonusObjects(level, root);
    }

    // ---------------------------------------------------------------- route checks
    public static TutorialRouteChecker CheckRoutes(Level level)
    {
        Transform root = GameObject.Find("Room C Objects").transform;
        TutorialRouteChecker rc = new TutorialRouteChecker(level, root);
        T Get<T>(string n) where T : Component { return root.Find(n).GetComponent<T>(); }

        Boulder[] boulders = { Get<Boulder>("Boulder_C1"), Get<Boulder>("Boulder_C2") };
        PressurePlate[] plates = { Get<PressurePlate>("Plate_C1"), Get<PressurePlate>("Plate_C2") };
        TriggerSquare[] resets = { Get<TriggerSquare>("Trigger_C_Reset1"), Get<TriggerSquare>("Trigger_C_Reset2") };
        PuzzleCounter plateCounter = Get<PuzzleCounter>("PlateCounter");
        Door gate1 = Get<Door>("Gate_C1"), gate2 = Get<Door>("Gate_C2"), gate3 = Get<Door>("Gate_C3"), gate4 = Get<Door>("Gate_C4");
        EventSquare sq1 = Get<EventSquare>("EventSquare_C_Bat1"), sq2 = Get<EventSquare>("EventSquare_C_Bat2");
        EnemyMover bat1 = Get<EnemyMover>("Bat_C1"), bat2 = Get<EnemyMover>("Bat_C2");
        PuzzleCounter torchCounter = Get<PuzzleCounter>("TorchCounter_C");
        Torch t1 = Get<Torch>("Torch_C1"), t2 = Get<Torch>("Torch_C2");
        Pickup keyC = Get<Pickup>("Key_C");
        MagicButton button = Get<MagicButton>("Button_C");
        Lock lockC = Get<Lock>("Lock_C");
        Monster d1 = Get<Monster>("Devil_C1"), d2 = Get<Monster>("Devil_C2");
        HiddenWall hidden = Get<HiddenWall>("HiddenWall_C");
        ShootingTarget target = Get<ShootingTarget>("Target_C");
        EventSquare targetSq = Get<EventSquare>("EventSquare_C_Target");
        EnemyMover imp = Get<EnemyMover>("Imp_C");
        RoomEntrance finalStairs = Get<RoomEntrance>("Stairs_C_Final");

        HashSet<Vector3Int> r0 = rc.Reach(Start, false);
        rc.Check("C step 1: at start the hall is reachable but the corridor past Gate C1 and the gauntlet are not",
            r0.Contains(V(8, 16)) && r0.Contains(V(11, 16)) && !r0.Contains(V(13, 16)) && !r0.Contains(V(30, 16)));
        rc.Check("C step 1: both plates are unreachable on foot (boulders block the lanes) and ignore players",
            !r0.Contains(rc.CellOf(plates[0])) && !r0.Contains(rc.CellOf(plates[1])) && !plates[0].countsPlayers && !plates[1].countsPlayers);
        bool lanes = true;
        for (int i = 0; i < 2; i++)
        {
            Vector3Int bc = rc.CellOf(boulders[i]), pc = rc.CellOf(plates[i]);
            bool clear = bc.y == pc.y;
            for (int x = bc.x + 1; x <= pc.x && clear; x++)
                clear &= level.floor.HasTile(Cell(x, bc.y)) && !level.walls.HasTile(Cell(x, bc.y)) && !level.pits.HasTile(Cell(x, bc.y));
            lanes &= clear && r0.Contains(bc + Vector3Int.left) && r0.Contains(rc.CellOf(resets[i])) && resets[i].resetBoulder == boulders[i]
                && !level.floor.HasTile(pc + Vector3Int.right);
        }
        rc.Check("C step 1: each boulder has a clear lane to its plate (dead end beyond), a push square, and a reachable reset square", lanes);
        rc.Check("C step 1: both plates feed the counter (press = add, release = remove); it opens/closes Gate C1",
            plateCounter.required == 2 && TutorialRouteChecker.WiresTo(plates[0].onPressed, plateCounter) && TutorialRouteChecker.WiresTo(plates[1].onPressed, plateCounter)
            && TutorialRouteChecker.WiresTo(plates[0].onReleased, plateCounter) && TutorialRouteChecker.WiresTo(plates[1].onReleased, plateCounter)
            && TutorialRouteChecker.WiresTo(plateCounter.onComplete, gate1) && TutorialRouteChecker.WiresTo(plateCounter.onUncomplete, gate1));

        // Step 2: gauntlet.
        HashSet<Vector3Int> r1 = rc.Reach(Start, false, boulders[0], boulders[1], gate1);
        rc.Check("C step 2: gauntlet walkway reachable only after Gate C1", r1.Contains(V(30, 16)) && !r0.Contains(V(30, 16)));
        rc.Check("C step 2: Gate C2 blocks the way on", r1.Contains(V(60, 16)) && !r1.Contains(V(62, 16)));
        Vector3Int s1 = rc.CellOf(sq1), s2 = rc.CellOf(sq2);
        rc.Check("C step 2: both Ranger squares reachable, arrival from the west possible",
            r1.Contains(s1) && r1.Contains(s1 + Vector3Int.left) && r1.Contains(s2) && r1.Contains(s2 + Vector3Int.left));
        bool crossing1 = BatCrosses(rc, bat1, s1), crossing2 = BatCrosses(rc, bat2, s2);
        rc.Check("C step 2: each patrol line crosses the walkway row within arrow range of a Ranger square", crossing1 && crossing2);
        rc.Check("C step 2: bats are flying and arrow-defeatable; patrol points are straight lines of 2+",
            bat1.GetComponent<Monster>().arrowCanDefeat && bat2.GetComponent<Monster>().arrowCanDefeat && bat1.patrolPoints.Length >= 2 && bat2.patrolPoints.Length >= 2);
        HashSet<Vector3Int> fly = rc.Reach(V(30, 16), true, boulders[0], boulders[1], gate1);
        rc.Check("C step 2: both torches and Key C are off the walkway (pits between), fairy flies to them and sees them from the walkway",
            !r1.Contains(rc.CellOf(t1)) && !r1.Contains(rc.CellOf(t2)) && !r1.Contains(rc.CellOf(keyC))
            && fly.Contains(rc.CellOf(t1)) && fly.Contains(rc.CellOf(t2)) && fly.Contains(rc.CellOf(keyC))
            && rc.FairyCanSee(r1, rc.CellOf(t1), 6f) && rc.FairyCanSee(r1, rc.CellOf(t2), 6f) && rc.FairyCanSee(r1, rc.CellOf(keyC), 6f));
        rc.Check("C step 2: torch counter needs 2 (both torches) and opens Gate C2",
            torchCounter.required == 2 && TutorialRouteChecker.WiresTo(t1.onLit, torchCounter) && TutorialRouteChecker.WiresTo(t2.onLit, torchCounter)
            && TutorialRouteChecker.WiresTo(torchCounter.onComplete, gate2));

        // Step 3: relay.
        HashSet<Vector3Int> r2 = rc.Reach(Start, false, boulders[0], boulders[1], gate1, gate2);
        Vector3Int bc3 = rc.CellOf(button), gc3 = rc.CellOf(gate3), lc = rc.CellOf(lockC);
        rc.Check("C step 3: relay hall and button reachable only after Gate C2", r2.Contains(bc3) && !r1.Contains(bc3));
        rc.Check("C step 3: Gate C3 blocks the lock corridor until the button is pressed", r2.Contains(gc3 + Vector3Int.left) && !r2.Contains(gc3) && !r2.Contains(lc + Vector3Int.left));
        rc.Check("C step 3: button (not staying) opens Gate C3 for " + GateC3Seconds + "s and stays pressed as long",
            !button.staysActive && Mathf.Approximately(button.activeSeconds, GateC3Seconds) && TutorialRouteChecker.WiresTo(button.onActivated, gate3));
        float stepTime = PlayerStepTime();
        Vector3Int standBy = bc3 + Vector3Int.left;
        int rogueSteps = rc.Distance(standBy, lc, false, gate3, lockC);          // button-adjacent -> through Gate C3 -> into the lock
        int wizardSteps = rc.Distance(bc3, gc3, false, gate3);                    // button -> gate square
        rc.Check("C step 3: Rogue button-adjacent -> Gate C3 -> Lock C takes " + rogueSteps + " steps = " + (rogueSteps * stepTime).ToString("0.0") + "s of " + GateC3Seconds + "s",
            rogueSteps > 0 && rogueSteps * stepTime <= GateC3Seconds - 1f);
        rc.Check("C step 3: Wizard button -> Gate C3 takes " + wizardSteps + " steps = " + (wizardSteps * stepTime).ToString("0.0") + "s of " + GateC3Seconds + "s",
            wizardSteps > 0 && wizardSteps * stepTime <= GateC3Seconds - 1f);
        HashSet<Vector3Int> r3 = rc.Reach(Start, false, boulders[0], boulders[1], gate1, gate2, gate3, lockC);
        rc.Check("C step 3: key name matches; devil 1 blocks the final hall until the Paladin clears it; final hall reachable after",
            lockC.keyName == keyC.itemName && r3.Contains(lc + Vector3Int.right) && !r3.Contains(V(83, 16))
            && rc.Reach(Start, false, boulders[0], boulders[1], gate1, gate2, gate3, lockC, d1).Contains(V(83, 16)));

        // Step 4: final hall.
        HashSet<Vector3Int> r4 = rc.Reach(Start, false, boulders[0], boulders[1], gate1, gate2, gate3, lockC, d1);
        Vector3Int tsq = rc.CellOf(targetSq);
        rc.Check("C step 4: target square reachable, arrival from the south possible; target not walkable even after the wall is revealed",
            r4.Contains(tsq) && r4.Contains(tsq + Vector3Int.down) && !rc.Reach(Start, false, boulders[0], boulders[1], gate1, gate2, gate3, lockC, d1, hidden).Contains(rc.CellOf(target)));
        rc.Check("C step 4: arrow north is stopped by the hidden wall, but hits the target once the Wizard revealed it",
            !rc.ArrowHits(tsq, Vector2Int.up, 10, target) && rc.ArrowHits(tsq, Vector2Int.up, 10, target, hidden));
        rc.Check("C step 4: Wizard can walk up to the hidden wall", r4.Contains(rc.CellOf(hidden) + Vector3Int.down));
        rc.Check("C step 4: target opens Gate C4; corridor beyond not reachable before",
            TutorialRouteChecker.WiresTo(target.onHit, gate4) && !r4.Contains(rc.CellOf(gate4) + Vector3Int.right) && !r4.Contains(V(113, 16)));
        HashSet<Vector3Int> r5 = rc.Reach(Start, false, boulders[0], boulders[1], gate1, gate2, gate3, lockC, d1, gate4);
        rc.Check("C step 4: devil 2 still blocks the Stairs after Gate C4 opens", r5.Contains(V(107, 16)) && !r5.Contains(V(113, 16)));
        HashSet<Vector3Int> r6 = rc.Reach(Start, false, boulders[0], boulders[1], gate1, gate2, gate3, lockC, d1, gate4, d2);
        rc.Check("C step 4: final Stairs reachable only after everything, and load Pandemonium_Level",
            r6.Contains(rc.CellOf(finalStairs)) && finalStairs.loadSceneName == "Pandemonium_Level" && !r0.Contains(rc.CellOf(finalStairs)));
        // Bonus: never required, reachable with the extra steps.
        HiddenWall hiddenBonus = Get<HiddenWall>("HiddenWall_CBonus");
        Pickup bonusKey = Get<Pickup>("Key_BonusC");
        Chest bonusChest = Get<Chest>("Chest_BonusC");
        Vector3Int bk = rc.CellOf(bonusKey), hb = rc.CellOf(hiddenBonus);
        rc.Check("C bonus: Stairs reachable with the bonus wall never touched (bonus never required)", r6.Contains(rc.CellOf(finalStairs)) && !r6.Contains(bk));
        HashSet<Vector3Int> rb = rc.Reach(Start, false, boulders[0], boulders[1], gate1, gate2, hiddenBonus);
        rc.Check("C bonus: Wizard can walk up to the odd wall (relay hall) and the key is reachable once it is revealed",
            r2.Contains(hb + Vector3Int.down) && rb.Contains(bk) && !r2.Contains(bk));
        rc.Check("C bonus: chest is in the relay hall (Rogue reaches it after Gate C2), needs BonusC (differs from Key C), 50 gold",
            r2.Contains(rc.CellOf(bonusChest)) && bonusChest.needsKey && bonusChest.keyName == bonusKey.itemName && bonusKey.itemName != keyC.itemName && bonusChest.goldInside == 50);
        rc.Check("C: imp wanders (radius 2) with no chokepoint in its box and only the Paladin defeats it; devils are Paladin-only",
            imp.mode == EnemyMover.Mode.Wander && imp.wanderRadius == 2 && !imp.GetComponent<Monster>().arrowCanDefeat && !rc.WanderBoxHitsChokepoint(imp) && d1.IsDefeatedByTag("Paladin") && d2.IsDefeatedByTag("Paladin"));
        return rc;
    }

    // True if the arrow line east of the square crosses a patrol point's x within range, and the patrol line spans the square's row.
    static bool BatCrosses(TutorialRouteChecker rc, EnemyMover bat, Vector3Int square)
    {
        int minY = int.MaxValue, maxY = int.MinValue, x = 0;
        foreach (Transform p in bat.patrolPoints)
        {
            Vector3Int c = rc.CellOf(p);
            minY = Mathf.Min(minY, c.y);
            maxY = Mathf.Max(maxY, c.y);
            x = c.x;
        }
        return square.y > minY && square.y < maxY && x > square.x && x - square.x <= 10;
    }
}
