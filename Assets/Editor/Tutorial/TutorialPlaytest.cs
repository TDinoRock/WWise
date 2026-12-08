using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor-only "four humans" playtest of Tutorial_Level (nothing here ships in a build).
/// It NEVER cheats: no teleport, no Open/Defeat/Light/Unlock calls, no state changes. It only sends the same text
/// messages a SerialController delivers to each player's KeyboardPlayerInput ("Up/Right/Down/Left", and the Wizard's
/// tilt "1" then "0"), one step per message, with human pacing (small gaps, thinking pauses). Every goal then waits
/// for its REAL effect (gate open, counter complete, chest open, room change) with a timeout.
/// Menus: Pandemonium/Tutorial/Playtest. Log: Recordings/playtest_log.txt, summary: Recordings/playtest_summary.txt.
/// </summary>
[InitializeOnLoad]
public static class TutorialPlaytest
{
    const string ArmedKey = "TutorialPlaytest.Armed";
    const string RecordKey = "TutorialPlaytest.Record";
    const string SpeedKey = "TutorialPlaytest.Speed";
    const string RoomAOnlyKey = "TutorialPlaytest.RoomAOnly";

    /// <summary>Raised when a run starts / ends (the recorder hooks in here).</summary>
    public static Action<bool> onRunStarted;   // arg = record mode
    public static Action onRunFinished;
    public static bool Running => run != null && !run.finished;

    static Run run;

