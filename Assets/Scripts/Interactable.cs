using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Interactable : MonoBehaviour
{
    // every active Interactable registers itself here so the manager can find them
    public static readonly List<Interactable> All = new List<Interactable>();

    [Header("Dialogue")]
    public string speakerName = "Robot";
    [Tooltip("Each element is one page of dialogue.")]
    [TextArea(2, 4)]
    public string[] lines;

    [Header("Interaction")]
    [Tooltip("How close the player has to be, measured from this object's pivot.")]
    public float interactDistance = 3f;
    [Tooltip("How far above the pivot the 'Press E' popup floats.")]
    public float promptHeight = 2f;

    [Header("Events")]
    [Tooltip("Runs after the last line is closed. Use it to open a door, enable an object, etc.")]
    public UnityEvent onDialogueFinished;

    void OnEnable()  { All.Add(this); }
    void OnDisable() { All.Remove(this); }
}