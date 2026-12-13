using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastTrainGame.Editor
{
    internal sealed partial class TrainCarriage
    {
        public const string ShinigamiFolder = Art + "ShinigamiLow";
        public const string ShinigamiModelPath = ShinigamiFolder + "/ShinigamiLow.fbx";
        public const string ShinigamiAtlasPath = ShinigamiFolder + "/ShinigamiAtlas.png";
        public const string ShinigamiControllerPath = "Assets/_Game/Animations/Shinigami.controller";

        private void AuthorHaunting(LastTrain game)
        {
            game.depotWall = root.Find("Terminal vestibule").gameObject;
            var passage = Child(root, "Connecting gangway", Vector3.zero);
            game.gangway = passage;
            var black = Mat("Gangway rubber", "#10121a", true);
            var rim = Mat("Gangway steel", "#56596a", true);
            var ivory = Mat("Gangway lights", "#ffe4bc", true);
            var source = root.Find("Blender modular carriage") ?? procedural;
            var next = Object.Instantiate(source, passage, false);
            next.name = "Adjacent carriage";
            next.localPosition = Vector3.forward * 8.2f;
            foreach (var part in next.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false;
            foreach (var collider in next.GetComponentsInChildren<Collider>()) collider.enabled = false;
            Box(passage, "Far doors", new Vector3(0, 1, 15.08f), new Vector3(1.18f, 2.12f, .06f), rim);
            Box(passage, "Far seam", new Vector3(0, 1, 15.04f), new Vector3(.022f, 2, .02f), black);
            Box(passage, "Floor", new Vector3(0, -.04f, .6f), new Vector3(1.36f, .08f, 1.24f), black);
            Box(passage, "Ceiling", new Vector3(0, 2.19f, .6f), new Vector3(1.36f, .08f, 1.24f), black);
            Box(passage, "Overhead strip", new Vector3(0, 2.14f, .6f), new Vector3(.72f, .04f, .16f), ivory);
            for (int d = -1; d <= 1; d += 2)
            {
                Box(passage, "Wall", new Vector3(d * .68f, 1.08f, .6f), new Vector3(.06f, 2.16f, 1.23f), black);
                Box(passage, "Guide", new Vector3(d * .45f, .014f, .6f), new Vector3(.025f, .01f, 1.2f), ivory);
                for (int i = 0; i < 4; i++)
                    Box(passage, "Rib", new Vector3(d * .63f, 1.08f, .15f + i * .3f), new Vector3(.065f, 2.16f, .055f), rim);
            }
            passage.gameObject.SetActive(false);

            var patina = Child(root, "Oxidation", Vector3.zero);
            game.patina = patina.gameObject;
            game.patinaMaterial = MaterialAsset(new Material(Shader.Find("Last Train/Carriage Patina")), "Oxidation");
            var carriage = root.Find("Blender modular carriage");
            if (carriage)
                foreach (var filter in carriage.GetComponentsInChildren<MeshFilter>())
                {
                    if (!filter.GetComponent<Renderer>().enabled || filter.name.Contains("Lamp")) continue;
                    var layer = Child(patina, "Wear " + filter.name, Vector3.zero);
                    layer.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                    layer.localScale = filter.transform.lossyScale;
                    layer.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    var renderer = layer.gameObject.AddComponent<MeshRenderer>();
                    var slots = new Material[filter.sharedMesh.subMeshCount];
                    for (int i = 0; i < slots.Length; i++) slots[i] = game.patinaMaterial;
                    renderer.sharedMaterials = slots;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            patina.gameObject.SetActive(false);
            AuthorWatcher(game);
        }

        private void AuthorWatcher(LastTrain game)
        {
            var w = Child(root, "The last passenger", new Vector3(-.84f, 0, 6.52f));
            game.watcher = w;

            GameObject tripoWatcher = finalArt ? AssetDatabase.LoadAssetAtPath<GameObject>(ShinigamiModelPath) : null;
            if (tripoWatcher)
            {
                ConfigureShinigamiImport();
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(tripoWatcher);
                visual.transform.SetParent(w, false);
                visual.name = "ShinigamiLow";
                // Face toward -Z (looking down the carriage aisle at Yuna approaching from -Z).
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.Euler(0, 180f, 0);

                var texture = AssetDatabase.LoadAssetAtPath<Texture>(ShinigamiAtlasPath);
                var bodyMat = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    name = "Shinigami Low",
                    mainTexture = texture,
                    color = Color.white
                };
                bodyMat.SetFloat("_Smoothness", 0.12f);
                bodyMat = MaterialAsset(bodyMat, "Shinigami Low");

                var eyeGlowMat = Mat("Shinigami Pupil Glow", "#ffdf7e", true);
                var socketDarkMat = Mat("Shinigami Socket Void", "#040308", true);

                SkinnedMeshRenderer mainBody = null;
                foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.shadowCastingMode = ShadowCastingMode.On;
                    smr.receiveShadows = true;
                    if (smr.name.Contains("Pupil") || smr.name.Contains("Gaze"))
                        smr.sharedMaterial = eyeGlowMat;
                    else if (smr.name.Contains("Socket"))
                        smr.sharedMaterial = socketDarkMat;
                    else
                    {
                        smr.sharedMaterial = bodyMat;
                        if (!mainBody) mainBody = smr;
                    }
                }
                foreach (var mr in visual.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    if (mr.name.Contains("Pupil") || mr.name.Contains("Gaze"))
                        mr.sharedMaterial = eyeGlowMat;
                    else if (mr.name.Contains("Socket"))
                        mr.sharedMaterial = socketDarkMat;
                    else
                        mr.sharedMaterial = bodyMat;
                }

                Animator animator = ConfigureShinigamiAnimator(visual);

                Transform[] nodes = visual.GetComponentsInChildren<Transform>(true);
                Transform head = nodes.FirstOrDefault(t => t.name == "Head");
                Transform leftEye = nodes.FirstOrDefault(t => t.name == "LeftPupil" || t.name == "LeftEye");
                Transform rightEye = nodes.FirstOrDefault(t => t.name == "RightPupil" || t.name == "RightEye");

                var gaze = w.gameObject.AddComponent<ShinigamiGaze>();
                gaze.Bind(head, leftEye, rightEye, mainBody, animator, game.motor ? game.motor.transform : null, game.view, true, true);
                game.watcherGaze = gaze;
                w.gameObject.SetActive(false);
                return;
            }

            // Procedural fallback when Tripo Shinigami FBX is not yet present.
            var dark = Mat("Mourning ink", "#090913", true);
            var ash = Mat("Mask porcelain", "#c1af8e");
            var hollow = Mat("Eye hollows", "#050308", true);
            var light = Mat("Pinprick", "#ffdb78", true);
            w.localScale = new Vector3(-1, 1, 1);
            Sphere(w, "Shroud", new Vector3(0, .82f, 0), new Vector3(.65f, 1.86f, .37f), dark);
            for (int i = -3; i <= 3; i++)
            {
                var strip = Sphere(w, "Torn hem", new Vector3(.09f * i, .63f, -.08f), new Vector3(.14f, 1.32f - .10f * Mathf.Cos(i * 4), .23f), dark);
                strip.transform.localRotation = Quaternion.Euler(0, 0, i * 4);
            }
            var face = Child(w, "Cracked mask", new Vector3(-.29f, 1.67f, -.13f));
            face.localRotation = Quaternion.Euler(-7, 9, 34);
            Sphere(face, "Cowl", new Vector3(.015f, .025f, .015f), new Vector3(.62f, .68f, .42f), dark);
            Sphere(face, "Mask", new Vector3(0, .025f, -.122f), new Vector3(.41f, .59f, .32f), ash);
            Sphere(face, "Jaw", new Vector3(0, -.149f, -.148f), new Vector3(.30f, .27f, .22f), ash);
            Transform leftGaze = null, rightGaze = null;
            foreach (int side in new[] { -1, 1 })
            {
                Sphere(face, "Socket", new Vector3(.09f * side, .026f, -.266f), new Vector3(.16f, .181f, .064f), hollow);
                var pupil = Sphere(face, side < 0 ? "LeftPupil" : "RightPupil", new Vector3(.09f * side, .022f, -.302f), new Vector3(.018f, .018f, .012f), light);
                if (side < 0) leftGaze = pupil.transform;
                else rightGaze = pupil.transform;
            }
            Sphere(face, "Nose", new Vector3(0, -.074f, -.268f), new Vector3(.05f, .076f, .028f), hollow);
            Sphere(face, "Grin", new Vector3(0, -.16f, -.25f), new Vector3(.197f, .112f, .036f), dark);
            for (int i = -3; i <= 3; i++)
                Box(face, "Tooth", new Vector3(i * .027f, -.15f - .003f * i * i, -.27f + .001f * i * i), new Vector3(.013f, .047f - .014f * Mathf.Cos(i * 3), .012f), ash);
            for (int i = 0; i < 4; i++)
            {
                var finger = Sphere(w, "Finger", new Vector3(-.319f, 1.32f - i * .056f, -.19f), new Vector3(.16f - i * .016f, .031f, .05f), ash);
                finger.transform.localRotation = Quaternion.Euler(0, 0, -13 + i * 5);
                var crack = Box(face, "Hairline", new Vector3(-.034f + .014f * (i % 2), .115f + i * .039f, -.278f + .019f * i), new Vector3(.009f, .056f, .015f), dark);
                crack.transform.localRotation = Quaternion.Euler(-22, 0, i % 2 == 0 ? 22 : -22);
            }
            var fallbackGaze = w.gameObject.AddComponent<ShinigamiGaze>();
            fallbackGaze.Bind(face, leftGaze, rightGaze, null, null, game.motor ? game.motor.transform : null, game.view, true, true);
            game.watcherGaze = fallbackGaze;
            w.gameObject.SetActive(false);
        }

        private static Animator ConfigureShinigamiAnimator(GameObject visual)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(ShinigamiModelPath).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
            AnimationClip idle = clips.FirstOrDefault(c => c.name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0) ?? clips.FirstOrDefault();
            AnimationClip loom = clips.FirstOrDefault(c => c.name.IndexOf("Loom", StringComparison.OrdinalIgnoreCase) >= 0) ?? idle;
            if (!idle) return visual.GetComponent<Animator>();

            if (!AssetDatabase.IsValidFolder("Assets/_Game/Animations"))
                AssetDatabase.CreateFolder("Assets/_Game", "Animations");

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ShinigamiControllerPath);
            if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(ShinigamiControllerPath);
            if (!controller.parameters.Any(p => p.name == "Loom"))
                controller.AddParameter("Loom", AnimatorControllerParameterType.Bool);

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
                idleState.speed = 0.85f;
                machine.defaultState = idleState;

                var loomState = machine.AddState("Loom");
                loomState.motion = loom;
                loomState.speed = 0.90f;

                var toLoom = idleState.AddTransition(loomState);
                toLoom.hasExitTime = false;
                toLoom.duration = 0.25f;
                toLoom.AddCondition(AnimatorConditionMode.If, 0, "Loom");

                var back = loomState.AddTransition(idleState);
                back.hasExitTime = false;
                back.duration = 0.25f;
                back.AddCondition(AnimatorConditionMode.IfNot, 0, "Loom");
            }

            foreach (ChildAnimatorState entry in machine.states)
            {
                if (entry.state.name == "Idle" || entry.state.name == "Freaky") { entry.state.motion = idle; entry.state.speed = 0.85f; }
                else if (entry.state.name == "Loom") { entry.state.motion = loom; entry.state.speed = 0.90f; }
                EditorUtility.SetDirty(entry.state);
            }
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);

            Animator animator = visual.GetComponent<Animator>();
            if (!animator) animator = visual.AddComponent<Animator>();
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(ShinigamiModelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar) animator.avatar = avatar;
            animator.applyRootMotion = false;
            animator.runtimeAnimatorController = controller;
            Debug.Log($"Shinigami Animator configured: avatarValid={animator.avatar && animator.avatar.isValid}, clips={string.Join(", ", clips.Select(c => c.name))}");
            return animator;
        }

        private static void ConfigureShinigamiImport()
        {
            if (AssetImporter.GetAtPath(ShinigamiAtlasPath) is TextureImporter texture)
            {
                texture.maxTextureSize = 2048;
                texture.sRGBTexture = true;
                texture.textureCompression = TextureImporterCompression.Compressed;
                texture.compressionQuality = 70;
                texture.mipmapEnabled = true;
                if (AssetDatabase.WriteImportSettingsIfDirty(ShinigamiAtlasPath)) AssetDatabase.ImportAsset(ShinigamiAtlasPath);
            }
            if (AssetImporter.GetAtPath(ShinigamiModelPath) is ModelImporter importer)
            {
                ModelImporterClipAnimation[] definitions = importer.defaultClipAnimations;
                foreach (var def in definitions)
                {
                    bool isLoop = def.name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0;
                    def.loopTime = isLoop;
                    def.loopPose = isLoop;
                }
                importer.importBlendShapes = true;
                importer.importAnimation = true;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                if (definitions.Length > 0) importer.clipAnimations = definitions;
                importer.SaveAndReimport();
            }
        }
    }
}
