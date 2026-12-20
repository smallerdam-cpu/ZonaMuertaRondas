using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Zombie base: persigue al jugador por NavMesh, golpea barricadas y jugador.
// ZombiePool crea su cuerpo visual y lo reutiliza entre rondas.
[RequireComponent(typeof(NavMeshAgent))]
public class ZombieController : MonoBehaviour, IDamageable
{
    [Header("Combate")]
    [SerializeField] private float playerDamage = 10f; // Dano por golpe al jugador.
    [SerializeField] private float barricadeDamage = 15f; // Dano por golpe a barricada.
    [SerializeField] private float attackRange = 1.7f; // Distancia para golpear al jugador.
    [SerializeField] private float barricadeAttackRange = 2.6f; // Distancia para golpear barricada.
    [SerializeField] private float attackCooldown = 1f; // Segundos entre golpes.

    private NavMeshAgent agent; // Navegacion del zombie.
    private Transform playerTransform; // Jugador a perseguir.
    private PlayerHealth playerHealth; // Vida del jugador.
    private Renderer[] bodyRenderers; // Partes visuales para destello de dano.
    private Color[] originalColors; // Colores normales del cuerpo.
    private float currentHealth; // Vida actual.
    private float nextAttackTime; // Momento del siguiente golpe.
    private float nextPathUpdateTime; // Momento de recalcular ruta.
    private bool isDead; // True despues de morir.

    // Se avisa al morir indicando si el golpe final fue headshot.
    public event Action<ZombieController, bool> OnDied;

    // True si el zombie esta vivo y activo.
    public bool IsAlive
    {
        get { return !isDead && gameObject.activeInHierarchy; }
    }

    // Prepara referencias al crearse en el pool.
    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.radius = 0.35f;
        agent.height = 1.8f;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.9f;
        agent.autoBraking = false;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

