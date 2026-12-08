using System.Collections.Generic;
using UnityEngine;
using static TutorialBuildKit;

/// <summary>
/// Room A (x 0..119): four corner cells with one lesson each, a central hallway, and the
/// collective four-seal puzzle on the right half. Layout is drawn with rectangles in MakeMap();
/// objects are placed and wired in BuildObjects(). See docs/ideas/tutorial-level/rooms.md.
/// </summary>
public static class TutorialRoomA
{
    public const int XMin = 0, XMax = 119;

    // Start squares (cell coordinates).
    public static readonly Vector2Int PaladinStart = new Vector2Int(2, 29);   // top-left cell
    public static readonly Vector2Int RogueStart = new Vector2Int(2, 2);      // bottom-left cell
    public static readonly Vector2Int WizardStart = new Vector2Int(57, 29);   // top-right cell of the left half
    public static readonly Vector2Int RangerStart = new Vector2Int(57, 2);    // bottom-right cell of the left half

    static readonly Vector2Int HallProbe = new Vector2Int(30, 14);            // a hallway square used by the checks
    static readonly Vector2Int ExitPassage = new Vector2Int(119, 16);         // square beyond the exit gate

    // ---------------------------------------------------------------- map
    static string[] MakeMap()
    {
        MapCanvas m = new MapCanvas(0, 0, 120, 32, '#');

        // Hallway (4 tall) and the opening in the divider wall (x=60) into the hub.
        m.Fill(1, 13, 59, 16, '.');
        m.Fill(60, 13, 60, 16, '.');

        // Paladin cell (top-left). Exit: corridor x=10 (devil), bend (10,19) holding the boulder,
        // dead-end alcove (10,18) straight ahead, then east and down into the hallway at x=12.
        m.Fill(1, 22, 20, 30, '.');
        m.Fill(10, 18, 10, 21, '.');
        m.Fill(11, 19, 12, 19, '.');
        m.Fill(12, 17, 12, 18, '.');

        // Rogue cell (bottom-left). Exit: corridor x=10 with the lock at (10,11).
        m.Fill(1, 1, 20, 9, '.');
        m.Fill(10, 10, 10, 12, '.');

        // Wizard cell (top-right of left half). Exit: hidden wall (48,21) -> chamber with a pit
        // -> gate 1 (43,19) -> button room -> gate 2 (40,17) -> hallway.
        m.Fill(39, 22, 58, 30, '.');
        m.Set(48, 21, '.');
        m.Fill(44, 18, 48, 20, '.');
        m.Fill(49, 18, 50, 20, '_');
        m.Fill(51, 18, 53, 20, '.');
        m.Set(43, 19, '.');
        m.Fill(38, 18, 42, 20, '.');
        m.Set(40, 17, '.');

        // Ranger cell (bottom-right of left half). A pit splits the cell; the target is on the far side.
        // Exit: corridor x=55 with the gate at (55,11).
        m.Fill(39, 1, 58, 9, '.');
        m.Fill(49, 1, 50, 9, '_');
        m.Fill(55, 10, 55, 12, '.');

        // Hub (right half): one big hall with alcoves for each seal.
        m.Fill(61, 10, 117, 21, '.');
        m.Fill(68, 22, 68, 25, '.');                                   // Paladin seal alcove (devil)
        m.Fill(106, 22, 106, 25, '.');                                 // corridor up to the Ranger pocket
        m.Fill(94, 26, 107, 28, '.');                                  // Ranger pocket
        m.Fill(98, 26, 99, 28, '_');                                   // pit across the whole pocket
        m.Fill(70, 6, 70, 9, '.');                                     // Wizard seal alcove (button)
        m.Fill(78, 6, 78, 9, '.');                                     // Rogue seal alcove (lock)
        m.Fill(82, 3, 88, 9, '_');                                     // pit with the Seal key island
        m.Set(85, 6, '.');
        m.Fill(90, 2, 97, 9, '.');                                     // bonus platform (chest + Ranger square)
        m.Fill(98, 3, 110, 9, '_');                                    // bonus pit with the Bonus key island
        m.Set(104, 6, '.');

        // Exit passage through the shared wall: gate (118,16), then (119,16); (120,16) belongs to Room B's stub.
        m.Fill(118, 16, 119, 16, '.');
        return m.ToRows();
    }

