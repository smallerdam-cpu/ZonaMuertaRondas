using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Crea Assets/Animations/JugadorAnimator.controller con animaciones
// humanas propias: idle, caminar, correr y apuntar con rifle.
public static class CrearAnimatorJugador
{
    [MenuItem("ZonaMuerta/Crear Animator Jugador")]
    public static void Crear()
    {
        string path = "Assets/Animations/JugadorAnimator.controller";
        AnimatorController controller =
            AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Velocidad", AnimatorControllerParameterType.Float);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = Agregar(machine, "Idle", "HumanM@MilitaryIdle01", 0f, 0f);
        AnimatorState walk = Agregar(machine, "Caminar", "HumanM@Walk01_Forward", 0f, 80f);
        AnimatorState run = Agregar(machine, "Correr", "HumanM@Run01_Forward", 0f, 160f);
        machine.defaultState = idle;

        Transicion(idle, walk, AnimatorConditionMode.Greater, 0.2f);
        Transicion(walk, idle, AnimatorConditionMode.Less, 0.2f);
        Transicion(walk, run, AnimatorConditionMode.Greater, 3.2f);
        Transicion(run, walk, AnimatorConditionMode.Less, 3.2f);
        Transicion(idle, run, AnimatorConditionMode.Greater, 3.2f);
        Transicion(run, idle, AnimatorConditionMode.Less, 0.2f);

        // Capa superior: torso y brazos apuntando con rifle.
        AvatarMask mask = new AvatarMask();
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
        AssetDatabase.CreateAsset(mask, "Assets/Animations/MascaraTorso.mask");
        controller.AddLayer("Torso");
        AnimatorControllerLayer[] layers = controller.layers;
        layers[1].defaultWeight = 1f;
        layers[1].avatarMask = mask;
        controller.layers = layers;
        AnimatorControllerLayer layer = controller.layers[1];
        AnimatorState aim = Agregar(layer.stateMachine, "Apuntar",
            "HumanM@AssaultRifle_Aim01", 0f, 0f);
        layer.stateMachine.defaultState = aim;

        AssetDatabase.SaveAssets();
        Debug.Log("JugadorAnimator creado en " + path);
    }

    // Agrega un estado con el clip buscado por nombre en el proyecto.
    private static AnimatorState Agregar(AnimatorStateMachine machine,
        string stateName, string clipName, float x, float y)
    {
        AnimatorState state = machine.AddState(stateName, new Vector3(x, y, 0f));
        foreach (string guid in AssetDatabase.FindAssets(clipName + " t:AnimationClip"))
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                AssetDatabase.GUIDToAssetPath(guid));
            if (clip != null && clip.name == clipName) { state.motion = clip; break; }
        }
        if (state.motion == null) Debug.LogWarning("Clip no encontrado: " + clipName);
        return state;
    }

    // Transicion por velocidad con fundido corto.
    private static void Transicion(AnimatorState from, AnimatorState to,
        AnimatorConditionMode mode, float threshold)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.15f;
        transition.AddCondition(mode, threshold, "Velocidad");
    }
}
