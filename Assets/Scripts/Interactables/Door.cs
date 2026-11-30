using UnityEngine;

public class Door : InteractableBase
{
    public bool requiresKeycard = true;
    public Transform hinge;
    public float openAngle = 100f;
    public float swingSpeed = 220f;
    public float closeAfter = 6f;
    public Renderer statusLight;

    public Door otherLeaf;
    public bool staffEntry;

    private Vector3 closedArm;
    private Quaternion closedRotation;
    private Rigidbody body;
    private float angle;
    private float targetAngle;
    private float closeAt;
    private bool open;
    private Material statusMaterial;

    public bool IsOpen => open;

    private void Awake()
    {
        if (!hinge)
            hinge = transform;
        closedRotation = hinge.rotation;
        body = hinge.GetComponent<Rigidbody>();
        var panel = hinge.GetComponentInChildren<Renderer>();
        closedArm = panel ? Vector3.ProjectOnPlane(panel.bounds.center - hinge.position, Vector3.up) : Vector3.right * 0.5f;
        if (statusLight)
            statusMaterial = statusLight.material;
        SetStatus(false);
    }

    public bool Use(PlayerCarry carry)
    {
        bool staffPass = staffEntry && carry && carry.TryGetComponent<MuseumHeist>(out var heist) && heist.HasBag;
        if (requiresKeycard && !staffPass && (!carry || !carry.HasKeycard))
        {
            Flash();
            return false;
        }
        Vector3 from = carry ? carry.transform.position : hinge.position - hinge.forward;
        Open(from);
        if (otherLeaf)
            otherLeaf.Open(from);
        return true;
    }

    public void Open(Vector3 from)
    {
        if (Mathf.Abs(angle) < 0.5f && !open)
        {
            Vector3 away = hinge.position + closedArm - from;
            targetAngle = Vector3.Dot(Vector3.Cross(Vector3.up, closedArm), away) >= 0f ? openAngle : -openAngle;
        }
        open = true;
        closeAt = Time.time + closeAfter;
        SetStatus(true);
    }

    private bool Occupied()
    {
        Vector3 center = hinge.position + closedArm + Vector3.up;
        foreach (Collider nearby in Physics.OverlapSphere(center, closedArm.magnitude + 0.68f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            if (nearby is CharacterController)
                return true;
        return false;
    }

    public override void Interact()
    {
        Use(null);
    }

    private void FixedUpdate()
    {
        if (open && Time.time >= closeAt)
        {
            if (Occupied() || (otherLeaf && otherLeaf.Occupied()))
                closeAt = Time.time + 0.4f;
            else
            {
                open = false;
                SetStatus(false);
            }
        }
        float goal = open ? targetAngle : 0f;
        if (Mathf.Approximately(angle, goal))
            return;
        if (!open && Occupied())
        {
            open = true;
            closeAt = Time.time + 0.5f;
            SetStatus(true);
            return;
        }
        angle = Mathf.MoveTowards(angle, goal, swingSpeed * Time.fixedDeltaTime);
        float eased = Mathf.SmoothStep(0f, openAngle, Mathf.Abs(angle) / openAngle) * Mathf.Sign(angle);
        Quaternion rotation = Quaternion.AngleAxis(eased, Vector3.up) * closedRotation;
        if (body)
            body.MoveRotation(rotation);
        else
            hinge.rotation = rotation;
    }

    private void Flash()
    {
        if (statusMaterial)
            Paint(new Color(1f, 0.15f, 0.1f));
        CancelInvoke(nameof(ResetStatus));
        Invoke(nameof(ResetStatus), 0.6f);
    }

    private void ResetStatus()
    {
        SetStatus(open);
    }

    private void SetStatus(bool unlocked)
    {
        if (!statusMaterial)
            return;
        Paint(!requiresKeycard || unlocked ? new Color(0.2f, 1f, 0.35f) : new Color(1f, 0.55f, 0.1f));
    }

    private void Paint(Color color)
    {
        statusMaterial.color = color;
        statusMaterial.EnableKeyword("_EMISSION");
        statusMaterial.SetColor("_EmissionColor", color * 1.6f);
    }

    private void OnDestroy()
    {
        if (statusMaterial)
            Destroy(statusMaterial);
    }
}