    // A small floor patch inside Room B so the trapdoor entrance has somewhere to stand.
    // Room B's own builder is free to overwrite it. Made once, when the scene is created.
    public static void BuildBStub(Level level, Room roomB)
    {
        MapCanvas stub = new MapCanvas(120, 13, 6, 7, '#');
        stub.Fill(120, 16, 124, 16, '.');
        stub.Fill(121, 14, 124, 18, '.');
        PaintRoom(level, stub.ToRows(), 120, 19);
        RebuildWallShadows(level, 120, 125);

        Transform rootB = MakeRoot("Room B Objects");
        RoomEntrance entrance = Place<RoomEntrance>(level, "RoomEntrance", 121, 16, rootB, "Trapdoor to Room B", "Entrance_B_in");
        entrance.room = roomB;
        Touch(entrance);
        roomB.entrances = new List<RoomEntrance> { entrance };
        Touch(roomB);
    }

    // ---------------------------------------------------------------- build
    public static void Build(Level level, Room roomA)
    {
        ClearTiles(level, XMin, XMax);
        Transform root = MakeRoot("Room A Objects");
        ClearChildren(root);

        PaintRoom(level, MakeMap(), 0, 31);
        PaintDecor(level, XMin, XMax, 1234, 0.04f);
        RebuildWallShadows(level, XMin, XMax);

        BuildObjects(level, roomA, root);
        MovePlayers(level);
    }

    static void Lit(Level level, Transform root, params int[] xy)
    {
        for (int i = 0; i + 1 < xy.Length; i += 2)
            Place(level, "Torch", xy[i], xy[i + 1], root, TorchLabel);
    }

    // Teaches the torch rule before the pit lesson: a torch the Wizard can walk right up to (it does not block),
    // plus signs. Off every chokepoint, so nothing gets blocked. Also used to patch an existing scene in place.
    public static void AddWizardDemo(Level level, Transform root)
    {
        Place(level, "Torch", 54, 27, root, TorchLabel, "Torch_Wizard_Demo");
        Place(level, "Sign", 56, 29, root, "Only Fungle's fairy can light torches. Send the fairy out (tilt), press Right near a torch. Lit torches stay lit.", "Sign_Wizard_Start");
        Place(level, "Sign", 55, 27, root, "Fungle can't light it by walking. Try the fairy!", "Sign_Wizard_Demo");
    }

    static void Sign(Level level, Transform root, int x, int y, string text)
    {
        Place(level, "Sign", x, y, root, text);
    }

