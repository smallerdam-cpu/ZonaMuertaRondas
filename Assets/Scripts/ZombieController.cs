using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Tipos de zombie: normal y especiales originales.
public enum ZombieType
{
    Normal,
    Corredor,
    Bruto,
    Saltador,
    Escupidor,
    Explosivo,
    Jefe
}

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
    private float maxHealth; // Vida maxima de esta activacion.
    private GameObject healthBarRoot; // Barra de vida sobre la cabeza.
    private Transform healthBarFill; // Relleno que se acorta con el dano.
    private Renderer healthBarFillRenderer; // Color del relleno segun vida.
    private float nextAttackTime; // Momento del siguiente golpe.
    private float nextPathUpdateTime; // Momento de recalcular ruta.
    private bool isDead; // True despues de morir.
    private ZombieType zombieType; // Tipo actual segun la ronda.
    private GameObject spitProjectile; // Proyectil reutilizable del Escupidor.
    private float nextSpecialTime; // Momento de la siguiente habilidad especial.
    private bool isLeaping; // True mientras el Saltador esta en el aire.
    private float nextBossSummonTime; // Momento en que el Jefe invoca corredores.
    private bool isCharging; // True mientras el Jefe embiste.
    private Animator animator; // Animaciones del modelo real.
    private float nextHitAnimTime; // Limita la animacion de golpe recibido.
    private Color[] baseColors; // Colores originales del modelo.

    // Se avisa al morir indicando si el golpe final fue headshot.
    public event Action<ZombieController, ZombieType, bool> OnDied;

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

        animator = GetComponentInChildren<Animator>();
        bodyRenderers = GetComponentsInChildren<Renderer>();
        originalColors = new Color[bodyRenderers.Length];
        baseColors = new Color[bodyRenderers.Length];

        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            baseColors[i] = bodyRenderers[i].material.color;
            originalColors[i] = baseColors[i];
        }

        CreateSpitProjectile();
        // Sin barra de vida: el dano se ve con numeros flotantes.
    }

    // Crea la barra de vida flotante sobre la cabeza.
    // Fondo oscuro y relleno de color, sin colliders y sin raycast.
    private void CreateHealthBar()
    {
        healthBarRoot = new GameObject("BarraVida");
        healthBarRoot.transform.SetParent(transform);
        healthBarRoot.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        healthBarRoot.transform.localRotation = Quaternion.identity;
        healthBarRoot.transform.localScale = Vector3.one;

        CreateHealthBarQuad(
            "Fondo",
            new Vector3(0f, 0f, 0f),
            new Vector3(1.04f, 0.16f, 1f),
            new Color(0.08f, 0.08f, 0.08f));

        GameObject fill = CreateHealthBarQuad(
            "Relleno",
            new Vector3(0f, 0f, -0.01f),
            new Vector3(1f, 0.11f, 1f),
            new Color(0.25f, 0.9f, 0.3f));

        healthBarFill = fill.transform;
        healthBarFillRenderer = fill.GetComponent<Renderer>();
        healthBarRoot.SetActive(false);
    }

    // Crea un quad de la barra de vida con color plano.
    private GameObject CreateHealthBarQuad(
        string objectName, Vector3 localPosition, Vector3 localScale, Color color)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = objectName;
        quad.transform.SetParent(healthBarRoot.transform);
        quad.transform.localPosition = localPosition;
        quad.transform.localRotation = Quaternion.identity;
        quad.transform.localScale = localScale;
        quad.layer = LayerMask.NameToLayer("Ignore Raycast");

        Collider quadCollider = quad.GetComponent<Collider>();
        if (quadCollider != null)
        {
            Destroy(quadCollider);
        }

        Renderer quadRenderer = quad.GetComponent<Renderer>();
        if (quadRenderer != null)
        {
            Shader shader = Shader.Find("Unlit/Color");
            Material material = new Material(shader != null ? shader : Shader.Find("Standard"));
            material.color = color;
            quadRenderer.sharedMaterial = material;
            quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            quadRenderer.receiveShadows = false;
        }

        return quad;
    }

    // Actualiza largo y color de la barra segun la vida restante.
    // Se muestra al recibir dano; el Jefe la trae siempre visible.
    private void UpdateHealthBar()
    {
        return; // Barra de vida retirada.
        #pragma warning disable CS0162
        if (healthBarRoot == null)
        {
            return;
        }

        float fraction = maxHealth > 0f
            ? Mathf.Clamp01(currentHealth / maxHealth)
            : 0f;

        bool show = !isDead && (fraction < 1f || zombieType == ZombieType.Jefe);
        healthBarRoot.SetActive(show);

        if (!show)
        {
            return;
        }

        healthBarFill.localScale = new Vector3(fraction, 0.11f, 1f);
        healthBarFill.localPosition = new Vector3(-(1f - fraction) * 0.5f, 0f, -0.01f);

        if (healthBarFillRenderer != null)
        {
            healthBarFillRenderer.material.color = Color.Lerp(
                new Color(0.9f, 0.15f, 0.1f),
                new Color(0.25f, 0.9f, 0.3f),
                fraction);
        }
    }

    // La barra siempre mira a la camara del jugador.
    private void LateUpdate()
    {
        if (healthBarRoot == null || !healthBarRoot.activeInHierarchy)
        {
            return;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            healthBarRoot.transform.rotation = mainCamera.transform.rotation;
        }
    }

    // Crea el proyectil reutilizable del Escupidor.
    private void CreateSpitProjectile()
    {
        spitProjectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        spitProjectile.name = "Escupitajo";
        spitProjectile.transform.localScale = Vector3.one * 0.16f;
        spitProjectile.layer = LayerMask.NameToLayer("Ignore Raycast");

        Collider projectileCollider = spitProjectile.GetComponent<Collider>();
        if (projectileCollider != null)
        {
            Destroy(projectileCollider);
        }

        Renderer projectileRenderer = spitProjectile.GetComponent<Renderer>();
        if (projectileRenderer != null)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.color = new Color(0.3f, 0.9f, 0.25f);
            projectileRenderer.sharedMaterial = material;
        }

        spitProjectile.SetActive(false);
    }

    // Activa el zombie en una posicion con vida y velocidad de la ronda.
    public bool Activate(Vector3 position, float health, float speed, Transform player, ZombieType type)
    {
        // Activar primero: el zombie nace inactivo en el pool y su Awake
        // todavia no corrio, asi que agente y renderers aun no existen.
        gameObject.SetActive(true);
        StopAllCoroutines();
        isDead = false;
        zombieType = type;
        currentHealth = health;
        isLeaping = false;
        nextSpecialTime = Time.time + 2f;
        nextBossSummonTime = Time.time + 15f;
        isCharging = false;
        ConfigureType(ref currentHealth, ref speed);
        maxHealth = currentHealth;
        UpdateHealthBar();
        playerTransform = player;
        playerHealth = player != null ? player.GetComponent<PlayerHealth>() : null;
        nextAttackTime = 0f;
        nextPathUpdateTime = 0f;

        transform.rotation = Quaternion.identity;
        SetCollidersEnabled(true);
        RestoreColors();
        ResetAnimator(speed);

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
        if (AudioManager.Instance != null && UnityEngine.Random.value < 0.35f)
        {
            if (zombieType == ZombieType.Jefe || zombieType == ZombieType.Bruto)
            {
                AudioManager.Instance.BossRoar();
            }
            else if (UnityEngine.Random.value < 0.5f)
            {
                AudioManager.Instance.ZombieGroan();
            }
            else
            {
                AudioManager.Instance.ZombieGrowl();
            }
        }
        return true;
    }

    // Ajusta escala, color, vida, velocidad y dano segun el tipo.
    private void ConfigureType(ref float health, ref float speed)
    {
        playerDamage = 10f;
        barricadeDamage = 15f;
        transform.localScale = Vector3.one;
        Color tint = Color.white; // Normal: colores originales del modelo.

        switch (zombieType)
        {
            case ZombieType.Corredor:
                health *= 0.65f;
                speed *= 1.65f;
                transform.localScale = Vector3.one * 0.92f;
                tint = new Color(1.2f, 1.15f, 0.45f);
                break;
            case ZombieType.Bruto:
                health *= 4f;
                speed *= 0.62f;
                playerDamage = 25f;
                barricadeDamage = 35f;
                transform.localScale = Vector3.one * 1.35f;
                tint = new Color(1.25f, 0.45f, 0.4f);
                break;
            case ZombieType.Saltador:
                health *= 0.85f;
                speed *= 1.15f;
                transform.localScale = Vector3.one * 0.9f;
                tint = new Color(0.85f, 0.55f, 1.25f);
                break;
            case ZombieType.Escupidor:
                health *= 0.9f;
                speed *= 0.9f;
                tint = new Color(0.45f, 1.15f, 1.05f);
                break;
            case ZombieType.Jefe:
                health *= 10f;
                speed *= 0.85f;
                playerDamage = 40f;
                barricadeDamage = 80f;
                transform.localScale = Vector3.one * 1.8f;
                tint = new Color(0.22f, 0.22f, 0.28f);
                break;
            case ZombieType.Explosivo:
                health *= 0.9f;
                speed *= 1.15f;
                // Gordo: ancho de panza, listo para reventar.
                transform.localScale = new Vector3(1.45f, 1.05f, 1.45f);
                tint = new Color(0.55f, 1.3f, 0.35f);
                break;
        }

        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            // Tinte como multiplicador: el especial se distingue sin
            // borrar los colores de ropa y piel del modelo.
            originalColors[i] = baseColors[i] * tint;
            bodyRenderers[i].material.color = originalColors[i];
        }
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

        if (TryUseSpecialAbility(distanceToPlayer))
        {
            return;
        }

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

    // Usa la habilidad del tipo especial si toca. True si consumio el frame.
    private bool TryUseSpecialAbility(float distanceToPlayer)
    {
        if (isLeaping || isCharging)
        {
            return true;
        }

        if (zombieType == ZombieType.Jefe)
        {
            return TryBossAbilities(distanceToPlayer);
        }

        if (zombieType == ZombieType.Explosivo && distanceToPlayer <= 2f)
        {
            Die(false);
            return true;
        }

        if (Time.time < nextSpecialTime)
        {
            return false;
        }

        if (zombieType == ZombieType.Saltador && distanceToPlayer >= 4f && distanceToPlayer <= 8f)
        {
            nextSpecialTime = Time.time + 5f;
            StartCoroutine(LeapRoutine());
            return true;
        }

        if (zombieType == ZombieType.Escupidor && distanceToPlayer <= 11f && distanceToPlayer > attackRange)
        {
            agent.isStopped = true;
            FaceTarget(playerTransform.position);
            nextSpecialTime = Time.time + 2.5f;
            StartCoroutine(SpitRoutine());
            return true;
        }

        return false;
    }

    // Habilidades del Jefe: golpe de suelo, embestida e invocacion.
    private bool TryBossAbilities(float distanceToPlayer)
    {
        if (Time.time >= nextBossSummonTime)
        {
            nextBossSummonTime = Time.time + 18f;
            SummonRunners();
        }

        if (Time.time < nextSpecialTime)
        {
            return false;
        }

        if (distanceToPlayer <= 3.5f)
        {
            nextSpecialTime = Time.time + 6f;
            GroundSlam();
            return true;
        }

        if (distanceToPlayer >= 7f && distanceToPlayer <= 16f)
        {
            nextSpecialTime = Time.time + 8f;
            StartCoroutine(ChargeRoutine());
            return true;
        }

        return false;
    }

    // Golpe de suelo del Jefe: dano en area si estas cerca.
    private void GroundSlam()
    {
        PlayAttackAnimation();
        agent.isStopped = true;
        FaceTarget(playerTransform.position);

        float distance = Vector3.Distance(transform.position, playerTransform.position);
        if (distance <= 5f && playerHealth != null)
        {
            float damage = 10f + 20f * (1f - distance / 5f);
            playerHealth.TakeDamage(damage, playerTransform.position, false);
        }
    }

    // Embestida recta del Jefe hacia donde estaba el jugador.
    private IEnumerator ChargeRoutine()
    {
        isCharging = true;
        agent.enabled = false;

        Vector3 direction = playerTransform.position - transform.position;
        direction.y = 0f;
        direction.Normalize();
        transform.rotation = Quaternion.LookRotation(direction);

        float elapsed = 0f;
        bool hitPlayer = false;

        while (elapsed < 0.85f)
        {
            elapsed += Time.deltaTime;
            transform.position += direction * 10f * Time.deltaTime;

            if (!hitPlayer &&
                Vector3.Distance(transform.position, playerTransform.position) <= 2f &&
                playerHealth != null)
            {
                hitPlayer = true;
                playerHealth.TakeDamage(30f, playerTransform.position, false);
            }

            yield return null;
        }

        agent.enabled = true;
        NavMeshHit navMeshHit;
        if (NavMesh.SamplePosition(transform.position, out navMeshHit, 4f, NavMesh.AllAreas))
        {
            agent.Warp(navMeshHit.position);
        }

        isCharging = false;
    }

    // El Jefe invoca tres corredores desde los spawns.
    private void SummonRunners()
    {
        if (ZombiePool.Instance == null)
        {
            return;
        }

        for (int i = 0; i < 3; i++)
        {
            ZombiePool.Instance.SpawnZombie(ZombieType.Corredor, 100f, 2.4f);
        }
    }

    // Salto en arco del Saltador hacia la posicion del jugador.
    private IEnumerator LeapRoutine()
    {
        isLeaping = true;
        agent.enabled = false;

        Vector3 startPosition = transform.position;
        Vector3 targetPosition = playerTransform.position;
        float duration = 0.7f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            Vector3 position = Vector3.Lerp(startPosition, targetPosition, progress);
            position.y += Mathf.Sin(progress * Mathf.PI) * 1.6f;
            transform.position = position;
            yield return null;
        }

        transform.position = targetPosition;
        agent.enabled = true;

        NavMeshHit navMeshHit;
        if (NavMesh.SamplePosition(targetPosition, out navMeshHit, 3f, NavMesh.AllAreas))
        {
            agent.Warp(navMeshHit.position);
        }

        if (Vector3.Distance(transform.position, playerTransform.position) <= 2f && playerHealth != null)
        {
            playerHealth.TakeDamage(15f, playerTransform.position, false);
        }

        isLeaping = false;
    }

    // Escupitajo del Escupidor hacia el jugador.
    private IEnumerator SpitRoutine()
    {
        if (spitProjectile == null)
        {
            yield break;
        }

        Vector3 startPosition = transform.position + Vector3.up * 1.6f;
        Vector3 targetPosition = playerTransform.position + Vector3.up * 1.2f;
        float duration = Mathf.Max(0.25f, Vector3.Distance(startPosition, targetPosition) / 12f);
        float elapsed = 0f;

        spitProjectile.transform.position = startPosition;
        spitProjectile.SetActive(true);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            Vector3 position = Vector3.Lerp(startPosition, targetPosition, progress);
            position.y += Mathf.Sin(progress * Mathf.PI) * 0.8f;
            spitProjectile.transform.position = position;
            EffectsManager.Instance.Radioactive(position, 2);
            yield return null;
        }

        spitProjectile.SetActive(false);
        EffectsManager.Instance.Radioactive(spitProjectile.transform.position, 25);
        if (AudioManager.Instance != null) AudioManager.Instance.ZombieSpit();

        if (Vector3.Distance(spitProjectile.transform.position, playerTransform.position + Vector3.up) <= 1.4f &&
            playerHealth != null)
        {
            playerHealth.TakeDamage(12f, playerTransform.position, false);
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
        if (zombieType == ZombieType.Escupidor || zombieType == ZombieType.Explosivo)
        {
            EffectsManager.Instance.Radioactive(hitPoint, isHeadshot ? 22 : 12);
        }
        else
        {
            EffectsManager.Instance.Blood(hitPoint, isHeadshot ? 26 : 14);
        }
        if (AudioManager.Instance != null) AudioManager.Instance.ZombieHurt();
        UpdateHealthBar();
        StartCoroutine(HitFlashRoutine());

        if (currentHealth > 0f && Time.time >= nextHitAnimTime && animator != null)
        {
            nextHitAnimTime = Time.time + 0.45f;
            animator.SetTrigger("Golpe");
        }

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
        PlayAttackAnimation();
        if (AudioManager.Instance != null) AudioManager.Instance.ZombieAttack();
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
        PlayAttackAnimation();
        if (AudioManager.Instance != null) AudioManager.Instance.ZombieAttack();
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
        UpdateHealthBar();
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
        agent.enabled = false;
        SetCollidersEnabled(false);
        Vector3 effectPosition = transform.position + Vector3.up * 1.1f;
        if (zombieType == ZombieType.Explosivo)
        {
            EffectsManager.Instance.Explosion(effectPosition);
            EffectsManager.Instance.Radioactive(effectPosition, 45);
            if (AudioManager.Instance != null) AudioManager.Instance.Explosion();
        }
        else if (zombieType == ZombieType.Escupidor)
        {
            EffectsManager.Instance.Radioactive(effectPosition, 40);
        }
        else
        {
            EffectsManager.Instance.Blood(effectPosition, 35);
        }
        if (AudioManager.Instance != null) AudioManager.Instance.ZombieDeath();
        if (zombieType == ZombieType.Explosivo && playerHealth != null)
        {
            float explosionDistance = Vector3.Distance(transform.position, playerTransform.position);
            if (explosionDistance <= 4f)
            {
                float explosionDamage = 10f + 25f * (1f - explosionDistance / 4f);
                playerHealth.TakeDamage(explosionDamage, playerTransform.position, false);
            }
        }

        if (animator != null)
        {
            animator.SetBool("Corriendo", false);
            animator.SetTrigger("Morir");
        }

        OnDied?.Invoke(this, zombieType, wasHeadshot);
        StartCoroutine(DeathRoutine());
    }

    // Baja el cuerpo al suelo durante la animacion de muerte:
    // el clip deja el modelo flotando sobre el piso.
    private IEnumerator DeathRoutine()
    {
        Vector3 startPosition = transform.position;
        Vector3 groundPosition = startPosition + Vector3.down * 0.55f * transform.localScale.y;
        float elapsed = 0f;

        while (elapsed < 0.6f)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(
                startPosition, groundPosition, Mathf.Clamp01(elapsed / 0.6f));
            yield return null;
        }

        yield return new WaitForSeconds(1.2f);
        gameObject.SetActive(false);
    }

    // Reinicia el Animator al reutilizar el zombie del pool.
    private void ResetAnimator(float speed)
    {
        // El modelo visible cambia segun el tipo (Polyy): buscar el
        // Animator del modelo ACTIVO, no el primero apagado del pool.
        animator = null;
        foreach (Animator candidate in GetComponentsInChildren<Animator>(true))
        {
            if (candidate.gameObject.activeInHierarchy)
            {
                animator = candidate;
                break;
            }
        }
        if (animator == null)
        {
            return;
        }

        animator.enabled = true;
        animator.Rebind();
        animator.ResetTrigger("Atacar");
        animator.ResetTrigger("Golpe");
        animator.ResetTrigger("Morir");
        animator.SetBool("Corriendo", speed >= 3f);
        animator.Play("walk_loop", 0, 0f);
    }

    // Dispara la animacion de ataque.
    private void PlayAttackAnimation()
    {
        if (animator != null && !isDead)
        {
            animator.SetTrigger("Atacar");
        }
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
