using System.Collections.Generic;
using GameAudio;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor tool: puts the new Panda art on every object in the open scene, sets up the characters
/// (walk flip, keys, Paladin speech bubble), the HUD portraits and the light-revealed labels,
/// and saves one prefab per puzzle object into Assets/Prefabs/Tutorial.
///
/// Menu: Pandemonium > Art > ... . Safe to run again: it only sets art and adds missing components.
/// </summary>
public static class PandaArtSwap
{
    const string Icons = "Assets/Art/Icons/Panda/";
    const string Tiles = "Assets/Art/Tiles/Sliced/";
    const string Chars = "Assets/Art/Characters/";
    public const string PrefabFolder = "Assets/Prefabs/Tutorial";
    const int ColourMixedLayer = 17;

    static Sprite Icon(string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(Icons + n + ".png"); }
    static Sprite Tile(string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(Tiles + n + ".png"); }
    static Sprite Char(string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(Chars + n + ".PNG"); }

    // Character tag -> file names of its art and the name shown on the HUD.
    static readonly Dictionary<string, string[]> CharacterArt = new Dictionary<string, string[]>
    {
        // tag:      walk 1,          walk 2,          portrait,         HUD name
        { "Paladin", new[] { "SvetkaFront1", "SvetkaFront2", "SvetkaNeutral",  "Svetlana" } },
        { "Rogue",   new[] { "ValeFront1",   "ValeFront2",   "ValefarNeutral", "Valefar" } },
        { "Wizard",  new[] { "FungleFront1", "FungleFront2", "FungleNeutral",  "Fungle" } },
        { "Ranger",  new[] { "DarcyFront1",  "DarcyFront2",  "DarcyNeutral",   "Darcy" } },
    };

    [MenuItem("Pandemonium/Art/Swap Art In Open Scene")]
    public static void SwapOpenScene()
    {
        SwapObjects();
        SetUpCharacters();
        SetUpHud();
        SetUpLabels();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("PandaArtSwap: art swapped in " + EditorSceneManager.GetActiveScene().name);
    }

    // ---------- Objects ----------
    static void SwapObjects()
    {
        foreach (Monster m in Find<Monster>())
        {
            bool imp = m.name.Contains("Imp");
            SetSprite(m, m.isFlying ? Icon("Bat_Flying") : Icon(imp ? "Devil_B" : "Devil_A"));
            m.defeatedSprite = m.isFlying ? Icon("Bat_Dead") : Icon("Devil_Dead");
        }
        foreach (Boulder b in Find<Boulder>()) SetSprite(b, Icon("Boulder"));
        foreach (Lock l in Find<Lock>()) SetSprite(l, Icon("Door"));
        foreach (Chest c in Find<Chest>()) { SetSprite(c, Icon("Chest_Closed")); c.openSprite = Icon("Chest_Open"); }
        foreach (Door d in Find<Door>()) { SetSprite(d, Tile("Gate")); d.closedSprite = Tile("Gate"); }
        foreach (MagicButton b in Find<MagicButton>())
        {
            SetSprite(b, Icon("Button_Red"));
            b.activeSprite = Icon("Button_Green");
            b.activeColor = Color.white; // the green sprite shows it; no extra tint
        }
        foreach (ShootingTarget t in Find<ShootingTarget>())
        {
            SetSprite(t, Icon("Target_Red"));
            t.hitSprite = Icon("Target_Green");
            t.hitColor = Color.white;
        }
        foreach (Torch t in Find<Torch>())
        {
            t.unlitSprite = Icon("Torch_Unlit");
            t.litSprite = Icon("Torch_Lit");
            SetSprite(t, t.isLit ? t.litSprite : t.unlitSprite);
        }
        foreach (HiddenWall w in Find<HiddenWall>()) SetSprite(w, Tile("HiddenWall"));
        foreach (Pickup p in Find<Pickup>()) SetSprite(p, Icon("Key"));
        foreach (EventSquare e in Find<EventSquare>())
        {
            SetSprite(e, Icon("Swirls"));
            if (e.outline != null) { Undo.RecordObject(e.outline, "Art"); e.outline.sprite = Icon("Badge_Yellow"); }
        }
        foreach (PressurePlate p in Find<PressurePlate>())
        {
            p.releasedSprite = Icon("Badge_Grey");
            p.pressedSprite = Icon("Badge_Green");
            SetSprite(p, p.releasedSprite);
        }
        foreach (RoomEntrance e in Find<RoomEntrance>())
            SetSprite(e, Icon(string.IsNullOrEmpty(e.loadSceneName) ? "Trapdoor" : "Stairs"));

        // Signs have no script: find them by their old placeholder sprite.
        foreach (SpriteRenderer sr in Find<SpriteRenderer>())
            if (sr.sprite != null && sr.sprite.name == "Sign_0") { Undo.RecordObject(sr, "Art"); sr.sprite = Icon("Sign"); }

        // Fairy flaps its wings.
        foreach (Fairy f in Find<Fairy>())
        {
            SpriteFlipper flip = f.GetComponent<SpriteFlipper>();
            if (flip == null) flip = Undo.AddComponent<SpriteFlipper>(f.gameObject);
            flip.sprites = new[] { Icon("Fairy_WingsUp"), Icon("Fairy_WingsOut") };
            flip.secondsPerSprite = 0.15f;
            flip.playOnStart = true;
            SetSprite(f, Icon("Fairy_WingsUp"));
        }
    }

