using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(Player), typeof(PlayerCarry))]
public sealed class PlayerGun : MonoBehaviour
{
    private const float Range = 80f;

    private readonly Dictionary<CarryItem, int> rounds = new();
    private Player player;
    private PlayerCarry carry;
    private InputAction reload;
    private CarryItem reloading;
    private float reloadDone;
    private float nextShot;
    private float hitMarkerUntil;

    public float Kick { get; private set; }

    private void Start()
    {
        player = GetComponent<Player>();
        carry = GetComponent<PlayerCarry>();
        reload = new InputAction("Reload", InputActionType.Button, "<Keyboard>/r");
        reload.Enable();
    }

    private void OnDestroy()
    {
        reload?.Dispose();
    }

    public int Rounds(CarryItem gun)
    {
        return rounds.TryGetValue(gun, out int left) ? left : GunStats.For(gun).Magazine;
    }

    private void Update()
    {
        Kick = Mathf.MoveTowards(Kick, 0f, Time.deltaTime * 9f);
        CarryItem gun = carry.HeldItem;
        if (!GunStats.IsGun(gun) || !carry.view || player.ChangingCharacter)
            return;
        if (GameManager.Gary && GameManager.Gary.GetState() != GameState.Playing)
            return;

        GunStats stats = GunStats.For(gun);
        int left = Rounds(gun);
        if (reloading && reloading != gun)
            reloading = null;
        if (reloading == gun && Time.time >= reloadDone)
        {
            rounds[gun] = stats.Magazine;
            reloading = null;
            left = stats.Magazine;
        }
        if (reloading != gun && reload.WasPressedThisFrame() && left < stats.Magazine)
            StartReload(gun, stats);

        InputAction attack = player.attackAction.action;
        bool trigger = stats.Automatic ? attack.IsPressed() : attack.WasPressedThisFrame();
        if (!trigger || reloading == gun || Time.time < nextShot)
            return;
        if (left <= 0)
        {
            StartReload(gun, stats);
            return;
        }

        GetComponent<FirstPersonCrew>()?.Gunshot();
        rounds[gun] = left - 1;
        nextShot = Time.time + stats.Interval;
        Transform view = carry.view;
        Vector2 spread = Random.insideUnitCircle * stats.Spread;
        Vector3 direction = (view.forward + view.right * spread.x + view.up * spread.y).normalized;

        Vector3 end = view.position + direction * Range;
        bool impact = false;
        RaycastHit[] hits = Physics.RaycastAll(view.position, direction, Range, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.IsChildOf(transform))
                continue;
            end = hit.point;
            impact = true;
            Health health = Health.Find(hit.collider);
            if (health && !health.Dead)
            {
                health.Damage(stats.Damage, transform);
                hitMarkerUntil = Time.unscaledTime + 0.15f;
            }
            else if (hit.rigidbody && !hit.rigidbody.isKinematic)
                hit.rigidbody.AddForceAtPosition(direction * 2.5f, hit.point, ForceMode.Impulse);
            break;
        }

        ShotEffects.Fire(GunStats.Muzzle(gun, view.forward), end, impact, 0.55f);
        player.AddRecoil(stats.Recoil);
        Kick = 1f;
    }

    private void StartReload(CarryItem gun, GunStats stats)
    {
        reloading = gun;
        reloadDone = Time.time + stats.Reload;
    }

    private void OnGUI()
    {
        if (MuseumIntro.IsPlaying) return;
        CarryItem gun = carry ? carry.HeldItem : null;
        if (!GunStats.IsGun(gun))
            return;

        float scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 2f);
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(22 * scale),
            alignment = TextAnchor.LowerRight,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;
        string text = reloading == gun ? "Reloading..." : $"{Rounds(gun)} / {GunStats.For(gun).Magazine}";
        GUI.Label(new Rect(Screen.width - 260f * scale, Screen.height - 70f * scale, 240f * scale, 50f * scale), text, style);

        if (Time.unscaledTime < hitMarkerUntil)
        {
            var marker = new GUIStyle(style) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(20 * scale) };
            marker.normal.textColor = new Color(1f, 0.3f, 0.25f);
            GUI.Label(new Rect(Screen.width * 0.5f - 20f, Screen.height * 0.5f - 20f, 40f, 40f), "x", marker);
        }
    }
}
