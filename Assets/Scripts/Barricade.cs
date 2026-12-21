using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Barricada de tablas que bloquea una entrada.
// Los zombies la golpearan despues; el jugador podra repararla con dinero.
public class Barricade : MonoBehaviour
{
    [SerializeField] private float maxHealth = 300f; // Vida total de la barricada.

    private readonly List<GameObject> planks = new List<GameObject>(); // Tablas visuales.
    private BoxCollider boxCollider; // Collider que bloquea el paso.
    private NavMeshObstacle navMeshObstacle; // Hueco en NavMesh para que no la atraviesen.
    private float currentHealth; // Vida actual.

    // Vida actual de la barricada.
    public float CurrentHealth
    {
        get { return currentHealth; }
    }

    // True cuando la barricada ya no bloquea.
    public bool IsBroken
    {
        get { return currentHealth <= 0f; }
    }

    // Prepara vida y referencias al crear la barricada.
    private void Awake()
    {
        currentHealth = maxHealth;
        boxCollider = GetComponent<BoxCollider>();
        navMeshObstacle = GetComponent<NavMeshObstacle>();
    }

    // Registra una tabla visual creada por MapBootstrap.
    public void RegisterPlank(GameObject plank)
    {
        if (plank != null && !planks.Contains(plank))
        {
            planks.Add(plank);
        }
    }

    // Recibe dano, oculta tablas segun la vida y abre el paso al romperse.
    public void TakeDamage(float amount)
    {
        if (IsBroken || amount <= 0f)
        {
            return;
        }

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (AudioManager.Instance != null)
        {
            if (IsBroken) AudioManager.Instance.BarricadeBreak();
            else AudioManager.Instance.BarricadeHit();
        }
        UpdatePlanks();
        UpdateBlocking();
    }

    // Repara la barricada hasta su vida maxima.
    public void RepairFull()
    {
        currentHealth = maxHealth;
        UpdatePlanks();
        UpdateBlocking();
    }

    // Muestra tablas en proporcion a la vida restante.
    private void UpdatePlanks()
    {
        float healthPercent = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        int visiblePlanks = Mathf.CeilToInt(planks.Count * healthPercent);

        for (int i = 0; i < planks.Count; i++)
        {
            planks[i].SetActive(i < visiblePlanks);
        }
    }

    // Activa o desactiva bloqueo fisico y de NavMesh segun la vida.
    private void UpdateBlocking()
    {
        bool blocks = !IsBroken;

        if (boxCollider != null)
        {
            boxCollider.enabled = blocks;
        }

        if (navMeshObstacle != null)
        {
            navMeshObstacle.enabled = blocks;
        }
    }
}
