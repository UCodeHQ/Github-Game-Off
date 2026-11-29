using UnityEngine;

public readonly struct GunStats
{
    public readonly float Damage;
    public readonly float Interval;
    public readonly int Magazine;
    public readonly float Reload;
    public readonly bool Automatic;
    public readonly float Spread;
    public readonly float Recoil;
    public readonly float GuardDamage;
    public readonly float GuardInterval;
    public readonly float AimPitch;

    private GunStats(float damage, float interval, int magazine, float reload, bool automatic, float spread,
        float recoil, float guardDamage, float guardInterval, float aimPitch)
    {
        Damage = damage;
        Interval = interval;
        Magazine = magazine;
        Reload = reload;
        Automatic = automatic;
        Spread = spread;
        Recoil = recoil;
        GuardDamage = guardDamage;
        GuardInterval = guardInterval;
        AimPitch = aimPitch;
    }

    public static bool IsGun(CarryItem item)
    {
        return item && item.name is "Pistol" or "AR Rifle";
    }

    public static GunStats For(CarryItem item)
    {
        return item && item.name == "AR Rifle"
            ? new GunStats(20f, 0.11f, 30, 1.8f, true, 0.014f, 0.9f, 6f, 0.45f, -83f)
            : new GunStats(34f, 0.22f, 12, 1.3f, false, 0.006f, 2.2f, 8f, 0.9f, -82f);
    }

    public static Vector3 Muzzle(CarryItem item, Vector3 direction)
    {
        Renderer[] renderers = item.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return item.transform.position;
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        Vector3 size = bounds.extents;
        float reach = Mathf.Abs(direction.x) * size.x + Mathf.Abs(direction.y) * size.y + Mathf.Abs(direction.z) * size.z;
        return bounds.center + direction * reach;
    }
}
