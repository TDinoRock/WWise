using System.Reflection;
using System.Text;
using UnityEditor;

/// <summary>
/// The Editor throttles itself to a few frames per second while it is not the focused window, which breaks timed puzzles
/// in the playtest and the recording. This switches the Editor's Interaction Mode to "No Throttling" for the length of a
/// run and puts the user's own setting back afterwards.
/// </summary>
public static class TutorialEditorSpeed
{
    const string SavedKey = "TutorialEditorSpeed.SavedMode";

    static System.Type Provider { get { return typeof(Editor).Assembly.GetType("UnityEditor.PreferencesProvider"); } }

    public static string Probe()
    {
        StringBuilder sb = new StringBuilder();
        foreach (System.Type type in typeof(Editor).Assembly.GetTypes())
            foreach (MemberInfo m in type.GetMembers(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                string n = m.Name.ToLower();
                if (n.Contains("interactionmode") || n.Contains("throttle")) sb.AppendLine(type.FullName + "." + m.Name + " (" + m.MemberType + ")");
            }
        return sb.ToString();
    }

    // Returns what it did, for the log.
    public static string NoThrottle(bool on)
    {
        System.Type t = Provider;
        System.Type modeType = t.GetNestedType("InteractionMode", BindingFlags.NonPublic | BindingFlags.Public);
        PropertyInfo prop = t.GetProperty("interactionMode", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (prop == null || modeType == null) return "interaction mode API not found";
        if (on)
        {
            object current = prop.GetValue(null);
            SessionState.SetString(SavedKey, current.ToString());
            prop.SetValue(null, System.Enum.Parse(modeType, "NoThrottling"));
            return "Interaction Mode: " + current + " -> NoThrottling";
        }
        string saved = SessionState.GetString(SavedKey, "");
        if (saved == "") return "nothing to restore";
        prop.SetValue(null, System.Enum.Parse(modeType, saved));
        SessionState.EraseString(SavedKey);
        return "Interaction Mode restored to " + saved;
    }
}
