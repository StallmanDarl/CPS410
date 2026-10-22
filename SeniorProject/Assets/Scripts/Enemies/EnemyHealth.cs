using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 100;

    private int currentHealth;
    private bool isDead;

    private EnemyRespawner respawner;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void SetRespawner(EnemyRespawner owner)
    {
        respawner = owner;
    }

    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        Debug.Log(
            "Enemy took " + damage +
            " damage. Health: " + currentHealth
        );

        if (currentHealth <= 0)
            Die();
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log("Enemy died.");

        if (GameManager.Instance != null)
            GameManager.Instance.AddKnowledge(5);

        if (respawner != null)
            respawner.NotifyEnemyDefeated(gameObject);

        Destroy(gameObject);
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }

    public int GetMaxHealth()
    {
        return maxHealth;
    }

    public bool IsDead()
    {
        return isDead;
    }
}