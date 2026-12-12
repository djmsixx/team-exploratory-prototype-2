using UnityEngine;

[RequireComponent(typeof(CapsuleCollider))]
public class PlayerPhase : MonoBehaviour
{
    [Tooltip("0 = left click, 1 = right click, 2 = middle click")]
    public int phaseMouseButton = 1;
    public string phaseableLayerName = "Phaseable";
    public float slowMultiplier = 0.4f;
    public float slowSmoothing = 10f;
    public Renderer playerRenderer;
    public Color phasedColor = new Color(0.4f, 0.8f, 1f);
    public bool IsPhasing { get; private set; }
    public bool InsideWall { get; private set; }
    public float SpeedMultiplier { get; private set; } = 1f;
    private CapsuleCollider capsule;
    private int phaseableLayer;
    private int phaseableMask;
    private bool wantsPhase;
    private Color normalColor;
    private readonly Collider[] hits = new Collider[8];

    [Header("Visual Effects")]
    public GameObject phasingGlow;


    void Start()
    {
        capsule = GetComponent<CapsuleCollider>();
        phaseableLayer = LayerMask.NameToLayer(phaseableLayerName);

        if (phaseableLayer < 0)
        {
            Debug.LogError($"Layer '{phaseableLayerName}' doesn't exist. Add it in Project Settings > Tags and Layers.");
            enabled = false;
            return;
        }

        phaseableMask = 1 << phaseableLayer;

        if (playerRenderer == null) playerRenderer = GetComponent<Renderer>();
        if (playerRenderer != null) normalColor = playerRenderer.material.color;
    }

    
    void Update()
    {
        InsideWall = IsOverlappingPhaseable();

        // Only allow toggling when outside a phaseable object.
        if (Input.GetMouseButtonDown(phaseMouseButton) && !InsideWall)
        {
            wantsPhase = !wantsPhase;
        }

        if (wantsPhase && !IsPhasing)
        {
            SetPhasing(true);
        }
        else if (!wantsPhase && IsPhasing)
        {
            SetPhasing(false);
        }

        float target = (IsPhasing && InsideWall) ? slowMultiplier : 1f;

        SpeedMultiplier = Mathf.Lerp(SpeedMultiplier,target,1f - Mathf.Exp(-slowSmoothing * Time.deltaTime));
    }


    void SetPhasing(bool on)
    {
        IsPhasing = on;
        Physics.IgnoreLayerCollision(gameObject.layer, phaseableLayer, on);

        if (playerRenderer != null)
            playerRenderer.material.color = on ? phasedColor : normalColor;

        if (phasingGlow != null)
        phasingGlow.SetActive(on);
    }

    
    bool IsOverlappingPhaseable()
    {
        Vector3 scale = transform.lossyScale;

        // Determine the collider's orientation.
        Vector3 axis;
        float axisScale;
        float perpendicularScale;

        switch (capsule.direction)
        {
            case 0: // X axis
                axis = transform.right;
                axisScale = Mathf.Abs(scale.x);
                perpendicularScale = Mathf.Max(
                    Mathf.Abs(scale.y),
                    Mathf.Abs(scale.z)
                );
                break;

            case 2: // Z axis
                axis = transform.forward;
                axisScale = Mathf.Abs(scale.z);
                perpendicularScale = Mathf.Max(
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y)
                );
                break;

            default: // Y axis
                axis = transform.up;
                axisScale = Mathf.Abs(scale.y);
                perpendicularScale = Mathf.Max(
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.z)
                );
                break;
        }

        // Convert collider dimensions into world-space units.
        float radius = capsule.radius * perpendicularScale * 0.9f;
        float height = Mathf.Max(
            capsule.height * axisScale,
            2f * radius
        );

        float halfSegment = Mathf.Max(0f, height * 0.5f - radius);

        Vector3 center = transform.TransformPoint(capsule.center);

        Vector3 p1 = center + axis * halfSegment;
        Vector3 p2 = center - axis * halfSegment;

        int count = Physics.OverlapCapsuleNonAlloc(
            p1,
            p2,
            radius,
            hits,
            phaseableMask,
            QueryTriggerInteraction.Ignore
        );

        return count > 0;
    }


    void OnDisable()
    {
            Physics.IgnoreLayerCollision(gameObject.layer, phaseableLayer, false);
    }

    public void ResetPhase()
    {
        wantsPhase = false;
        InsideWall = false;
        SpeedMultiplier = 1f;

        if (IsPhasing)
        {
            SetPhasing(false);
        }
    }
}