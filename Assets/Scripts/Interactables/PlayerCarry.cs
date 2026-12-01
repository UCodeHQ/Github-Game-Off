using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class PlayerCarry : MonoBehaviour
{
    public const int SlotCount = 6;

    public Transform view;
    public Transform hand;
    public InputActionAsset inputActions;

    private const float Reach = 3f;
    private const float AimRadius = 0.085f;
    private static readonly Dictionary<string, Texture2D> Icons = new();
    private readonly CarryItem[] slots = new CarryItem[SlotCount];
    private readonly InputAction[] slotKeys = new InputAction[SlotCount];
    private InputAction interact;
    private bool enabledInteract;
    private Player player;
    private int selected;
    private string notice;
    private float noticeUntil;
    private Texture2D slotTexture;
    private Texture2D barTexture;
    private Texture2D frameTexture;

    public CarryItem HeldItem => slots[selected];
    public int Selected => selected;
    public IReadOnlyList<CarryItem> Slots => slots;

    public bool HasKeycard
    {
        get
        {
            foreach (CarryItem item in slots)
                if (item && item.IsKeycard)
                    return true;
            return false;
        }
    }

    private void OnEnable()
    {
        player = GetComponent<Player>();
        interact = inputActions?.FindAction("Player/Interact");
        enabledInteract = interact != null && !interact.enabled;
        if (enabledInteract)
            interact.Enable();
        for (int i = 0; i < SlotCount; i++)
        {
            slotKeys[i] = new InputAction("Slot " + (i + 1), InputActionType.Button, "<Keyboard>/" + (i + 1));
            slotKeys[i].Enable();
        }
    }

    private void OnDisable()
    {
        if (enabledInteract)
            interact.Disable();
        foreach (InputAction key in slotKeys)
            key?.Dispose();
    }

    private void Update()
    {
        if (!view || !hand)
            return;
        if (player && player.ChangingCharacter)
            return;
        if (GameManager.Gary && GameManager.Gary.GetState() != GameState.Playing)
            return;

        for (int i = 0; i < SlotCount; i++)
            if (slotKeys[i].WasPressedThisFrame())
                Select(i);
        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (scroll > 0.1f)
                Select((selected + SlotCount - 1) % SlotCount);
            else if (scroll < -0.1f)
                Select((selected + 1) % SlotCount);
        }

        if (interact == null || !interact.WasPressedThisFrame())
            return;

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

        if (closest.collider && TryGetComponent<MuseumHeist>(out var heist) && heist.Use(closest.transform))
            return;

        var door = closest.collider ? closest.collider.GetComponentInParent<Door>() : null;
        if (door)
        {
            if (!door.Use(this))
                Notify(door.staffEntry ? "Janitor has the staff pass" : "Keycard required");
            return;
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

        if (item && (closest.point - hand.position).sqrMagnitude <= Reach * Reach)
        {
            int slot = slots[selected] ? FreeSlot() : selected;
            if (slot < 0)
                Notify("Inventory full");
            else if (item.TryHold(hand, FirstPerson))
            {
                slots[slot] = item;
                Select(slot, true);
            }
            return;
        }

        CarryItem held = HeldItem;
        if (!held)
            return;
        if (held.Owner)
            Notify("Issued gear stays with its officer");
        else if (held.TryDrop(transform))
            slots[selected] = null;
    }

    private bool FirstPerson => player && player.FirstPerson;

    private int FreeSlot()
    {
        for (int i = 0; i < SlotCount; i++)
            if (!slots[i])
                return i;
        return -1;
    }

    public void Select(int slot, bool force = false)
    {
        if (slot == selected && !force)
            return;
        selected = Mathf.Clamp(slot, 0, SlotCount - 1);
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            CarryItem item = slots[i];
            if (!item)
                continue;
            Icon(item);
            item.SetHand(hand, FirstPerson);
            item.gameObject.SetActive(i == selected);
        }
    }

    public void SetHand(Transform nextHand)
    {
        hand = nextHand;
        Refresh();
    }

    public void ChangeBody(Transform oldBody, Transform oldBodyHand, Transform newBody, Transform newHand)
    {
        hand = newHand;
        for (int i = 0; i < SlotCount; i++)
        {
            CarryItem item = slots[i];
            if (!item || !item.Owner || item.Owner != oldBody)
                continue;
            slots[i] = null;
            item.Stow(oldBodyHand);
        }

        foreach (CarryItem item in FindObjectsByType<CarryItem>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            if (item.Owner != newBody || System.Array.IndexOf(slots, item) >= 0)
                continue;
            int slot = FreeSlot();
            if (slot < 0)
                break;
            slots[slot] = item;
            item.gameObject.SetActive(true);
            item.Attach(hand, FirstPerson);
        }

        int issuedGun = System.Array.FindIndex(slots, item => item && item.Owner == newBody && GunStats.IsGun(item));
        if (issuedGun >= 0)
            selected = issuedGun;
        else if (!slots[selected])
            selected = Mathf.Max(0, System.Array.FindIndex(slots, item => item));
        Refresh();
    }

    public void Notify(string message)
    {
        notice = message;
        noticeUntil = Time.unscaledTime + 1.8f;
    }

    private void OnGUI()
    {
        if (MuseumIntro.IsPlaying) return;
        if (!view || !hand)
            return;

        var center = new Rect(Screen.width * 0.5f - 1f, Screen.height * 0.5f - 1f, 3, 3);
        GUI.DrawTexture(center, Texture2D.whiteTexture);
        DrawHotbar();

        if (Time.unscaledTime < noticeUntil && !string.IsNullOrEmpty(notice))
        {
            var style = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect((Screen.width - 300f) * 0.5f, Screen.height * 0.5f + 48f, 300f, 30f), notice, style);
        }
    }

    private void DrawHotbar()
    {
        if (!slotTexture)
        {
            slotTexture = Solid(new Color(0.03f, 0.03f, 0.035f, 0.96f));
            barTexture = Solid(new Color(0.16f, 0.16f, 0.17f, 0.92f));
            frameTexture = Solid(new Color(0.95f, 0.82f, 0.35f, 1f));
        }

        float scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 2f);
        float size = 52f * scale;
        float gap = 10f * scale;
        float width = SlotCount * size + (SlotCount - 1) * gap + gap * 2f;
        float height = size + gap * 2f;
        var bar = new Rect((Screen.width - width) * 0.5f, Screen.height - height - 14f * scale, width, height);
        GUI.DrawTexture(bar, barTexture);

        var number = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(13 * scale),
            alignment = TextAnchor.UpperCenter,
            fontStyle = FontStyle.Bold
        };
        number.normal.textColor = Color.white;
        var label = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(15 * scale),
            alignment = TextAnchor.LowerCenter,
            fontStyle = FontStyle.Bold
        };
        label.normal.textColor = new Color(1f, 1f, 1f, 0.9f);

        for (int i = 0; i < SlotCount; i++)
        {
            var slot = new Rect(bar.x + gap + i * (size + gap), bar.y + gap, size, size);
            if (i == selected)
                GUI.DrawTexture(new Rect(slot.x - 3f * scale, slot.y - 3f * scale, slot.width + 6f * scale, slot.height + 6f * scale), frameTexture);
            GUI.DrawTexture(slot, slotTexture);
            CarryItem item = slots[i];
            if (item)
            {
                Icons.TryGetValue(item.name, out Texture2D icon);
                if (icon)
                    GUI.DrawTexture(new Rect(slot.x + 4f * scale, slot.y + 8f * scale, slot.width - 8f * scale, slot.height - 12f * scale), icon, ScaleMode.ScaleToFit);
            }
            GUI.Label(new Rect(slot.x, slot.y + 1f * scale, slot.width, slot.height), (i + 1).ToString(), number);
        }

        CarryItem held = HeldItem;
        if (held)
            GUI.Label(new Rect(bar.x, bar.y - 28f * scale, bar.width, 26f * scale), held.name, label);
    }

    private static Texture2D Solid(Color color)
    {
        var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private static Texture2D Icon(CarryItem item)
    {
        if (Icons.TryGetValue(item.name, out var icon))
            return icon;

        var renderers = item.GetComponentsInChildren<MeshFilter>(true);
        if (renderers.Length == 0)
            return Icons[item.name] = null;

        var stage = new GameObject("Icon Stage") { hideFlags = HideFlags.HideAndDontSave };
        stage.transform.position = new Vector3(0f, -500f, 0f);
        int layer = 31;
        var bounds = new Bounds();
        bool first = true;
        foreach (MeshFilter filter in renderers)
        {
            var source = filter.GetComponent<MeshRenderer>();
            if (!source)
                continue;
            var part = new GameObject(filter.name) { layer = layer, hideFlags = HideFlags.HideAndDontSave };
            part.transform.SetParent(stage.transform, false);
            Matrix4x4 local = item.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            part.transform.localPosition = local.GetColumn(3);
            part.transform.localRotation = local.rotation;
            part.transform.localScale = local.lossyScale;
            part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            part.AddComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
            Bounds partBounds = part.GetComponent<MeshRenderer>().bounds;
            if (first)
                bounds = partBounds;
            else
                bounds.Encapsulate(partBounds);
            first = false;
        }

        Vector3 size = bounds.size;
        bool lengthwise = size.z >= size.x;
        Vector3 side = lengthwise ? Vector3.right : Vector3.back;
        float wide = lengthwise ? size.z : size.x;

        var rig = new GameObject("Icon Camera") { hideFlags = HideFlags.HideAndDontSave };
        var camera = rig.AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(wide, size.y) * 0.56f;
        camera.cullingMask = 1 << layer;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 20f;
        rig.transform.position = bounds.center + (side + Vector3.up * 0.25f).normalized * 5f;
        rig.transform.LookAt(bounds.center);

        var lamp = new GameObject("Icon Light") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Light>();
        lamp.type = LightType.Directional;
        lamp.cullingMask = 1 << layer;
        lamp.intensity = 1.2f;
        lamp.transform.rotation = Quaternion.Euler(40f, -30f, 0f);

        var target = RenderTexture.GetTemporary(128, 128, 16, RenderTextureFormat.ARGB32);
        camera.targetTexture = target;
        camera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        icon = new Texture2D(128, 128, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        icon.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
        icon.Apply();
        RenderTexture.active = previous;
        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        DestroyImmediate(rig);
        DestroyImmediate(lamp.gameObject);
        DestroyImmediate(stage);
        Icons[item.name] = icon;
        return icon;
    }
}
