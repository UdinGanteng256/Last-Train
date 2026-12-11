using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LastTrainGame.Editor
{
    internal static class TrainHeroAnimation
    {
        public const string ModelPath = "Assets/_Game/Art/YunaCinematic/YunaTripo.fbx";

        public static void ConfigureImport()
        {
            const string path = ModelPath;
            const string atlasPath = "Assets/_Game/Art/YunaCinematic/AcceptedAtlas.png";
            if (AssetImporter.GetAtPath(atlasPath) is TextureImporter textureImporter)
            {
                bool textureSettingsChanged = !textureImporter.sRGBTexture
                    || textureImporter.maxTextureSize != 2048
                    || textureImporter.textureCompression != TextureImporterCompression.Compressed
                    || textureImporter.compressionQuality != 60
                    || !textureImporter.mipmapEnabled;
                textureImporter.sRGBTexture = true;
                textureImporter.maxTextureSize = 2048;
                textureImporter.textureCompression = TextureImporterCompression.Compressed;
                textureImporter.compressionQuality = 60;
                textureImporter.mipmapEnabled = true;
                if (textureSettingsChanged) textureImporter.SaveAndReimport();
            }
            if (AssetImporter.GetAtPath(path) is ModelImporter importer)
            {
                ModelImporterClipAnimation[] definitions = importer.defaultClipAnimations;
                foreach (ModelImporterClipAnimation definition in definitions)
                {
                    definition.loopTime = !definition.name.Contains("Inspect", StringComparison.OrdinalIgnoreCase);
                    definition.loopPose = definition.loopTime;
                }
                bool missingClips = definitions.Length > 0 && importer.clipAnimations.Length == 0;
                bool missingAvatar = importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel;
                bool wrongAnimationType = importer.animationType != ModelImporterAnimationType.Generic;
                if (missingClips) importer.clipAnimations = definitions;
                if (missingAvatar) importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                if (wrongAnimationType) importer.animationType = ModelImporterAnimationType.Generic;
                if (missingClips || missingAvatar || wrongAnimationType) importer.SaveAndReimport();
            }
        }

        public static void Configure(LastTrain game, GameObject visual)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
            AnimationClip idle = Find(clips, "idle");
            AnimationClip walk = Find(clips, "walk");
            AnimationClip inspect = Find(clips, "inspect");
            if (!idle || !walk || !inspect)
                throw new InvalidOperationException($"Tripo Yuna needs Idle, Walk, and Inspect clips. Imported: {string.Join(", ", clips.Select(clip => clip.name))}");
            const string controllerPath = "Assets/_Game/Animations/Yuna.controller";
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Animations"))
                AssetDatabase.CreateFolder("Assets/_Game", "Animations");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            if (!controller.parameters.Any(parameter => parameter.name == "Walk"))
                controller.AddParameter("Walk", AnimatorControllerParameterType.Float);
            if (!controller.parameters.Any(parameter => parameter.name == "Inspect"))
                controller.AddParameter("Inspect", AnimatorControllerParameterType.Bool);

            AnimatorControllerLayer[] layers = controller.layers;
            AnimatorStateMachine machine = layers[0].stateMachine;
            if (!machine)
            {
                machine = new AnimatorStateMachine { name = "Base Layer", hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(machine, controller);
                layers[0].stateMachine = machine;
                controller.layers = layers;
            }

            if (machine.states.Length == 0)
            {
                var idleState = machine.AddState("Idle");
                idleState.motion = idle;
                machine.defaultState = idleState;
                var walkState = machine.AddState("Walk");
                walkState.motion = walk;
                Connect(idleState, walkState, AnimatorConditionMode.Greater, 0.12f, "Walk");
                Connect(walkState, idleState, AnimatorConditionMode.Less, 0.10f, "Walk");
                if (inspect)
                {
                    var inspectState = machine.AddState("Inspect");
                    inspectState.motion = inspect;
                    Connect(idleState, inspectState, AnimatorConditionMode.If, 0, "Inspect");
                    Connect(walkState, inspectState, AnimatorConditionMode.If, 0, "Inspect");
                    Connect(inspectState, idleState, AnimatorConditionMode.IfNot, 0, "Inspect");
                }
            }
            foreach (ChildAnimatorState entry in machine.states)
            {
                entry.state.motion = entry.state.name switch
                {
                    "Idle" => idle,
                    "Walk" => walk,
                    "Inspect" => inspect,
                    _ => entry.state.motion
                };
                EditorUtility.SetDirty(entry.state);
            }

            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            Animator animator = visual.GetComponent<Animator>();
            if (!animator) animator = visual.AddComponent<Animator>();
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar) animator.avatar = avatar;
            animator.applyRootMotion = false;
            animator.runtimeAnimatorController = controller;
            game.heroAnimator = animator;
        }

        private static AnimationClip Find(AnimationClip[] clips, string value)
            => clips.FirstOrDefault(clip => clip.name.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0);

        private static void Connect(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string parameter)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.13f;
            transition.AddCondition(mode, threshold, parameter);
        }
    }
}
