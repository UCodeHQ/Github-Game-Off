using UnityEngine;

public class Door : InteractableBase
{
    public bool requiresKeycard = true;
    public Transform hinge;
    public float openAngle = 100f;
    public float swingSpeed = 220f;
    public float closeAfter = 6f;
    public Renderer statusLight;

    private Quaternion closedRotation;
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
        closedRotation = hinge.localRotation;
        if (statusLight)
            statusMaterial = statusLight.material;
        SetStatus(false);
    }

    public bool Use(PlayerCarry carry)
    {
        if (requiresKeycard && (!carry || !carry.HasKeycard))
        {
            Flash();
            return false;
        }
        Open(carry ? carry.transform.position : hinge.position - hinge.forward);
        return true;
    }

    public void Open(Vector3 from)
    {
        if (!open)
        {
            Vector3 arm = ClosedCenter() - hinge.position;
            arm.y = 0f;
            Vector3 away = Vector3.ProjectOnPlane(ClosedCenter() - from, Vector3.up);
            Vector3 swing = Quaternion.AngleAxis(openAngle, hinge.up) * arm - arm;
            targetAngle = Vector3.Dot(swing, away) >= 0f ? openAngle : -openAngle;
        }
        open = true;
        closeAt = Time.time + closeAfter;
        SetStatus(true);
    }

    private Vector3 ClosedCenter()
    {
        Quaternion now = hinge.localRotation;
        hinge.localRotation = closedRotation;
        Renderer[] parts = hinge.GetComponentsInChildren<Renderer>();
        Vector3 center = hinge.position;
        if (parts.Length > 0)
        {
            Bounds bounds = parts[0].bounds;
            foreach (Renderer part in parts)
                bounds.Encapsulate(part.bounds);
            center = bounds.center;
        }
        hinge.localRotation = now;
        return center;
    }

    public override void Interact()
    {
        Open(hinge.position - hinge.forward);
    }

    private void Update()
    {
        if (open && Time.time >= closeAt)
        {
            open = false;
            SetStatus(false);
        }
        float goal = open ? targetAngle : 0f;
        if (Mathf.Approximately(angle, goal))
            return;
        angle = Mathf.MoveTowards(angle, goal, swingSpeed * Time.deltaTime);
        hinge.localRotation = closedRotation * Quaternion.Euler(0f, angle, 0f);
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
