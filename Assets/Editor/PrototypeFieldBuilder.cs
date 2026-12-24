using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fermata.EditorTools
{
    /// <summary>
    /// Unity 기본 오브젝트만으로 테스트 필드, 플레이어, 적, 소품을 만든다.
    /// 다시 실행하면 Prototype 폴더의 프리팹·재질과 Prototype_Field 씬을 새로 덮어쓴다.
    /// </summary>
    public static class PrototypeFieldBuilder
    {
        const string ScenePath = "Assets/Scenes/Prototype_Field.unity";
        const string PrefabFolder = "Assets/Prefabs/Prototype";
        const string MaterialFolder = "Assets/Materials/Prototype";

        static readonly Vector2 FieldRadius = new Vector2(15f, 10f);
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Material outline;

        [MenuItem("FERMATA/기초 필드 씬 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("FERMATA", "플레이를 멈춘 뒤 다시 실행해 주세요.", "확인");
                return;
            }
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("FERMATA",
                    "Prototype_Field 씬과 Prototype 폴더의 프리팹·재질을 처음 상태로 다시 만듭니다.\n직접 고친 내용은 사라집니다.",
                    "다시 만들기", "취소"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            materials.Clear();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            outline = Unlit("Outline", "10151D");

            GameObject playerPrefab = BuildPlayer();
            GameObject enemyPrefab = BuildEnemy();
            GameObject[] trees = { BuildTree("Tree_A", 1f, "1F5A5C", "2B7470"), BuildTree("Tree_B", 1.25f, "274B68", "33648A") };
            GameObject bush = BuildBush();
            GameObject rock = BuildRock();
            GameObject pillar = BuildPillar();
            GameObject grass = BuildGrass();

            BuildLighting();
            BuildGround();
            BuildBoundary();
            BuildProps(trees, bush, rock, pillar, grass);

            GameObject player = Place(playerPrefab, null, new Vector3(-3f, 0f, -1f));
            FollowCamera follow = BuildCamera(player.transform);

            var systems = new GameObject("Systems");
            systems.AddComponent<GameFeel>().followCamera = follow;
            var hud = systems.AddComponent<PrototypeHud>();
            hud.input = player.GetComponent<PlayerInputReader>();
            hud.playerHealth = player.GetComponent<Health>();

            var enemies = new GameObject("Enemies").transform;
            foreach (Vector3 position in new[] { new Vector3(5f, 0f, 1f), new Vector3(9f, 0f, -3f), new Vector3(8f, 0f, 5f) })
            {
                var enemy = Place(enemyPrefab, enemies, position).GetComponent<SimpleEnemy>();
                enemy.target = player.transform;
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
            }

            follow.Snap();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = follow.gameObject;
            Debug.Log("[FERMATA] 기초 필드 씬을 만들었습니다: " + ScenePath);
        }

        /// <summary>R 키 재시작(SceneManager.LoadScene)이 되려면 빌드 목록에 씬이 있어야 한다.</summary>
        static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == ScenePath)) return;
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------- 캐릭터 ----------

        class Rig
        {
            public GameObject root;
            public Transform visual, body, arm;
            public PaperRig paper;
            public readonly List<Renderer> tint = new List<Renderer>();
        }

        static GameObject BuildPlayer()
        {
            Rig rig = CreateRig("Player", 1f);
            Material coat = Unlit("Coat", "27324A"), coatDark = Unlit("CoatDark", "1B2336");
            Material skin = Unlit("Skin", "F3D9C4"), hair = Unlit("Hair", "F1F3F6"), hairShade = Unlit("HairShade", "CBD4E0");
            Material white = Unlit("White", "FFFFFF"), gold = Unlit("Gold", "E8C678"), dark = Unlit("Dark", "141A26");

            AddLegs(rig, coatDark);
            Part(rig, rig.body, PrimitiveType.Capsule, "CoatTail", -0.24f, -0.3f, 0.24f, 0.62f, -24f, coatDark, 1);
            Part(rig, rig.body, PrimitiveType.Capsule, "Coat", 0f, -0.1f, 0.58f, 0.78f, 0f, coat, 2);
            Part(rig, rig.body, PrimitiveType.Sphere, "Shirt", 0.14f, 0f, 0.2f, 0.36f, 0f, white, 3);
            Part(rig, rig.body, PrimitiveType.Sphere, "Button", 0.14f, 0.1f, 0.09f, 0.09f, 0f, gold, 4);
            Part(rig, rig.body, PrimitiveType.Sphere, "HairBack", -0.08f, 0.56f, 0.88f, 0.84f, 0f, hairShade, 5);
            Part(rig, rig.body, PrimitiveType.Sphere, "Face", 0.05f, 0.5f, 0.72f, 0.66f, 0f, skin, 6);
            Part(rig, rig.body, PrimitiveType.Sphere, "EyeBack", 0.1f, 0.46f, 0.09f, 0.17f, 0f, dark, 7);
            Part(rig, rig.body, PrimitiveType.Sphere, "EyeFront", 0.3f, 0.46f, 0.09f, 0.17f, 0f, dark, 7);
            Part(rig, rig.body, PrimitiveType.Sphere, "HairTop", -0.02f, 0.78f, 0.84f, 0.4f, 6f, hair, 8);
            Part(rig, rig.body, PrimitiveType.Sphere, "HairSide", -0.32f, 0.52f, 0.26f, 0.56f, -8f, hair, 8);
            Part(rig, rig.body, PrimitiveType.Capsule, "HairTuft", 0.02f, 1.02f, 0.14f, 0.32f, -28f, hair, 7);

            Part(rig, rig.arm, PrimitiveType.Capsule, "Baton", 0.92f, 0f, 0.07f, 1f, 90f, gold, 10);
            Part(rig, rig.arm, PrimitiveType.Capsule, "Sleeve", 0.18f, 0f, 0.19f, 0.46f, 90f, coat, 11);
            Part(rig, rig.arm, PrimitiveType.Sphere, "Glove", 0.42f, 0f, 0.22f, 0.22f, 0f, white, 12);

            var health = rig.root.AddComponent<Health>();
            health.max = 6;
            AddCapsule(rig.root, 0.38f, 1.5f);
            rig.root.AddComponent<PlayerInputReader>();
            var player = rig.root.AddComponent<PlayerController>();
            player.rig = rig.paper;
            player.slash = AddSlash(rig.root.transform, "Slash_Player", new Color(1f, 0.93f, 0.68f, 0.95f));
            AddHealthBar(rig, health, Unlit("BarPlayer", "7FE0B0"));
            return SavePrefab(Finish(rig), "Player");
        }

        static GameObject BuildEnemy()
        {
            Rig rig = CreateRig("Enemy", 1.1f);
            Material armor = Unlit("Armor", "7B8494"), armorDark = Unlit("ArmorDark", "4C5464");
            Material cloth = Unlit("Cloth", "9C3445"), eye = Unlit("EnemyEye", "FFB45C");
            Material blade = Unlit("Blade", "C9D1DC"), dark = Unlit("Dark", "141A26");

            AddLegs(rig, armorDark);
            Part(rig, rig.body, PrimitiveType.Capsule, "Cape", -0.24f, -0.12f, 0.42f, 0.9f, -14f, cloth, 1);
            Part(rig, rig.body, PrimitiveType.Capsule, "Body", 0f, -0.1f, 0.7f, 0.82f, 0f, armorDark, 2);
            Part(rig, rig.body, PrimitiveType.Sphere, "Chest", 0.06f, 0.06f, 0.6f, 0.5f, 0f, armor, 3);
            Part(rig, rig.body, PrimitiveType.Capsule, "Plume", -0.18f, 0.94f, 0.2f, 0.5f, 34f, cloth, 4);
            Part(rig, rig.body, PrimitiveType.Sphere, "Helmet", 0f, 0.56f, 0.76f, 0.76f, 0f, armor, 5);
            Part(rig, rig.body, PrimitiveType.Cube, "Visor", 0.13f, 0.54f, 0.48f, 0.16f, 0f, dark, 6);
            Part(rig, rig.body, PrimitiveType.Sphere, "EyeBack", 0.08f, 0.54f, 0.09f, 0.09f, 0f, eye, 7);
            Part(rig, rig.body, PrimitiveType.Sphere, "EyeFront", 0.27f, 0.54f, 0.09f, 0.09f, 0f, eye, 7);

            Part(rig, rig.arm, PrimitiveType.Capsule, "Blade", 1.02f, 0f, 0.17f, 1.15f, 90f, blade, 10);
            Part(rig, rig.arm, PrimitiveType.Cube, "Guard", 0.52f, 0f, 0.1f, 0.4f, 0f, cloth, 11);
            Part(rig, rig.arm, PrimitiveType.Capsule, "Sleeve", 0.18f, 0f, 0.23f, 0.5f, 90f, armorDark, 12);
            Part(rig, rig.arm, PrimitiveType.Sphere, "Glove", 0.42f, 0f, 0.24f, 0.24f, 0f, armor, 13);

            var health = rig.root.AddComponent<Health>();
            health.max = 6;
            AddCapsule(rig.root, 0.45f, 1.6f);
            var enemy = rig.root.AddComponent<SimpleEnemy>();
            enemy.rig = rig.paper;
            enemy.slash = AddSlash(rig.root.transform, "Slash_Enemy", new Color(1f, 0.42f, 0.36f, 0.9f));

            var telegraph = new GameObject("Telegraph").AddComponent<AttackTelegraph>();
            telegraph.transform.SetParent(rig.root.transform, false);
            telegraph.area = FlatMesh(telegraph.transform, "Area", 0.05f, Transparent("TelegraphArea", new Color(1f, 0.2f, 0.18f, 0.22f)));
            telegraph.fill = FlatMesh(telegraph.transform, "Fill", 0.06f, Transparent("TelegraphFill", new Color(1f, 0.25f, 0.2f, 0.4f)));
            enemy.telegraph = telegraph;
            AddHealthBar(rig, health, Unlit("BarEnemy", "E2525C"));
            return SavePrefab(Finish(rig), "Enemy");
        }

        static Rig CreateRig(string name, float scale)
        {
            var rig = new Rig { root = new GameObject(name) };
            AddShadow(rig.root.transform, 0.95f * scale);
            rig.visual = Child(rig.root.transform, "Visual", new Vector3(0f, 0.04f, 0f));
            rig.visual.localScale = Vector3.one * scale;
            rig.visual.gameObject.AddComponent<Billboard>();
            Transform flip = Child(rig.visual, "Flip", Vector3.zero);
            rig.body = Child(flip, "Body", new Vector3(0f, 0.7f, 0f));
            rig.arm = Child(rig.body, "ArmPivot", new Vector3(0.08f, 0.02f, 0f));
            rig.paper = rig.root.AddComponent<PaperRig>();
            rig.paper.flip = flip;
            rig.paper.body = rig.body;
            rig.paper.armPivot = rig.arm;
            return rig;
        }

        static void AddLegs(Rig rig, Material material)
        {
            rig.paper.legBack = Child(rig.body, "LegBack", new Vector3(-0.14f, -0.32f, 0f));
            rig.paper.legFront = Child(rig.body, "LegFront", new Vector3(0.14f, -0.32f, 0f));
            Part(rig, rig.paper.legBack, PrimitiveType.Capsule, "Shape", 0f, -0.16f, 0.2f, 0.42f, 0f, material, 0);
            Part(rig, rig.paper.legFront, PrimitiveType.Capsule, "Shape", 0f, -0.16f, 0.2f, 0.42f, 0f, material, 0);
        }

        static GameObject Finish(Rig rig)
        {
            rig.paper.tintTargets = rig.tint.ToArray();
            return rig.root;
        }

        static void AddCapsule(GameObject root, float radius, float height)
        {
            var controller = root.GetComponent<CharacterController>();
            if (controller == null) controller = root.AddComponent<CharacterController>();
            controller.radius = radius;
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f + 0.02f, 0f);
            controller.stepOffset = 0.1f;
            controller.skinWidth = 0.03f;
            controller.minMoveDistance = 0f;
        }

        static SlashEffect AddSlash(Transform parent, string materialName, Color color)
        {
            MeshFilter filter = FlatMesh(parent, "Slash", 0.85f, Transparent(materialName, color));
            var slash = filter.gameObject.AddComponent<SlashEffect>();
            slash.color = color;
            return slash;
        }

        static MeshFilter FlatMesh(Transform parent, string name, float height, Material material)
        {
            Transform t = Child(parent, name, new Vector3(0f, height, 0f));
            var filter = t.gameObject.AddComponent<MeshFilter>();
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            NoShadow(renderer);
            return filter;
        }

        static void AddHealthBar(Rig rig, Health health, Material fillMaterial)
        {
            Transform root = Child(rig.visual, "HealthBar", new Vector3(0f, 2.05f, -0.5f));
            Transform content = Child(root, "Content", Vector3.zero);
            Primitive(content, PrimitiveType.Quad, "Back", Vector3.zero, new Vector3(1.08f, 0.17f, 1f), 0f, outline);
            Transform fill = Child(content, "Fill", new Vector3(-0.5f, 0f, -0.02f));
            Primitive(fill, PrimitiveType.Quad, "Bar", new Vector3(0.5f, 0f, 0f), new Vector3(1f, 0.09f, 1f), 0f, fillMaterial);
            var bar = root.gameObject.AddComponent<HealthBar>();
            bar.health = health;
            bar.content = content.gameObject;
            bar.fill = fill;
        }

        // ---------- 소품 ----------

        static GameObject BuildTree(string name, float scale, string leafDark, string leafLight)
        {
            Transform visual = PropRoot(name, scale, 1.5f, out GameObject root);
            Material trunk = Unlit("Trunk", "3B2F3C"), dark = Unlit(name + "_LeafDark", leafDark), light = Unlit(name + "_LeafLight", leafLight);
            Part(null, visual, PrimitiveType.Cube, "Trunk", 0f, 0.4f, 0.36f, 0.8f, 0f, trunk, 0);
            Part(null, visual, PrimitiveType.Sphere, "LeafLeft", -0.7f, 1.2f, 1.5f, 1.35f, 0f, dark, 1);
            Part(null, visual, PrimitiveType.Sphere, "LeafRight", 0.7f, 1.3f, 1.5f, 1.4f, 0f, dark, 1);
            Part(null, visual, PrimitiveType.Sphere, "LeafTop", 0f, 2f, 1.8f, 1.6f, 0f, dark, 2);
            Part(null, visual, PrimitiveType.Sphere, "LeafLight", 0.12f, 2.15f, 1.15f, 0.85f, 0f, light, 3, false);
            AddObstacle(root, 0.35f * scale);
            return SavePrefab(root, name);
        }

        static GameObject BuildBush()
        {
            Transform visual = PropRoot("Bush", 1f, 1.5f, out GameObject root);
            Material dark = Unlit("BushDark", "1C4F50"), light = Unlit("BushLight", "2F7A70");
            Part(null, visual, PrimitiveType.Sphere, "Left", -0.45f, 0.32f, 0.9f, 0.75f, 0f, dark, 0);
            Part(null, visual, PrimitiveType.Sphere, "Right", 0.45f, 0.3f, 0.9f, 0.7f, 0f, dark, 0);
            Part(null, visual, PrimitiveType.Sphere, "Middle", 0f, 0.46f, 1.05f, 0.95f, 0f, dark, 1);
            Part(null, visual, PrimitiveType.Sphere, "Light", 0.08f, 0.62f, 0.6f, 0.4f, 0f, light, 2, false);
            return SavePrefab(root, "Bush");
        }

        static GameObject BuildRock()
        {
            Transform visual = PropRoot("Rock", 1f, 1.4f, out GameObject root);
            Material dark = Unlit("RockDark", "4A5568"), light = Unlit("RockLight", "6C7A90");
            Part(null, visual, PrimitiveType.Sphere, "Base", 0f, 0.36f, 1.2f, 0.85f, 0f, dark, 0);
            Part(null, visual, PrimitiveType.Sphere, "Side", 0.5f, 0.24f, 0.6f, 0.5f, 0f, dark, 1);
            Part(null, visual, PrimitiveType.Sphere, "Light", -0.12f, 0.54f, 0.66f, 0.34f, 8f, light, 2, false);
            AddObstacle(root, 0.5f);
            return SavePrefab(root, "Rock");
        }

        static GameObject BuildPillar()
        {
            Transform visual = PropRoot("Pillar", 1f, 1.2f, out GameObject root);
            Material stone = Unlit("Stone", "8E99AB"), shade = Unlit("StoneShade", "68748A");
            Part(null, visual, PrimitiveType.Cube, "Shaft", 0f, 1.05f, 0.62f, 1.9f, 0f, stone, 0);
            Part(null, visual, PrimitiveType.Cube, "Shade", 0.18f, 1.05f, 0.2f, 1.8f, 0f, shade, 1, false);
            Part(null, visual, PrimitiveType.Cube, "Foot", 0f, 0.14f, 0.95f, 0.28f, 0f, shade, 2);
            Part(null, visual, PrimitiveType.Cube, "Cap", 0f, 2.05f, 0.92f, 0.26f, 0f, stone, 2);
            AddObstacle(root, 0.42f);
            return SavePrefab(root, "Pillar");
        }

        static GameObject BuildGrass()
        {
            var root = new GameObject("Grass");
            Transform visual = Child(root.transform, "Visual", Vector3.zero);
            visual.gameObject.AddComponent<Billboard>();
            Material blade = Unlit("GrassBlade", "3F9482");
            Part(null, visual, PrimitiveType.Capsule, "A", -0.1f, 0.13f, 0.07f, 0.3f, 22f, blade, 0, false);
            Part(null, visual, PrimitiveType.Capsule, "B", 0f, 0.18f, 0.07f, 0.4f, 0f, blade, 0, false);
            Part(null, visual, PrimitiveType.Capsule, "C", 0.1f, 0.13f, 0.07f, 0.3f, -22f, blade, 0, false);
            return SavePrefab(root, "Grass");
        }

        static Transform PropRoot(string name, float scale, float shadowWidth, out GameObject root)
        {
            root = new GameObject(name);
            AddShadow(root.transform, shadowWidth * scale);
            Transform visual = Child(root.transform, "Visual", new Vector3(0f, 0.04f, 0f));
            visual.localScale = Vector3.one * scale;
            visual.gameObject.AddComponent<Billboard>();
            return visual;
        }

        static void AddObstacle(GameObject root, float radius)
        {
            var collider = root.AddComponent<CapsuleCollider>();
            collider.radius = radius;
            collider.height = 3f;
            collider.center = new Vector3(0f, 1.5f, 0f);
        }

        // ---------- 필드 ----------

        static void BuildLighting()
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.82f, 0.9f, 1f);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.48f, 0.56f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hex("0F1E2B");
            RenderSettings.fogStartDistance = 23f;
            RenderSettings.fogEndDistance = 44f;
        }

        static void BuildGround()
        {
            Transform ground = new GameObject("Ground").transform;
            var floor = ground.gameObject.AddComponent<BoxCollider>();
            floor.center = new Vector3(0f, -0.5f, 0f);
            floor.size = new Vector3(120f, 1f, 120f);

            GameObject outside = Primitive(ground, PrimitiveType.Plane, "Outside", new Vector3(0f, -0.06f, 0f), Vector3.one * 12f, 0f, Lit("GroundOutside", "1B3D45"));
            outside.GetComponent<Renderer>().receiveShadows = true;

            Disc(ground, "FieldEdge", Vector3.zero, FieldRadius * 2f + Vector2.one * 0.9f, -0.03f, Lit("GroundEdge", "28565A"));
            Disc(ground, "Field", Vector3.zero, FieldRadius * 2f, -0.01f, Lit("GroundField", "3A7472"));

            var random = new System.Random(7);
            Material patch = Lit("GroundPatch", "417F7A");
            for (int i = 0; i < 16; i++)
            {
                Vector2 p = InsideField(random, 0.8f);
                float size = Range(random, 1.2f, 3.2f);
                // 서로 겹쳐도 깜빡이지 않도록 높이를 조금씩 다르게 둔다.
                Disc(ground, "Patch", new Vector3(p.x, 0f, p.y), new Vector2(size, size * Range(random, 0.5f, 0.8f)), -0.006f + i * 0.0003f, patch);
            }
            Material line = Lit("GroundLine", "B79B62"), inner = Lit("GroundInner", "46857F");
            Disc(ground, "CenterLine", Vector3.zero, new Vector2(8.4f, 8.4f), 0.004f, line);
            Disc(ground, "CenterInner", Vector3.zero, new Vector2(8.1f, 8.1f), 0.010f, inner);
        }

        static void Disc(Transform parent, string name, Vector3 center, Vector2 size, float top, Material material)
        {
            const float half = 0.01f;
            center.y = top - half;
            GameObject disc = Primitive(parent, PrimitiveType.Cylinder, name, center, new Vector3(size.x, half, size.y), 0f, material);
            disc.GetComponent<Renderer>().receiveShadows = true;
        }

        static void BuildBoundary()
        {
            Transform boundary = new GameObject("Boundary (보이지 않는 벽)").transform;
            const int count = 40;
            for (int i = 0; i < count; i++)
            {
                Vector3 a = OnField(i / (float)count, 1f), b = OnField((i + 1) / (float)count, 1f);
                var wall = new GameObject("Wall").AddComponent<BoxCollider>();
                wall.transform.SetParent(boundary, false);
                Vector3 along = b - a;
                wall.transform.SetPositionAndRotation((a + b) * 0.5f + Vector3.up * 2f, Quaternion.LookRotation(along));
                wall.size = new Vector3(0.6f, 4f, along.magnitude + 0.3f);
            }
        }

        static void BuildProps(GameObject[] trees, GameObject bush, GameObject rock, GameObject pillar, GameObject grass)
        {
            Transform props = new GameObject("Props").transform;
            var random = new System.Random(21);

            // 뒤쪽·양옆은 나무로 두르고, 카메라와 가까운 앞쪽은 시야를 가리지 않게 덤불만 둔다.
            for (int ring = 0; ring < 3; ring++)
            {
                int count = 34 + ring * 6;
                for (int i = 0; i < count; i++)
                {
                    float u = (i + Range(random, -0.3f, 0.3f)) / count;
                    Vector3 position = OnField(u, 1.1f + ring * 0.16f);
                    bool front = position.z < -FieldRadius.y * 0.45f;
                    if (front && ring > 0) continue;
                    GameObject prefab = front || random.NextDouble() < 0.25 ? bush : trees[random.Next(trees.Length)];
                    Place(prefab, props, position).transform.localScale = Vector3.one * Range(random, 0.9f, 1.25f);
                }
            }

            foreach (Vector3 p in new[] { new Vector3(-6.5f, 0f, 5f), new Vector3(6.5f, 0f, 5f), new Vector3(-10.5f, 0f, -1f), new Vector3(11f, 0f, 0.5f) })
                Place(pillar, props, p);
            foreach (Vector3 p in new[] { new Vector3(-8f, 0f, -4.5f), new Vector3(2.5f, 0f, 7.2f), new Vector3(6f, 0f, -6.5f) })
                Place(rock, props, p);
            for (int i = 0; i < 45; i++)
            {
                Vector2 p = InsideField(random, 0.94f);
                if (p.magnitude < 4.4f) continue;
                Place(grass, props, new Vector3(p.x, 0f, p.y)).transform.localScale = Vector3.one * Range(random, 0.8f, 1.4f);
            }
        }

        static FollowCamera BuildCamera(Transform target)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("0F1E2B");
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 90f;
            go.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var follow = go.AddComponent<FollowCamera>();
            follow.target = target;
            return follow;
        }

        // ---------- 도우미 ----------

        static Transform Child(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        /// <summary>납작하게 누른 기본 오브젝트 하나와 그 뒤의 외곽선을 만든다.</summary>
        static void Part(Rig rig, Transform parent, PrimitiveType type, string name, float x, float y,
            float width, float height, float angle, Material material, int layer, bool withOutline = true)
        {
            const float thickness = 0.01f, line = 0.09f;
            // 캡슐은 기본 높이가 2라서 절반으로 맞춘다.
            float unit = type == PrimitiveType.Capsule ? 0.5f : 1f;
            GameObject part = Primitive(parent, type, name, new Vector3(x, y, -layer * 0.02f),
                new Vector3(width, height * unit, thickness), angle, material);
            if (rig != null) rig.tint.Add(part.GetComponent<Renderer>());
            if (withOutline)
                Primitive(parent, type, name + "_Outline", new Vector3(x, y, 0.05f),
                    new Vector3(width + line, (height + line) * unit, thickness), angle, outline);
        }

        static GameObject Primitive(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, float angle, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            NoShadow(renderer);
            return go;
        }

        static void AddShadow(Transform parent, float width) =>
            Primitive(parent, PrimitiveType.Cylinder, "BlobShadow", new Vector3(0f, 0.025f, 0f),
                new Vector3(width, 0.002f, width * 0.55f), 0f, Transparent("BlobShadow", new Color(0.02f, 0.05f, 0.09f, 0.45f)));

        static void NoShadow(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static GameObject SavePrefab(GameObject source, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, PrefabFolder + "/" + name + ".prefab");
            Object.DestroyImmediate(source);
            return prefab;
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            return go;
        }

        static Vector3 OnField(float u, float scale)
        {
            float a = u * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(a) * FieldRadius.x * scale, 0f, Mathf.Sin(a) * FieldRadius.y * scale);
        }

        static Vector2 InsideField(System.Random random, float scale)
        {
            float a = Range(random, 0f, Mathf.PI * 2f), r = Mathf.Sqrt((float)random.NextDouble()) * scale;
            return new Vector2(Mathf.Cos(a) * FieldRadius.x * r, Mathf.Sin(a) * FieldRadius.y * r);
        }

        static float Range(System.Random random, float min, float max) => min + (max - min) * (float)random.NextDouble();

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        static Material Unlit(string name, string hex) => GetMaterial(name, "Universal Render Pipeline/Unlit", Hex(hex));

        static Material Lit(string name, string hex)
        {
            Material material = GetMaterial(name, "Universal Render Pipeline/Lit", Hex(hex));
            material.SetFloat("_Smoothness", 0f);
            return material;
        }

        static Material Transparent(string name, Color color)
        {
            Material material = GetMaterial(name, "Universal Render Pipeline/Unlit", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        static Material GetMaterial(string name, string shaderName, Color color)
        {
            if (materials.TryGetValue(name, out Material cached) && cached != null) return cached;
            string path = MaterialFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = shader;
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            materials[name] = material;
            return material;
        }
    }
}
