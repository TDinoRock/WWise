using UnityEngine;

/// <summary>
/// Keeps an object (like a name label) upright even when its parent rotates.
/// The players turn to face where they walk; without this their labels would spin too.
/// </summary>
public class KeepUpright : MonoBehaviour
{
    [Tooltip("Rotation to keep, in degrees. 0 = normal upright text.")]
    public float angle = 0f;

    // LateUpdate runs after the parent has turned this frame.
    private void LateUpdate()
    {
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