    // ---------- Characters ----------
    static void SetUpCharacters()
    {
        int output = 0;
        foreach (PlayerMover p in Find<PlayerMover>())
        {
            string[] art;
            if (!CharacterArt.TryGetValue(p.tag, out art)) continue; // the fairy is not a character

            Undo.RecordObject(p, "Art");
            p.rotateToFace = false; // the walk sprites face the camera; spinning them looks wrong
            SetSprite(p, Char(art[0]));

            WalkSpriteFlipper walk = p.GetComponent<WalkSpriteFlipper>();
            if (walk == null) walk = Undo.AddComponent<WalkSpriteFlipper>(p.gameObject);
            walk.frontWalk = new[] { Char(art[0]), Char(art[1]) };
            walk.frontStanding = null; // standing = first walk sprite (Neutral is a large portrait)

            if (p.GetComponent<KeyCarrier>() == null) Undo.AddComponent<KeyCarrier>(p.gameObject);
            PlayerAudioOutput audio = p.GetComponent<PlayerAudioOutput>();
            if (audio == null) audio = Undo.AddComponent<PlayerAudioOutput>(p.gameObject);
            audio.outputIndex = output++;

            if (p.CompareTag("Paladin")) SetUpPaladinSpeech(p.gameObject);
        }
    }

    // The user's TextToSpeech (portrait Sprite + Speech bubble with Text) becomes a SpeechBubble.
    static void SetUpPaladinSpeech(GameObject paladin)
    {
        Transform tts = paladin.transform.Find("TextToSpeech");
        if (tts == null) return;
        SpeechBubble bubble = paladin.GetComponent<SpeechBubble>();
        if (bubble == null) bubble = Undo.AddComponent<SpeechBubble>(paladin);
        bubble.bubble = tts.gameObject; // portrait + bubble show only while talking
        Transform speech = tts.Find("Speech");
        if (speech != null)
        {
            bubble.text = speech.GetComponentInChildren<TMP_Text>(true);
            if (bubble.text != null) bubble.text.gameObject.layer = ColourMixedLayer;
        }
        Transform portrait = tts.Find("Sprite");
        if (portrait != null)
        {
            SpriteFlipper flip = portrait.GetComponent<SpriteFlipper>();
            if (flip != null)
            {
                flip.playOnStart = false; // the speech bubble starts it while talking
                flip.stoppedSprite = Char("SvetkaNeutral");
                bubble.talkFlipper = flip;
            }
        }
    }

    // ---------- HUD ----------
    static void SetUpHud()
    {
        foreach (PlayerPanel panel in Find<PlayerPanel>())
        {
            string[] art;
            if (panel.character == null || !CharacterArt.TryGetValue(panel.character.tag, out art)) continue;
            Undo.RecordObject(panel, "Art");
            panel.displayName = art[3];
            if (panel.nameText != null) { Undo.RecordObject(panel.nameText, "Art"); panel.nameText.text = art[3]; }
            if (panel.icon != null)
            {
                Undo.RecordObject(panel.icon, "Art");
                panel.icon.sprite = Char(art[2]);
                panel.icon.preserveAspect = true;
                panel.icon.color = Color.white;
            }
        }
    }

