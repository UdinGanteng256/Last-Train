using System.Collections.Generic;
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastTrainGame.Editor
{
    internal sealed class TrainCarriage
    {
        private const string Art = "Assets/_Game/Art/";
        private readonly Dictionary<string, Material> materials = new();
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
            Material alert = Mat("Memory marker", "#e8c4a0", true);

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
                    Box(procedural, "Lamp diffuser", new Vector3(x * 0.58f, 2.478f, z), new Vector3(0.16f, 0.025f, 2.03f), lantern);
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
                    game.finalBarrier = Box(root, "Exit collision", new Vector3(0, 1.12f, z), new Vector3(1.05f, 2.3f, 0.17f), null, true).GetComponent<Collider>();
                    for (int side = -1; side <= 1; side += 2)
                        Box(root, "Exit jamb collision", new Vector3(side * 1.008f, 1.12f, z), new Vector3(0.96f, 2.3f, 0.26f), null, true);
                }
                Box(root, "Door threshold", new Vector3(0, 0.014f, z - end * 0.24f), new Vector3(1.20f, 0.019f, 0.22f), silver);
                Transform a = DoorLeaf(-1, z, dark, silver, trim);
                Transform b = DoorLeaf(1, z, dark, silver, trim);
                if (end == 1) { game.doorLeft = a; game.doorRight = b; }
            }

            Box(root, "Clock casing", new Vector3(0, 2.31f, 6.74f), new Vector3(0.49f, 0.22f, 0.04f), cloth);
            WorldSign("00:00", new Vector3(0, 2.31f, 6.713f), 0.16f, "#eed2b8");
            Box(root, "Door label", new Vector3(0, 1.89f, 6.82f), new Vector3(0.31f, 0.085f, 0.014f), dark);
            WorldSign("EXIT", new Vector3(0, 1.89f, 6.811f), 0.062f, "#cfd9ee");

            game.exit = Child(root, "Exit interaction", new Vector3(0, 0.8f, 6.7f));
            game.beacon = Box(root, "Interaction marker", Vector3.zero, Vector3.one, alert).transform;
            game.beacon.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var skyMaterial = MaterialAsset(new Material(Shader.Find("Last Train/Moving Windows")), "Passing exterior");
            var sky = new GameObject("Passing exterior · shared contrast").transform;
            game.outside = Box(sky, "West skyline", new Vector3(-1.58f, 1.43f, 0), new Vector3(0.04f, 3.2f, 30), skyMaterial).GetComponent<Renderer>();
            Renderer east = Box(sky, "East skyline", new Vector3(1.58f, 1.43f, 0), new Vector3(0.04f, 3.2f, 30), skyMaterial).GetComponent<Renderer>();
            game.outside = CombineSky(sky, game.outside, east, skyMaterial);
            Box(root, "Vestibule walkway", new Vector3(0, -0.115f, 7.44f), new Vector3(1.40f, 0.23f, 0.98f), floor, true);
            Box(root, "Sunrise beyond vestibule", new Vector3(0, 1.28f, 7.90f), new Vector3(1.7f, 2.6f, 0.09f), Mat("Sunrise portal", "#f6dbb5", true));
            game.sunriseLight = Child(root, "Returning daylight", new Vector3(0.04f, 1.68f, 7.30f)).gameObject.AddComponent<Light>();
            game.sunriseLight.type = LightType.Point;
            game.sunriseLight.color = ColorOf("#ffd1a0");
            game.sunriseLight.range = 4.2f;
            game.sunriseLight.intensity = 0;
            game.sunriseLight.shadows = LightShadows.None;

            if (finalArt) ImportCarriage();
            AuthorPlayer(game);
            game.handPhone = Box(game.character, "Yuna’s phone", new Vector3(0.16f, 1.04f, 0.27f), new Vector3(0.071f, 0.143f, 0.019f), dark);
            game.handPhone.transform.localRotation = Quaternion.Euler(-28, 0, -14);
            Box(game.handPhone.transform, "Phone display", new Vector3(0, 0, -0.51f), new Vector3(0.80f, 0.84f, 0.04f), Mat("Final phone screen", "#d2d9e7", true));
            game.handPhone.SetActive(false);
            AuthorPhases(game, wall, dark, alert);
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
            bool isTripo = TrainHeroAnimation.ModelPath.Contains("YunaCinematic", StringComparison.Ordinal);
            Texture tripoAtlas = isTripo
                ? AssetDatabase.LoadAssetAtPath<Texture>(Art + "YunaCinematic/AcceptedAtlas.png") : null;
            if (isTripo && !tripoAtlas)
                throw new InvalidOperationException("The accepted Tripo atlas is missing from Assets/_Game/Art/YunaCinematic/AcceptedAtlas.png.");
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!slots[i]) continue;
                    string section = slots[i].name.Contains("Body") ? "Body"
                        : slots[i].name.Contains("Outfit") ? "Outfit" : "Hair";
                    var texture = isTripo ? slots[i].mainTexture ? slots[i].mainTexture : tripoAtlas
                        : AssetDatabase.LoadAssetAtPath<Texture>($"{Art}Hero/Textures/T_Yuna_{section}_BaseColor.png");
                    Color color = texture ? Color.white : slots[i].HasProperty("_Color") ? slots[i].color : Color.white;
                    var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
                    material.name = "Yuna " + slots[i].name;
                    material.SetFloat("_Smoothness", isTripo ? 0.22f : section == "Hair" ? 0.23f : 0.18f);
                    material.mainTexture = texture ? texture : slots[i].mainTexture;
                    slots[i] = MaterialAsset(material, "Yuna " + slots[i].name);
                }
                renderer.sharedMaterials = slots;
            }
            TrainHeroAnimation.Configure(game, visual);
        }

        private void AuthorLighting(LastTrain game)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ColorOf("#a4a8c5");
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
            game.view.farClipPlane = 32;
            game.view.allowHDR = false;
            game.view.allowMSAA = false;
            camera.AddComponent<AudioListener>();
        }

        private void AuthorPhases(LastTrain game, Material wall, Material dark, Material alert)
        {
            var ticket = Box(root, "Ticket · fading ink", new Vector3(finalArt ? 0.86f : 0.715f, finalArt ? 0.485f : 0.564f, -2.61f), new Vector3(0.233f, 0.030f, 0.136f), Mat("Ticket paper", "#e0cab4"));
            Box(ticket.transform, "Ticket print", new Vector3(0, 0.52f, 0.03f), new Vector3(0.73f, 0.06f, 0.10f), dark);
            Box(ticket.transform, "Ticket fare mark", new Vector3(0.22f, 0.52f, -0.23f), new Vector3(0.19f, 0.06f, 0.10f), alert);

            var photo = Box(root, "Instant photograph", new Vector3(finalArt ? -0.86f : -0.76f, finalArt ? 0.485f : 0.562f, finalArt ? 0.61f : 0.03f), new Vector3(0.228f, 0.028f, 0.218f), Mat("Photo paper", "#efe4d6"));
            Texture photoTexture = finalArt
                ? AssetDatabase.LoadAssetAtPath<Texture>(Art + "Memory/PlatformPhoto.png")
                    ?? AssetDatabase.LoadAssetAtPath<Texture>(Art + "Memory/Photo.png")
                : null;
            if (photoTexture)
            {
                var image = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { mainTexture = photoTexture };
                var card = GameObject.CreatePrimitive(PrimitiveType.Quad);
                card.name = "Photograph print";
                card.transform.SetParent(root, false);
                card.transform.position = photo.transform.position + Vector3.up * 0.016f + Vector3.forward * 0.012f;
                card.transform.rotation = Quaternion.Euler(90, 0, 0);
                card.transform.localScale = new Vector3(0.193f, 0.172f, 1);
                card.GetComponent<Renderer>().sharedMaterial = MaterialAsset(image, "Family photograph");
                Object.DestroyImmediate(card.GetComponent<Collider>());
                card.transform.SetParent(photo.transform, true);
                game.memoryPhoto.texture = photoTexture;
            }
            else Box(photo.transform, "Photo print", new Vector3(0, 0.52f, 0.05f), new Vector3(0.86f, 0.04f, 0.76f), wall);

            var phone = Box(root, "Phone · saved message", new Vector3(finalArt ? 0.86f : 0.76f, finalArt ? 0.493f : 0.565f, finalArt ? 4.8f : 5.19f), new Vector3(0.106f, 0.042f, 0.207f), dark);
            if (finalArt)
            {
                Mesh shell = AssetDatabase.LoadAllAssetsAtPath(Art + "Memory/PhoneShell.obj").OfType<Mesh>().FirstOrDefault();
                if (shell) phone.GetComponent<MeshFilter>().sharedMesh = shell;
            }
            Box(phone.transform, "Phone screen", new Vector3(0, 0.52f, 0), new Vector3(0.83f, 0.05f, 0.88f), Mat("Phone notification", "#a6acd4", true));

            game.phases = new[]
            {
                Phase("Awakening", "ticket", ticket, "Last spring. On the back, in Mom’s handwriting: Keep this side dry.", "I meant to come home.", "#a8b9ea", "#304a7c", 0.30f),
                Phase("Familiarity", "photograph", photo, "A crease runs through the photograph. I’m squinting. Mom’s still holding the bento bag.", "You always got there first.", "#ebc6b0", "#72506a", 0.20f),
                Phase("Denial", "phone", phone, "Take your time. When you get home, send me ‘I’m home.’ That’s enough.", "I thought I had more time.", "#727caa", "#080e20", 0.11f),
                Phase("Acceptance", "", null, "", "When I get home, I’ll call someone I miss.", "#ffe0b9", "#dca478", 0.035f)
            };
        }

        private static LastTrain.Phase Phase(string title, string item, GameObject prop, string memory,
            string reaction, string wash, string sky, float volume)
            => new() { title = title, item = item, prop = prop, memory = memory, reaction = reaction,
                wash = ColorOf(wash), outside = ColorOf(sky), trainVolume = volume };

        private void WorldSign(string message, Vector3 pos, float height, string color)
        {
            var item = new GameObject("Sign · " + message, typeof(RectTransform), typeof(Canvas));
            item.transform.SetParent(root, false);
            item.transform.position = pos;
            item.transform.localScale = Vector3.one * 0.0015f;
            var rect = (RectTransform)item.transform;
            rect.sizeDelta = new Vector2(340, 180);
            item.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            TrainUI.Label(item.transform, message, 0, 0, 340, 180, Mathf.RoundToInt(height / 0.0015f),
                ColorOf(color), TextAnchor.MiddleCenter, true);
        }

        internal static Transform Child(Transform parent, string name, Vector3 position)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(parent, false);
            transform.localPosition = position;
            return transform;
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
            if (materials.TryGetValue(name, out var material)) return material;
            material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"))
                { color = ColorOf(hex) };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.19f);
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
