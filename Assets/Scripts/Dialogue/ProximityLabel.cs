using System.Collections.Generic;
using GameAudio;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A sign / label that is only visible while a player's light reaches it. Put it on the label's
/// text box. It toggles Renderers (not the GameObject) so this script keeps running while hidden,
/// and never touches text colour.
/// </summary>
public class ProximityLabel : MonoBehaviour
{
    [Tooltip("Things to show/hide. Left empty = every Renderer on this object and its children.")]
    public GameObject[] showHide;

    [Tooltip("Optional sound played when the label appears (routed through RoutedSound's outputs).")]
    public RoutedSound announce;

    [Tooltip("On: the sound plays only the first time the label appears.")]
    public bool announceOnlyOnce = false;

    [Tooltip("Minimum seconds between two announcements.")]
    [Min(0f)] public float announceCooldown = 5f;

    [Tooltip("Off (default): every player hears the announcement.\n" +
             "On: only the output of the player whose light revealed it hears it.")]
    public bool onlyRevealingPlayerHears = false;

    [Tooltip("Scales the reach: 1 = exactly the light's radius.")]
    [Min(0f)] public float radiusMultiplier = 1f;

    [Tooltip("Extra lights that can reveal this label, e.g. lit torches.")]
    public GameLight[] extraLights;

    [Tooltip("Is the label showing right now?")]
    public bool isVisible;

    [Tooltip("True once the announce sound has played (used by Announce Only Once).")]
    public bool hasAnnounced;

    public UnityEvent onShown;
    public UnityEvent onHidden;

    private readonly List<GameLight> playerLights = new List<GameLight>();
    private GameLight[] playerLightArray;
    private readonly List<Renderer> renderers = new List<Renderer>();
    private float lastAnnounceTime = -9999f;

    private static readonly string[] playerTags = { "Paladin", "Rogue", "Wizard", "Ranger", "Fairy" };

    private void Start()
    {
        // Collect the renderers to toggle.
        if (showHide != null && showHide.Length > 0)
        {
            for (int i = 0; i < showHide.Length; i++)
            {
                if (showHide[i] == null) continue;
                renderers.AddRange(showHide[i].GetComponentsInChildren<Renderer>(true));
            }
        }
        else
        {
            renderers.AddRange(GetComponentsInChildren<Renderer>(true));
        }

        // Cache the players' lights once; looking them up every frame would be wasteful.
        GameLight[] all = FindObjectsByType<GameLight>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            if (IsPlayer(all[i].gameObject)) playerLights.Add(all[i]);
        }

        playerLightArray = playerLights.ToArray(); // array made once, so Update allocates nothing
        SetRenderers(false);
        isVisible = false;
    }

    private void Update()
    {
        GameLight reveal = FindRevealingLight();
        bool shouldShow = reveal != null;

        if (shouldShow == isVisible) return;
        isVisible = shouldShow;
        SetRenderers(isVisible);

        if (isVisible)
        {
            Announce(reveal);
            onShown.Invoke();
        }
        else
        {
            onHidden.Invoke();
        }
    }

    // Returns a light that is on and close enough, or null. Prefers the closest one.
    private GameLight FindRevealingLight()
    {
        GameLight best = null;
        float bestDistance = float.MaxValue;
        CheckLights(playerLightArray, ref best, ref bestDistance);
        CheckLights(extraLights, ref best, ref bestDistance);
        return best;
    }

    private void CheckLights(GameLight[] lights, ref GameLight best, ref float bestDistance)
    {
        if (lights == null) return;
        for (int i = 0; i < lights.Length; i++)
        {
            GameLight l = lights[i];
            if (l == null || !l.isActiveAndEnabled || !l.lightOn) continue;

            float reach = l.radius * l.squareSize * radiusMultiplier;
            float d = Vector2.Distance(l.transform.position, transform.position);
            if (d <= reach && d < bestDistance)
            {
                best = l;
                bestDistance = d;
            }
        }
    }

    private void Announce(GameLight reveal)
    {
        if (announce == null) return;
        if (announceOnlyOnce && hasAnnounced) return;
        if (Time.time - lastAnnounceTime < announceCooldown) return;

        hasAnnounced = true;
        lastAnnounceTime = Time.time;

        // Every player hears it: Play() uses all the outputs enabled on the RoutedSound.
        // (Optional: tick onlyRevealingPlayerHears to send it only to that player's output.)
        PlayerAudioOutput output = reveal.GetComponentInParent<PlayerAudioOutput>();
        if (onlyRevealingPlayerHears && output != null) announce.PlayOnly((OutputRoute)output.outputIndex);
        else announce.Play();
    }

    private void SetRenderers(bool on)
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] != null) renderers[i].enabled = on;
        }
    }

    private static bool IsPlayer(GameObject go)
    {
        // The light may sit on a child of the player, so check up the hierarchy too.
        Transform t = go.transform;
        while (t != null)
        {
            for (int i = 0; i < playerTags.Length; i++)
            {
                if (t.CompareTag(playerTags[i])) return true;
            }
            t = t.parent;
        }
        return false;
    }
}
