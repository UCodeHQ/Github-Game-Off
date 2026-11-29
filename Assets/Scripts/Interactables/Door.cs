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
        Vector3 away = hinge.position - from;
        float side = Vector3.Dot(hinge.parent ? hinge.parent.forward : Vector3.forward, away) >= 0f ? 1f : -1f;
        if (!open)
            targetAngle = openAngle * side;
        open = true;
        closeAt = Time.time + closeAfter;
        SetStatus(true);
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
            statusMaterial.color = new Color(1f, 0.15f, 0.1f);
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
        statusMaterial.color = !requiresKeycard || unlocked ? new Color(0.2f, 1f, 0.35f) : new Color(1f, 0.55f, 0.1f);
    }

    private void OnDestroy()
    {
        if (statusMaterial)
            Destroy(statusMaterial);
    }
}
