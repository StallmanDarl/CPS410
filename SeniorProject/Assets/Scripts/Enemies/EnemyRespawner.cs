using System.Collections;
using UnityEngine;

public class EnemyRespawner : MonoBehaviour
{
    [Header("Respawning")]
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private float respawnDelay = 5f;

    private GameObject currentEnemy;
    private bool waitingToRespawn;

    private void Start()
    {
        SpawnEnemy();
    }

    private void SpawnEnemy()
    {
        if (enemyPrefab == null)
        {
            Debug.LogWarning(
                "EnemyRespawner has no enemy prefab assigned."
            );
            return;
        }

        currentEnemy = Instantiate(
            enemyPrefab,
            transform.position,
            transform.rotation
        );

        EnemyHealth health =
            currentEnemy.GetComponent<EnemyHealth>();

        if (health != null)
            health.SetRespawner(this);
        else
            Debug.LogWarning(
                "Enemy prefab is missing EnemyHealth."
            );
    }

    public void NotifyEnemyDefeated(GameObject enemy)
    {
        if (enemy != currentEnemy || waitingToRespawn)
            return;

        currentEnemy = null;
        StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator RespawnAfterDelay()
    {
        waitingToRespawn = true;

        yield return new WaitForSeconds(respawnDelay);

        SpawnEnemy();

        waitingToRespawn = false;
    }
}