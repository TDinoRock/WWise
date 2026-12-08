using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Makes every TextMeshPro text bold with character spacing 10, in the open scene or in every prefab
/// under Assets/Prefabs. Other style flags are kept. Safe to run again.
/// </summary>
public static class TextStyleTool
{
    public const float Spacing = 10f;

    static readonly string[] SceneList =
    {
        "Assets/Scenes/Intro_MainMenu.unity",
        "Assets/Scenes/Tutorial_Level.unity",
        "Assets/Scenes/Pandemonium_Level.unity",
    };

    static bool Apply(TMP_Text text)
    {
        FontStyles style = text.fontStyle | FontStyles.Bold;
        if (style == text.fontStyle && Mathf.Approximately(text.characterSpacing, Spacing)) return false;
        text.fontStyle = style;
        text.characterSpacing = Spacing;
        return true;
    }

    [MenuItem("Pandemonium/Text/Make All Text Bold + Spaced")]
    public static void ApplyToOpenScene()
    {
        int changed = ChangeOpenScene(null);
        Debug.Log("TextStyleTool: " + changed + " texts changed in " + EditorSceneManager.GetActiveScene().name);
    }

    // Changes every text in the open scene (inactive ones too). Overflowing UI texts are added to "overflow" if given.
    static int ChangeOpenScene(List<string> overflow)
    {
        int changed = 0;
        foreach (TMP_Text text in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (!text.gameObject.scene.IsValid() || text.gameObject.scene != EditorSceneManager.GetActiveScene()) continue;
            if (EditorUtility.IsPersistent(text)) continue;
            Undo.RecordObject(text, "Bold + spaced text");
            if (Apply(text))
            {
                changed++;
                EditorUtility.SetDirty(text);
                if (PrefabUtility.IsPartOfPrefabInstance(text)) PrefabUtility.RecordPrefabInstancePropertyModifications(text);
            }
            if (overflow != null && text is TextMeshProUGUI && text.gameObject.activeInHierarchy) CheckOverflow(text, overflow);
        }
        if (changed > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return changed;
    }

    static void CheckOverflow(TMP_Text text, List<string> overflow)
    {
        text.ForceMeshUpdate();
        Rect rect = text.rectTransform.rect;
        bool tooWide = text.textWrappingMode == TextWrappingModes.NoWrap && text.preferredWidth > rect.width + 1f;
        if (text.isTextOverflowing || tooWide || text.preferredHeight > rect.height + 1f)
            overflow.Add(EditorSceneManager.GetActiveScene().name + "/" + Path(text.transform) + " \"" + Trim(text.text) + "\" (" + text.preferredWidth.ToString("0") + "x" + text.preferredHeight.ToString("0") + " in " + rect.width.ToString("0") + "x" + rect.height.ToString("0") + ")");
    }

    static string Trim(string s) { return s.Length > 30 ? s.Substring(0, 30) + "..." : s; }

    static string Path(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }

    [MenuItem("Pandemonium/Text/Make All Prefab Text Bold + Spaced")]
    public static void ApplyToPrefabs()
    {
        int changed = 0, prefabsSaved = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            int here = 0;
            foreach (TMP_Text text in contents.GetComponentsInChildren<TMP_Text>(true))
                if (Apply(text)) here++;
            if (here > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                prefabsSaved++;
            }
            PrefabUtility.UnloadPrefabContents(contents);
            changed += here;
        }
        Debug.Log("TextStyleTool: " + changed + " texts changed in " + prefabsSaved + " prefabs under Assets/Prefabs");
    }

    // Opens each game scene in turn, applies the style, saves it, and returns the report (counts + overflow list).
    public static string ApplyToAllScenes()
    {
        string original = EditorSceneManager.GetActiveScene().path;
        EditorSceneManager.SaveOpenScenes();
        System.Text.StringBuilder report = new System.Text.StringBuilder();
        List<string> overflow = new List<string>();
        foreach (string path in SceneList)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int changed = ChangeOpenScene(overflow);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            report.AppendLine(path + ": " + changed + " texts changed");
        }
        report.AppendLine("Overflowing UI texts: " + overflow.Count);
        foreach (string o in overflow) report.AppendLine("  " + o);
        if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
        return report.ToString();
    }
}
