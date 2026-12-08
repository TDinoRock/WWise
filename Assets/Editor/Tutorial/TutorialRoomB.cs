using System.Collections.Generic;
using UnityEngine;
using static TutorialBuildKit;

/// <summary>
/// Room B (x 120..239): the cascade. Every step unlocks the next, so everyone is needed.
/// All coordinates below are LOCAL (0..119); X0 turns them into scene columns.
/// Flow: entry hall -> devil corridor + Lock B -> lane hall (Ranger shoots the bat, fairy lights 3 torches in the
/// dark wing) -> torch gate -> boulder hall (plate opens Gate W) -> Wizard hall (timed button, Ranger shoots the
/// target through Gate T, which opens the pit gate) -> final hall (Stairs key on a pit island) -> Lock Stairs -> Room C.
/// </summary>
public static class TutorialRoomB
{
    public const int X0 = 120;
    public const int XMin = 120, XMax = 239;
    public const float GateTSeconds = 10f;

    static readonly Vector3Int Start = new Vector3Int(X0 + 1, 16, 0); // the trapdoor square (everyone arrives here)

    static void Fill(MapCanvas m, int x1, int y1, int x2, int y2, char ch) { m.Fill(X0 + x1, y1, X0 + x2, y2, ch); }
    static Vector3Int V(int x, int y) { return new Vector3Int(X0 + x, y, 0); }

    // ---------------------------------------------------------------- map
    static string[] MakeMap()
    {
        MapCanvas m = new MapCanvas(X0, 0, 120, 32, '#');

        Fill(m, 0, 16, 0, 16, '.');            // passage from Room A
        Fill(m, 1, 12, 10, 20, '.');           // entry hall (trapdoor at 1,16)
        Fill(m, 11, 16, 20, 16, '.');          // corridor: devil (13,16), Lock B (18,16)

        // Lane hall: Ranger square (31,16), full-height pit, then a 1-wide opening (37,16) guarded by the bat.
        Fill(m, 21, 13, 34, 19, '.');
        Fill(m, 35, 13, 36, 19, '_');
        Fill(m, 37, 16, 37, 16, '.');
        // Dark wing (only the fairy gets in): pits with the three unlit torches around them.
        Fill(m, 38, 13, 58, 19, '.');
        Fill(m, 42, 14, 43, 18, '_');
        Fill(m, 50, 13, 51, 16, '_');
        // Bonus nook (x56..58, y13..15): walled in on the west; its south side is three bonus gates (56..58,16).
        Fill(m, 55, 13, 55, 15, '#');

        // Torch gate corridor down to the boulder hall.
        Fill(m, 28, 10, 28, 12, '.');
        Fill(m, 22, 2, 46, 9, '.');
        // Gate W corridor (gate 48, devil 49) into the Wizard hall.
        Fill(m, 47, 5, 49, 5, '.');
        Fill(m, 50, 2, 72, 9, '.');
        Fill(m, 73, 5, 74, 5, '.');            // Gate T (73,5) and the target (74,5)
        // Pit gate corridor up to the final hall.
        Fill(m, 68, 10, 68, 12, '.');

        // Final hall with the Stairs key island.
        Fill(m, 61, 13, 117, 30, '.');
        Fill(m, 80, 20, 88, 28, '_');
        Fill(m, 84, 24, 84, 24, '.');
        // Exit passage (Lock Stairs at 118,16) through the shared wall into Room C.
        Fill(m, 118, 16, 119, 16, '.');
        return m.ToRows();
    }

    // ---------------------------------------------------------------- build
    public static void Build(Level level, Room roomB)
    {
        ClearTiles(level, XMin, XMax);
        Transform root = MakeRoot("Room B Objects");
        ClearChildren(root);

        PaintRoom(level, MakeMap(), X0, 31);
        PaintDecor(level, XMin, XMax, 4321, 0.03f);
        RebuildWallShadows(level, XMin, XMax);
        BuildObjects(level, roomB, root);
    }

    static T P<T>(Level level, Transform root, string prefab, int x, int y, string label, string name) where T : Component
    {
        return Place<T>(level, prefab, X0 + x, y, root, label, name);
    }

