using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Empujon cuerpo a cuerpo tipo Left 4 Dead: tecla Q, arco al frente,
// solo empuja sin quitar vida. Con animacion de golpe del arma y
// tambaleo del zombie al retroceder. Clase propia, no toca armas.
public class MeleeController : MonoBehaviour
{
    public float range = 2.2f;
    public float pushForce = 1.8f;
    public float cooldown = 0.55f;

    private float nextHitTime;
    private Camera playerCamera;
    private Transform weaponView;
    private Quaternion weaponRestRotation;
    private Vector3 weaponRestPosition;
    private bool swinging;

    private void Start()
    {
        playerCamera = GetComponentInChildren<Camera>();
        Transform found = transform.Find("Main Camera/ArmaVista");
        if (found == null)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
                if (child.name == "ArmaVista") { found = child; break; }
        }
        weaponView = found;
        if (weaponView != null)
        {
            weaponRestRotation = weaponView.localRotation;
            weaponRestPosition = weaponView.localPosition;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (!Input.GetKeyDown(KeyCode.Q)) return;
        if (Time.time < nextHitTime) return;
        nextHitTime = Time.time + cooldown;
        Hit();
        if (weaponView != null && !swinging) StartCoroutine(SwingWeapon());
    }

    // Animacion del golpe: el arma se va de lado y regresa.
    private IEnumerator SwingWeapon()
    {
        swinging = true;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.28f;
            float swing = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            weaponView.localRotation = weaponRestRotation *
                Quaternion.Euler(0f, -55f * swing, -25f * swing);
            weaponView.localPosition = weaponRestPosition +
                new Vector3(-0.18f * swing, -0.05f * swing, 0.12f * swing);
            yield return null;
        }
        weaponView.localRotation = weaponRestRotation;
        weaponView.localPosition = weaponRestPosition;
        swinging = false;
    }

    // Busca zombies en un arco al frente y los empuja tambaleandose.
    private void Hit()
    {
        Vector3 origin = transform.position + Vector3.up * 1.2f;
        Vector3 forward = playerCamera != null
            ? playerCamera.transform.forward : transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Collider[] hits = Physics.OverlapSphere(origin, range);
        HashSet<ZombieController> pushedZombies = new HashSet<ZombieController>();
        foreach (Collider col in hits)
        {
            if (col.transform.IsChildOf(transform)) continue;
            ZombieController zombieCtrl = col.GetComponentInParent<ZombieController>();
            if (zombieCtrl == null || !pushedZombies.Add(zombieCtrl)) continue;

            Vector3 toTarget = col.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude > 0.1f &&
                Vector3.Angle(forward, toTarget) > 70f) continue;

            Transform zombie = zombieCtrl.transform;
            Vector3 pushed = zombie.position + forward * pushForce;
            NavMeshAgent agent = zombie.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh) agent.Warp(pushed);
            else zombie.position = pushed;

            StartCoroutine(Stumble(zombie));
        }
    }

    // Tambaleo: el modelo se inclina hacia atras y se recupera.
    private IEnumerator Stumble(Transform zombie)
    {
        Transform model = zombie.childCount > 0 ? zombie.GetChild(0) : zombie;
        Quaternion rest = model.localRotation;
        float t = 0f;
        while (t < 1f && model != null)
        {
            t += Time.deltaTime / 0.45f;
            float tilt = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * -28f;
            model.localRotation = rest * Quaternion.Euler(tilt, 0f, 0f);
            yield return null;
        }
        if (model != null) model.localRotation = rest;
    }
}
