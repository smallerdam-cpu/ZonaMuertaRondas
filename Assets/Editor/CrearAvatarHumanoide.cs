// Crea un Avatar Humanoid para modelos GLB con huesos Mixamo (mixamorig:*).
// Va en Assets/Editor. No va en ningun GameObject.
// Uso: selecciona el zombie en el Hierarchy y menu ZonaMuerta > Crear Avatar Humanoid.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class CrearAvatarHumanoide
{
    // Mapa hueso humano de Unity -> nombre Mixamo del modelo.
    static readonly Dictionary<string, string> Mapa = new Dictionary<string, string>
    {
        { "Hips", "mixamorig:Hips" },
        { "Spine", "mixamorig:Spine" },
        { "Chest", "mixamorig:Spine1" },
        { "UpperChest", "mixamorig:Spine2" },
        { "Neck", "mixamorig:Neck" },
        { "Head", "mixamorig:Head" },
        { "LeftShoulder", "mixamorig:LeftShoulder" },
        { "LeftUpperArm", "mixamorig:LeftArm" },
        { "LeftLowerArm", "mixamorig:LeftForeArm" },
        { "LeftHand", "mixamorig:LeftHand" },
        { "RightShoulder", "mixamorig:RightShoulder" },
        { "RightUpperArm", "mixamorig:RightArm" },
        { "RightLowerArm", "mixamorig:RightForeArm" },
        { "RightHand", "mixamorig:RightHand" },
        { "LeftUpperLeg", "mixamorig:LeftUpLeg" },
        { "LeftLowerLeg", "mixamorig:LeftLeg" },
        { "LeftFoot", "mixamorig:LeftFoot" },
        { "LeftToes", "mixamorig:LeftToeBase" },
        { "RightUpperLeg", "mixamorig:RightUpLeg" },
        { "RightLowerLeg", "mixamorig:RightLeg" },
        { "RightFoot", "mixamorig:RightFoot" },
        { "RightToes", "mixamorig:RightToeBase" },
    };

    [MenuItem("ZonaMuerta/Crear Avatar Humanoid")]
    static void Crear()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null)
        {
            Debug.LogError("Selecciona primero el zombie en el Hierarchy.");
            return;
        }

        // Esqueleto completo con la pose actual (T-pose del modelo).
        Transform[] todos = root.GetComponentsInChildren<Transform>(true);
        List<SkeletonBone> esqueleto = new List<SkeletonBone>();
        foreach (Transform t in todos)
        {
            SkeletonBone hueso = new SkeletonBone();
            hueso.name = t.name;
            hueso.position = t.localPosition;
            hueso.rotation = t.localRotation;
            hueso.scale = t.localScale;
            esqueleto.Add(hueso);
        }

        // Huesos humanos mapeados a los nombres Mixamo.
        List<HumanBone> humanos = new List<HumanBone>();
        foreach (KeyValuePair<string, string> par in Mapa)
        {
            HumanBone hueso = new HumanBone();
            hueso.humanName = par.Key;
            hueso.boneName = par.Value;
            hueso.limit.useDefaultValues = true;
            humanos.Add(hueso);
        }

        HumanDescription descripcion = new HumanDescription();
        descripcion.skeleton = esqueleto.ToArray();
        descripcion.human = humanos.ToArray();
        descripcion.upperArmTwist = 0.5f;
        descripcion.lowerArmTwist = 0.5f;
        descripcion.upperLegTwist = 0.5f;
        descripcion.lowerLegTwist = 0.5f;
        descripcion.armStretch = 0.05f;
        descripcion.legStretch = 0.05f;
        descripcion.feetSpacing = 0f;
        descripcion.hasTranslationDoF = false;

        Avatar avatar = AvatarBuilder.BuildHumanAvatar(root, descripcion);
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
        {
            Debug.LogError("No se pudo crear el Avatar Humanoid de " + root.name);
            return;
        }

        avatar.name = root.name + "Avatar";
        string ruta = "Assets/Animations/" + root.name + "Avatar.asset";
        AssetDatabase.CreateAsset(avatar, ruta);
        AssetDatabase.SaveAssets();

        Animator animator = root.GetComponent<Animator>();
        if (animator != null)
        {
            animator.avatar = avatar;
            EditorUtility.SetDirty(root);
        }

        Debug.Log("Avatar creado y asignado: " + ruta);
    }

    [MenuItem("ZonaMuerta/Crear Avatares de ZombiesPolyy")]
    static void CrearTodos()
    {
        // Crea el Avatar de cada GLB en Assets/Models/ZombiesPolyy de una vez.
        string[] guids = AssetDatabase.FindAssets("", new[] { "Assets/Models/ZombiesPolyy" });
        int creados = 0;
        foreach (string guid in guids)
        {
            string rutaAsset = AssetDatabase.GUIDToAssetPath(guid);
            if (!rutaAsset.EndsWith(".glb")) continue;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaAsset);
            if (prefab == null) continue;

            string rutaAvatar = "Assets/Animations/" + prefab.name + "Avatar.asset";
            if (AssetDatabase.LoadAssetAtPath<Avatar>(rutaAvatar) != null) continue;

            GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Avatar avatar = ConstruirAvatar(instancia);
            Object.DestroyImmediate(instancia);
            if (avatar == null) continue;

            avatar.name = prefab.name + "Avatar";
            AssetDatabase.CreateAsset(avatar, rutaAvatar);
            creados++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Avatares creados: " + creados);
    }

    static Avatar ConstruirAvatar(GameObject root)
    {
        Transform[] todos = root.GetComponentsInChildren<Transform>(true);
        List<SkeletonBone> esqueleto = new List<SkeletonBone>();
        foreach (Transform t in todos)
        {
            SkeletonBone hueso = new SkeletonBone();
            hueso.name = t.name;
            hueso.position = t.localPosition;
            hueso.rotation = t.localRotation;
            hueso.scale = t.localScale;
            esqueleto.Add(hueso);
        }

        List<HumanBone> humanos = new List<HumanBone>();
        foreach (KeyValuePair<string, string> par in Mapa)
        {
            HumanBone hueso = new HumanBone();
            hueso.humanName = par.Key;
            hueso.boneName = par.Value;
            hueso.limit.useDefaultValues = true;
            humanos.Add(hueso);
        }

        HumanDescription descripcion = new HumanDescription();
        descripcion.skeleton = esqueleto.ToArray();
        descripcion.human = humanos.ToArray();
        descripcion.upperArmTwist = 0.5f;
        descripcion.lowerArmTwist = 0.5f;
        descripcion.upperLegTwist = 0.5f;
        descripcion.lowerLegTwist = 0.5f;
        descripcion.armStretch = 0.05f;
        descripcion.legStretch = 0.05f;
        descripcion.feetSpacing = 0f;
        descripcion.hasTranslationDoF = false;

        Avatar avatar = AvatarBuilder.BuildHumanAvatar(root, descripcion);
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
        {
            Debug.LogError("No se pudo crear el Avatar de " + root.name);
            return null;
        }
        return avatar;
    }
}
