using System.Collections.Generic;
using UnityEngine;

// Arma visible en la mano derecha en tercera persona. Clase propia:
// sigue el arma equipada en WeaponController sin tocar su logica.
public class HandWeaponController : MonoBehaviour
{
    [SerializeField] private GameObject playerModel; // Modelo del jugador.
    [SerializeField] private WeaponController weaponController; // Arma equipada.

    private readonly Dictionary<WeaponType, GameObject> models =
        new Dictionary<WeaponType, GameObject>();

    // Crea las 5 armas bajo el hueso de la mano derecha, ocultas.
    private void Awake()
    {
        if (playerModel == null) return;
        Animator animator = playerModel.GetComponentInChildren<Animator>();
        if (animator == null) return;
        Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (hand == null) return;

        Crear(WeaponType.Pistola, "Armas/PROP_01_Pistol", hand);
        Crear(WeaponType.Subfusil, "Armas/PROP_04_SMG", hand);
        Crear(WeaponType.Rifle, "Armas/PROP_06_AssaultRifle", hand);
        Crear(WeaponType.Escopeta, "Armas/PROP_08_Shotgun", hand);
        Crear(WeaponType.Francotirador, "Armas/PROP_09_SniperRifle", hand);
    }

    // Instancia un arma en la mano con escala y giro de agarre.
    private void Crear(WeaponType type, string path, Transform hand)
    {
        GameObject prefab = Resources.Load<GameObject>(path);
        if (prefab == null) return;
        GameObject model = Instantiate(prefab, hand);
        model.transform.localPosition = new Vector3(0f, 0.02f, 0.04f);
        model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        model.transform.localScale = Vector3.one * 2.5f;
        foreach (Collider c in model.GetComponentsInChildren<Collider>()) c.enabled = false;
        model.SetActive(false);
        models[type] = model;
    }

    // Muestra solo el arma equipada y solo con el modelo visible.
    private void Update()
    {
        bool visible = playerModel != null && playerModel.activeInHierarchy;
        foreach (KeyValuePair<WeaponType, GameObject> pair in models)
            pair.Value.SetActive(visible && weaponController != null &&
                pair.Key == weaponController.CurrentWeaponType);
    }
}