    static void BuildObjects(Level level, Room roomA, Transform root)
    {
        // ---------------- Paladin cell: devil, then boulder into the alcove
        Place(level, "Devil", 10, 21, root, "Devil", "Devil_Paladin");
        Place(level, "Boulder", 10, 19, root, "Boulder", "Boulder_Paladin");
        Sign(level, root, 11, 24, "Svetlana: step into the devil, then push the boulder into the dead end");
        Lit(level, root, 9, 22, 11, 22, 11, 19, 12, 18);

        // ---------------- Rogue cell: key + locked door, optional chest
        Pickup cellKey = Place<Pickup>(level, "Key", 14, 5, root, "Key", "Key_Cell");
        cellKey.itemName = "Cell";
        Touch(cellKey);
        Lock rogueLock = Place<Lock>(level, "Lock", 10, 11, root, "Locked door", "Lock_Rogue");
        rogueLock.keyName = "Cell";
        Touch(rogueLock);
        Chest rogueChest = Place<Chest>(level, "Chest", 19, 2, root, "Chest", "Chest_Rogue");
        rogueChest.needsKey = false;
        rogueChest.goldInside = 10;
        Touch(rogueChest);
        Sign(level, root, 12, 7, "Valefar: pick up the key, then walk into the locked door");
        Lit(level, root, 9, 9, 11, 9, 15, 5, 18, 3);

        // ---------------- Wizard cell: hidden wall, torch across a pit, gate, button, gate
        HiddenWall hiddenWall = Place<HiddenWall>(level, "HiddenWall", 48, 21, root, "Odd wall", "HiddenWall_Wizard");
        GameObject hiddenShadow = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(level.wallShadowPrefab, level.walls.transform);
        hiddenShadow.name = "Hidden Wall Shadow (" + hiddenWall.name + ")";
        hiddenShadow.transform.position = CellCenter(level, 48, 21);
        hiddenWall.shadowCaster = hiddenShadow.GetComponent<UnityEngine.Rendering.Universal.ShadowCaster2D>();
        Touch(hiddenWall);

        Torch wizardTorch = Place<Torch>(level, "Torch", 52, 19, root, TorchLabel, "Torch_Wizard");
        Door wizardGate1 = Place<Door>(level, "Gate", 43, 19, root, "Gate", "Gate_Wizard_1");
        MagicButton wizardButton = Place<MagicButton>(level, "MagicButton", 40, 19, root, "Magic button", "Button_Wizard");
        Door wizardGate2 = Place<Door>(level, "Gate", 40, 17, root, "Gate", "Gate_Wizard_2");
        Wire(wizardTorch, wizardTorch.onLit, wizardGate1.Open);
        Wire(wizardButton, wizardButton.onActivated, wizardGate2.Open);
        Sign(level, root, 49, 24, "Fungle: walk into the odd wall. Fairy: Up = search, Right = light a torch");
        Lit(level, root, 47, 22, 49, 22, 48, 18, 51, 20, 41, 19, 39, 19);

        AddWizardDemo(level, root);

        // ---------------- Ranger cell: event square facing a target across a pit
        EventSquare rangerSquare = Place<EventSquare>(level, "EventSquare", 54, 5, root, "Shooting square", "EventSquare_Ranger");
        rangerSquare.isMarked = true;
        Touch(rangerSquare);
        ShootingTarget rangerTarget = Place<ShootingTarget>(level, "Target", 46, 5, root, "Target", "Target_Ranger");
        Door rangerGate = Place<Door>(level, "Gate", 55, 11, root, "Gate", "Gate_Ranger");
        Wire(rangerTarget, rangerTarget.onHit, rangerGate.Open);
        Sign(level, root, 56, 6, "Darcy: step onto the swirl walking west to shoot the target");
        Lit(level, root, 54, 4, 51, 3, 51, 7, 47, 4, 47, 6, 56, 9, 54, 9);

        // ---------------- Hallway torches
        Lit(level, root, 10, 14, 12, 15, 40, 15, 55, 14, 58, 13);

        // ---------------- Hub: four seals + counter + exit
        PuzzleCounter counter = Place<PuzzleCounter>(level, "PuzzleCounter", 62, 11, root, null, "SealCounter");
        counter.required = 4;
        Touch(counter);

        Monster sealDevil = Place<Monster>(level, "Devil", 68, 24, root, "Devil", "Devil_Seal");
        WireCounter(sealDevil, sealDevil.onDefeated, counter);
        MagicButton sealButton = Place<MagicButton>(level, "MagicButton", 70, 7, root, "Magic button", "Button_Seal");
        sealButton.staysActive = true;
        Touch(sealButton);
        WireCounter(sealButton, sealButton.onActivated, counter);
        EventSquare sealSquare = Place<EventSquare>(level, "EventSquare", 102, 26, root, "Shooting square", "EventSquare_Seal");
        sealSquare.isMarked = true;
        Touch(sealSquare);
        ShootingTarget sealTarget = Place<ShootingTarget>(level, "Target", 95, 26, root, "Target", "Target_Seal");
        sealTarget.resetAfterSeconds = 0f; // must not reset, or it could count twice
        Touch(sealTarget);
        WireCounter(sealTarget, sealTarget.onHit, counter);
        Lock sealLock = Place<Lock>(level, "Lock", 78, 8, root, "Locked door", "Lock_Seal");
        sealLock.keyName = "Seal";
        Touch(sealLock);
        WireCounter(sealLock, sealLock.onUnlocked, counter);
        Pickup sealKey = Place<Pickup>(level, "Key", 85, 6, root, "Seal key", "Key_Seal");
        sealKey.itemName = "Seal";
        Touch(sealKey);

        Door exitGate = Place<Door>(level, "Gate", 118, 16, root, "Exit gate", "Gate_Exit");
        Wire(counter, counter.onComplete, exitGate.Open);
        RoomEntrance backEntrance = Place<RoomEntrance>(level, "RoomEntrance", 119, 16, root, "Trapdoor back to Room A", "Entrance_A_back");
        backEntrance.room = roomA;
        Touch(backEntrance);

        // Bonus: key on a pit island, bat loop around it, locked chest. Never required.
        Pickup bonusKey = Place<Pickup>(level, "Key", 104, 6, root, "Bonus key", "Key_Bonus");
        bonusKey.itemName = "Bonus";
        Touch(bonusKey);
        Chest bonusChest = Place<Chest>(level, "Chest", 96, 6, root, "Locked chest", "Chest_Bonus");
        bonusChest.needsKey = true;
        bonusChest.keyName = "Bonus";
        bonusChest.goldInside = 50;
        Touch(bonusChest);
        EventSquare bonusSquare = Place<EventSquare>(level, "EventSquare", 91, 4, root, "Shooting square", "EventSquare_Bonus");
        bonusSquare.isMarked = true;
        Touch(bonusSquare);
        EnemyMover bat = Place<EnemyMover>(level, "PatrolBat", 95, 4, root, "Bat", "Bat_Bonus");
        SetPatrol(level, bat, new Vector2Int(95, 4), new Vector2Int(109, 4), new Vector2Int(109, 8), new Vector2Int(95, 8));

        EnemyMover imp = Place<EnemyMover>(level, "Imp", 90, 16, root, "Imp", "Imp_Hub");
        imp.mode = EnemyMover.Mode.Wander;
        imp.wanderRadius = 2;
        imp.GetComponent<Monster>().arrowCanDefeat = false; // only the Paladin defeats the imp
        Touch(imp.GetComponent<Monster>());
        Touch(imp);

        // Hub signs and torches
        Sign(level, root, 65, 14, "Four seals open the far door: one for each of us");
        Sign(level, root, 66, 21, "Svetlana: step into the devil");
        Sign(level, root, 72, 10, "Fungle: step on the button");
        Sign(level, root, 80, 10, "Valefar: needs the Seal key. Fungle's fairy fetches it (Left), then Fungle walks into Valefar");
        Sign(level, root, 86, 10, "Seal key across the pit");
        Sign(level, root, 105, 21, "Darcy: go up, then west onto the swirl to shoot the target");
        Sign(level, root, 95, 9, "Bonus chest: needs the Bonus key. Mind the bat");
        Sign(level, root, 91, 3, "Darcy: shoot the bat from here. Then the chest is safe.");
        Sign(level, root, 116, 18, "The exit opens when all four seals are done");
        Lit(level, root, 67, 21, 69, 21, 69, 10, 71, 10, 77, 10, 79, 10, 82, 10, 88, 10,
            97, 27, 100, 27, 102, 27, 94, 3, 97, 8, 117, 15, 117, 17, 62, 16);

        // ---------------- Paladin dialogue (speech bubble lives on the Paladin player object)
        SpeechBubble paladin = GameObject.Find("Players/Paladin").GetComponent<SpeechBubble>();
        DialogueTrigger start = MakeDialogue(level, root, "Dialogue_Start", 3, 29, paladin,
            "Svetlana: We're split up! Everyone, clear your own cell and meet in the hall.");
        start.triggerOnStart = true;
        start.delaySeconds = 1f;
        Touch(start);

        DialogueTrigger hubEntry = MakeDialogue(level, root, "Dialogue_HubEntry", 64, 15, paladin,
            "Svetlana: Four seals hold that door. One for each of us.");
        TriggerSquare hubSquare = Place<TriggerSquare>(level, "TriggerSquare", 62, 14, root, null, "Trigger_HubEntry");
        hubSquare.onlyOnce = true;
        Touch(hubSquare);
        Wire(hubSquare, hubSquare.onTriggered, hubEntry.Trigger);

        DialogueTrigger keyHint = MakeDialogue(level, root, "Dialogue_KeyPickedUp", 64, 16, paladin,
            "Svetlana: A key! Only Valefar can use it. Walk into Valefar to hand it over.");
        Wire(sealKey, sealKey.onPickedUp, keyHint.Trigger);

        DialogueTrigger bonusHint = MakeDialogue(level, root, "Dialogue_BonusChest", 64, 17, paladin,
            "Svetlana: That bat guards the chest. Darcy, shoot it from the marked square, and keep the fairy away until it's gone.");
        TriggerSquare bonusSquareTrigger = Place<TriggerSquare>(level, "TriggerSquare", 92, 6, root, null, "Trigger_BonusChest");
        bonusSquareTrigger.onlyOnce = true;
        Touch(bonusSquareTrigger);
        Wire(bonusSquareTrigger, bonusSquareTrigger.onTriggered, bonusHint.Trigger);

        // ---------------- Room entrances list
        roomA.entrances = new List<RoomEntrance> { backEntrance };
        Touch(roomA);
    }

