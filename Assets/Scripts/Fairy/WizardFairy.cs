using UnityEngine;

/// <summary>
/// Goes on the Wizard. Shaking the controller (KeyboardPlayerInput's On Tilt -> Toggle) sends the
/// fairy out or calls it back. While the fairy is out the Wizard stands still and its four direction
/// buttons become fairy commands:
///   Up = Search, Right = Light torch, Down = Mark event squares, Left = Pick up small items (keys).
/// </summary>
[RequireComponent(typeof(PlayerMover))]
public class WizardFairy : MonoBehaviour
{
    [Tooltip("The fairy in the scene. It starts switched off.")]
    public Fairy fairy;
    [Tooltip("Seconds before the fairy can be summoned again after it is killed.")]
    [Min(0f)] public float cooldown = 30f;

    [Header("State (shown for debugging)")]
    public bool fairyOut;
    public bool fairyReturning;
    public float cooldownRemaining;

    private PlayerMover wizard;

    /// <summary>True while the fairy is out and can take commands.</summary>
    public bool IsFairyOut => fairyOut && !fairyReturning;

    private void Awake()
    {
        wizard = GetComponent<PlayerMover>();
        if (fairy != null)
        {
            fairy.onDied.AddListener(OnFairyDied);
            fairy.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (cooldownRemaining > 0f) cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);

        // While the fairy is put away it rides along with the Wizard, so it never sits somewhere
        // else in the room pulling the camera's Target Group towards an old spot.
        if (!fairyOut && fairy != null) fairy.transform.position = transform.position;
    }

    /// <summary>
    /// Puts the fairy away at once (e.g. the party moved to another room). Anything it carried goes
    /// to the Wizard, and the Wizard can move again.
    /// </summary>
    public void RecallInstantly()
    {
        if (!fairyOut || fairy == null) return;
        fairy.ReturnInstantly(transform);
        fairy.gameObject.SetActive(false);
        FreeWizard();
    }

    /// <summary>Hook this to the Wizard's KeyboardPlayerInput "On Tilt" event.</summary>
    public void Toggle()
    {
        if (fairy == null || fairyReturning) return;

        if (!fairyOut) Summon();
        else Recall();
    }

    private void Summon()
    {
        if (cooldownRemaining > 0f)
        {
            Debug.Log($"[Wizard] Fairy recovering: {cooldownRemaining:0}s left.", this);
            return;
        }

        fairy.gameObject.SetActive(true);
        fairy.mover.SnapTo(wizard.cell);
        fairy.SetSearchOrigin(wizard.cell);
        fairyOut = true;

        // The Wizard stands completely still while the fairy is out.
        wizard.ReleaseAll();
        wizard.movementLocked = true;
    }

    // The fairy flies back first; the Wizard can only move once it arrives.
    private void Recall()
    {
        fairyReturning = true;
        fairy.ReturnTo(wizard, OnFairyBack);
    }

    private void OnFairyBack()
    {
        fairy.gameObject.SetActive(false);
        FreeWizard();
    }

    // Killed: the Wizard can move again straight away, and the fairy needs time to recover.
    private void OnFairyDied()
    {
        FreeWizard();
        cooldownRemaining = cooldown;
    }

    private void FreeWizard()
    {
        fairyOut = false;
        fairyReturning = false;
        wizard.movementLocked = false;
    }

    /// <summary>The Wizard's direction buttons while the fairy is out.</summary>
    public void Command(Vector2Int direction)
    {
        if (!IsFairyOut) return;

        if (direction == Vector2Int.up) fairy.Search();
        else if (direction == Vector2Int.right) fairy.LightTorch();
        else if (direction == Vector2Int.down) fairy.MarkEventSquares();
        else if (direction == Vector2Int.left) fairy.PickUpItems();
    }
}
