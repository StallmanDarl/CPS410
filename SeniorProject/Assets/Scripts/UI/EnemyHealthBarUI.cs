using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBarUI : MonoBehaviour
{
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, 0f);

    private Camera mainCamera;

    private void Start()
    {
        mainCamera = Camera.main;

        if (enemyHealth == null)
            enemyHealth = GetComponentInParent<EnemyHealth>();

        if (healthSlider != null && enemyHealth != null)
        {
            healthSlider.minValue = 0;
            healthSlider.maxValue = enemyHealth.GetMaxHealth();
            healthSlider.interactable = false;
        }
    }

    private void LateUpdate()
    {
        if (enemyHealth == null || healthSlider == null)   
            return;

        healthSlider.value = enemyHealth.GetCurrentHealth();

        if (target != null)
            transform.position = target.position + offset;

        if (mainCamera != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - mainCamera.transform.position);
        }
    }
}