    static TutorialPlaytest()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += Tick;
    }

    [MenuItem("Pandemonium/Tutorial/Playtest/Run playtest (fast, Play mode)")]
    static void MenuRun() { Arm(false, 3f); }

    [MenuItem("Pandemonium/Tutorial/Playtest/Run playtest (real time, Play mode)")]
    static void MenuRunReal() { Arm(false, 1f); }

    public static void Arm(bool record, float speed, bool roomAOnly = false)
    {
        SessionState.SetBool(RoomAOnlyKey, roomAOnly);
        SessionState.SetBool(ArmedKey, true);
        SessionState.SetBool(RecordKey, record);
        SessionState.SetFloat(SpeedKey, speed);
        if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode first."); return; }
        EditorApplication.EnterPlaymode();
    }

    static void OnPlayMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ArmedKey, false))
        {
            SessionState.SetBool(ArmedKey, false);
            run = new Run(SessionState.GetBool(RecordKey, false), SessionState.GetFloat(SpeedKey, 1f), SessionState.GetBool(RoomAOnlyKey, false));
            run.Begin();
        }
        if (change == PlayModeStateChange.ExitingPlayMode && run != null && !run.finished) run.Finish("Play mode exited early");
    }

    static void Tick()
    {
        if (run != null && !run.finished && EditorApplication.isPlaying) run.Tick();
    }

    class PlaytestFail : Exception { public PlaytestFail(string m) : base(m) { } }

    // ------------------------------------------------------------------------------------------------ the run
    class Actor
    {
        public string name;
        public PlayerMover mover;
        public KeyboardPlayerInput input;
        public KeyCarrier carrier;
        public WizardFairy wf;   // Wizard only
        public string tag;
        public Vector3Int Cell { get { return mover.cell; } }
        public Fairy Fairy { get { return wf.fairy; } }
    }

    class Th { public Stack<IEnumerator> stack = new Stack<IEnumerator>(); public bool done; public string name; }

    class Goal { public string name; public float start, end; public bool pass; public int sendBacks; }

    class Run
    {
        public bool finished;
        readonly bool record;
        readonly float speed;
        readonly List<Th> threads = new List<Th>();
        readonly List<Goal> goals = new List<Goal>();
        readonly StringBuilder log = new StringBuilder();
        Goal current;
        float t0;
        int sendBacks;
        float lastFlush;
        bool finalReached;
        string failMessage;
        Actor P, R, W, G;   // Paladin, Rogue, Wizard, Ranger (Darcy)
        Grid grid;
        readonly Dictionary<string, Transform> cache = new Dictionary<string, Transform>();
        static readonly Vector2Int Up = Vector2Int.up, Down = Vector2Int.down, Left = Vector2Int.left, Right = Vector2Int.right;

        readonly bool roomAOnly;
        public Run(bool record, float speed, bool roomAOnly) { this.record = record; this.speed = speed; this.roomAOnly = roomAOnly; }

        float T { get { return Time.time - t0; } }

        // ---------------------------------------------------------------- lifecycle
        public void Begin()
        {
            t0 = Time.time;
            Time.timeScale = speed;
            Application.runInBackground = true;       // keep running when the Editor is not the focused window
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            grid = UnityEngine.Object.FindAnyObjectByType<Grid>();
            Transform players = GameObject.Find("Players").transform;
            P = MakeActor(players, "Paladin"); R = MakeActor(players, "Rogue"); W = MakeActor(players, "Wizard"); G = MakeActor(players, "Ranger");
            W.wf = W.input.fairyCommands;
            if (RoomManager.Instance != null) RoomManager.Instance.onPlayerSentBack.AddListener(OnSentBack);
            SceneManager.sceneLoaded += OnSceneLoaded;
            Log("playtest start, speed x" + speed + (record ? ", recording" : ""));
            if (onRunStarted != null) onRunStarted(record);
            Spawn(Main(), "main");
        }

        Actor MakeActor(Transform players, string n)
        {
            Transform t = players.Find(n);
            Actor a = new Actor();
            a.name = n;
            a.mover = t.GetComponent<PlayerMover>();
            a.input = t.GetComponent<KeyboardPlayerInput>();
            a.carrier = t.GetComponent<KeyCarrier>();
            a.tag = t.tag;
            return a;
        }

        void OnSentBack(GameObject who)
        {
            sendBacks++;
            if (current != null) current.sendBacks++;
            Log("SENT BACK: " + who.name + " (total " + sendBacks + ")");
        }

        void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (s.name == "Pandemonium_Level") finalReached = true;
        }

        public void Tick()
        {
            if (finalReached)
            {
                Log("Scene Pandemonium_Level loaded: the party left the tutorial");
                EndGoal();
                Finish(null);
                return;
            }
            foreach (Th th in threads.ToArray())
            {
                if (finished) return;
                if (!th.done) Step(th);
            }
            if (!finished && Time.realtimeSinceStartup - lastFlush > 5f) Flush();
        }

        void Step(Th th)
        {
            for (int guard = 0; guard < 50; guard++)
            {
                IEnumerator top = th.stack.Peek();
                bool more;
                try { more = top.MoveNext(); }
                catch (Exception ex)
                {
                    Log("FAIL in thread '" + th.name + "': " + ex.Message);
                    if (current != null) { current.pass = false; current.end = T; }
                    Finish(ex.Message);
                    return;
                }
                if (!more)
                {
                    th.stack.Pop();
                    if (th.stack.Count == 0) { th.done = true; return; }
                    continue;
                }
                IEnumerator sub = top.Current as IEnumerator;
                if (sub != null) { th.stack.Push(sub); continue; }
                return;
            }
        }

        Th Spawn(IEnumerator e, string name)
        {
            Th th = new Th();
            th.name = name;
            th.stack.Push(e);
            threads.Add(th);
            return th;
        }

        public void Finish(string failure)
        {
            if (finished) return;
            finished = true;
            failMessage = failure;
            Time.timeScale = 1f;
            if (RoomManager.Instance != null) RoomManager.Instance.onPlayerSentBack.RemoveListener(OnSentBack);
            SceneManager.sceneLoaded -= OnSceneLoaded;

            StringBuilder s = new StringBuilder();
            s.AppendLine("TUTORIAL PLAYTEST " + (failure == null ? "COMPLETE" : "FAILED: " + failure));
            foreach (Goal g in goals)
                s.AppendLine((g.pass ? "PASS " : "FAIL ") + g.name.PadRight(46) + (g.end - g.start).ToString("0.0").PadLeft(7) + " s   send-backs " + g.sendBacks);
            s.AppendLine("Total game time " + T.ToString("0.0") + " s, send-backs " + sendBacks);
            Log(s.ToString());
            Flush();
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Recordings");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "playtest_summary.txt"), s.ToString());
            Debug.Log(s.ToString());
            if (onRunFinished != null) onRunFinished();
            else if (!record) EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
        }

        void Flush()
        {
            Log("frames " + Time.frameCount + ", real seconds " + Time.realtimeSinceStartup.ToString("0.0") + ", dt " + Time.deltaTime.ToString("0.000"));
            lastFlush = Time.realtimeSinceStartup;
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Recordings");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "playtest_log.txt"), log.ToString());
        }

        void Log(string msg)
        {
            log.AppendLine("[" + T.ToString("0.00").PadLeft(7) + "] " + msg);
        }

        void BeginGoal(string name)
        {
            current = new Goal { name = name, start = T };
            goals.Add(current);
            Log("=== GOAL: " + name);
        }

        void EndGoal()
        {
            if (current == null || current.end > 0f) return;
            current.pass = true;
            current.end = T;
            Log("=== GOAL PASS: " + current.name + " in " + (current.end - current.start).ToString("0.0") + " s");
        }

        // ---------------------------------------------------------------- scene lookups
        Transform Find(string n)
        {
            Transform t;
            if (cache.TryGetValue(n, out t) && t != null) return t;
            foreach (string root in new[] { "Room A Objects", "Room B Objects", "Room C Objects" })
            {
                GameObject r = GameObject.Find(root);
                if (r == null) continue;
                t = r.transform.Find(n);
                if (t != null) { cache[n] = t; return t; }
            }
            throw new PlaytestFail("object not found: " + n);
        }

        T O<T>(string n) where T : Component
        {
            T c = Find(n).GetComponent<T>();
            if (c == null) throw new PlaytestFail(n + " has no " + typeof(T).Name);
            return c;
        }

        Vector3Int Cl(string n) { return grid.WorldToCell(Find(n).position); }
        static Vector3Int V(int x, int y) { return new Vector3Int(x, y, 0); }
        static Vector3Int Plus(Vector3Int c, Vector2Int d) { return new Vector3Int(c.x + d.x, c.y + d.y, 0); }

        // ---------------------------------------------------------------- basic waiting
        IEnumerator Sleep(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }

        static float Rand(float a, float b) { return UnityEngine.Random.Range(a, b); }

        IEnumerator Think() { return Sleep(Rand(0.5f, 1.5f)); }

        IEnumerator Until(Func<bool> cond, float timeout, string what)
        {
            float end = Time.time + timeout;
            while (!cond())
            {
                if (Time.time > end) throw new PlaytestFail("timeout waiting for: " + what);
                yield return null;
            }
            Log("ok: " + what);
        }

        IEnumerator WaitAll(params Th[] ths)
        {
            while (true)
            {
                bool all = true;
                foreach (Th t in ths) if (!t.done) all = false;
                if (all) yield break;
                yield return null;
            }
        }

        // ---------------------------------------------------------------- input (the ONLY way the bot acts)
        static string Msg(Vector2Int d)
        {
            if (d == Up) return "Up";
            if (d == Right) return "Right";
            if (d == Down) return "Down";
            return "Left";
        }

        void SendMsg(Actor a, string msg)
        {
            Log(a.name + " sends '" + msg + "'  (at " + a.Cell.x + "," + a.Cell.y + ")");
            a.input.SendMessage("OnMessageArrived", msg, SendMessageOptions.DontRequireReceiver);
        }

        // One button press. Waits until the character stopped moving first, like a person watching the screen.
        IEnumerator Press(Actor a, Vector2Int d)
        {
            while (a.mover.isMoving) yield return null;
            SendMsg(a, Msg(d));
            yield return null;
            float limit = Time.time + 1f;
            while (a.mover.isMoving && Time.time < limit) yield return null;
            yield return Sleep(Rand(0.1f, 0.3f));
        }

        IEnumerator PressN(Actor a, Vector2Int d, int n)
        {
            for (int i = 0; i < n; i++) yield return Press(a, d);
        }

        // ---------------------------------------------------------------- walking (BFS over the live level)
        HashSet<Vector3Int> BlockedFor(Actor a)
        {
            HashSet<Vector3Int> set = new HashSet<Vector3Int>();
            foreach (GridObject o in GridObject.All)
                if (o != null && o.blocksMovement) set.Add(o.Cell);
            foreach (Monster m in UnityEngine.Object.FindObjectsByType<Monster>(FindObjectsInactive.Exclude))
            {
                if (m.isDefeated || m.IsDefeatedByTag(a.tag)) continue;
                EnemyMover e = m.GetComponent<EnemyMover>();
                if (e == null) continue;
                // Stay a square away from anything that moves and would hurt us (both where it is and where it is heading).
                Vector3Int here = grid.WorldToCell(m.transform.position);
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        set.Add(V(e.cell.x + dx, e.cell.y + dy));
                        set.Add(V(here.x + dx, here.y + dy));
                    }
            }
            return set;
        }

        static readonly Vector2Int[] Order = { Right, Up, Down, Left };

        // First move of the shortest path to goal, or false if there is none right now.
        bool NextMove(Actor a, Vector3Int goal, out Vector2Int move)
        {
            move = Vector2Int.zero;
            HashSet<Vector3Int> blocked = BlockedFor(a);
            Dictionary<Vector3Int, Vector3Int> from = new Dictionary<Vector3Int, Vector3Int>();
            Queue<Vector3Int> q = new Queue<Vector3Int>();
            Vector3Int start = a.Cell;
            from[start] = start;
            q.Enqueue(start);
            while (q.Count > 0)
            {
                Vector3Int c = q.Dequeue();
                if (c == goal) break;
                foreach (Vector2Int d in Order)
                {
                    Vector3Int n = Plus(c, d);
                    if (from.ContainsKey(n) || n.x < -2 || n.x > 365 || n.y < -2 || n.y > 34) continue;
                    if (blocked.Contains(n) || !a.mover.CanEnter(n)) continue;
                    from[n] = c;
                    q.Enqueue(n);
                }
            }
            if (!from.ContainsKey(goal) || goal == start) return false;
            Vector3Int step = goal;
            while (from[step] != start) step = from[step];
            move = new Vector2Int(step.x - start.x, step.y - start.y);
            return true;
        }

        IEnumerator Walk(Actor a, Vector3Int goal)
        {
            float end = Time.time + 240f;
            float lastLog = -10f;
            while (a.Cell != goal || a.mover.isMoving)
            {
                if (Time.time > end) throw new PlaytestFail(a.name + " could not walk to " + goal.x + "," + goal.y + " (stuck at " + a.Cell.x + "," + a.Cell.y + ")");
                if (a.mover.isMoving) { yield return null; continue; }
                Vector2Int move;
                if (!NextMove(a, goal, out move))
                {
                    if (Time.time - lastLog > 5f) { Log(a.name + " waits: no safe path to " + goal.x + "," + goal.y); lastLog = Time.time; }
                    yield return Sleep(0.5f);
                    continue;
                }
                if (UnityEngine.Random.value < 0.04f) yield return Sleep(Rand(0.4f, 0.9f));   // a human glance at the screen
                yield return Press(a, move);
            }
        }

        // Walk to the square next to `square`, then step onto it moving in `dir` (so the character arrives facing dir).
        IEnumerator Arrive(Actor a, Vector3Int square, Vector2Int dir)
        {
            yield return Walk(a, V(square.x - dir.x, square.y - dir.y));
            yield return Press(a, dir);
        }

        // ---------------------------------------------------------------- Wizard + fairy
        IEnumerator Tilt(Actor w)
        {
            SendMsg(w, "1");
            yield return Sleep(0.3f);
            SendMsg(w, "0");
        }

        IEnumerator FairyOut(Actor w)
        {
            while (w.wf.cooldownRemaining > 0f) yield return Sleep(1f);
            if (w.wf.IsFairyOut) yield break;
            yield return Think();
            yield return Tilt(w);
            yield return Until(() => w.wf.IsFairyOut, 3f, "fairy is out");
            yield return Sleep(0.4f);
        }

        IEnumerator FairyBack(Actor w)
        {
            if (!w.wf.fairyOut) yield break;
            yield return Sleep(0.5f);
            yield return Tilt(w);
            yield return Until(() => !w.wf.fairyOut, 60f, "fairy is back with the Wizard");
            yield return Sleep(0.4f);
        }

        // Presses the fairy command until done(). With a focus square (the torch or key we want), she is first sent wandering
        // (Up = Search) until she can SEE it, then asked (Right = light, Left = pick up); like a player watching the screen.
        IEnumerator FairyUntil(Actor w, Vector2Int cmd, Func<bool> done, float total, string what, Func<Vector3Int?> focus = null)
        {
            float end = Time.time + total;
            while (!done())
            {
                if (Time.time > end)
                {
                    DumpFairy(w);
                    throw new PlaytestFail("timeout waiting for: " + what);
                }
                if (!w.wf.IsFairyOut) yield return FairyOut(w);   // she may have died: wait out the cooldown and send her again
                Vector3Int? f = focus != null ? focus() : (Vector3Int?)null;
                if (f.HasValue && !w.Fairy.CanSee(f.Value))
                {
                    if (w.Fairy.state != Fairy.State.Searching) { SendMsg(w, Msg(Up)); yield return Sleep(0.3f); }
                    float watch = Time.time + 40f;
                    while (!done() && w.wf.IsFairyOut && !w.Fairy.CanSee(f.Value) && Time.time < watch) yield return null;
                    if (done()) break;
                    if (!w.Fairy.CanSee(f.Value)) continue;
                    yield return Sleep(Rand(0.2f, 0.5f));          // reaction time
                }
                SendMsg(w, Msg(cmd));
                float sent = Time.time;
                yield return Sleep(0.4f);
                float idleEnd = Time.time + 25f;
                while (w.wf.IsFairyOut && w.Fairy.state != Fairy.State.Idle && Time.time < idleEnd && !done()) yield return null;
                if (done()) break;
                if (f.HasValue || Time.time - sent > 1.2f) { yield return Sleep(Rand(0.3f, 0.8f)); continue; }   // ask again
                // answered at once = nothing in sight: let her wander for a few seconds, then ask again
                SendMsg(w, Msg(Up));
                yield return Sleep(Rand(2.5f, 5f));
            }
            Log("ok: " + what);
        }

        void DumpFairy(Actor w)
        {
            Log("DEBUG fairy at " + w.Fairy.mover.cell + " state " + w.Fairy.state + " out=" + w.wf.IsFairyOut + " wizard at " + w.Cell);
            foreach (Torch t in UnityEngine.Object.FindObjectsByType<Torch>(FindObjectsInactive.Exclude))
            {
                if (t.isLit) continue;
                float d = Vector2.Distance(new Vector2(t.Cell.x, t.Cell.y), new Vector2(w.Fairy.mover.cell.x, w.Fairy.mover.cell.y));
                if (d < 12f) Log("DEBUG unlit torch " + t.name + " at " + t.Cell + " dist " + d.ToString("0.0") + " canSee " + w.Fairy.CanSee(t.Cell));
            }
        }

        // ---------------------------------------------------------------- Ranger
        IEnumerator ShootFrom(Actor r, Vector3Int square, Vector2Int dir, Func<bool> ready, Func<bool> done, float timeout, string what)
        {
            yield return Walk(r, V(square.x - dir.x, square.y - dir.y));
            float end = Time.time + timeout;
            while (!done())
            {
                if (Time.time > end) throw new PlaytestFail("timeout waiting for: " + what);
                if (ready != null)
                {
                    while (!ready() && !done() && Time.time < end) yield return null;
                    if (done()) break;
                    yield return Sleep(Rand(0.1f, 0.3f));
                }
                else yield return Think();
                yield return Press(r, dir);                      // arrives on the square: the arrow flies
                float wait = Time.time + 1.4f;
                while (!done() && Time.time < wait) yield return null;
                if (done()) break;
                yield return Press(r, new Vector2Int(-dir.x, -dir.y));   // missed: step back and try again
            }
            Log("ok: " + what);
        }

        // ---------------------------------------------------------------- the whole level
        IEnumerator Main()
        {
            yield return Sleep(2f);
            SendMsg(W, "1");   // the tilt switch's first reading (upright); it never toggles the fairy

            BeginGoal("A1 corner lessons (all four cells)"); yield return RoomACorners(); EndGoal();
            BeginGoal("A2 hub: four seals open the exit"); yield return RoomASeals(); EndGoal();
            BeginGoal("A3 bonus chest (shoot bat, fetch key, open)"); yield return RoomABonus(); EndGoal();
            BeginGoal("A4 leave Room A"); yield return LeaveA(); EndGoal();

            if (roomAOnly)
            {
                yield return Sleep(1.5f);   // a moment of the party standing in Room B
                Finish(null);
                yield break;
            }
            BeginGoal("B1 key, devil, lock"); yield return RoomB1(); EndGoal();
            BeginGoal("B2 bat, torches, bonus key and chest"); yield return RoomB2(); EndGoal();
            BeginGoal("B3 boulder plate and devil"); yield return RoomB3(); EndGoal();
            BeginGoal("B4 timed button and target"); yield return RoomB4(); EndGoal();
            BeginGoal("B5 stairs key and exit lock"); yield return RoomB5(); EndGoal();

            BeginGoal("C1 two boulder plates"); yield return RoomC1(); EndGoal();
            BeginGoal("C2 bats, torches, key"); yield return RoomC2(); EndGoal();
            BeginGoal("C3 timed relay and lock"); yield return RoomC3(); EndGoal();
            BeginGoal("C4 hidden wall, target, devil, stairs"); yield return RoomC4();
            // the final stairs load Pandemonium_Level; Tick() ends the goal when that scene arrives
            yield return Until(() => finalReached, 20f, "stairs load Pandemonium_Level");
        }

        // ================================================================ Room A
        IEnumerator RoomACorners()
        {
            Th p = Spawn(CornerPaladin(), "Paladin");
            Th r = Spawn(CornerRogue(), "Rogue");
            Th w = Spawn(CornerWizard(), "Wizard");
            Th g = Spawn(CornerRanger(), "Ranger");
            yield return WaitAll(p, r, w, g);
            // everyone meets in the hall, then walks into the hub
            Th[] gather = {
                Spawn(Walk(P, V(63, 15)), "P gather"), Spawn(Walk(R, V(63, 14)), "R gather"),
                Spawn(Walk(W, V(64, 15)), "W gather"), Spawn(Walk(G, V(64, 14)), "G gather") };
            yield return WaitAll(gather);
        }

        IEnumerator CornerPaladin()
        {
            Monster devil = O<Monster>("Devil_Paladin");
            Boulder boulder = O<Boulder>("Boulder_Paladin");
            yield return Walk(P, V(10, 22));
            yield return Think();
            yield return Press(P, Down);                       // into the devil
            yield return Until(() => devil.isDefeated, 4f, "Paladin defeated the devil");
            yield return Press(P, Down);
            yield return Think();
            yield return Press(P, Down);                       // pushes the boulder into the dead end
            yield return Until(() => boulder.Cell == V(10, 18), 4f, "boulder is in the dead end");
            yield return Walk(P, V(12, 15));
        }

        IEnumerator CornerRogue()
        {
            Chest chest = O<Chest>("Chest_Rogue");
            Lock rogueLock = O<Lock>("Lock_Rogue");
            yield return Walk(R, Cl("Chest_Rogue"));
            yield return Until(() => chest.isOpen, 3f, "Rogue opened the practice chest");
            yield return Think();
            yield return Walk(R, Cl("Key_Cell"));
            yield return Until(() => R.carrier.HasKey("Cell"), 3f, "Rogue holds the cell key");
            yield return Walk(R, V(10, 10));
            yield return Think();
            yield return Press(R, Up);                          // into the lock
            yield return Until(() => !rogueLock.isLocked, 3f, "Rogue unlocked her door");
            yield return Walk(R, V(11, 14));
        }

        IEnumerator CornerWizard()
        {
            Torch demo = O<Torch>("Torch_Wizard_Demo");
            Torch torch = O<Torch>("Torch_Wizard");
            HiddenWall hidden = O<HiddenWall>("HiddenWall_Wizard");
            Door gate1 = O<Door>("Gate_Wizard_1"), gate2 = O<Door>("Gate_Wizard_2");
            MagicButton button = O<MagicButton>("Button_Wizard");
            // the lesson: the fairy lights a torch the Wizard cannot light by walking
            yield return Think();
            yield return FairyOut(W);
            yield return FairyUntil(W, Right, () => demo.isLit, 90f, "demo torch is lit by the fairy");
            yield return FairyBack(W);
            yield return Walk(W, V(48, 22));
            yield return Think();
            yield return Press(W, Down);                        // into the odd wall
            yield return Until(() => hidden.isRevealed, 3f, "Wizard revealed the odd wall");
            yield return Walk(W, V(48, 20));
            yield return FairyOut(W);
            yield return FairyUntil(W, Right, () => torch.isLit, 150f, "the chamber torch is lit", () => Cl("Torch_Wizard"));
            yield return FairyBack(W);
            yield return Until(() => gate1.isOpen, 5f, "gate 1 opened by the torch");
            yield return Walk(W, Cl("Button_Wizard"));
            yield return Until(() => button.isActive && gate2.isOpen, 5f, "button pressed, gate 2 open");
            yield return Walk(W, V(40, 15));
        }

        IEnumerator CornerRanger()
        {
            ShootingTarget target = O<ShootingTarget>("Target_Ranger");
            Door gate = O<Door>("Gate_Ranger");
            yield return ShootFrom(G, Cl("EventSquare_Ranger"), Left, null, () => target.isHit, 90f, "Ranger hit her target");
            yield return Until(() => gate.isOpen, 3f, "Ranger's gate is open");
            yield return Walk(G, V(55, 14));
        }

        IEnumerator RoomASeals()
        {
            PuzzleCounter counter = O<PuzzleCounter>("SealCounter");
            Door exit = O<Door>("Gate_Exit");
            Th p = Spawn(SealPaladin(), "Paladin seal");
            Th g = Spawn(SealRanger(), "Ranger seal");
            Th wr = Spawn(SealWizardRogue(), "Wizard+Rogue seals");
            yield return WaitAll(p, g, wr);
            yield return Until(() => counter.isComplete, 10f, "all four seals are done");
            yield return Until(() => exit.isOpen, 5f, "exit gate is open");
        }

        IEnumerator SealPaladin()
        {
            Monster devil = O<Monster>("Devil_Seal");
            yield return Walk(P, V(68, 23));
            yield return Think();
            yield return Press(P, Up);
            yield return Until(() => devil.isDefeated, 4f, "seal devil defeated");
            yield return Walk(P, V(70, 14));
        }

        IEnumerator SealRanger()
        {
            ShootingTarget target = O<ShootingTarget>("Target_Seal");
            yield return ShootFrom(G, Cl("EventSquare_Seal"), Left, null, () => target.isHit, 120f, "seal target hit");
            yield return Walk(G, V(104, 18));
        }

        IEnumerator SealWizardRogue()
        {
            MagicButton button = O<MagicButton>("Button_Seal");
            Lock sealLock = O<Lock>("Lock_Seal");
            Th rogueWait = Spawn(RogueWaitsForSealKey(sealLock), "Rogue seal lock");
            yield return Walk(W, Cl("Button_Seal"));
            yield return Until(() => button.isActive, 3f, "seal button pressed");
            yield return Walk(W, V(85, 10));
            yield return FairyOut(W);
            yield return FairyUntil(W, Left, () => W.Fairy.carrying.Count > 0 || W.carrier.HasKey("Seal"), 120f, "fairy holds the Seal key", () => Cl("Key_Seal"));
            yield return FairyBack(W);
            yield return Until(() => W.carrier.HasKey("Seal"), 5f, "Wizard holds the Seal key");
            yield return Walk(W, V(78, 11));                  // walk into Valefar (waiting there) to hand it over
            yield return Until(() => R.carrier.HasKey("Seal"), 10f, "Valefar received the Seal key");
            yield return WaitAll(rogueWait);
            yield return Walk(W, V(76, 12));
        }

        IEnumerator RogueWaitsForSealKey(Lock sealLock)
        {
            yield return Walk(R, V(78, 11));
            yield return Until(() => R.carrier.HasKey("Seal"), 300f, "Rogue holds the Seal key");
            yield return Think();
            yield return Walk(R, V(78, 9));
            yield return Press(R, Down);                        // into the lock
            yield return Until(() => !sealLock.isLocked, 3f, "Rogue opened the seal lock");
        }

        IEnumerator RoomABonus()
        {
            Monster bat = O<Monster>("Bat_Bonus");
            EnemyMover batMove = O<EnemyMover>("Bat_Bonus");
            Chest chest = O<Chest>("Chest_Bonus");
            yield return Walk(G, V(91, 10));                  // go round the platform's west side, away from the bat's loop
            Th ranger = Spawn(ShootFrom(G, Cl("EventSquare_Bonus"), Right,
                () => batMove.patrolIndex == 1 && batMove.cell.y == 4 && batMove.cell.x >= 95 && batMove.cell.x <= 96,
                () => bat.isDefeated, 240f, "bonus bat shot"), "Ranger bat");
            Th rogue = Spawn(Walk(R, V(97, 11)), "Rogue wait");
            yield return WaitAll(ranger);
            yield return Walk(W, V(104, 10));
            yield return FairyOut(W);
            yield return FairyUntil(W, Left, () => W.Fairy.carrying.Count > 0 || W.carrier.HasKey("Bonus"), 120f, "fairy holds the Bonus key", () => Cl("Key_Bonus"));
            yield return FairyBack(W);
            yield return Until(() => W.carrier.HasKey("Bonus"), 5f, "Wizard holds the Bonus key");
            yield return WaitAll(rogue);
            yield return Walk(W, R.Cell);
            yield return Until(() => R.carrier.HasKey("Bonus"), 3f, "Rogue got the Bonus key");
            yield return Think();
            yield return Walk(R, Cl("Chest_Bonus"));
            yield return Until(() => chest.isOpen, 3f, "bonus chest is open");
        }

        IEnumerator LeaveA()
        {
            yield return Think();
            Th[] others = { Spawn(Walk(R, V(116, 15)), "R"), Spawn(Walk(W, V(116, 17)), "W"), Spawn(Walk(G, V(115, 16)), "G") };
            yield return Walk(P, V(116, 16));
            yield return WaitAll(others);
            // Paladin leads: stepping on the trapdoor brings the whole party along
            yield return Walk(P, Cl("Entrance_B_in"));
            yield return Until(() => RoomManager.Instance.currentRoom.name.Contains("B"), 5f, "party arrived in Room B");
            yield return Sleep(0.8f);
        }

        // ================================================================ Room B
        IEnumerator RoomB1()
        {
            Monster devil = O<Monster>("Devil_B1");
            Lock lockB = O<Lock>("Lock_B");
            Th rogueKey = Spawn(Walk(R, Cl("Key_B")), "Rogue key");
            Th paladin = Spawn(PaladinDevilB(devil), "Paladin devil");
            yield return WaitAll(rogueKey, paladin);
            yield return Until(() => R.carrier.HasKey("B"), 3f, "Rogue holds Key B");
            yield return Walk(R, V(137, 16));
            yield return Think();
            yield return Press(R, Right);
            yield return Until(() => !lockB.isLocked, 3f, "Lock B is open");
        }

        IEnumerator PaladinDevilB(Monster devil)
        {
            yield return Walk(P, V(132, 16));
            yield return Think();
            yield return Press(P, Right);
            yield return Until(() => devil.isDefeated, 4f, "devil 1 defeated");
        }

        IEnumerator RoomB2()
        {
            Monster bat = O<Monster>("Bat_B1");
            PuzzleCounter torches = O<PuzzleCounter>("TorchCounter");
            Torch bonusTorch = O<Torch>("Torch_B_Bonus");
            Door bonusGate = O<Door>("Gate_B_Bonus");
            Door torchGate = O<Door>("Gate_B_Torch");
            Chest chest = O<Chest>("Chest_BonusB");
            Th others = Spawn(WaitInLaneHall(), "others to lane hall");
            yield return ShootFrom(G, Cl("EventSquare_B_Bat"), Right, null, () => bat.isDefeated, 90f, "bat 1 shot across the pit");
            yield return WaitAll(others);
            yield return Walk(W, V(153, 16));
            yield return FairyOut(W);
            yield return FairyUntil(W, Right, () => torches.isComplete && bonusTorch.isLit, 400f, "three wing torches (and the extra torch) are lit", () => NextWingTorch());
            yield return Until(() => torchGate.isOpen && bonusGate.isOpen, 5f, "torch gate and the nook gate are open");
            yield return FairyUntil(W, Left, () => W.Fairy.carrying.Count > 0 || W.carrier.HasKey("BonusB"), 240f, "fairy holds the BonusB key", () => Cl("Key_BonusB"));
            yield return FairyBack(W);
            yield return Until(() => W.carrier.HasKey("BonusB"), 5f, "Wizard holds the BonusB key");
            yield return Walk(R, W.Cell);                   // Valefar walks into Fungle: the key changes hands
            yield return Until(() => R.carrier.HasKey("BonusB"), 3f, "Rogue got the BonusB key");
            yield return Think();
            yield return Walk(R, Cl("Chest_BonusB"));
            yield return Until(() => chest.isOpen, 3f, "Room B bonus chest is open");
        }

        // The next required wing torch that is still dark, else the extra one (nook gate).
        Vector3Int? NextWingTorch()
        {
            foreach (string n in new[] { "Torch_B_Wing1", "Torch_B_Wing2", "Torch_B_Wing3", "Torch_B_Bonus" })
                if (!O<Torch>(n).isLit) return Cl(n);
            return null;
        }

        IEnumerator WaitInLaneHall()
        {
            Th a = Spawn(Walk(P, V(145, 15)), "P"), b = Spawn(Walk(R, V(143, 17)), "R");
            yield return WaitAll(a, b);
        }

        IEnumerator RoomB3()
        {
            Boulder boulder = O<Boulder>("Boulder_B");
            PressurePlate plate = O<PressurePlate>("Plate_B");
            Door gateW = O<Door>("Gate_B_W");
            Monster devil2 = O<Monster>("Devil_B2");
            Th others = Spawn(OthersToBoulderHall(), "others to boulder hall");
            Vector3Int bc = boulder.Cell;
            yield return Walk(P, V(bc.x - 1, bc.y));
            yield return Think();
            for (int i = 0; i < 12 && !plate.isPressed; i++) yield return Press(P, Right);
            yield return Until(() => plate.isPressed && gateW.isOpen, 5f, "boulder holds the plate, gate W is open");
            yield return Walk(P, V(Cl("Gate_B_W").x, Cl("Gate_B_W").y));
            yield return Think();
            yield return Press(P, Right);
            yield return Until(() => devil2.isDefeated, 4f, "devil 2 defeated");
            yield return WaitAll(others);
        }

        IEnumerator OthersToBoulderHall()
        {
            Th a = Spawn(Walk(R, V(163, 7)), "R"), b = Spawn(Walk(G, V(163, 3)), "G"), c = Spawn(Walk(W, V(162, 8)), "W");
            yield return WaitAll(a, b, c);
        }

        IEnumerator RoomB4()
        {
            MagicButton button = O<MagicButton>("Button_B_Timed");
            Door gateT = O<Door>("Gate_B_T");
            ShootingTarget target = O<ShootingTarget>("Target_B");
            Door pitGate = O<Door>("Gate_B_Pit");
            Vector3Int square = Cl("EventSquare_B_Target");
            Th paladin = Spawn(Walk(P, V(180, 8)), "P");
            Th rogue = Spawn(Walk(R, V(182, 8)), "R");
            Th ranger = Spawn(RangerTimed(square, gateT, target), "Ranger timed shot");
            Vector3Int buttonCell = Cl("Button_B_Timed");
            yield return Walk(W, V(buttonCell.x - 1, buttonCell.y));
            yield return Think();
            for (int tries = 0; tries < 4 && !target.isHit; tries++)
            {
                yield return Press(W, Right);                    // step on the button: Gate T opens for 10 s
                yield return Until(() => target.isHit || !button.isActive, 20f, "button window over or target hit");
                if (target.isHit) break;
                yield return Press(W, Left);                     // step off, pause, try again
                yield return Think();
            }
            yield return Until(() => target.isHit && pitGate.isOpen, 5f, "target hit, pit gate open");
            yield return WaitAll(ranger, paladin, rogue);
            Th[] up = { Spawn(Walk(P, V(188, 15)), "P"), Spawn(Walk(R, V(189, 15)), "R"), Spawn(Walk(G, V(188, 16)), "G"), Spawn(Walk(W, V(190, 15)), "W") };
            yield return WaitAll(up);
        }

        IEnumerator RangerTimed(Vector3Int square, Door gateT, ShootingTarget target)
        {
            yield return Walk(G, V(square.x - 1, square.y));
            while (!target.isHit)
            {
                yield return Until(() => gateT.isOpen || target.isHit, 120f, "Gate T opens");
                if (target.isHit) break;
                yield return Sleep(Rand(0.3f, 0.7f));            // reaction time
                yield return Press(G, Right);                   // onto the swirl: the arrow flies through the open gate
                float wait = Time.time + 1.5f;
                while (!target.isHit && Time.time < wait) yield return null;
                if (!target.isHit)
                {
                    yield return Press(G, Left);
                    yield return Until(() => !gateT.isOpen || target.isHit, 15f, "Gate T closes again");
                }
            }
        }

        IEnumerator RoomB5()
        {
            Monster bat = O<Monster>("Bat_B2");
            Lock lockStairs = O<Lock>("Lock_B_Stairs");
            Th ranger = Spawn(ShootFrom(G, Cl("EventSquare_B_Bat2"), Right, null, () => bat.isDefeated, 90f, "bat 2 shot"), "Ranger");
            Th rogue = Spawn(Walk(R, V(236, 16)), "Rogue to lock");
            yield return WaitAll(ranger);
            yield return Walk(W, V(204, 19));
            yield return FairyOut(W);
            yield return FairyUntil(W, Left, () => W.Fairy.carrying.Count > 0 || W.carrier.HasKey("Stairs"), 120f, "fairy holds the Stairs key", () => Cl("Key_Stairs"));
            yield return FairyBack(W);
            yield return Until(() => W.carrier.HasKey("Stairs"), 5f, "Wizard holds the Stairs key");
            yield return WaitAll(rogue);
            yield return Walk(W, R.Cell);
            yield return Until(() => R.carrier.HasKey("Stairs"), 3f, "Rogue got the Stairs key");
            yield return Think();
            yield return Walk(R, V(237, 16));
            yield return Press(R, Right);
            yield return Until(() => !lockStairs.isLocked, 3f, "the exit lock is open");
            yield return Think();
            Th[] others = { Spawn(Walk(P, V(237, 15)), "P"), Spawn(Walk(G, V(237, 17)), "G"), Spawn(Walk(W, V(236, 17)), "W") };
            yield return WaitAll(others);
            yield return Walk(R, Cl("Entrance_C_in"));
            yield return Until(() => RoomManager.Instance.currentRoom.name.Contains("C"), 5f, "party arrived in Room C");
            yield return Sleep(0.8f);
        }

        // ================================================================ Room C
        IEnumerator RoomC1()
        {
            PressurePlate plate1 = O<PressurePlate>("Plate_C1"), plate2 = O<PressurePlate>("Plate_C2");
            Door gate1 = O<Door>("Gate_C1");
            Boulder b1 = O<Boulder>("Boulder_C1"), b2 = O<Boulder>("Boulder_C2");
            Th others = Spawn(OthersWaitC1(), "others wait");
            Vector3Int c1 = b1.Cell;
            yield return Walk(P, V(c1.x - 1, c1.y));
            yield return Think();
            for (int i = 0; i < 12 && !plate1.isPressed; i++) yield return Press(P, Right);
            Vector3Int c2 = b2.Cell;
            yield return Walk(P, V(c2.x - 1, c2.y));
            yield return Think();
            for (int i = 0; i < 12 && !plate2.isPressed; i++) yield return Press(P, Right);
            yield return Until(() => gate1.isOpen, 5f, "both plates held: Gate C1 is open");
            yield return WaitAll(others);
        }

        IEnumerator OthersWaitC1()
        {
            Th[] w = { Spawn(Walk(R, V(246, 15)), "R"), Spawn(Walk(G, V(246, 17)), "G"), Spawn(Walk(W, V(247, 16)), "W") };
            yield return WaitAll(w);
        }

        IEnumerator RoomC2()
        {
            EnemyMover bat1 = O<EnemyMover>("Bat_C1"), bat2 = O<EnemyMover>("Bat_C2");
            Monster m1 = O<Monster>("Bat_C1"), m2 = O<Monster>("Bat_C2");
            PuzzleCounter torches = O<PuzzleCounter>("TorchCounter_C");
            Torch t1 = O<Torch>("Torch_C1"), t2 = O<Torch>("Torch_C2");
            Door gate2 = O<Door>("Gate_C2");
            Vector3Int s1 = Cl("EventSquare_C_Bat1"), s2 = Cl("EventSquare_C_Bat2");
            // everyone else waits west of the first bat's column while the Ranger works
            Th others = Spawn(OthersWaitBat1(s1), "others behind the ranger");
            yield return ShootFrom(G, s1, Right, () => BatReady(bat1, 16), () => m1.isDefeated, 180f, "bat C1 shot");
            yield return WaitAll(others);
            Th follow = Spawn(FollowTo(s2), "others follow");
            yield return ShootFrom(G, s2, Right, () => BatReady(bat2, 16), () => m2.isDefeated, 180f, "bat C2 shot");
            yield return WaitAll(follow);
            // fairy trip 1 near the first torch and the key
            yield return Walk(W, V(s2.x - 3, 16));
            yield return FairyOut(W);
            yield return FairyUntil(W, Right, () => t1.isLit, 150f, "torch C1 lit", () => Cl("Torch_C1"));
            yield return FairyUntil(W, Left, () => W.Fairy.carrying.Count > 0 || W.carrier.HasKey("C"), 150f, "fairy holds Key C", () => Cl("Key_C"));
            yield return FairyBack(W);
            // fairy trip 2 near the second torch
            Vector3Int c2 = Cl("Torch_C2");
            yield return Walk(W, V(c2.x, 16));
            yield return FairyOut(W);
            yield return FairyUntil(W, Right, () => t2.isLit, 150f, "torch C2 lit", () => Cl("Torch_C2"));
            yield return FairyBack(W);
            yield return Until(() => torches.isComplete && gate2.isOpen, 5f, "both torches lit: Gate C2 is open");
            yield return Walk(R, W.Cell);
            yield return Until(() => R.carrier.HasKey("C"), 3f, "Rogue got Key C");
        }

        // The bat is about to cross the walkway row (heading towards it), so an arrow fired now meets it there.
        bool BatReady(EnemyMover bat, int row)
        {
            int y = bat.cell.y;
            bool up = bat.patrolPoints != null && bat.patrolPoints.Length > 1 && bat.patrolIndex == 1;
            return up ? (y >= row - 3 && y <= row - 2) : (y <= row + 3 && y >= row + 2);
        }

        IEnumerator OthersWaitBat1(Vector3Int s1)
        {
            Th[] w = { Spawn(Walk(P, V(s1.x - 3, 16)), "P"), Spawn(Walk(R, V(s1.x - 4, 15)), "R"), Spawn(Walk(W, V(s1.x - 4, 17)), "W") };
            yield return WaitAll(w);
        }

        IEnumerator FollowTo(Vector3Int s2)
        {
            Th[] w = { Spawn(Walk(P, V(s2.x - 4, 15)), "P"), Spawn(Walk(R, V(s2.x - 5, 16)), "R"), Spawn(Walk(W, V(s2.x - 4, 17)), "W") };
            yield return WaitAll(w);
        }

        IEnumerator RoomC3()
        {
            MagicButton button = O<MagicButton>("Button_C");
            Door gate3 = O<Door>("Gate_C3");
            Lock lockC = O<Lock>("Lock_C");
            Monster devil = O<Monster>("Devil_C1");
            Vector3Int bc = Cl("Button_C"), gc = Cl("Gate_C3"), lc = Cl("Lock_C");
            // get to the relay hall: Gate C2 is open. Rogue + Wizard by the button, the others by the gate.
            Th[] pos = {
                Spawn(Walk(R, V(bc.x - 1, bc.y)), "R"), Spawn(Walk(W, V(bc.x - 1, bc.y)), "W"),
                Spawn(Walk(P, V(gc.x - 1, gc.y)), "P"), Spawn(Walk(G, V(gc.x - 1, gc.y + 1)), "G") };
            yield return WaitAll(pos);
            yield return Think();
            Th rogue = Spawn(RogueRelay(gate3, lockC, gc, lc), "Rogue relay");
            Th paladin = Spawn(PaladinRelay(gate3, lockC, devil, lc), "Paladin relay");
            Th ranger = Spawn(FollowRelay(G, gate3, lc), "Ranger relay");
            yield return Press(W, Right);                         // Fungle steps on the button
            yield return Until(() => button.isActive && gate3.isOpen, 3f, "button pressed, Gate C3 open");
            yield return Walk(W, V(gc.x + 1, gc.y));              // Fungle runs through too
            yield return WaitAll(rogue, paladin, ranger);
            yield return Walk(W, V(lc.x, lc.y));
        }

        IEnumerator RogueRelay(Door gate3, Lock lockC, Vector3Int gc, Vector3Int lc)
        {
            yield return Until(() => gate3.isOpen, 30f, "Gate C3 opens (Rogue)");
            yield return Sleep(Rand(0.3f, 0.6f));
            yield return Walk(R, V(lc.x - 1, lc.y));
            yield return Press(R, Right);
            yield return Until(() => !lockC.isLocked, 3f, "Lock C is open");
        }

        IEnumerator PaladinRelay(Door gate3, Lock lockC, Monster devil, Vector3Int lc)
        {
            yield return Until(() => gate3.isOpen, 30f, "Gate C3 opens (Paladin)");
            yield return Sleep(Rand(0.3f, 0.6f));
            yield return Walk(P, V(lc.x + 1, lc.y));              // waits for the lock if needed
            yield return Think();
            yield return Press(P, Right);                         // into devil 1
            yield return Until(() => devil.isDefeated, 4f, "devil C1 defeated");
        }

        IEnumerator FollowRelay(Actor a, Door gate3, Vector3Int lc)
        {
            yield return Until(() => gate3.isOpen, 30f, "Gate C3 opens (Ranger)");
            yield return Sleep(Rand(0.3f, 0.6f));
            yield return Walk(a, V(lc.x + 1, lc.y));
        }

        IEnumerator RoomC4()
        {
            HiddenWall hidden = O<HiddenWall>("HiddenWall_C");
            ShootingTarget target = O<ShootingTarget>("Target_C");
            Door gate4 = O<Door>("Gate_C4");
            Monster devil2 = O<Monster>("Devil_C2");
            Vector3Int hc = Cl("HiddenWall_C"), ts = Cl("EventSquare_C_Target");
            Th wizard = Spawn(WizardRevealC(hidden, hc), "Wizard hidden wall");
            Th ranger = Spawn(ShootFrom(G, ts, Up, null, () => target.isHit, 150f, "target C hit"), "Ranger target");
            yield return Walk(P, V(Cl("Gate_C4").x - 1, 16));
            yield return Until(() => gate4.isOpen, 200f, "Gate C4 is open");
            yield return WaitAll(wizard, ranger);
            yield return Walk(P, V(Cl("Gate_C4").x + 2, 16));
            yield return Think();
            yield return Press(P, Right);                         // into devil 2
            yield return Until(() => devil2.isDefeated, 4f, "devil C2 defeated");
            yield return Think();
            Th[] others = { Spawn(Walk(R, V(Cl("Stairs_C_Final").x - 2, 16)), "R"), Spawn(Walk(G, V(Cl("Stairs_C_Final").x - 3, 16)), "G"), Spawn(Walk(W, V(Cl("Stairs_C_Final").x - 4, 16)), "W") };
            yield return Walk(P, V(Cl("Stairs_C_Final").x - 1, 16));
            yield return WaitAll(others);
            yield return Think();
            yield return Press(P, Right);                         // onto the stairs
        }

        IEnumerator WizardRevealC(HiddenWall hidden, Vector3Int hc)
        {
            yield return Walk(W, V(hc.x, hc.y - 1));
            yield return Think();
            yield return Press(W, Up);
            yield return Until(() => hidden.isRevealed, 3f, "Wizard revealed the odd wall in the final hall");
            yield return Walk(W, V(hc.x - 2, hc.y - 2));
        }
    }
}