    static void BuildObjects(Level level, Room roomB, Transform root)
    {
        // ---------------- entrances
        RoomEntrance entranceIn = P<RoomEntrance>(level, root, "RoomEntrance", 1, 16, "Trapdoor", "Entrance_B_in");
        entranceIn.room = roomB;
        Touch(entranceIn);
        RoomEntrance entranceBack = P<RoomEntrance>(level, root, "RoomEntrance", 119, 16, "Trapdoor back to Room B", "Entrance_B_back");
        entranceBack.room = roomB;
        Touch(entranceBack);
        roomB.entrances = new List<RoomEntrance> { entranceIn, entranceBack };
        Touch(roomB);

        DialogueTrigger entryDialogue = PlaceDialogue(level, root, X0, "Dialogue_B_Entry", 3, 14,
            "Svetlana: Nothing here opens alone. Watch how each lock feeds the next.");
        PlaceDialogueSquare(level, root, X0, "Trigger_B_Entry", 2, 16, entryDialogue);

        // ---------------- entry hall: Key B
        Pickup keyB = P<Pickup>(level, root, "Key", 6, 19, "Key", "Key_B");
        keyB.itemName = "B";
        Touch(keyB);
        PlaceSign(level, root, X0, 7, 14, "Anyone can pick up the key. Only Valefar can use it: walk into Valefar to hand it over");
        PlaceTorches(level, root, X0, 5, 19, 7, 19, 10, 15, 10, 17);

        // ---------------- step 1 + 2: devil, then Lock B
        P<Monster>(level, root, "Devil", 13, 16, "Devil", "Devil_B1");
        Lock lockB = P<Lock>(level, root, "Lock", 18, 16, "Locked door", "Lock_B");
        lockB.keyName = "B";
        Touch(lockB);
        PlaceSign(level, root, X0, 12, 15, "Svetlana: step into the devil");
        PlaceTorches(level, root, X0, 12, 17, 14, 16, 17, 16, 19, 16);

        // ---------------- step 3: Ranger shoots the bat across the pit
        EventSquare batSquare = P<EventSquare>(level, root, "EventSquare", 31, 16, "Shooting square", "EventSquare_B_Bat");
        batSquare.isMarked = true;
        Touch(batSquare);
        P<Monster>(level, root, "Bat", 37, 16, "Bat", "Bat_B1");
        PlaceSign(level, root, X0, 30, 17, "Darcy: walk east onto the swirl to shoot the bat. Bats kill the fairy");
        PlaceTorches(level, root, X0, 31, 15, 34, 14, 34, 18, 24, 14, 24, 18);

        // ---------------- step 4: fairy lights 3 torches in the dark wing -> torch gate
        PuzzleCounter torchCounter = P<PuzzleCounter>(level, root, "PuzzleCounter", 26, 14, null, "TorchCounter");
        torchCounter.required = 3;
        Touch(torchCounter);
        Door torchGate = P<Door>(level, root, "Gate", 28, 11, "Gate", "Gate_B_Torch");
        Wire(torchCounter, torchCounter.onComplete, torchGate.Open);
        int[] torchCells = { 46, 18, 54, 14, 56, 18 };
        for (int i = 0; i < 3; i++)
        {
            Torch t = P<Torch>(level, root, "Torch", torchCells[i * 2], torchCells[i * 2 + 1], TorchLabel, "Torch_B_Wing" + (i + 1));
            WireCounter(t, t.onLit, torchCounter);
        }
        PlaceSign(level, root, X0, 27, 15, "Fungle: send the fairy over the pit (Up = search, Right = light a torch) once the bat is gone");
        PlaceTorches(level, root, X0, 27, 12, 29, 12);

        // ---------------- step 5: boulder onto the plate holds Gate W open
        Boulder boulder = P<Boulder>(level, root, "Boulder", 36, 5, "Boulder", "Boulder_B");
        PressurePlate plate = P<PressurePlate>(level, root, "PressurePlate", 41, 5, "Pressure plate", "Plate_B");
        plate.countsPlayers = false;   // only the boulder counts, so the Paladin's push can't be skipped
        plate.countsBoulders = true;
        Touch(plate);
        Door gateW = P<Door>(level, root, "Gate", 48, 5, "Gate", "Gate_B_W");
        Wire(plate, plate.onPressed, gateW.Open);
        Wire(plate, plate.onReleased, gateW.Close);
        TriggerSquare reset = P<TriggerSquare>(level, root, "TriggerSquare", 36, 3, null, "Trigger_B_ResetBoulder");
        reset.resetBoulder = boulder;
        Touch(reset);
        P<Monster>(level, root, "Devil", 49, 5, "Devil", "Devil_B2");
        EnemyMover imp = P<EnemyMover>(level, root, "Imp", 32, 6, "Imp", "Imp_B");
        imp.mode = EnemyMover.Mode.Wander;
        imp.wanderRadius = 2;
        Touch(imp);
        imp.GetComponent<Monster>().arrowCanDefeat = false; // only the Paladin defeats the imp
        Touch(imp.GetComponent<Monster>());
        PlaceSign(level, root, X0, 35, 7, "Svetlana: push the boulder east onto the plate. If it jams, step on the square below it to roll it back");
        PlaceSign(level, root, X0, 46, 7, "Svetlana: the devil behind the gate is yours too");
        PlaceTorches(level, root, X0, 41, 4, 41, 6, 34, 4, 47, 4, 47, 6, 29, 9);

        // ---------------- step 6: timed button -> Gate T; Ranger shoots the target through it -> pit gate
        MagicButton button = P<MagicButton>(level, root, "MagicButton", 56, 3, "Magic button (opens a gate for 10 seconds)", "Button_B_Timed");
        button.staysActive = false;
        button.activeSeconds = GateTSeconds;   // pops back up when the gate closes, so it can be pressed again
        Touch(button);
        Door gateT = P<Door>(level, root, "Gate", 73, 5, "Gate", "Gate_B_T");
        WireFloat(button, button.onActivated, gateT.OpenFor, GateTSeconds);
        ShootingTarget target = P<ShootingTarget>(level, root, "Target", 74, 5, "Target", "Target_B");
        EventSquare targetSquare = P<EventSquare>(level, root, "EventSquare", 66, 5, "Shooting square", "EventSquare_B_Target");
        targetSquare.isMarked = true;
        Touch(targetSquare);
        Door pitGate = P<Door>(level, root, "Gate", 68, 11, "Gate", "Gate_B_Pit");
        Wire(target, target.onHit, pitGate.Open);
        PlaceSign(level, root, X0, 54, 4, "Fungle: the button opens the far gate for 10 seconds");
        PlaceSign(level, root, X0, 64, 4, "Darcy: be ready next to the swirl, then step east onto it while the gate is open");
        PlaceTorches(level, root, X0, 56, 4, 66, 4, 66, 6, 72, 4, 72, 6, 69, 9, 67, 9);

        // ---------------- step 7: fairy fetches the Stairs key -> Wizard -> Rogue -> Lock Stairs
        Pickup keyStairs = P<Pickup>(level, root, "Key", 84, 24, "Stairs key", "Key_Stairs");
        keyStairs.itemName = "Stairs";
        Touch(keyStairs);
        P<Monster>(level, root, "Bat", 82, 24, "Bat", "Bat_B2");
        EventSquare bat2Square = P<EventSquare>(level, root, "EventSquare", 74, 24, "Shooting square", "EventSquare_B_Bat2");
        bat2Square.isMarked = true;
        Touch(bat2Square);
        Lock lockStairs = P<Lock>(level, root, "Lock", 118, 16, "Locked door (Stairs key)", "Lock_B_Stairs");
        lockStairs.keyName = "Stairs";
        Touch(lockStairs);
        PlaceSign(level, root, X0, 70, 25, "Darcy: shoot the bat from the swirl. Fungle: fairy, Left = pick up the key");
        PlaceSign(level, root, X0, 114, 18, "Valefar: the exit lock needs the Stairs key");
        PlaceTorches(level, root, X0, 79, 19, 89, 19, 79, 29, 89, 29, 73, 24, 117, 15, 117, 17, 62, 16);

        AddBonusObjects(level, root);
    }

