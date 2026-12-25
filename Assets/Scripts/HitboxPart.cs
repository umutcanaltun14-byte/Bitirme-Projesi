using UnityEngine;

public enum HitZone
{
    Head,
    Body,
    Legs
}

public class HitboxPart : MonoBehaviour
{
    public HitZone zone = HitZone.Body;
    public int damageAmount = 34;
    public HealthComponent ownerHealth;

    void Awake()
    {
        if (ownerHealth == null)
        {
            ownerHealth = GetComponentInParent<HealthComponent>();
        }
    }
}
