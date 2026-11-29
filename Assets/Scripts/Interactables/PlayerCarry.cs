using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class PlayerCarry : MonoBehaviour
{
    public Transform view;
    public Transform hand;
    public InputActionAsset inputActions;

    private const float Reach = 3f;
    private const float AimRadius = 0.085f;
    private InputAction interact;
    private bool enabledInteract;
    private CarryItem heldItem;
    private Player player;
    public CarryItem HeldItem => heldItem;

    private void OnEnable()
    {
        player = GetComponent<Player>();
        interact = inputActions?.FindAction("Player/Interact");
        enabledInteract = interact != null && !interact.enabled;
        if (enabledInteract)
            interact.Enable();
    }

    private void OnDisable()
    {
        if (enabledInteract)
            interact.Disable();

        if (heldItem)
            heldItem.Release();
        heldItem = null;
    }

    private void Update()
    {
        if (interact == null || !interact.WasPressedThisFrame() || !view || !hand)
            return;
        if (player && player.ChangingCharacter)
            return;
        if (GameManager.Gary && GameManager.Gary.GetState() != GameState.Playing)
            return;

        if (heldItem)
        {
            if (heldItem.TryDrop(transform))
                heldItem = null;
            return;
        }

        RaycastHit closest = default;
        float distance = Vector3.Distance(view.position, hand.position) + Reach;
        foreach (RaycastHit hit in Physics.RaycastAll(view.position, view.forward, distance,
                     Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(transform) && hit.distance < distance)
            {
                distance = hit.distance;
                closest = hit;
            }
        }

        var item = closest.collider ? closest.collider.GetComponentInParent<CarryItem>() : null;
        if (!item && player && player.FirstPerson)
        {
            distance += AimRadius;
            foreach (RaycastHit hit in Physics.SphereCastAll(view.position, AimRadius, view.forward, distance,
                         Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= distance || (hit.point - hand.position).sqrMagnitude > Reach * Reach)
                    continue;
                var nearby = hit.collider.GetComponentInParent<CarryItem>();
                if (!nearby || (Physics.Linecast(view.position, hit.collider.bounds.center, out var blocker,
                        Physics.AllLayers, QueryTriggerInteraction.Ignore) && blocker.collider != hit.collider))
                    continue;
                distance = hit.distance;
                closest = hit;
                item = nearby;
            }
        }

        if (item && (closest.point - hand.position).sqrMagnitude <= Reach * Reach &&
            item.TryHold(hand, player && player.FirstPerson))
            heldItem = item;
    }

    public void SetHand(Transform nextHand)
    {
        hand = nextHand;
        if (heldItem)
            heldItem.SetHand(hand, player && player.FirstPerson);
    }

    private void OnGUI()
    {
        if (!view || !hand)
            return;

        var center = new Rect(Screen.width * 0.5f, Screen.height * 0.5f, 2, 2);
        GUI.DrawTexture(center, Texture2D.whiteTexture);
    }
}