    // ---------------------------------------------------------------- bonus (never required)
    // Sealed nook in the dark wing holds the BonusB key. An EXTRA torch (not part of the 3-torch counter) opens its gate,
    // so the fairy lights a 4th torch, fetches the key, Wizard hands it to the Rogue, Rogue opens the chest in the lane hall.
    static void AddBonusObjects(Level level, Transform root, bool withChest = true)
    {
        Door gate1 = P<Door>(level, root, "Gate", 56, 16, "Gate", "Gate_B_Bonus");
        Door gate2 = P<Door>(level, root, "Gate", 57, 16, "Gate", "Gate_B_Bonus2");
        Door gate3 = P<Door>(level, root, "Gate", 58, 16, "Gate", "Gate_B_Bonus3");
        Torch torch = P<Torch>(level, root, "Torch", 52, 18, TorchLabel, "Torch_B_Bonus");
        Wire(torch, torch.onLit, gate1.Open);
        Wire(torch, torch.onLit, gate2.Open);
        Wire(torch, torch.onLit, gate3.Open);
        Pickup key = P<Pickup>(level, root, "Key", 57, 15, "Bonus key", "Key_BonusB");
        key.itemName = "BonusB";
        Touch(key);
        if (!withChest) return;
        Chest chest = P<Chest>(level, root, "Chest", 22, 18, "Locked chest", "Chest_BonusB");
        chest.needsKey = true;
        chest.keyName = "BonusB";
        chest.goldInside = 50;
        Touch(chest);
        PlaceSign(level, root, X0, 23, 17, "Bonus chest: needs the BonusB key. Fungle: a sealed nook in the dark wing hides it. Light the extra torch near it");
    }

