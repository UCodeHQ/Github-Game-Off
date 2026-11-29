using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public sealed class CarryItem : MonoBehaviour
{
    public Vector3 gripOffset;
    public Vector3 gripAngles;

    private Rigidbody body;
    private BoxCollider shape;
    private Transform originalParent;
    private RigidbodyInterpolation interpolation;
    private CollisionDetectionMode collisionDetection;
    private Transform broom;
    private Quaternion broomRotation;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        shape = GetComponent<BoxCollider>();
        originalParent = transform.parent;
        interpolation = body.interpolation;
        collisionDetection = body.collisionDetectionMode;
        if (name == "Broom" && transform.childCount > 0)
        {
            broom = transform.GetChild(0);
            broomRotation = broom.localRotation;
        }
    }

    public Transform Owner { get; set; }
    public bool IsKeycard => name == "Keycard";
    public bool Held => body && body.isKinematic && !shape.enabled;

    public bool TryHold(Transform hand, bool firstPerson = false)
    {
        if (body.isKinematic || !shape.enabled)
            return false;
        Attach(hand, firstPerson);
        return true;
    }

    public void Stow(Transform bodyHand)
    {
        gameObject.SetActive(true);
        Attach(bodyHand, false);
        gameObject.SetActive(GunStats.IsGun(this));
    }

    public void Attach(Transform hand, bool firstPerson)
    {
        if (!body)
            Awake();
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        body.interpolation = RigidbodyInterpolation.None;
        body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        body.isKinematic = true;
        shape.enabled = false;
        SetHand(hand, firstPerson);
    }

    public void Scatter(Vector3 position)
    {
        Owner = null;
        gameObject.SetActive(true);
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        Release();
    }

    public void SetHand(Transform hand, bool firstPerson)
    {
        transform.SetParent(hand, true);
        Vector3 angles = firstPerson ? name switch
        {
            "AR Rifle" => new Vector3(-83f, -12f, 0f),
            "Pistol" => new Vector3(-82f, 0f, 0f),
            "Lockpick" or "Flashlight" => new Vector3(-90f, 0f, 0f),
            "Broom" => new Vector3(0f, 90f, 180f),
            "Fire Extinguisher" => new Vector3(-90f, -90f, 180f),
            "Throwable Bottle" => new Vector3(-90f, 0f, 180f),
            "Keycard" => new Vector3(-65f, 0f, 0f),
            _ => Vector3.zero
        } : gripAngles;
        Vector3 offset = gripOffset;
        if (firstPerson)
        {
            offset += name switch
            {
                "AR Rifle" => new Vector3(-0.072f, 0.02f, 0f),
                "Broom" => new Vector3(0.34f, 0.24f, 0f),
                "Lockpick" => new Vector3(0f, 0.03f, 0.08f),
                "Fire Extinguisher" => new Vector3(-0.035f, 0.16f, 0.16f),
                "Throwable Bottle" => new Vector3(-0.025f, 0.1f, 0.14f),
                "Keycard" => new Vector3(-0.03f, 0.05f, 0.07f),
                _ => Vector3.zero
            };
        }
        transform.SetLocalPositionAndRotation(offset, Quaternion.Euler(angles));
        if (broom)
            broom.localRotation = firstPerson ? Quaternion.AngleAxis(35f, Vector3.right) * broomRotation : broomRotation;
    }

    public bool TryDrop(Transform player)
    {
        Quaternion rotation = Quaternion.LookRotation(player.forward, Vector3.up);
        Vector3 scale = transform.lossyScale;
        Vector3 halfSize = Vector3.Scale(shape.size * 0.5f, scale);
        float distance = 0.75f + new Vector2(halfSize.x, halfSize.z).magnitude;
        Vector3 forward = player.position + player.forward * distance;
        forward.y = Mathf.Max(transform.position.y, player.position.y + halfSize.y + 0.08f);
        Vector3 side = player.right * distance;
        Vector3 right = forward + side;
        Vector3 left = forward - side;
        Vector3 center;
        if (CanDropAt(player, forward, halfSize, rotation))
            center = forward;
        else if (CanDropAt(player, right, halfSize, rotation))
            center = right;
        else if (CanDropAt(player, left, halfSize, rotation))
            center = left;
        else
            return false;

        transform.SetPositionAndRotation(center - rotation * Vector3.Scale(shape.center, scale), rotation);
        Release();
        return true;
    }

    private bool CanDropAt(Transform player, Vector3 center, Vector3 halfSize, Quaternion rotation)
    {
        if (Physics.CheckBox(center, halfSize, rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            return false;

        Vector3 start = shape.transform.TransformPoint(shape.center);
        Vector3 movement = center - start;
        if (movement.sqrMagnitude > 0.0001f)
        {
            foreach (RaycastHit hit in Physics.BoxCastAll(start, halfSize, movement.normalized, rotation,
                         movement.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(player))
                    return false;
            }
        }

        return true;
    }

    public void Release()
    {
        if (!body.isKinematic)
            return;

        transform.SetParent(originalParent, true);
        if (broom)
            broom.localRotation = broomRotation;
        shape.enabled = true;
        body.isKinematic = false;
        body.collisionDetectionMode = collisionDetection;
        body.interpolation = interpolation;
        body.WakeUp();
    }
}
