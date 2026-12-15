using System.Collections.Generic;
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace LastTrainGame.Editor
{
    internal sealed partial class TrainCarriage
    {
        private const string Art = "Assets/_Game/Art/";
        private readonly Dictionary<string, Material> materials = new();
        private readonly List<Renderer> lamps = new();
        private readonly bool finalArt;
        private Transform root, procedural;

        public TrainCarriage(bool finalArt) => this.finalArt = finalArt;

        public void Author(LastTrain game)
        {
            root = new GameObject("Train · Carriage 00").transform;
            procedural = Child(root, "Built-in carriage modules", Vector3.zero);
            Material floor = Mat("Aisle linoleum", "#353b50");
            Material rubber = Mat("Floor nosing", "#222837");
            Material wall = Mat("Enamel panels", "#7d8499");
            Material metal = Mat("Steel mullions", "#4a546c");
            Material dark = Mat("Window seals", "#272f43");
            Material seat = Mat("Lavender upholstery", "#666a91");
            Material trim = Mat("Lavender piping", "#9a9fbc");
            Material silver = Mat("Brushed steel", "#8493a8");
            Material lantern = Mat("Fluorescent diffusers", "#d8d9ee", true);
            Material cloth = Mat("Lettering plate", "#202537");

            Box(procedural, "Floor", new Vector3(0, -0.115f, 0), new Vector3(2.9f, 0.23f, 14), floor, true);
            Box(procedural, "Ceiling", new Vector3(0, 2.61f, 0), new Vector3(2.9f, 0.12f, 14), metal);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side;
                Box(procedural, "Lower enamel wall", new Vector3(x * 1.43f, 0.465f, 0), new Vector3(0.16f, 0.93f, 14), wall, true);
                Box(procedural, "Upper enamel wall", new Vector3(x * 1.43f, 2.29f, 0), new Vector3(0.16f, 0.64f, 14), wall);
                Box(procedural, "Window sill", new Vector3(x * 1.35f, 0.96f, 0), new Vector3(0.08f, 0.085f, 14), dark);
                Box(procedural, "Window top rail", new Vector3(x * 1.35f, 1.97f, 0), new Vector3(0.08f, 0.073f, 14), dark);
                Box(procedural, "Aisle edge strip", new Vector3(x * 0.545f, 0.006f, 0), new Vector3(0.022f, 0.013f, 13.73f), trim);
                Box(procedural, "Ceiling cove", new Vector3(x * 1.21f, 2.51f, 0), new Vector3(0.21f, 0.12f, 14), metal);

                for (int bay = 0; bay < 5; bay++)
                {
                    float z = -5.6f + bay * 2.8f;
                    Box(procedural, $"Window mullion {side}/{bay}", new Vector3(x * 1.43f, 1.44f, z + 1.28f), new Vector3(0.18f, 1.04f, 0.29f), metal);
                    Box(procedural, $"Bench plinth {side}/{bay}", new Vector3(x * 1.065f, 0.22f, z), new Vector3(0.51f, 0.42f, 2.23f), rubber);
                    Box(procedural, "Seat collision", new Vector3(x * 0.96f, 0.26f, z), new Vector3(0.73f, 0.52f, 2.35f), null, true);
                    for (int cushion = -1; cushion <= 1; cushion++)
                    {
                        float cz = z + cushion * 0.76f;
                        Box(procedural, "Seat cushion", new Vector3(x * 0.98f, 0.475f, cz), new Vector3(0.735f, 0.136f, 0.737f), seat);
                        var back = Box(procedural, "Seat back", new Vector3(x * 1.276f, 0.734f, cz), new Vector3(0.18f, 0.57f, 0.74f), seat);
                        back.transform.localRotation = Quaternion.Euler(0, 0, -side * 8f);
                        Box(procedural, "Seat seam", new Vector3(x * 0.607f, 0.516f, cz), new Vector3(0.01f, 0.012f, 0.72f), trim);
                    }
                    if (bay % 2 == 0)
                    {
                        Cylinder(procedural, "Grab pole", new Vector3(x * 0.92f, 1.28f, z + 1.17f), 0.028f, 2.56f, silver);
                        Cylinder(procedural, "Mounting collar", new Vector3(x * 0.92f, 2.48f, z + 1.17f), 0.061f, 0.12f, metal);
                    }
                    Box(procedural, "Lamp housing", new Vector3(x * 0.58f, 2.52f, z), new Vector3(0.24f, 0.07f, 2.21f), rubber);
                    GameObject diffuser = Box(procedural, "Lamp diffuser", new Vector3(x * 0.58f, 2.478f, z), new Vector3(0.16f, 0.025f, 2.03f), lantern);
                    if (side > 0 && bay >= 1 && bay <= 3) lamps.Add(diffuser.GetComponent<Renderer>());
                }
            }

            for (int end = -1; end <= 1; end += 2)
            {
                float z = end * 6.92f;
                for (int side = -1; side <= 1; side += 2)
                    Box(procedural, "End wall", new Vector3(side * 1.008f, 1.30f, z), new Vector3(0.90f, 2.6f, 0.15f), wall);
                Box(procedural, "Door lintel", new Vector3(0, 2.37f, z), new Vector3(1.15f, 0.45f, 0.18f), metal);
                if (end < 0)
                    Box(root, "Entrance collision", new Vector3(0, 1.12f, z), new Vector3(2.9f, 2.3f, 0.17f), null, true);
                else
                {
                    Box(root, "Exit collision", new Vector3(0, 1.12f, z), new Vector3(1.05f, 2.3f, 0.17f), null, true);
                    for (int side = -1; side <= 1; side += 2)
                        Box(root, "Exit jamb collision", new Vector3(side * 1.008f, 1.12f, z), new Vector3(0.96f, 2.3f, 0.26f), null, true);
                }
                Box(root, "Door threshold", new Vector3(0, 0.014f, z - end * 0.24f), new Vector3(1.20f, 0.019f, 0.22f), silver);
                Transform a = DoorLeaf(-1, z, dark, silver, trim);
                Transform b = DoorLeaf(1, z, dark, silver, trim);
                if (end == 1) { game.doorLeft = a; game.doorRight = b; }
                else { game.rearDoorLeft = a; game.rearDoorRight = b; }
            }

            Box(root, "Clock casing", new Vector3(0, 2.31f, 6.74f), new Vector3(0.49f, 0.22f, 0.04f), cloth);
            game.clockText = WorldSign("00:00", new Vector3(0, 2.31f, 6.713f), 0.16f, "#eed2b8");
            Box(root, "Door label", new Vector3(0, 1.89f, 6.82f), new Vector3(0.51f, 0.10f, 0.014f), dark);
            game.frontSignText = WorldSign("EXIT", new Vector3(0, 1.89f, 6.811f), 0.062f, "#cfd9ee");

            game.exit = Child(root, "Exit interaction", new Vector3(0, 0.8f, 6.7f));
            game.rearExit = Child(root, "Rear exit interaction", new Vector3(0, 0.8f, -6.70f));

            var skyMaterial = MaterialAsset(new Material(Shader.Find("Last Train/Moving Windows")), "Passing exterior");
            var sky = new GameObject("Passing exterior · shared contrast").transform;
            game.outside = Box(sky, "West skyline", new Vector3(-22.5f, 4.5f, 0), new Vector3(0.08f, 18f, 74), skyMaterial).GetComponent<Renderer>();
            Renderer east = Box(sky, "East skyline", new Vector3(22.5f, 4.5f, 0), new Vector3(0.08f, 18f, 74), skyMaterial).GetComponent<Renderer>();
            game.outside = CombineSky(sky, game.outside, east, skyMaterial);
            Box(root, "Vestibule walkway", new Vector3(0, -0.115f, 7.44f), new Vector3(1.40f, 0.23f, 0.98f), floor, true);
            Box(root, "Terminal vestibule", new Vector3(0, 1.28f, 7.96f), new Vector3(2.12f, 2.64f, 0.09f), Mat("Depot dark", "#40495b", true));

            game.endingLight = Child(root, "Depot torch", new Vector3(0.38f, 2.14f, 6.38f)).gameObject.AddComponent<Light>();
            game.endingLight.type = LightType.Spot;
            game.endingLight.color = ColorOf("#dfe7f5");
            game.endingLight.range = 10f;
            game.endingLight.spotAngle = 64f;
            game.endingLight.intensity = 0;
            game.endingLight.shadows = LightShadows.None;
            game.endingLight.transform.rotation = Quaternion.LookRotation(
                (new Vector3(0.97f, 0.52f, 4.86f) - game.endingLight.transform.position).normalized);

            if (finalArt)
            {
                ImportCarriage();
                // The imported lamp strip is one combined mesh. Tint only these three lenses.
                lamps.Clear();
                var lens = Mat("Variable lamp", "#f2e0dc", true);
                for (int i = 1; i <= 3; i++)
                    lamps.Add(Box(root, "Office light " + i, new Vector3(.44f, 2.509f, -4.5f + 1.8f * i),
                        new Vector3(.12f, .004f, 1.25f), lens).GetComponent<Renderer>());
            }
            game.dimmedLamps = lamps.ToArray();
            AuthorPlayer(game);
            AuthorStory(game);
            AuthorHaunting(game);
            AuthorAtmosphere(game);
            if (game.beats == null || game.beats.Length != 7) game.beats = LastTrain.CreateBeats();
            AuthorLighting(game);
        }

        private void ImportCarriage()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Carriage/Carriage.fbx");
            if (!model) return;
            var carriage = (GameObject)PrefabUtility.InstantiatePrefab(model);
            carriage.transform.SetParent(root, false);
            carriage.name = "Blender modular carriage";
            foreach (Renderer visual in procedural.GetComponentsInChildren<Renderer>()) visual.enabled = false;
            foreach (Collider col in procedural.GetComponentsInChildren<Collider>())
            {
                if (col.name == "Seat collision") col.enabled = false;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                // Match Carriage.fbx continuous 6-bay benches (|X| >= 0.755, Z in [-5.33, 5.33]) with zero mid-bay gaps.
                Box(procedural, "Carriage seat collision", new Vector3(side * 1.09f, 0.56f, 0f), new Vector3(0.71f, 1.12f, 10.68f), null, true);
                for (int end = -1; end <= 1; end += 2)
                {
                    Box(procedural, "Vestibule pilaster collision", new Vector3(side * 1.235f, 1.18f, end * 5.45f), new Vector3(0.43f, 2.36f, 0.52f), null, true);
                    Box(procedural, "Vestibule pole collision", new Vector3(side * 0.88f, 1.18f, end * 6.15f), new Vector3(0.11f, 2.36f, 0.11f), null, true);
                }
            }
            Renderer[] renderers = carriage.GetComponentsInChildren<Renderer>();
            Bounds modelBounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) modelBounds.Encapsulate(renderer.bounds);
            if (modelBounds.size.y > modelBounds.size.z)
                carriage.transform.localRotation = Quaternion.Euler(-90, 0, 0);

            Bounds worldBounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) worldBounds.Encapsulate(renderer.bounds);
            Debug.Log($"Carriage import measured {worldBounds.size:F2} m (width, height, length), floor underside {worldBounds.min.y:F2} m.");
            foreach (Renderer renderer in renderers)
            {
                renderer.gameObject.isStatic = true;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (renderer.name.Contains("WindowGlass") || renderer.name.EndsWith("_Clock"))
                {
                    renderer.enabled = false;
                    continue;
                }

                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!slots[i]) continue;
                    string name = slots[i].name.Replace("M_Carriage_", "");
                    string color = name switch
                    {
                        "Floor" => "#242c41",
                        "Runner" => "#434b64",
                        "WallLower" => "#48536d",
                        "WallUpper" => "#566078",
                        "Ceiling" => "#929bae",
                        "Steel" => "#485670",
                        "Chrome" => "#a7afc0",
                        "SeatCushion" => "#7683ac",
                        "SeatShell" => "#333e56",
                        "SeatWelt" => "#c6bdc5",
                        "LampDiffuser" => "#f2e0dc",
                        "LampHousing" => "#31394c",
                        "DoorFrame" => "#536075",
                        "PosterAccent" => "#7f8ab8",
                        _ => "#657079"
                    };
                    slots[i] = Mat("Carriage " + name, color, name == "LampDiffuser");
                }
                renderer.sharedMaterials = slots;

            }
        }

        private Renderer CombineSky(Transform parent, Renderer west, Renderer east, Material material)
        {
            var mesh = new Mesh { name = "Two exterior strips" };
            mesh.CombineMeshes(new[]
            {
                new CombineInstance { mesh = west.GetComponent<MeshFilter>().sharedMesh, transform = west.localToWorldMatrix },
                new CombineInstance { mesh = east.GetComponent<MeshFilter>().sharedMesh, transform = east.localToWorldMatrix }
            });
            Object.DestroyImmediate(west.gameObject);
            Object.DestroyImmediate(east.gameObject);
            const string path = Art + "Exterior Strips.asset";
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved) { EditorUtility.CopySerialized(mesh, saved); Object.DestroyImmediate(mesh); }
            else { AssetDatabase.CreateAsset(mesh, path); saved = mesh; }
            parent.gameObject.AddComponent<MeshFilter>().sharedMesh = saved;
            var renderer = parent.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private Transform DoorLeaf(int side, float z, Material dark, Material metal, Material trim)
        {
            Transform leaf = Child(root, "Sliding leaf", new Vector3(side * 0.265f, 1.10f, z));
            Box(leaf, "Door panel", Vector3.zero, new Vector3(0.53f, 2.19f, 0.09f), metal);
            Box(leaf, "Inset window seal", new Vector3(0, 0.29f, z > 0 ? -0.049f : 0.049f), new Vector3(0.413f, 0.66f, 0.02f), dark);
            Box(leaf, "Vertical warning edge", new Vector3(-side * 0.247f, -0.15f, z > 0 ? -0.05f : 0.05f), new Vector3(0.018f, 1.77f, 0.013f), trim);
            return leaf;
        }

        private void AuthorPlayer(LastTrain game)
        {
            var player = new GameObject("Player · Yuna");
            var motor = player.AddComponent<CharacterController>();
            motor.height = 1.59f;
            motor.radius = 0.22f;
            motor.center = Vector3.up * 0.795f;
            motor.stepOffset = 0.065f;
            motor.skinWidth = 0.025f;
            motor.minMoveDistance = 0;
            game.motor = motor;
            game.character = Child(player.transform, "Character visual", Vector3.zero);
            GameObject hero = finalArt ? AssetDatabase.LoadAssetAtPath<GameObject>(TrainHeroAnimation.ModelPath) : null;
            if (hero)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(hero);
                visual.transform.SetParent(game.character, false);
                SetupImportedHero(game, visual);
                return;
            }

            var hair = Mat("Platinum hair", "#e8e0da");
            var skin = Mat("Ivory skin", "#efdde3");
            var top = Mat("Lavender knit", "#7f8ab8");
            var skirt = Mat("Charcoal skirt", "#232537");
            var stocking = Mat("Graphite stockings", "#48414b");
            var boots = Mat("Black boots", "#1e202a");
            var buckle = Mat("Silver jewelry", "#b8b8ce");
            var iris = Mat("Lavender eyes", "#7065a8");
            Transform body = game.character;

            Sphere(body, "Torso · lavender knit", new Vector3(0, 1.15f, 0), new Vector3(0.325f, 0.42f, 0.216f), top);
            Cylinder(body, "Turtleneck", new Vector3(0, 1.36f, 0), 0.067f, 0.105f, top);
            Sphere(body, "Side slit skirt", new Vector3(0, 0.876f, -0.011f), new Vector3(0.37f, 0.34f, 0.23f), skirt);
            Sphere(body, "Face", new Vector3(0, 1.485f, 0.024f), new Vector3(0.207f, 0.254f, 0.197f), skin);
            Sphere(body, "Platinum crown", new Vector3(0, 1.549f, -0.018f), new Vector3(0.231f, 0.244f, 0.222f), hair);
            Sphere(body, "Fringe", new Vector3(0, 1.573f, 0.075f), new Vector3(0.20f, 0.105f, 0.111f), hair);
            game.ponytail = Child(body, "High ponytail hinge", new Vector3(0, 1.625f, -0.100f));
            var tail = Sphere(game.ponytail, "Long platinum ponytail", new Vector3(0, -0.325f, -0.10f), new Vector3(0.13f, 0.69f, 0.124f), hair);
            tail.transform.localRotation = Quaternion.Euler(15, 0, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                Sphere(body, "Eye", new Vector3(side * 0.043f, 1.496f, 0.112f), new Vector3(0.046f, 0.021f, 0.012f), iris);
                Sphere(body, "Face framing strand", new Vector3(side * 0.103f, 1.375f, 0.046f), new Vector3(0.043f, 0.36f, 0.045f), hair);
                Sphere(body, "Earring", new Vector3(side * 0.103f, 1.439f, 0.008f), new Vector3(0.019f, 0.036f, 0.017f), buckle);
                Transform arm = Child(body, "Shoulder", new Vector3(side * 0.167f, 1.281f, 0));
                Transform leg = Child(body, "Hip", new Vector3(side * 0.087f, 0.81f, 0));
                Sphere(arm, "Lavender sleeve", new Vector3(0, -0.167f, 0), new Vector3(0.108f, 0.407f, 0.105f), top);
                Sphere(arm, "Hand", new Vector3(0, -0.366f, 0.015f), new Vector3(0.070f, 0.106f, 0.063f), skin);
                Sphere(leg, "Upper leg", new Vector3(0, -0.13f, 0), new Vector3(0.15f, 0.35f, 0.16f), skin);
                Sphere(leg, "Stocking", new Vector3(0, -0.419f, 0), new Vector3(0.126f, 0.56f, 0.131f), stocking);
                Sphere(leg, "Ankle boot", new Vector3(0, -0.725f, 0.035f), new Vector3(0.109f, 0.169f, 0.213f), boots);
                Box(leg, "Buckle", new Vector3(side * 0.042f, -0.67f, 0.039f), new Vector3(0.025f, 0.026f, 0.045f), buckle);
                if (side < 0) { game.leftArm = arm; game.leftLeg = leg; }
                else { game.rightArm = arm; game.rightLeg = leg; }
            }
        }

        private void SetupImportedHero(LastTrain game, GameObject visual)
        {
            var renderer = visual.GetComponentInChildren<SkinnedMeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            var texture = AssetDatabase.LoadAssetAtPath<Texture>(TrainHeroAnimation.ArtFolder + "/YunaAtlas.png");
            if (!texture) throw new InvalidOperationException("Missing Yuna low-poly atlas");
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                name = "Yuna Low", mainTexture = texture, color = Color.white
            };
            material.SetFloat("_Smoothness", 0.08f);
            renderer.sharedMaterial = MaterialAsset(material, material.name);
            TrainHeroAnimation.Configure(game, visual);
            visual.AddComponent<YunaExpression>().Bind(game, renderer);
        }

        private void AuthorLighting(LastTrain game)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ColorOf("#858daa");
            game.atmosphere.fluorescentPools = new Light[2];
            // Two short-range pools share the four-light mobile budget with sweep and phone.
            for (int side = -1; side <= 1; side += 2)
            {
                var pool = Child(root, "Fluorescent bounce " + side, new Vector3(0f, 2.31f, side * 3.15f))
                    .gameObject.AddComponent<Light>();
                game.atmosphere.fluorescentPools[side < 0 ? 0 : 1] = pool;
                pool.type = LightType.Point;
                pool.color = ColorOf("#ffebd3");
                pool.range = 3.95f;
                pool.intensity = 1.35f;
                pool.shadows = LightShadows.None;
            }
            var light = new GameObject("Carriage wash").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.55f;
            light.shadows = LightShadows.Soft;
            light.shadowBias = 0.04f;
            light.shadowNormalBias = 0.25f;
            light.transform.rotation = Quaternion.Euler(55, -37, 0);
            game.carriageLight = light;

            var camera = new GameObject("Cinematic camera");
            camera.tag = "MainCamera";
            game.view = camera.AddComponent<Camera>();
            game.view.clearFlags = CameraClearFlags.SolidColor;
            game.view.backgroundColor = ColorOf("#101524");
            game.view.fieldOfView = 57;
            game.view.nearClipPlane = 0.04f;
            game.view.farClipPlane = 65;
            game.view.allowHDR = false;
            game.view.allowMSAA = false;
            var cameraData = game.view.GetUniversalAdditionalCameraData();
            cameraData.requiresColorTexture = false;
            cameraData.requiresDepthTexture = false;
            cameraData.renderPostProcessing = false;
            camera.AddComponent<AudioListener>();
        }

        private void AuthorStory(LastTrain game)
        {
            Material paper = Mat("Ticket paper", "#e0cab4");
            Material ink = Mat("Receipt ink", "#4b4a58");
            Material cup = Mat("Paper cup", "#ded7c9");
            Material cupRim = Mat("Cup rim", "#c4bbaa");
            Material phoneShell = Mat("Phone shell", "#1b1f2b");
            Material coat = Mat("Folded coat", "#5a5f7d");
            Material bag = Mat("Canvas bag", "#4d4a52");
            Material silhouette = Mat("Staff silhouette", "#10131b", true);

            game.receipt = Box(root, "Receipt · folded", new Vector3(1.02f, 0.476f, -2.61f), new Vector3(0.233f, 0.009f, 0.136f), paper);
            Box(game.receipt.transform, "Receipt print", new Vector3(0, 0.54f, 0.34f), new Vector3(0.72f, 0.05f, 0.04f), ink);

            game.receiptDuplicate = Box(root, "Receipt · duplicate", new Vector3(1.02f, 0.476f, -2.36f), new Vector3(0.233f, 0.009f, 0.136f), paper);
            Box(game.receiptDuplicate.transform, "Duplicate print", new Vector3(0, 0.54f, 0.34f), new Vector3(0.72f, 0.05f, 0.04f), ink);
            foreach(var slip in new[]{ game.receipt, game.receiptDuplicate })
            {
                for(int i=0; i<6; i++)
                    Box(slip.transform, "Ink line", new Vector3(-.15f+i*.052f,.54f,-.10f), new Vector3(.012f,.045f,i%3==0?.37f:.55f), ink);
                for(int i=0; i<9; i++)
                    Box(slip.transform, "Barcode", new Vector3(.26f+i*.012f,.54f,.01f), new Vector3(.005f,.045f,.54f), ink);
            }
            game.receiptDuplicate.SetActive(false);

            var cups = Child(root, "Overtime cups", new Vector3(-1.02f, 0.545f, .9f));
            for (int i = 0; i < 4; i++)
            {
                GameObject body = Cylinder(cups, "Paper cup " + i, new Vector3(0, 0, -0.48f + i * 0.32f), 0.040f, 0.150f, cup);
                Cylinder(body.transform, "Cup rim", new Vector3(0, 1f, 0), .54f, .09f, cupRim);
                Cylinder(body.transform, "Coffee", new Vector3(0, 1.05f, 0), .455f, .04f, ink);
                Cylinder(body.transform, "Kraft sleeve", new Vector3(0, -.08f, 0), .515f, .84f, paper);
            }
            game.cupRow = cups.gameObject;
            game.cupRow.SetActive(false);

            var phone = Box(root, "Phone · Yuna's own", new Vector3(1.02f, 0.492f, 4.80f), new Vector3(0.106f, 0.027f, 0.207f), phoneShell);
            GameObject screen = Box(phone.transform, "Phone screen", new Vector3(0, 0.56f, 0), new Vector3(0.85f, 0.22f, 0.86f),
                Mat("Final phone screen", "#c9d6f2", true));
            Box(phone.transform,"Camera island",new Vector3(.19f,-.54f,.29f),new Vector3(.44f,.13f,.29f),ink);
            for(int i=0;i<2;i++)
                Cylinder(phone.transform,"Lens",new Vector3(.19f,-.62f,.23f+.12f*i),.088f,.09f,phoneShell);
            game.seatPhone = phone;
            game.seatPhoneScreen = screen.GetComponent<Renderer>();
            game.seatPhoneScreen.enabled = false;
            phone.SetActive(false);

            game.phoneGlow = Child(root, "Phone glow", new Vector3(1.02f, 0.62f, 4.82f)).gameObject.AddComponent<Light>();
            game.phoneGlow.type = LightType.Point;
            game.phoneGlow.color = ColorOf("#cfe0ff");
            game.phoneGlow.range = 1.7f;
            game.phoneGlow.intensity = 0;
            game.phoneGlow.shadows = LightShadows.None;

            var folded = Box(root, "Folded coat", new Vector3(1.03f, 0.52f, 4.04f), new Vector3(0.40f, 0.10f, 0.30f), coat);
            Box(folded.transform, "Coat fold", new Vector3(0, 0.55f, 0.24f), new Vector3(0.92f, 0.22f, 0.20f), coat);
            Box(folded.transform, "Bag", new Vector3(0.05f, 0.72f, -0.86f), new Vector3(0.78f, 1.05f, 0.58f), bag);
            Box(folded.transform, "Collar", new Vector3(.28f,.56f,0), new Vector3(.30f,.17f,.46f), ink);
            for (int i=0;i<3;i++)
                Cylinder(folded.transform, "Coat button", new Vector3(-.32f+i*.16f,.56f,-.07f),.025f,.064f,cupRim);
            Material brassKey = Mat("House key brass", "#d8b468");
            Box(folded.transform, "House key blade", new Vector3(.08f, .64f, .18f), new Vector3(.18f, .05f, .04f), brassKey);
            Cylinder(folded.transform, "House key bow", new Vector3(-.04f, .64f, .18f), .045f, .05f, brassKey);
            game.coatProp = folded;
            game.coatProp.SetActive(false);

            var staff = Child(root, "Staff silhouette", new Vector3(0.08f, 0.014f, 7.24f));
            // A station attendant in profile, backlit by the depot.
            void Limb(string name, Vector3 a, Vector3 b, float width)
            {
                var part = Sphere(staff, name, (a + b) * .5f, new Vector3(width, (b - a).magnitude + width * .58f, width), silhouette);
                part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            }
            Sphere(staff, "Uniform jacket", new Vector3(.025f, 1.18f, -.02f), new Vector3(.44f, .73f, .31f), silhouette);
            Sphere(staff, "Uniform hem", new Vector3(0, .96f, 0), new Vector3(.40f, .32f, .30f), silhouette);
            Limb("Collar", new Vector3(.04f, 1.39f, 0), new Vector3(.08f, 1.6f, -.06f), .14f);
            Sphere(staff, "Staff head", new Vector3(.09f, 1.62f, -.08f), new Vector3(.21f, .265f, .23f), silhouette);
            Cylinder(staff, "Cap", new Vector3(.09f, 1.72f, -.08f), .133f, .082f, silhouette);
            Sphere(staff, "Visor", new Vector3(.15f, 1.682f, -.159f), new Vector3(.234f, .035f, .188f), silhouette);
            foreach (int side in new[] { -1, 1 })
            {
                var foot = new Vector3(side * .125f, .094f, -side * .105f);
                Limb("Trouser leg", new Vector3(side * .088f, .94f, 0), foot, .166f);
                Sphere(staff, "Shoe", foot + new Vector3(.018f, -.033f, -.048f), new Vector3(.15f,.12f,.26f), silhouette);
                Vector3 elbow = new Vector3(side * .23f, 1.14f, -.055f);
                Limb("Sleeve", new Vector3(.038f + side * .14f, 1.39f, 0), elbow, .15f);
                Limb("Forearm", elbow, side > 0 ? new Vector3(.12f,1.49f,-.22f) : new Vector3(-.20f,.84f,-.125f), .115f);
            }
            game.staffSilhouette = staff.gameObject;
            game.staffSilhouette.SetActive(false);
        }

        private void AuthorAtmosphere(LastTrain game)
        {
            var atmosphere = root.gameObject.AddComponent<TrainAtmosphere>();
            atmosphere.journey = game;
            game.atmosphere = atmosphere;

            // 1. Hand straps clamped to exact Carriage.fbx overhead handrail (X=±1.08, Y=2.04, between brackets)
            Material strapBand = Mat("Hand strap band", "#252a3a");
            Material strapRing = Mat("Hand strap ring", "#d6d9e6");
            Material posterFrame = Mat("Transit poster frame", "#202638");
            Material posterCard = Mat("Transit poster card", "#3c4663");
            Material posterAccent = Mat("Transit poster accent", "#c7b7df", true);
            Material routeLine = Mat("Transit route line", "#e5c98a", true);

            Transform strapsRoot = Child(root, "Hanging hand straps", Vector3.zero);
            var strapList = new List<Transform>();
            float[] strapZs = { -5.4f, -3.6f, -1.8f, 0f, 1.8f, 3.6f, 5.4f };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < strapZs.Length; i++)
                {
                    Transform pivot = Child(strapsRoot, $"HandStrap_{side}_{i}", new Vector3(side * 1.08f, 2.04f, strapZs[i]));
                    // Rail clamp collar wrapped tightly around the 17 mm chrome bar
                    Box(pivot, "Rail collar", Vector3.zero, new Vector3(0.044f, 0.044f, 0.042f), strapBand);
                    Box(pivot, "Strap belt", new Vector3(0f, -0.075f, 0f), new Vector3(0.014f, 0.13f, 0.026f), strapBand);
                    Box(pivot, "Ring top", new Vector3(0f, -0.145f, 0f), new Vector3(0.016f, 0.018f, 0.088f), strapRing);
                    Box(pivot, "Ring bottom", new Vector3(0f, -0.230f, 0f), new Vector3(0.016f, 0.020f, 0.088f), strapRing);
                    Box(pivot, "Ring front", new Vector3(0f, -0.188f, 0.039f), new Vector3(0.016f, 0.085f, 0.014f), strapRing);
                    Box(pivot, "Ring back", new Vector3(0f, -0.188f, -0.039f), new Vector3(0.016f, 0.085f, 0.014f), strapRing);
                    strapList.Add(pivot);
                }

                // Subtle overhead transit route strips mounted cleanly above the luggage rack
                for (int bay = 0; bay < 3; bay++)
                {
                    float pz = -3.6f + bay * 3.6f;
                    Transform poster = Child(root, $"TransitPoster_{side}_{bay}", new Vector3(side * 1.38f, 2.34f, pz));
                    poster.localRotation = Quaternion.Euler(12f, side > 0 ? 90f : -90f, 0f);
                    Box(poster, "Frame", Vector3.zero, new Vector3(1.06f, 0.18f, 0.014f), posterFrame);
                    Box(poster, "Card", new Vector3(0f, 0f, -0.008f), new Vector3(0.98f, 0.14f, 0.006f), posterCard);
                    Box(poster, "Route bar", new Vector3(0f, 0.012f, -0.012f), new Vector3(0.80f, 0.014f, 0.004f), bay == 1 ? routeLine : posterAccent);
                    for (int dot = -2; dot <= 2; dot++)
                        Box(poster, "Stop node", new Vector3(dot * 0.18f, 0.012f, -0.014f), new Vector3(0.024f, 0.024f, 0.004f), strapRing);
                    foreach (Transform part in poster)
                        GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }
            atmosphere.handStraps = strapList.ToArray();

            // 2. World-space Car Number Plate beside front doorway
            Box(root, "Car number plate", new Vector3(0.74f, 1.89f, 6.82f), new Vector3(0.28f, 0.085f, 0.014f), posterFrame);
            game.carNumberText = WorldSign("CAR 01", new Vector3(0.74f, 1.89f, 6.811f), 0.042f, "#d0bee8");

            // 3. Real 3D Passing Night City outside both windows (catenary poles, mid buildings, far skyline)
            Author3DCity(atmosphere);

            // 4. Soft passing warm city streetlight sweep outside windows (non-strobing)
            Light sweep = Child(root, "City night sweep", new Vector3(1.85f, 1.55f, 8f)).gameObject.AddComponent<Light>();
            sweep.type = LightType.Point;
            sweep.color = ColorOf("#ffbe76");
            sweep.range = 5.4f;
            sweep.intensity = 0f;
            sweep.enabled = false;
            sweep.shadows = LightShadows.None;
            atmosphere.citySweepLight = sweep;

            // 6. Subtle floating ambient dust motes catching fluorescent light
            var dustObj = Child(root, "Carriage dust", new Vector3(0f, 1.45f, 0f)).gameObject;
            var ps = dustObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.016f, 0.030f);
            main.startColor = new Color(0.84f, 0.89f, 1f, 0.14f);
            main.maxParticles = 32;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = 4f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.1f, 1.9f, 12.2f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;
            var psRenderer = dustObj.GetComponent<ParticleSystemRenderer>();
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (particleShader)
            {
                var dustMat = new Material(particleShader) { color = new Color(0.86f, 0.90f, 1f, 0.16f) };
                if (dustMat.HasProperty("_Surface")) dustMat.SetFloat("_Surface", 1f);
                if (dustMat.HasProperty("_Blend")) dustMat.SetFloat("_Blend", 0f);
                psRenderer.sharedMaterial = MaterialAsset(dustMat, "Carriage dust mote");
            }
            atmosphere.dustParticles = ps;

            // Wire HUD vignette if TrainUI authored it
            var vignetteObj = GameObject.Find("Composure vignette");
            if (vignetteObj)
            {
                atmosphere.vignetteGroup = vignetteObj.GetComponent<CanvasGroup>();
                atmosphere.vignetteImage = vignetteObj.GetComponent<UnityEngine.UI.RawImage>();
            }
        }

        private void Author3DCity(TrainAtmosphere atmosphere)
        {
            Transform cityRoot = Child(root, "Passing 3D night city", Vector3.zero);
            Material concrete = Mat("City viaduct", "#1b2234", true);
            Material poleMetal = Mat("City catenary pole", "#2c354c", true);
            Material bldgDark = Mat("City building dark", "#131929", true);
            Material bldgMid = Mat("City building mid", "#1b2338", true);
            Material bldgFar = Mat("City skyline far", "#0f1524", true);
            Material winWarm = Mat("City window warm", "#f0c98d", true);
            Material neonCyan = Mat("City neon cyan", "#7aa6d9", true);
            Material beaconRed = Mat("City beacon red", "#d65a6a", true);

            // Static elevated viaduct parapet wall along both sides outside the train
            for (int side = -1; side <= 1; side += 2)
                Box(cityRoot, "Viaduct parapet " + side, new Vector3(side * 2.55f, 0.15f, 0f), new Vector3(0.28f, 1.35f, 58f), concrete).isStatic = true;

            // Near layer: steel catenary power poles zipping past right outside the windows
            var nearList = new List<Transform>();
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float z = -25f + i * 9.3f + (side > 0 ? 0f : 4.5f);
                    Transform pole = Child(cityRoot, $"CatenaryPole_{side}_{i}", new Vector3(side * 2.72f, 0f, z));
                    Box(pole, "Mast", new Vector3(0f, 2.3f, 0f), new Vector3(0.14f, 5.2f, 0.14f), poleMetal);
                    Box(pole, "Crossarm", new Vector3(-side * 0.45f, 3.65f, 0f), new Vector3(0.95f, 0.08f, 0.08f), poleMetal);
                    Box(pole, "Signal lamp", new Vector3(-side * 0.14f, 1.75f, 0f), new Vector3(0.06f, 0.16f, 0.06f), i % 3 == 0 ? winWarm : neonCyan);
                    nearList.Add(pole);
                }
            }
            atmosphere.cityNearProps = nearList.ToArray();

            // Mid layer: varied 3D city office/apartment blocks with lit window bands & neon accents
            var midList = new List<Transform>();
            float[] midHeights = { 9.5f, 14.2f, 7.8f, 16.5f, 11.4f, 8.6f, 13.8f, 10.2f, 15.0f, 9.0f, 12.6f, 7.4f };
            float[] midDepths = { 3.6f, 4.4f, 3.1f, 4.8f, 3.8f, 3.3f, 4.2f, 3.5f, 4.5f, 3.2f, 4.0f, 3.4f };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < midHeights.Length; i++)
                {
                    float z = -26f + i * 4.55f + (side > 0 ? 0.8f : -0.9f);
                    float xDist = 7.4f + (i % 3) * 2.15f;
                    float h = midHeights[i];
                    float d = midDepths[i];
                    float w = 3.2f + (i % 2) * 1.1f;
                    Transform bldg = Child(cityRoot, $"CityBlock_{side}_{i}", new Vector3(side * xDist, 0f, z));
                    Box(bldg, "Tower", new Vector3(0f, h * 0.5f - 2.6f, 0f), new Vector3(w, h, d), (i % 2 == 0) ? bldgDark : bldgMid);
                    // Rooftop aviation beacon on tall buildings
                    if (h > 12f)
                        Box(bldg, "Beacon", new Vector3(0f, h - 2.45f, 0f), new Vector3(0.22f, 0.22f, 0.22f), beaconRed);
                    midList.Add(bldg);
                }
            }
            atmosphere.cityMidBuildings = midList.ToArray();

            // Far layer: tall background skyline skyscrapers for deep 3D perspective parallax
            var farList = new List<Transform>();
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float z = -28f + i * 10.8f + (side > 0 ? 2.2f : -2.4f);
                    float h = 19f + (i % 3) * 5.5f;
                    Transform tower = Child(cityRoot, $"Skyscraper_{side}_{i}", new Vector3(side * (16.8f + (i % 2) * 2.2f), 0f, z));
                    Box(tower, "Shaft", new Vector3(0f, h * 0.5f - 3.5f, 0f), new Vector3(4.5f, h, 5.2f), bldgFar);
                    Box(tower, "Crown strip", new Vector3(-side * 2.28f, h - 4.8f, 0f), new Vector3(0.06f, 0.32f, 4.4f), i % 2 == 0 ? neonCyan : winWarm);
                    Box(tower, "Roof light", new Vector3(0f, h - 3.35f, 0f), new Vector3(0.28f, 0.28f, 0.28f), beaconRed);
                    farList.Add(tower);
                }
            }
            atmosphere.cityFarTowers = farList.ToArray();
        }

        private UnityEngine.UI.Text WorldSign(string message, Vector3 pos, float height, string color)
        {
            var item = new GameObject("Sign · " + message, typeof(RectTransform), typeof(Canvas));
            item.transform.SetParent(root, false);
            item.transform.position = pos;
            item.transform.localScale = Vector3.one * 0.0015f;
            var rect = (RectTransform)item.transform;
            rect.sizeDelta = new Vector2(340, 180);
            item.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            return TrainUI.Label(item.transform, message, 0, 0, 340, 180, Mathf.RoundToInt(height / 0.0015f),
                ColorOf(color), TextAnchor.MiddleCenter, true);
        }

        internal static Transform Child(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size,
            Material material, bool collider = false) => Shape(PrimitiveType.Cube, parent, name, position, size, material, collider);

        private static GameObject Sphere(Transform parent, string name, Vector3 position, Vector3 size, Material material)
            => Shape(PrimitiveType.Sphere, parent, name, position, size, material, false);

        private static GameObject Cylinder(Transform parent, string name, Vector3 position, float radius, float length, Material material)
            => Shape(PrimitiveType.Cylinder, parent, name, position, new Vector3(radius * 2, length / 2, radius * 2), material, false);

        private static GameObject Shape(PrimitiveType kind, Transform parent, string name, Vector3 position,
            Vector3 size, Material material, bool collider)
        {
            GameObject item = GameObject.CreatePrimitive(kind);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = size;
            var renderer = item.GetComponent<Renderer>();
            if (material) renderer.sharedMaterial = material;
            else renderer.enabled = false;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (parent.name == "Built-in carriage modules" && material) item.isStatic = true;
            if (!collider) Object.DestroyImmediate(item.GetComponent<Collider>());
            return item;
        }

        private Material Mat(string name, string hex, bool unlit = false)
        {
            if (materials.TryGetValue(name, out var existing)) return existing;
            bool facade = name is "City building dark" or "City building mid" or "City skyline far";
            string shader = facade ? "Last Train/Moving Windows" :
                unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit";
            var material = new Material(Shader.Find(shader)) { enableInstancing = true };
            if (facade)
            {
                // Windows share the tower draw and stay fixed to its local coordinates as it wraps.
                material.EnableKeyword("_CITY_FACADE");
                material.SetColor("_SkyTint", ColorOf(hex));
                material.SetFloat("_Far", name == "City skyline far" ? 1f : 0f);
            }
            else material.color = ColorOf(hex);
            if (!unlit)
            {
                (float metallic, float smoothness) = name switch
                {
                    "Carriage Chrome" => (.76f, .82f),
                    "Brushed steel" or "Carriage Steel" or "Carriage Rack" => (.52f, .48f),
                    "Steel mullions" or "Carriage DoorFrame" or "Carriage LampHousing" => (.32f, .38f),
                    "Carriage Floor" or "Aisle linoleum" => (0f, .56f),
                    "Carriage Runner" => (0f, .42f),
                    "Carriage SeatCushion" or "Lavender upholstery" or "Hand strap band" => (0f, .12f),
                    "Carriage SeatShell" or "Carriage SeatWelt" or "Hand strap ring" => (0f, .36f),
                    "Carriage WallUpper" or "Carriage WallLower" or "Enamel panels" => (.08f, .32f),
                    _ => (0f, .19f)
                };
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Smoothness", smoothness);
            }
            materials[name] = MaterialAsset(material, name);
            return materials[name];
        }

        private static Material MaterialAsset(Material value, string name)
        {
            const string folder = Art + "Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_Game/Art", "Materials");
            string path = $"{folder}/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!existing) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, existing);
            Object.DestroyImmediate(value);
            return existing;
        }

        internal static Color ColorOf(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color result);
            return result;
        }
    }
}