    static DialogueTrigger MakeDialogue(Level level, Transform root, string name, int x, int y, SpeechBubble speaker, string text)
    {
        DialogueTrigger trigger = Place<DialogueTrigger>(level, "DialogueTrigger", x, y, root, null, name);
        trigger.speaker = speaker;
        SpeechBubble.DialogueLine line = new SpeechBubble.DialogueLine();
        line.text = text; // voice event left empty on purpose
        trigger.lines = new[] { line };
        trigger.onlyOnce = true;
        Touch(trigger);
        return trigger;
    }

    // ---------------------------------------------------------------- players
    static void MovePlayers(Level level)
    {
        MoveTo(level, "Players/Paladin", PaladinStart);
        MoveTo(level, "Players/Rogue", RogueStart);
        MoveTo(level, "Players/Wizard", WizardStart);
        MoveTo(level, "Players/Ranger", RangerStart);
        MoveTo(level, "Players/Fairy", WizardStart); // the fairy starts on the Wizard's square
    }

    static void MoveTo(Level level, string path, Vector2Int cell)
    {
        // Transform.Find also finds inactive objects (the fairy is inactive until summoned).
        Transform found = GameObject.Find("Players").transform.Find(path.Substring("Players/".Length));
        if (found == null) { Debug.LogWarning("TutorialRoomA: " + path + " not found"); return; }
        GameObject go = found.gameObject;
        Vector3 position = CellCenter(level, cell.x, cell.y);
        position.z = go.transform.position.z;
        go.transform.position = position;
        EditorUtilityTouch(go.transform);
    }