        bodyRenderers = GetComponentsInChildren<Renderer>();
        originalColors = new Color[bodyRenderers.Length];

        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            originalColors[i] = bodyRenderers[i].material.color;
        }
    }

    // Activa el zombie en una posicion con vida y velocidad de la ronda.
    public bool Activate(Vector3 position, float health, float speed, Transform player)
    {
        StopAllCoroutines();
        isDead = false;
        currentHealth = health;
        playerTransform = player;
        playerHealth = player != null ? player.GetComponent<PlayerHealth>() : null;
        nextAttackTime = 0f;
        nextPathUpdateTime = 0f;

        transform.rotation = Quaternion.identity;
        gameObject.SetActive(true);
        SetCollidersEnabled(true);
        RestoreColors();

        agent.enabled = true;
        agent.speed = speed;

        // Busca el punto NavMesh valido mas cercano antes de colocar el agente.
        NavMeshHit navMeshHit;
        if (!NavMesh.SamplePosition(position, out navMeshHit, 5f, NavMesh.AllAreas))
        {
            Debug.LogWarning("Zombie sin NavMesh cercano en " + position);
            gameObject.SetActive(false);
            return false;
        }

        agent.Warp(navMeshHit.position);
        agent.isStopped = false;
        return true;
    }

    // Decide cada frame: golpear barricada, golpear jugador o perseguir.
    private void Update()
    {
        if (isDead || playerTransform == null || !agent.isOnNavMesh)
        {
            return;
        }

        Barricade blockingBarricade = FindBlockingBarricade();

        if (blockingBarricade != null)
        {
            agent.isStopped = true;
            FaceTarget(blockingBarricade.transform.position);
            TryAttackBarricade(blockingBarricade);
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        if (distanceToPlayer <= attackRange)
        {
            agent.isStopped = true;
            FaceTarget(playerTransform.position);
            TryAttackPlayer();
            return;
        }

        agent.isStopped = false;

        // Recalcular ruta 4 veces por segundo basta y ahorra CPU.
        if (Time.time >= nextPathUpdateTime)
        {
            nextPathUpdateTime = Time.time + 0.25f;
            agent.SetDestination(playerTransform.position);
        }
    }

    // Recibe dano de las armas y muere al llegar a cero.
    public void TakeDamage(float amount, Vector3 hitPoint, bool isHeadshot)
    {
        if (isDead || amount <= 0f)
        {
            return;
        }

        currentHealth -= amount;
        StartCoroutine(HitFlashRoutine());

        if (currentHealth <= 0f)
        {
            Die(isHeadshot);
        }
    }

    // Busca una barricada viva cercana que este entre zombie y jugador.
    private Barricade FindBlockingBarricade()
    {
        if (MapBootstrap.Instance == null)
        {
            return null;
        }

        foreach (Barricade barricade in MapBootstrap.Instance.Barricades)
        {
            if (barricade == null || barricade.IsBroken)
            {
                continue;
            }

            float distance = Vector3.Distance(transform.position, barricade.transform.position);

            if (distance > barricadeAttackRange)
            {
                continue;
            }

            Vector3 toBarricade = barricade.transform.position - transform.position;
            Vector3 toPlayer = playerTransform.position - transform.position;

            if (Vector3.Dot(toBarricade.normalized, toPlayer.normalized) > 0.5f)
            {
                return barricade;
            }
        }

        return null;
    }

    // Golpea la barricada si ya paso el tiempo entre ataques.
    private void TryAttackBarricade(Barricade barricade)
    {
        if (Time.time < nextAttackTime)
        {
            return;
        }

        nextAttackTime = Time.time + attackCooldown;
        barricade.TakeDamage(barricadeDamage);
    }

    // Golpea al jugador si ya paso el tiempo entre ataques.
    private void TryAttackPlayer()
    {
        if (Time.time < nextAttackTime || playerHealth == null)
        {
            return;
        }

        nextAttackTime = Time.time + attackCooldown;
        playerHealth.TakeDamage(playerDamage, playerTransform.position, false);
    }

    // Gira el zombie hacia su objetivo sin inclinarse.
    private void FaceTarget(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction),
                10f * Time.deltaTime);
        }
    }

    // Muere: cae, deja de bloquear y avisa al pool y a la economia.
    private void Die(bool wasHeadshot)
    {
        isDead = true;
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
        agent.enabled = false;
        SetCollidersEnabled(false);
        OnDied?.Invoke(this, wasHeadshot);
        StartCoroutine(DeathRoutine());
    }

    // Cae de espaldas y se desactiva para volver al pool.
    private IEnumerator DeathRoutine()
    {
        Quaternion startRotation = transform.rotation;
        Quaternion fallRotation = startRotation * Quaternion.Euler(-90f, 0f, 0f);
        float elapsed = 0f;

        while (elapsed < 0.35f)
        {
            elapsed += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(startRotation, fallRotation, elapsed / 0.35f);
            yield return null;
        }

        yield return new WaitForSeconds(1.2f);
        gameObject.SetActive(false);
    }

    // Destello rojo breve al recibir un disparo.
    private IEnumerator HitFlashRoutine()
    {
        SetColors(Color.red);
        yield return new WaitForSeconds(0.08f);
        RestoreColors();
    }

    // Aplica un color a todas las partes del cuerpo.
    private void SetColors(Color color)
    {
        foreach (Renderer bodyRenderer in bodyRenderers)
        {
            bodyRenderer.material.color = color;
        }
    }

    // Regresa el cuerpo a sus colores normales.
    private void RestoreColors()
    {
        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            bodyRenderers[i].material.color = originalColors[i];
        }
    }

    // Activa o desactiva colliders de cuerpo y cabeza.
    private void SetCollidersEnabled(bool enabled)
    {
        foreach (Collider bodyCollider in GetComponentsInChildren<Collider>())
        {
            bodyCollider.enabled = enabled;
        }
    }
}
