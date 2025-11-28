using UnityEngine;
using Fusion;

public class Projectile : MonoBehaviour
{
    private Transform target;
    private int damage;
    private HeroStats attacker;
    private float speed;
    private bool isAuthoritative; // Define se este projétil causa dano (Server) ou é só visual (Clients)

    private bool isSetup = false;

    public void Setup(Transform targetTransform, int damageAmount, HeroStats attackerStats, float projectileSpeed, bool authoritative)
    {
        this.target = targetTransform;
        this.damage = damageAmount;
        this.attacker = attackerStats;
        this.speed = projectileSpeed;
        this.isAuthoritative = authoritative;
        this.isSetup = true;
        
        // Destroi depois de 5s por segurança
        Destroy(gameObject, 5f);
    }

    void Start()
    {
        // Segurança: Se o Setup não for chamado em 0.1s, destrói (provavelmente erro de configuração)
        Invoke(nameof(CheckSetup), 0.1f);
    }

    void CheckSetup()
    {
        if (!isSetup)
        {
            Debug.LogWarning($"[Projectile] {gameObject.name} foi instanciado mas Setup() não foi chamado! Verifique se o script Projectile está no Prefab e se GetComponent funcionou.");
            Destroy(gameObject);
        }
    }

    void Update()
    {
        if (!isSetup) return;

        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        // Ajusta alvo para o centro do corpo (assumindo pivô no pé)
        Vector3 targetPos = target.position + Vector3.up * 1.0f;
        
        Vector3 dir = (targetPos - transform.position).normalized;
        float step = speed * Time.deltaTime;

        transform.position += dir * step;
        transform.LookAt(targetPos);

        if (Vector3.Distance(transform.position, targetPos) < 0.5f)
        {
            Hit();
        }
    }

    void Hit()
    {
        // Apenas o servidor (ou autoridade) aplica o dano
        if (isAuthoritative && target != null)
        {
            HeroStats targetStats = target.GetComponent<HeroStats>();
            if (targetStats != null)
            {
                // Aplica dano
                targetStats.TakeDamage(damage, attacker);

                // Aplica efeitos de contato (Mana, Lifesteal) no Atacante
                if (attacker != null)
                {
                    attacker.NotifyDealtDamage(targetStats, damage);

                    attacker.AddMana(5);

                    if (attacker.lifeSteal > 0)
                    {
                        int healAmount = Mathf.CeilToInt(damage * (attacker.lifeSteal / 100f));
                        if (healAmount > 0) attacker.Heal(healAmount);
                    }
                }
            }
        }

        // Aqui poderíamos instanciar uma partícula de impacto
        Destroy(gameObject);
    }
}