    // ---------- Labels: shown only inside a player's light ----------
    static void SetUpLabels()
    {
        foreach (TextMeshPro t in Find<TextMeshPro>())
        {
            if (t.name != "Label") continue;
            if (t.GetComponentInParent<PlayerMover>() != null) continue; // player name tags stay visible
            t.gameObject.layer = ColourMixedLayer;
            if (t.GetComponent<ProximityLabel>() == null) Undo.AddComponent<ProximityLabel>(t.gameObject);
        }
    }

    // ---------- Prefabs ----------
    [MenuItem("Pandemonium/Art/Make Tutorial Prefabs From Open Scene")]
    public static void MakePrefabs()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Tutorial");

        Monster devil = null, bat = null;
        foreach (Monster m in Find<Monster>()) { if (m.isFlying) bat = m; else devil = m; }

        Save(First<Boulder>(), "Boulder", null);
        Save(devil, "Devil", go => { var m = go.GetComponent<Monster>(); m.defeatedOnContactBy = new[] { "Paladin" }; m.arrowCanDefeat = false; });
        Save(bat, "Bat", go =>
        {
            var m = go.GetComponent<Monster>(); m.defeatedOnContactBy = new string[0]; m.arrowCanDefeat = true;
            // Stationary bat: a Patrol mover with no points stays put but still attacks the fairy when near.
            var mover = go.GetComponent<EnemyMover>() != null ? go.GetComponent<EnemyMover>() : go.AddComponent<EnemyMover>();
            mover.mode = EnemyMover.Mode.Patrol;
        });
        Save(devil, "Imp", go =>
        {
            var m = go.GetComponent<Monster>();
            m.defeatedOnContactBy = new[] { "Paladin" };
            m.arrowCanDefeat = false; // only the Paladin defeats the imp
            m.blocksMovement = false; // roaming enemies must not block, or they wall players in
            go.GetComponent<SpriteRenderer>().sprite = Icon("Devil_B");
            var mover = go.AddComponent<EnemyMover>();
            mover.mode = EnemyMover.Mode.Wander;
            mover.wanderRadius = 2;
        });
        Save(bat, "PatrolBat", go =>
        {
            var m = go.GetComponent<Monster>();
            m.defeatedOnContactBy = new string[0];
            m.arrowCanDefeat = true;
            m.blocksMovement = false;
            var mover = go.AddComponent<EnemyMover>();
            mover.mode = EnemyMover.Mode.Patrol;
        });
        Save(First<Lock>(), "Lock", go => { var l = go.GetComponent<Lock>(); l.needsKey = true; l.keyName = ""; l.isLocked = true; });
        Save(First<Chest>(), "Chest", go => { var c = go.GetComponent<Chest>(); c.needsKey = false; c.isOpen = false; });
        Save(First<Door>(), "Gate", go => { var d = go.GetComponent<Door>(); d.isOpen = false; go.GetComponent<SpriteRenderer>().enabled = true; });
        Save(First<MagicButton>(), "MagicButton", go => go.GetComponent<MagicButton>().isActive = false);
        Save(First<ShootingTarget>(), "Target", go => go.GetComponent<ShootingTarget>().isHit = false);
        Save(First<Torch>(), "Torch", go => { var t = go.GetComponent<Torch>(); t.isLit = false; go.GetComponent<SpriteRenderer>().sprite = t.unlitSprite; });
        Save(First<HiddenWall>(), "HiddenWall", go => { go.GetComponent<HiddenWall>().isRevealed = false; go.GetComponent<SpriteRenderer>().enabled = true; });
        Save(First<Pickup>(), "Key", go => { var p = go.GetComponent<Pickup>(); p.itemName = "Key"; p.pickableByPlayers = true; p.isHeld = false; });
        Save(First<EventSquare>(), "EventSquare", go => go.GetComponent<EventSquare>().isMarked = false);
        Save(First<RoomEntrance>(), "RoomEntrance", go => { var e = go.GetComponent<RoomEntrance>(); e.room = null; e.loadSceneName = ""; });
        Save(First<RoomEntrance>(), "Stairs", go => { var e = go.GetComponent<RoomEntrance>(); e.room = null; go.GetComponent<SpriteRenderer>().sprite = Icon("Stairs"); });

