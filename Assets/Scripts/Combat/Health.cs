using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class Health : MonoBehaviour
{
    public float maximum = 100f;

    public float Current { get; private set; }
    public bool Dead => Current <= 0f;
    public float Fraction => maximum > 0f ? Current / maximum : 0f;
    public event Action<float, Transform> Damaged;
    public event Action Died;

    private void Awake()
    {
        Current = maximum;
    }

    public void Damage(float amount, Transform source)
    {
        if (Dead || amount <= 0f)
            return;
        Current = Mathf.Max(0f, Current - amount);
        Damaged?.Invoke(amount, source);
        if (Dead)
            Died?.Invoke();
    }

    public static Health Find(Collider collider)
    {
        if (!collider)
            return null;
        var health = collider.GetComponentInParent<Health>();
        if (health)
            return health;
        var crew = collider.GetComponentInParent<FirstPersonCrew>();
        return crew ? crew.CurrentHealth : null;
    }
}
