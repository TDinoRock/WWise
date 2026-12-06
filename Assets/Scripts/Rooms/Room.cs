using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A puzzle room that fills both monitors.
/// </summary>
public class Room : MonoBehaviour
{
    [Header("Room Settings")]
    [Tooltip("The name of this puzzle room.")]
    public string roomName = "Room";

    [Tooltip("this room's camera; it follows the Target Group and its Confiner 2D keeps the view inside this room")]
    public Unity.Cinemachine.CinemachineCamera roomCamera;

    [Tooltip("Camera priority when this room is active.")]
    public int activePriority = 10;

    [Tooltip("Camera priority when this room is inactive.")]
    public int inactivePriority = 0;

    [Tooltip("Entrances belonging to this room. Filled automatically in Awake if empty.")]
    public List<RoomEntrance> entrances = new List<RoomEntrance>();

    private void Awake()
    {
        // Ensure the list exists.
        if (entrances == null)
        {
            entrances = new List<RoomEntrance>();
        }

        // If no entrances were assigned manually, find every entrance in the scene that belongs to this room.
        if (entrances.Count == 0)
        {
            RoomEntrance[] allEntrances = FindObjectsByType<RoomEntrance>(FindObjectsSortMode.None);
            foreach (RoomEntrance entrance in allEntrances)
            {
                if (entrance.room == this)
                {
                    entrances.Add(entrance);
                }
            }
        }
    }

    /// <summary>
    /// Activates or deactivates this room's camera by changing its priority.
    /// </summary>
    public void SetActive(bool active)
    {
        // If no camera is assigned, do nothing.
        if (roomCamera == null)
        {
            return;
        }

        // Higher priority makes Cinemachine switch to this camera.
        if (active)
        {
            roomCamera.Priority = activePriority;
        }
        else
        {
            roomCamera.Priority = inactivePriority;
        }
    }

    /// <summary>
    /// Returns the entrance in this room closest to the given position, or null if none exist.
    /// </summary>
    public RoomEntrance NearestEntranceTo(Vector3 position)
    {
        if (entrances == null || entrances.Count == 0)
        {
            return null;
        }

        RoomEntrance nearest = null;
        float shortestDistance = float.MaxValue;

        foreach (RoomEntrance entrance in entrances)
        {
            if (entrance == null)
            {
                continue;
            }

            float dist = Vector3.Distance(position, entrance.transform.position);
            if (dist < shortestDistance)
            {
                shortestDistance = dist;
                nearest = entrance;
            }
        }

        return nearest;
    }
}
