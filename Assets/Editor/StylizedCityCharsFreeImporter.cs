// Stylized City Characters - FREE Sampler - automatic import setup for Unity.
// Safe next to the other soresa-assets importers (own namespace).
// Keep this file inside a folder named "Editor". It runs whenever a model of the pack
// (any FBX whose path contains "StylizedCityChars_FreeSampler") is imported:
//   * char_*.fbx get a Humanoid avatar (Mixamo-style bone names, T-pose), so Mixamo and other
//     humanoid animations can be used on them too
//   * clips ending in _loop (idle, walk, run, crouch, aim, shoot, eat) are set to loop;
//     melee_swing, attack, bite, scream, hit and death play once (death stays on the ground)
//   * the extra weapon_r / weapon_l bones keep their animation (they turn the weapon for each clip)
// If you add this script after the models, right-click the FBX folder > Reimport.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace StylizedCityCharsFree
{
    public class StylizedCityCharsFreeImporter : AssetPostprocessor
    {
        bool IsPackAsset => assetPath.Replace('\\', '/').Contains("StylizedCityChars_FreeSampler");
        bool IsCharacter => System.IO.Path.GetFileName(assetPath).StartsWith("char_");

        void OnPreprocessModel()
        {
            if (!IsPackAsset) return;
            var mi = assetImporter as ModelImporter;
            if (mi == null) return;
            if (IsCharacter)
            {
                // the crawler has no lower legs, so Unity cannot build a Humanoid avatar for it: Generic
                bool human = !assetPath.Contains("crawler");
                mi.animationType = human ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            }
            else
            {
                mi.importAnimation = false;           // weapon_*.fbx are plain props
            }
        }

        void OnPreprocessAnimation()
        {
            if (!IsPackAsset || !IsCharacter) return;
            var mi = assetImporter as ModelImporter;
            if (mi == null) return;
            var clips = mi.defaultClipAnimations;
            // Humanoid clips drop the curves of non-human bones unless the clip mask lists them: include every
            // transform so weapon_r / weapon_l keep their per-clip rotation (the weapon points right in each clip)
            AvatarMask mask = null;
            var paths = mi.transformPaths;
            if (paths == null || paths.Length == 0)
            {
                // first import: Unity has not listed the transforms yet. Every character uses the same skeleton
                // under an armature named like the file (char_soldier.fbx -> char_soldier)
                string arm = System.IO.Path.GetFileNameWithoutExtension(assetPath) + "/Hips/Spine/Spine1/Spine2/";
                paths = new[] { arm + "RightShoulder/RightArm/RightForeArm/RightHand/weapon_r",
                                arm + "LeftShoulder/LeftArm/LeftForeArm/LeftHand/weapon_l" };
            }
            if (mi.animationType == ModelImporterAnimationType.Human)
            {
                mask = new AvatarMask();
                for (int b = 0; b < (int)AvatarMaskBodyPart.LastBodyPart; b++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)b, true);
                mask.transformCount = paths.Length;
                for (int i = 0; i < paths.Length; i++) { mask.SetTransformPath(i, paths[i]); mask.SetTransformActive(i, true); }
            }
            foreach (var c in clips)
            {
                if (mask != null)
                {
                    c.ConfigureClipFromMask(mask);
                    c.maskType = ClipAnimationMaskType.CreateFromThisModel;   // ConfigureClipFromMask alone leaves it at None
                }
                bool loop = c.name.EndsWith("_loop");
                c.loopTime = loop;
                c.loopPose = loop;
                c.lockRootRotation = true;            // clips stay in place; move the character from your controller
                c.lockRootHeightY = false;            // crouch and death lower the body
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }
    }
}
#endif