    static void EditorUtilityTouch(Transform t) { Touch(t); }

    // ---------------------------------------------------------------- route checks
    static Vector3Int V(Vector2Int c) { return new Vector3Int(c.x, c.y, 0); }
    static Vector3Int V(int x, int y) { return new Vector3Int(x, y, 0); }

    public static TutorialRouteChecker CheckRoutes(Level level)
    {
        Transform root = GameObject.Find("Room A Objects").transform;
        TutorialRouteChecker rc = new TutorialRouteChecker(level, root);
        T Get<T>(string n) where T : Component { return root.Find(n).GetComponent<T>(); }

        Vector3Int hall = V(HallProbe);

        // ---- Paladin
        Monster devil = Get<Monster>("Devil_Paladin");
        Boulder boulder = Get<Boulder>("Boulder_Paladin");
        Vector3Int paladin = V(PaladinStart);
        rc.Check("Paladin cannot reach hallway at start", !rc.Reach(paladin, false).Contains(hall));
        rc.Check("Paladin cannot reach hallway with devil defeated but boulder in place", !rc.Reach(paladin, false, devil).Contains(hall));
        rc.Check("Paladin cannot reach hallway with boulder moved but devil alive", !rc.Reach(paladin, false, boulder).Contains(hall));
        rc.Check("Paladin reaches hallway after devil + boulder", rc.Reach(paladin, false, devil, boulder).Contains(hall));
        rc.Check("Paladin can reach the devil's doorstep", rc.Reach(paladin, false).Contains(V(10, 22)));
        Vector3Int alcove = V(10, 18);
        rc.Check("Boulder alcove is floor straight ahead of the boulder and a dead end", AlcoveIsDeadEnd(level, alcove));

        // ---- Rogue
        Lock rogueLock = Get<Lock>("Lock_Rogue");
        Pickup cellKey = Get<Pickup>("Key_Cell");
        Vector3Int rogue = V(RogueStart);
        rc.Check("Rogue cannot reach hallway at start", !rc.Reach(rogue, false).Contains(hall));
        rc.Check("Rogue reaches the cell key at start", rc.Reach(rogue, false).Contains(rc.CellOf(cellKey)));
        rc.Check("Rogue reaches the lock's doorstep at start", rc.Reach(rogue, false).Contains(V(10, 10)));
        rc.Check("Rogue reaches hallway after unlocking", rc.Reach(rogue, false, rogueLock).Contains(hall));
        rc.Check("Cell lock and key names match", rogueLock.keyName == cellKey.itemName);
        rc.Check("Chest in Rogue cell is reachable", rc.Reach(rogue, false).Contains(rc.CellOf(Get<Chest>("Chest_Rogue"))));

        // ---- Wizard
        rc.Check("Wizard can walk up to the demo torch (it does not block)", rc.Reach(V(WizardStart), false).Contains(rc.CellOf(Get<Torch>("Torch_Wizard_Demo"))));
        HiddenWall hidden = Get<HiddenWall>("HiddenWall_Wizard");
        Torch torch = Get<Torch>("Torch_Wizard");
        Door gate1 = Get<Door>("Gate_Wizard_1");
        Door gate2 = Get<Door>("Gate_Wizard_2");
        MagicButton button = Get<MagicButton>("Button_Wizard");
        Vector3Int wizard = V(WizardStart);
        Vector3Int torchCell = rc.CellOf(torch);
        rc.Check("Wizard cannot reach hallway at start", !rc.Reach(wizard, false).Contains(hall));
        rc.Check("Wizard cannot reach the chamber before the hidden wall", !rc.Reach(wizard, false).Contains(V(48, 20)));
        HashSet<Vector3Int> afterHidden = rc.Reach(wizard, false, hidden);
        rc.Check("Wizard reaches chamber after hidden wall", afterHidden.Contains(V(48, 20)));
        rc.Check("Wizard cannot reach hallway / button before gate 1", !afterHidden.Contains(hall) && !afterHidden.Contains(rc.CellOf(button)));
        rc.Check("Wizard cannot walk to the torch across the pit", !afterHidden.Contains(torchCell));
        rc.Check("Fairy can fly to the torch (after hidden wall)", rc.Reach(wizard, true, hidden).Contains(torchCell));
        rc.Check("Fairy can see the torch from a square the Wizard reaches", rc.FairyCanSee(afterHidden, torchCell, 6f));
        HashSet<Vector3Int> afterGate1 = rc.Reach(wizard, false, hidden, gate1);
        rc.Check("Wizard reaches button only after gate 1", afterGate1.Contains(rc.CellOf(button)) && !afterHidden.Contains(rc.CellOf(button)));
        rc.Check("Wizard still cannot reach hallway before gate 2", !afterGate1.Contains(hall));
        rc.Check("Wizard reaches hallway after gate 2", rc.Reach(wizard, false, hidden, gate1, gate2).Contains(hall));
        rc.Check("Torch lights gate 1, button opens gate 2",
            TutorialRouteChecker.WiresTo(torch.onLit, gate1) && TutorialRouteChecker.WiresTo(button.onActivated, gate2));

        // ---- Ranger
        EventSquare rSquare = Get<EventSquare>("EventSquare_Ranger");
        ShootingTarget rTarget = Get<ShootingTarget>("Target_Ranger");
        Door rGate = Get<Door>("Gate_Ranger");
        Vector3Int ranger = V(RangerStart);
        HashSet<Vector3Int> rangerReach = rc.Reach(ranger, false);
        Vector3Int sq = rc.CellOf(rSquare);
        rc.Check("Ranger cannot reach hallway at start", !rangerReach.Contains(hall));
        rc.Check("Ranger reaches the shooting square", rangerReach.Contains(sq));
        rc.Check("Ranger can arrive on the square walking west (east neighbour reachable)", rangerReach.Contains(sq + Vector3Int.right));
        rc.Check("Ranger cannot walk to the target", !rangerReach.Contains(rc.CellOf(rTarget)));
        rc.Check("Arrow west from the square hits the target (clear line, in range)", rc.ArrowHits(sq, Vector2Int.left, 10, rTarget));
        rc.Check("Target opens the Ranger gate", TutorialRouteChecker.WiresTo(rTarget.onHit, rGate));
        rc.Check("Ranger reaches hallway after the gate opens", rc.Reach(ranger, false, rGate).Contains(hall));

        // ---- Hub
        Door exitGate = Get<Door>("Gate_Exit");
        PuzzleCounter counter = Get<PuzzleCounter>("SealCounter");
        Monster sealDevil = Get<Monster>("Devil_Seal");
        MagicButton sealButton = Get<MagicButton>("Button_Seal");
        EventSquare sealSquare = Get<EventSquare>("EventSquare_Seal");
        ShootingTarget sealTarget = Get<ShootingTarget>("Target_Seal");
        Lock sealLock = Get<Lock>("Lock_Seal");
        Pickup sealKey = Get<Pickup>("Key_Seal");
        Pickup bonusKey = Get<Pickup>("Key_Bonus");
        Chest bonusChest = Get<Chest>("Chest_Bonus");
        EventSquare bonusSquare = Get<EventSquare>("EventSquare_Bonus");
        EnemyMover bat = Get<EnemyMover>("Bat_Bonus");
        Vector3Int passage = V(ExitPassage);

        HashSet<Vector3Int> hub = rc.Reach(hall, false);
        rc.Check("Hub is reachable from the hallway", hub.Contains(V(110, 14)));
        rc.Check("Exit passage unreachable until the exit gate opens", !hub.Contains(passage));
        rc.Check("Exit passage reachable once the gate is open (no bonus needed)", rc.Reach(hall, false, exitGate).Contains(passage));
        rc.Check("Exit gate opens only from the seal counter", TutorialRouteChecker.WiresTo(counter.onComplete, exitGate));
        rc.Check("Counter needs 4 seals", counter.required == 4);
        rc.Check("All four seals feed the counter",
            TutorialRouteChecker.WiresTo(sealDevil.onDefeated, counter) && TutorialRouteChecker.WiresTo(sealButton.onActivated, counter)
            && TutorialRouteChecker.WiresTo(sealTarget.onHit, counter) && TutorialRouteChecker.WiresTo(sealLock.onUnlocked, counter));
        rc.Check("Seal devil's doorstep is reachable", hub.Contains(V(68, 22)));
        rc.Check("Seal button is reachable by the Wizard", hub.Contains(rc.CellOf(sealButton)));
        rc.Check("Seal lock's doorstep is reachable by the Rogue", hub.Contains(V(78, 9)));
        Vector3Int ssq = rc.CellOf(sealSquare);
        rc.Check("Ranger reaches the seal shooting square and can walk west onto it", hub.Contains(ssq) && hub.Contains(ssq + Vector3Int.right));
        rc.Check("Seal target cannot be walked to", !hub.Contains(rc.CellOf(sealTarget)));
        rc.Check("Arrow west from the seal square hits the seal target", rc.ArrowHits(ssq, Vector2Int.left, 10, sealTarget));
        rc.Check("Seal key island cannot be walked to", !hub.Contains(rc.CellOf(sealKey)));
        rc.Check("Fairy can fly to the Seal key and a Wizard square sees it", rc.Reach(hall, true).Contains(rc.CellOf(sealKey)) && rc.FairyCanSee(hub, rc.CellOf(sealKey), 6f));
        rc.Check("Seal key name matches the seal lock", sealKey.itemName == sealLock.keyName);
        rc.Check("Bonus key island cannot be walked to", !hub.Contains(rc.CellOf(bonusKey)));
        rc.Check("Fairy can fly to the Bonus key and a Wizard square sees it", rc.Reach(hall, true).Contains(rc.CellOf(bonusKey)) && rc.FairyCanSee(hub, rc.CellOf(bonusKey), 6f));
        rc.Check("Bonus chest is reachable by the Rogue and needs the Bonus key", hub.Contains(rc.CellOf(bonusChest)) && bonusChest.needsKey && bonusChest.keyName == bonusKey.itemName);
        rc.Check("Bonus chest key cannot open main-route locks (names differ)", bonusKey.itemName != sealLock.keyName && bonusKey.itemName != rogueLock.keyName);
        Vector3Int bsq = rc.CellOf(bonusSquare);
        HashSet<Vector3Int> route = rc.RouteCells(bat);
        int covered = rc.ArrowLineCells(bsq, Vector2Int.right, 10, route);
        rc.Check("Bonus: Ranger square reachable and arrived at walking east (west neighbour reachable)", hub.Contains(bsq) && hub.Contains(bsq + Vector3Int.left));
        rc.Check("Bonus: arrow line east runs ALONG the bat's route, covering " + covered + " route squares (need 3+)", covered >= 3);
        rc.Check("Bonus: chest cannot be reached without stepping on the bat's route",
            hub.Contains(rc.CellOf(bonusChest)) && !rc.ReachAvoiding(hall, false, route).Contains(rc.CellOf(bonusChest)));
        rc.Check("Bonus: Bonus key island is inside the loop (surrounded by route squares)", IsInsideLoop(rc.CellOf(bonusKey), route));
        rc.Check("Bat is a Patrol mover with a fairy attack range of 1+", bat.mode == EnemyMover.Mode.Patrol && bat.fairyAttackRange >= 1);
        EnemyMover impHub = Get<EnemyMover>("Imp_Hub");
        rc.Check("Imp: wanders (radius 2), only the Paladin defeats it, its wander box covers no 1-wide chokepoint",
            impHub.mode == EnemyMover.Mode.Wander && impHub.wanderRadius == 2 && !impHub.GetComponent<Monster>().arrowCanDefeat && impHub.GetComponent<Monster>().IsDefeatedByTag("Paladin")
            && !rc.WanderBoxHitsChokepoint(impHub));
        rc.Check("Bat loop has 4+ points", bat.patrolPoints != null && bat.patrolPoints.Length >= 4);
        return rc;
    }

    static bool AlcoveIsDeadEnd(Level level, Vector3Int alcove)
    {
        // Floor, not a pit, and the only open neighbour is the bend above it.
        if (!level.floor.HasTile(alcove) || level.pits.HasTile(alcove)) return false;
        return !level.floor.HasTile(alcove + Vector3Int.left) && !level.floor.HasTile(alcove + Vector3Int.right)
            && !level.floor.HasTile(alcove + Vector3Int.down);
    }

    // True if the square has route squares on all four sides (left/right/up/down along its row and column).
    static bool IsInsideLoop(Vector3Int c, HashSet<Vector3Int> route)
    {
        bool l = false, r = false, u = false, d = false;
        foreach (Vector3Int p in route)
        {
            if (p.y == c.y && p.x < c.x) l = true;
            if (p.y == c.y && p.x > c.x) r = true;
            if (p.x == c.x && p.y > c.y) u = true;
            if (p.x == c.x && p.y < c.y) d = true;
        }
        return l && r && u && d;
    }
}
