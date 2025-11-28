using UnityEngine;
using Fusion;

public class GenericUltimate : BaseUltimate
{
    [Header("Generic Ultimate Settings")]
    public int damageMultiplier = 3;
    public float healPercentage = 0.2f;

    public override void ExecuteUltimate(Transform target)
    {
        if (ownerStats == null || target == null) return;

        HeroStats targetStats = target.GetComponent<HeroStats>();
        if (targetStats != null)
        {
            // Causa dano massivo
            int ultDamage = ownerStats.attackDamage * damageMultiplier;
            targetStats.TakeDamage(ultDamage, ownerStats);
            
            // Cura o usuário
            int healAmount = Mathf.CeilToInt(ownerStats.maxHealth * healPercentage);
            ownerStats.Heal(healAmount);

            Debug.Log($"{gameObject.name} executou GenericUltimate em {target.name}!");
        }
    }
}
