using UnityEngine;

public class InteractionManager : MonoBehaviour
{
    [Header("Input")]
    public KeyCode interactKey = KeyCode.E;

    [Header("Dialogue")]
    public float charsPerSecond = 40f;
    public bool freezePlayerDuringDialogue = true;

    private Transform player;
    private playerMovement movement;
    private Rigidbody playerRb;

    private Interactable nearest;
    private Interactable active;
    private int lineIndex;
    private float charsShown;

    private GUIStyle boxStyle, promptStyle, nameStyle, textStyle, hintStyle;

    void Start()
    {
        movement = FindFirstObjectByType<playerMovement>();
        if (movement == null)
        {
            Debug.LogError("InteractionManager couldn't find a playerMovement in the scene.");
            enabled = false;
            return;
        }

        player = movement.transform;
        playerRb = player.GetComponent<Rigidbody>();
    }

    void Update()
    {
        // player is dead (your GameManager deactivates them): close everything
        bool playerGone = !player.gameObject.activeInHierarchy ||
                          (GameManager.Instance != null && GameManager.Instance.IsDead);
        if (playerGone)
        {
            if (active != null) EndDialogue(false);
            nearest = null;
            return;
        }

        if (active != null)
        {
            UpdateDialogue();
            return;
        }

        // something else (like the keypad) has taken control of the player
        if (!movement.enabled)
        {
            nearest = null;
            return;
        }

        nearest = FindNearest();
        if (nearest != null && Input.GetKeyDown(interactKey))
            StartDialogue(nearest);
    }

    Interactable FindNearest()
    {
        Interactable best = null;
        float bestDist = float.MaxValue;

        foreach (Interactable i in Interactable.All)
        {
            float d = Vector3.Distance(player.position, i.transform.position);
            if (d <= i.interactDistance && d < bestDist)
            {
                best = i;
                bestDist = d;
            }
        }
        return best;
    }

    void StartDialogue(Interactable target)
    {
        if (target.lines == null || target.lines.Length == 0) return;

        active = target;
        lineIndex = 0;
        charsShown = 0f;

        if (freezePlayerDuringDialogue)
        {
            movement.enabled = false;
            if (playerRb != null)
                playerRb.linearVelocity = new Vector3(0f, playerRb.linearVelocity.y, 0f);
        }
    }

    void UpdateDialogue()
    {
        string line = active.lines[lineIndex];

        if (charsShown < line.Length)
            charsShown += charsPerSecond * Time.deltaTime;

        if (Input.GetKeyDown(interactKey))
        {
            if (charsShown < line.Length)
            {
                charsShown = line.Length;   // first press finishes the typing
            }
            else
            {
                lineIndex++;
                charsShown = 0f;
                if (lineIndex >= active.lines.Length)
                    EndDialogue(true);
            }
        }
    }

    void EndDialogue(bool completed)
    {
        Interactable finished = active;
        active = null;

        if (movement != null) movement.enabled = true;

        if (completed && finished != null)
            finished.onDialogueFinished.Invoke();
    }

    // ---------- UI ----------

    void OnGUI()
    {
        if (player == null) return;

        SetupStyles();

        if (active != null) DrawDialogue();
        else if (nearest != null) DrawPrompt();
    }

    void SetupStyles()
    {
        // scale everything with screen height so it looks the same on any monitor
        float s = Screen.height / 1080f;

        if (boxStyle == null)
        {
            Texture2D bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.75f));
            bg.Apply();

            boxStyle = new GUIStyle();
            boxStyle.normal.background = bg;

            promptStyle = new GUIStyle(GUI.skin.label);
            promptStyle.alignment = TextAnchor.MiddleCenter;
            promptStyle.fontStyle = FontStyle.Bold;
            promptStyle.normal.textColor = Color.white;

            nameStyle = new GUIStyle(GUI.skin.label);
            nameStyle.fontStyle = FontStyle.Bold;
            nameStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);

            textStyle = new GUIStyle(GUI.skin.label);
            textStyle.wordWrap = true;
            textStyle.alignment = TextAnchor.UpperLeft;
            textStyle.normal.textColor = Color.white;

            hintStyle = new GUIStyle(GUI.skin.label);
            hintStyle.alignment = TextAnchor.LowerRight;
            hintStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
        }

        promptStyle.fontSize = Mathf.RoundToInt(22f * s);
        nameStyle.fontSize = Mathf.RoundToInt(28f * s);
        textStyle.fontSize = Mathf.RoundToInt(26f * s);
        hintStyle.fontSize = Mathf.RoundToInt(18f * s);
    }

    void DrawPrompt()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 sp = cam.WorldToScreenPoint(nearest.transform.position + Vector3.up * nearest.promptHeight);
        if (sp.z <= 0f) return;   // behind the camera

        float s = Screen.height / 1080f;
        float w = 280f * s, h = 46f * s;
        Rect r = new Rect(sp.x - w / 2f, Screen.height - sp.y - h / 2f, w, h);

        GUI.Box(r, GUIContent.none, boxStyle);
        GUI.Label(r, "Press " + interactKey + " to interact", promptStyle);
    }

    void DrawDialogue()
    {
        float s = Screen.height / 1080f;
        float w = Mathf.Min(Screen.width * 0.8f, 1100f * s);
        float h = 210f * s;
        Rect box = new Rect((Screen.width - w) / 2f, Screen.height - h - 40f * s, w, h);
        float pad = 24f * s;

        GUI.Box(box, GUIContent.none, boxStyle);

        GUI.Label(new Rect(box.x + pad, box.y + pad * 0.6f, w - 2f * pad, 40f * s),
                  active.speakerName, nameStyle);

        string line = active.lines[lineIndex];
        string shown = line.Substring(0, Mathf.Min(line.Length, (int)charsShown));
        GUI.Label(new Rect(box.x + pad, box.y + pad * 0.6f + 46f * s, w - 2f * pad, h - 100f * s),
                  shown, textStyle);

        bool lineDone = charsShown >= line.Length;
        bool last = lineIndex == active.lines.Length - 1;
        string hint = !lineDone ? interactKey + " to skip"
                    : last ? interactKey + " to close"
                    : interactKey + " to continue";

        GUI.Label(new Rect(box.x + pad, box.y + h - 38f * s, w - 2f * pad, 32f * s), hint, hintStyle);
    }
}