    // Edits an already built Room B in place (no rebuild).
    public static void PatchBonus(Level level)
    {
        Transform root = MakeRoot("Room B Objects");
        if (root.Find("Gate_B_Bonus3") != null) return;
        for (int y = 13; y <= 15; y++) { level.walls.SetTile(Cell(X0 + 55, y), level.wallTile); level.floor.SetTile(Cell(X0 + 55, y), null); }
        RebuildWallShadows(level, XMin, XMax, true);
        AddBonusObjects(level, root, root.Find("Chest_BonusB") == null);
    }

    // ---------------------------------------------------------------- route checks
    public static TutorialRouteChecker CheckRoutes(Level level)
    {
        Transform root = GameObject.Find("Room B Objects").transform;
        TutorialRouteChecker rc = new TutorialRouteChecker(level, root);
        T Get<T>(string n) where T : Component { return root.Find(n).GetComponent<T>(); }

        Monster d1 = Get<Monster>("Devil_B1"), d2 = Get<Monster>("Devil_B2");
        Lock lockB = Get<Lock>("Lock_B");
        Pickup keyB = Get<Pickup>("Key_B");
        EventSquare batSq = Get<EventSquare>("EventSquare_B_Bat");
        Monster bat1 = Get<Monster>("Bat_B1"), bat2 = Get<Monster>("Bat_B2");
        PuzzleCounter torchCounter = Get<PuzzleCounter>("TorchCounter");
        Door torchGate = Get<Door>("Gate_B_Torch"), gateW = Get<Door>("Gate_B_W"), gateT = Get<Door>("Gate_B_T"), pitGate = Get<Door>("Gate_B_Pit");
        Boulder boulder = Get<Boulder>("Boulder_B");
        PressurePlate plate = Get<PressurePlate>("Plate_B");
        TriggerSquare reset = Get<TriggerSquare>("Trigger_B_ResetBoulder");
        MagicButton button = Get<MagicButton>("Button_B_Timed");
        ShootingTarget target = Get<ShootingTarget>("Target_B");
        EventSquare targetSq = Get<EventSquare>("EventSquare_B_Target");
        EventSquare bat2Sq = Get<EventSquare>("EventSquare_B_Bat2");
        Pickup keyStairs = Get<Pickup>("Key_Stairs");
        Lock lockStairs = Get<Lock>("Lock_B_Stairs");
        EnemyMover imp = Get<EnemyMover>("Imp_B");
        Torch[] torches = { Get<Torch>("Torch_B_Wing1"), Get<Torch>("Torch_B_Wing2"), Get<Torch>("Torch_B_Wing3") };

        Vector3Int start = Start;
        HashSet<Vector3Int> r0 = rc.Reach(start, false);
        rc.Check("B start: Key B reachable, devil 1's doorstep reachable", r0.Contains(rc.CellOf(keyB)) && r0.Contains(V(12, 16)));
        rc.Check("B start: Lock B and the lane hall NOT reachable", !r0.Contains(V(18, 16)) && !r0.Contains(V(25, 16)));

        // Step 1: Paladin's devil.
        HashSet<Vector3Int> r1 = rc.Reach(start, false, d1);
        rc.Check("B step 1: after devil 1, Lock B's doorstep reachable but lane hall not", r1.Contains(V(17, 16)) && !r1.Contains(V(25, 16)));
        rc.Check("B step 1: devils are beaten only by the Paladin", d1.IsDefeatedByTag("Paladin") && d2.IsDefeatedByTag("Paladin") && !d1.IsDefeatedByTag("Ranger"));

        // Step 2: Rogue's lock.
        HashSet<Vector3Int> r2 = rc.Reach(start, false, d1, lockB);
        rc.Check("B step 2: lane hall reachable only after Lock B", r2.Contains(V(25, 16)) && !r1.Contains(V(25, 16)));
        rc.Check("B step 2: Lock B key name matches Key B", lockB.keyName == keyB.itemName);
        rc.Check("B step 2: torch gate and boulder hall NOT reachable yet", !r2.Contains(V(28, 10)) && !r2.Contains(V(30, 5)));

        // Step 3: Ranger shoots the bat.
        Vector3Int sq = rc.CellOf(batSq);
        rc.Check("B step 3: Ranger square reachable and arrival from the west possible", r2.Contains(sq) && r2.Contains(sq + Vector3Int.left));
        rc.Check("B step 3: arrow east hits the bat (range 10, over the pit)", rc.ArrowHits(sq, Vector2Int.right, 10, bat1));
        rc.Check("B step 3: bat is flying, arrow-defeatable, kills the fairy", bat1.isFlying && bat1.arrowCanDefeat && bat1.killsFairy && bat2.arrowCanDefeat);
        rc.Check("B step 3: dark wing NOT walkable", !r2.Contains(V(40, 16)) && !r2.Contains(V(37, 16)));

        // Step 4: fairy lights 3 torches.
        Vector3Int wizardSpot = V(25, 16);
        HashSet<Vector3Int> fly = rc.Reach(wizardSpot, true, d1, lockB);
        HashSet<Vector3Int> flyAvoidBat = rc.ReachAvoiding(wizardSpot, true, new[] { rc.CellOf(bat1) }, d1, lockB);
        bool allFly = true, allBlockedByBat = true, allSeen = true, noneWalk = true;
        foreach (Torch t in torches)
        {
            Vector3Int c = rc.CellOf(t);
            allFly &= fly.Contains(c);
            allBlockedByBat &= !flyAvoidBat.Contains(c);          // the only way in is over the bat's square
            allSeen &= rc.FairyCanSee(fly, c, 6f);
            noneWalk &= !r2.Contains(c);
        }
        rc.Check("B step 4: fairy can fly to all 3 torches and see each from a square it can reach", allFly && allSeen);
        rc.Check("B step 4: the bat's square is the fairy's only way into the wing", allBlockedByBat);
        rc.Check("B step 4: torches cannot be walked to", noneWalk);
        rc.Check("B step 4: counter needs 3, fed by all 3 torches, opens the torch gate",
            torchCounter.required == 3 && TutorialRouteChecker.WiresTo(torches[0].onLit, torchCounter) && TutorialRouteChecker.WiresTo(torches[1].onLit, torchCounter)
            && TutorialRouteChecker.WiresTo(torches[2].onLit, torchCounter) && TutorialRouteChecker.WiresTo(torchCounter.onComplete, torchGate));
        HashSet<Vector3Int> r4 = rc.Reach(start, false, d1, lockB, torchGate);
        rc.Check("B step 4: boulder hall reachable only after the torch gate", r4.Contains(V(30, 5)) && !r2.Contains(V(30, 5)));

        // Step 5: Paladin pushes the boulder onto the plate.
        Vector3Int bc = rc.CellOf(boulder), pc = rc.CellOf(plate);
        bool laneClear = bc.y == pc.y;
        for (int x = bc.x + 1; x <= pc.x && laneClear; x++)
            laneClear &= level.floor.HasTile(Cell(x, bc.y)) && !level.walls.HasTile(Cell(x, bc.y)) && !level.pits.HasTile(Cell(x, bc.y));
        rc.Check("B step 5: boulder can be pushed east in a clear row onto the plate; Paladin can stand west of it", laneClear && r4.Contains(bc + Vector3Int.left));
        rc.Check("B step 5: plate ignores players (only the boulder counts) and holds Gate W (open on press, close on release)",
            !plate.countsPlayers && plate.countsBoulders && TutorialRouteChecker.WiresTo(plate.onPressed, gateW) && TutorialRouteChecker.WiresTo(plate.onReleased, gateW));
        rc.Check("B step 5: reset square reaches the boulder and is reachable", reset.resetBoulder == boulder && r4.Contains(rc.CellOf(reset)));
        rc.Check("B step 5: Gate W blocks the way east before the plate", r4.Contains(V(47, 5)) && !r4.Contains(V(48, 5)) && !r4.Contains(V(50, 5)));
        HashSet<Vector3Int> r5a = rc.Reach(start, false, d1, lockB, torchGate, gateW);
        rc.Check("B step 5: Wizard hall not reachable with Gate W open but devil 2 alive", !r5a.Contains(V(50, 5)));
        HashSet<Vector3Int> r5 = rc.Reach(start, false, d1, lockB, torchGate, gateW, d2);
        rc.Check("B step 5: Wizard hall reachable after plate + devil 2", r5.Contains(V(50, 5)));
        rc.Check("B step 5: imp wanders (radius 2), only the Paladin defeats it, its wander box covers no 1-wide chokepoint",
            imp.mode == EnemyMover.Mode.Wander && imp.wanderRadius == 2 && !imp.GetComponent<Monster>().arrowCanDefeat && imp.GetComponent<Monster>().IsDefeatedByTag("Paladin") && !rc.WanderBoxHitsChokepoint(imp));

        // Step 6: timed button + target through Gate T.
        Vector3Int tsq = rc.CellOf(targetSq);
        rc.Check("B step 6: Wizard's button and Ranger's square are both reachable at this stage",
            r5.Contains(rc.CellOf(button)) && r5.Contains(tsq) && r5.Contains(tsq + Vector3Int.left));
        rc.Check("B step 6: arrow cannot reach the target while Gate T is closed", !rc.ArrowHits(tsq, Vector2Int.right, 10, target));
        rc.Check("B step 6: arrow east passes through the open Gate T and hits the target", rc.ArrowHits(tsq, Vector2Int.right, 10, target, gateT));
        float stepTime = PlayerStepTime();
        int arrowSquares = rc.CellOf(target).x - tsq.x;
        float needed = stepTime + arrowSquares / 12f;   // one step onto the square + arrow flight (12 squares/s)
        rc.Check("B step 6: Ranger waiting next to the square needs " + needed.ToString("0.0") + "s of the " + GateTSeconds + "s window", needed < GateTSeconds);
        rc.Check("B step 6: button opens Gate T for " + GateTSeconds + "s, stays pressed that long, target is not reachable on foot",
            !button.staysActive && Mathf.Approximately(button.activeSeconds, GateTSeconds) && TutorialRouteChecker.WiresTo(button.onActivated, gateT) && !r5.Contains(rc.CellOf(target)));
        rc.Check("B step 6: target opens the pit gate; final hall NOT reachable before",
            TutorialRouteChecker.WiresTo(target.onHit, pitGate) && !r5.Contains(V(68, 13)) && !r5.Contains(V(80, 16)));
        HashSet<Vector3Int> r6 = rc.Reach(start, false, d1, lockB, torchGate, gateW, d2, pitGate);
        rc.Check("B step 6: final hall reachable after the pit gate", r6.Contains(V(80, 16)));

        // Step 7: key from the island.
        Vector3Int kc = rc.CellOf(keyStairs);
        rc.Check("B step 7: Stairs key island cannot be walked to", !r6.Contains(kc));
        rc.Check("B step 7: fairy flies to the Stairs key and a walkable square sees it", rc.Reach(V(80, 16), true).Contains(kc) && rc.FairyCanSee(r6, kc, 6f));
        Vector3Int b2 = rc.CellOf(bat2), b2sq = rc.CellOf(bat2Sq);
        rc.Check("B step 7: Ranger can shoot bat 2 from its square (clear line, range 10)", r6.Contains(b2sq) && r6.Contains(b2sq + Vector3Int.left) && rc.ArrowHits(b2sq, Vector2Int.right, 10, bat2) && b2.x - b2sq.x <= 10);
        rc.Check("B step 7: Stairs lock matches the Stairs key; exit passage NOT reachable before", lockStairs.keyName == keyStairs.itemName && !r6.Contains(V(119, 16)));
        HashSet<Vector3Int> r7 = rc.Reach(start, false, d1, lockB, torchGate, gateW, d2, pitGate, lockStairs);
        rc.Check("B step 7: passage and Room C's entrance square reachable after the Stairs lock", r7.Contains(V(119, 16)));
        // Bonus: never required, reachable with the extra steps.
        Door gateBonus = Get<Door>("Gate_B_Bonus"), gateBonus2 = Get<Door>("Gate_B_Bonus2"), gateBonus3 = Get<Door>("Gate_B_Bonus3");
        Torch bonusTorch = Get<Torch>("Torch_B_Bonus");
        Pickup bonusKey = Get<Pickup>("Key_BonusB");
        Chest bonusChest = Get<Chest>("Chest_BonusB");
        Vector3Int bk = rc.CellOf(bonusKey);
        rc.Check("B bonus: exit is reachable with the nook gates never opened (bonus never required)", r7.Contains(V(119, 16)) && !r7.Contains(bk));
        rc.Check("B bonus: bonus torch is not part of the 3-torch counter and opens only the three nook gates",
            !TutorialRouteChecker.WiresTo(bonusTorch.onLit, torchCounter) && TutorialRouteChecker.WiresTo(bonusTorch.onLit, gateBonus) && TutorialRouteChecker.WiresTo(bonusTorch.onLit, gateBonus2)
            && TutorialRouteChecker.WiresTo(bonusTorch.onLit, gateBonus3) && torchCounter.required == 3);
        HashSet<Vector3Int> flyOpen = rc.Reach(wizardSpot, true, d1, lockB, gateBonus, gateBonus2, gateBonus3);
        rc.Check("B bonus: fairy cannot reach the key with the nook gates shut, can once they are open, and a square just outside sees it",
            !rc.Reach(wizardSpot, true, d1, lockB).Contains(bk) && flyOpen.Contains(bk) && rc.FairyCanSee(flyOpen, bk, 6f));
        rc.Check("B bonus: bonus torch is flyable and visible, key cannot be walked to",
            fly.Contains(rc.CellOf(bonusTorch)) && rc.FairyCanSee(fly, rc.CellOf(bonusTorch), 6f) && !r2.Contains(rc.CellOf(bonusTorch)) && !r6.Contains(bk));
        rc.Check("B bonus: chest is reachable by the Rogue right after Lock B, needs BonusB (differs from Key B / Stairs key)",
            r2.Contains(rc.CellOf(bonusChest)) && bonusChest.needsKey && bonusChest.keyName == bonusKey.itemName && bonusKey.itemName != keyB.itemName && bonusKey.itemName != keyStairs.itemName && bonusChest.goldInside == 50);
        rc.Check("B: entrance list has trapdoor in + back entrance", Get<RoomEntrance>("Entrance_B_in") != null && Get<RoomEntrance>("Entrance_B_back").room != null);
        return rc;
    }
}