        // Sign: the first sprite that uses the Sign art.
        foreach (SpriteRenderer sr in Find<SpriteRenderer>())
            if (sr.sprite == Icon("Sign")) { Save(sr, "Sign", null); break; }

        // Pressure plate: an event square's look, with the plate script instead.
        Save(First<EventSquare>(), "PressurePlate", go =>
        {
            Object.DestroyImmediate(go.GetComponent<EventSquare>());
            Transform outline = go.transform.Find("Outline");
            if (outline != null) Object.DestroyImmediate(outline.gameObject);
            var plate = go.AddComponent<PressurePlate>();
            plate.blocksMovement = false;
            plate.releasedSprite = Icon("Badge_Grey");
            plate.pressedSprite = Icon("Badge_Green");
            go.GetComponent<SpriteRenderer>().sprite = plate.releasedSprite;
        });

        // Invisible helpers.
        SaveEmpty("TriggerSquare", go => { go.AddComponent<TriggerSquare>().blocksMovement = false; });
        SaveEmpty("PuzzleCounter", go => go.AddComponent<PuzzleCounter>());
        SaveEmpty("DialogueTrigger", go => go.AddComponent<DialogueTrigger>());

        AssetDatabase.SaveAssets();
        Debug.Log("PandaArtSwap: prefabs saved in " + PrefabFolder);
    }

    // Copies a scene object, removes its scene-only links (events, grid), adjusts it and saves it as a prefab.
    static void Save(Component source, string prefabName, System.Action<GameObject> adjust)
    {
        if (source == null) { Debug.LogWarning("PandaArtSwap: no scene object to make " + prefabName + " from"); return; }
        GameObject copy = Object.Instantiate(source.gameObject);
        copy.name = prefabName;
        copy.transform.position = Vector3.zero;
        ClearSceneLinks(copy);
        if (adjust != null) adjust(copy);
        SetUpPrefabSounds(copy);
        PrefabUtility.SaveAsPrefabAsset(copy, PrefabFolder + "/" + prefabName + ".prefab");
        Object.DestroyImmediate(copy);
    }

    static void SaveEmpty(string prefabName, System.Action<GameObject> adjust)
    {
        GameObject go = new GameObject(prefabName);
        adjust(go);
        PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/" + prefabName + ".prefab");
        Object.DestroyImmediate(go);
    }

    // Prefabs can't point at scene objects: clear every UnityEvent listener and every
    // reference to a scene object (the scripts find the grid and tilemaps by themselves).
    static void ClearSceneLinks(GameObject go)
    {
        foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            SerializedObject so = new SerializedObject(mb);
            SerializedProperty p = so.GetIterator();
            while (p.Next(true))
            {
                if (p.name == "m_Calls" && p.isArray) { p.ClearArray(); continue; }
                if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != null)
                {
                    Object target = p.objectReferenceValue;
                    bool inScene = (target is Component || target is GameObject) && !EditorUtility.IsPersistent(target);
                    bool insideCopy = inScene && IsInside(target, go);
                    if (inScene && !insideCopy) p.objectReferenceValue = null;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static bool IsInside(Object target, GameObject root)
    {
        Transform t = target is Component ? ((Component)target).transform : ((GameObject)target).transform;
        return t == root.transform || t.IsChildOf(root.transform);
    }

    // Every sound on a prefab is heard by all four players.
    static void SetUpPrefabSounds(GameObject go)
    {
        foreach (RoutedSound s in go.GetComponentsInChildren<RoutedSound>(true))
            foreach (RoutedSound.Send send in s.sends) send.enabled = true;
    }

    // ---------- Helpers ----------
    static T[] Find<T>() where T : Object { return Object.FindObjectsByType<T>(FindObjectsInactive.Include); }
    static T First<T>() where T : Object { T[] all = Find<T>(); return all.Length > 0 ? all[0] : null; }

    static void SetSprite(Component c, Sprite s)
    {
        SpriteRenderer sr = c.GetComponent<SpriteRenderer>();
        if (sr == null || s == null) return;
        Undo.RecordObject(sr, "Art");
        sr.sprite = s;
        sr.color = Color.white;
    }
}
