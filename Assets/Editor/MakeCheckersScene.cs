using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tactics.Editor
{
    public static class MakeCheckersScene
    {
        public const string ScenePath = "Assets/Scenes/Checkers.unity";
        private const string InputPath = "Assets/Inputs/Tactics.inputactions";
        private const string ConsolePath = "Assets/Plugins/IngameDebugConsole/IngameDebugConsole.prefab";
        private const string PalettePath = "Assets/Settings/TablePalette.asset";
        private const string CheckerPath = "Assets/Prefabs/Checker.prefab";

        [MenuItem("Tactics/Create checkers scene")]
        public static void Generate()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            foreach (string folder in new[] { "Scenes", "Models", "Materials", "Prefabs", "Settings" })
                if (!AssetDatabase.IsValidFolder("Assets/" + folder))
                    AssetDatabase.CreateFolder("Assets", folder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            TablePalette palette = CreatePalette();
            Unit checker = CreateChecker(palette);
            var field = new GameObject("Battlefield").AddComponent<Battlefield>();
            field.SetLayout(CreateBoard(field.transform, palette), checker, palette);
            ConfigureCameraAndLight();

            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<EventSystem>().sendNavigationEvents = false;
            var pointer = events.GetComponent<InputSystemUIInputModule>();
            pointer.actionsAsset = actions;
            var references = AssetDatabase.LoadAllAssetsAtPath(InputPath).OfType<InputActionReference>().ToArray();
            pointer.point = references.First(reference => reference.action.name == "Point");
            pointer.leftClick = references.First(reference => reference.action.name == "Select");
            pointer.scrollWheel = references.First(reference => reference.action.name == "Scroll");

            var game = new GameObject("Turn control", typeof(BattleController), typeof(PlayerController));
            game.GetComponent<BattleController>().SetDependencies(field, game.GetComponent<PlayerController>(), CreateHud(), actions);
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ConsolePath));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Тактические шашки";
            AssetDatabase.SaveAssets();
            Debug.Log("CHECKERS_SCENE_READY " + ScenePath);
        }

        private static TablePalette CreatePalette()
        {
            TablePalette palette = AssetDatabase.LoadAssetAtPath<TablePalette>(PalettePath);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<TablePalette>();
                AssetDatabase.CreateAsset(palette, PalettePath);
            }

            palette.LightSquare = Material("Linen", "#E1C898", 0.16f);
            palette.DarkSquare = Material("Deep Teal", "#294540", 0.2f);
            palette.Candidate = Material("Required Capture", "#AC7737", 0.18f);
            palette.Destination = Material("Destination", "#57A180", 0.16f);
            palette.Selected = Material("Selected", "#4A7C9F", 0.16f);
            palette.Pending = Material("Confirmation", "#EAAD52", 0.22f);
            palette.Ivory = Material("Ivory", "#F8E3B5", 0.38f);
            palette.Charcoal = Material("Charcoal", "#3B4965", 0.42f);
            palette.Brass = Material("Brass", "#E3B861", 0.44f);
            EditorUtility.SetDirty(palette);
            return palette;
        }

        private static Material Material(string name, string color, float gloss)
        {
            string path = $"Assets/Materials/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.name = name;
            material.color = ColorFrom(color);
            material.SetFloat("_Glossiness", gloss);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Unit CreateChecker(TablePalette palette)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Models/Checker.asset");
            if (mesh == null)
            {
                mesh = CheckerMesh();
                AssetDatabase.CreateAsset(mesh, "Assets/Models/Checker.asset");
            }

            var root = new GameObject("Checker");
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.115f, 0f);
            collider.size = new Vector3(0.7f, 0.23f, 0.7f);
            var body = MeshObject("Turned checker", root.transform, mesh, palette.Ivory);
            var crown = new GameObject("King crown");
            crown.transform.SetParent(root.transform, false);
            var ring = MeshObject("Raised brass ring", crown.transform, mesh, palette.Brass);
            ring.transform.localPosition = Vector3.up * 0.17f;
            ring.transform.localScale = new Vector3(0.72f, 0.54f, 0.72f);
            for (int angle = 0; angle < 360; angle += 90)
            {
                float radians = angle * Mathf.Deg2Rad;
                Cube("Crown point", crown.transform, new Vector3(0.15f * Mathf.Cos(radians), 0.283f, 0.15f * Mathf.Sin(radians)),
                    new Vector3(0.10f, 0.07f, 0.10f), palette.Brass, false);
            }
            crown.SetActive(false);
            root.AddComponent<Unit>().SetModel(body, crown);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CheckerPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Unit>();
        }

        private static Mesh CheckerMesh()
        {
            const int segments = 48;
            Vector2[] profile =
            {
                new Vector2(0f, 0f), new Vector2(0.30f, 0f), new Vector2(0.36f, 0.037f),
                new Vector2(0.36f, 0.070f), new Vector2(0.33f, 0.085f), new Vector2(0.36f, 0.108f),
                new Vector2(0.36f, 0.145f), new Vector2(0.32f, 0.180f), new Vector2(0.26f, 0.180f),
                new Vector2(0.23f, 0.155f), new Vector2(0.16f, 0.155f), new Vector2(0.13f, 0.177f),
                new Vector2(0f, 0.177f)
            };
            var points = new Vector3[segments * profile.Length];
            var triangles = new int[6 * segments * (profile.Length - 1)];
            int triangle = 0;
            for (int ring = 0; ring < profile.Length; ring++)
            for (int segment = 0; segment < segments; segment++)
            {
                float angle = 2f * Mathf.PI * segment / segments;
                int first = ring * segments + segment;
                points[first] = new Vector3(profile[ring].x * Mathf.Cos(angle), profile[ring].y, profile[ring].x * Mathf.Sin(angle));
                if (ring == profile.Length - 1)
                    continue;

                int second = ring * segments + (segment + 1) % segments;
                triangles[triangle++] = first;
                triangles[triangle++] = first + segments;
                triangles[triangle++] = second;
                triangles[triangle++] = second;
                triangles[triangle++] = first + segments;
                triangles[triangle++] = second + segments;
            }
            var mesh = new Mesh { name = "Turned checker", vertices = points, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Cell[] CreateBoard(Transform parent, TablePalette palette)
        {
            Material wood = Material("Walnut", "#493326", 0.22f);
            Cube("Plinth", parent, new Vector3(0f, -0.29f, 0f), new Vector3(8.82f, 0.39f, 8.82f), wood, false);
            Cube("Brass inlay", parent, new Vector3(0f, -0.110f, 0f), new Vector3(8.86f, 0.035f, 8.86f), palette.Brass, false);
            Cube("Board frame", parent, new Vector3(0f, -0.052f, 0f), new Vector3(8.76f, 0.104f, 8.76f), wood, false);

            var cells = new Cell[BoardState.Count];
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int coordinate = 0; coordinate < BoardState.Width; coordinate++)
            {
                float offset = coordinate - 3.5f;
                Coordinate(parent, font, ((char)('A' + coordinate)).ToString(), new Vector3(offset, 0.015f, -4.18f));
                Coordinate(parent, font, (coordinate + 1).ToString(), new Vector3(-4.18f, 0.015f, offset));
            }

            for (int square = 0; square < cells.Length; square++)
            {
                int x = square % BoardState.Width;
                int z = square / BoardState.Width;
                string label = $"{(char)('A' + x)}{z + 1}";
                var cellObject = Cube(label, parent, new Vector3(x - 3.5f, 0f, z - 3.5f),
                    new Vector3(0.994f, 0.13f, 0.994f), BoardState.IsDark(square) ? palette.DarkSquare : palette.LightSquare, true);
                cells[square] = cellObject.AddComponent<Cell>();
                cells[square].SetSurface(square, cellObject.GetComponent<Renderer>());
            }
            return cells;
        }

        private static void ConfigureCameraAndLight()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(PhysicsRaycaster));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.transform.position = new Vector3(0f, 10.1f, -6.35f);
            camera.transform.LookAt(new Vector3(0f, -0.12f, 0f));
            camera.orthographic = true;
            camera.orthographicSize = 4.55f;
            camera.rect = new Rect(0.265f, 0f, 0.735f, 1f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = ColorFrom("#121E1E");
            cameraObject.AddComponent<BoardCameraFit>();

            var light = new GameObject("Warm key light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.95f;
            light.color = ColorFrom("#FFF2DA");
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(53f, -36f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ColorFrom("#C0C9C6");
        }

        private static BoardHud CreateHud()
        {
            var root = new GameObject("Board interface", typeof(Canvas), typeof(CanvasScaler), typeof(BoardHud));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform panel = Rectangle("Sidebar", root.transform, new Vector2(0f, 0f), new Vector2(0.265f, 1f),
                Vector2.zero, Vector2.zero);
            Tint(panel, "#182726");
            Tint(Rectangle("Divider", panel, new Vector2(1f, 0f), Vector2.one, new Vector2(-1, 0), Vector2.zero), "#344843");
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            TextAt("Title", panel, font, "ШАШКИ", 40, FontStyle.Bold, "#F3E2C0", 27, -83);
            TextAt("Mode", panel, font, "ИГРА ДЛЯ ДВОИХ", 15, FontStyle.Normal, "#A8BBB1", 88, -118);
            Tint(Rectangle("Rule", panel, Vector2.up, Vector2.one, new Vector2(28f, -152f), new Vector2(-28f, -151f)), "#344843");

            RectTransform turnCard = Rectangle("Turn panel", panel, Vector2.up, Vector2.one, new Vector2(28, -350), new Vector2(-28, -179));
            Tint(turnCard, "#223633");
            Text turn = TextAt("Turn", turnCard, font, "ХОД 01", 15, FontStyle.Bold, "#A8BBB1", 16, -45);
            var marker = Tint(Rectangle("Side marker", turnCard, Vector2.up, Vector2.up, new Vector2(18, -76), new Vector2(30, -64)),
                "#EEDBA7");
            Text side = TextAt("Side", turnCard, font, "Ход светлых", 24, FontStyle.Bold, "#F3E2C0", 45, -92, 40);
            Text prompt = TextAt("Instruction", turnCard, font, "Выберите свою шашку.", 16, FontStyle.Normal, "#D0DED3", 93, -151);

            TextAt("Control title", panel, font, "УПРАВЛЕНИЕ", 15, FontStyle.Bold, "#A8BBB1", 390, -420);
            TextAt("Control list", panel, font, "ЛКМ — выбрать шашку и клетку\nПробел — подтвердить ход\nEsc — отменить выбор\nУдерживайте Tab — начать заново", 17,
                FontStyle.Normal, "#E4E6D7", 431, -565);
            TextAt("Highlight legend", panel, font, "Золотой — шашки для взятия.\nЗелёный — доступные клетки.", 16, FontStyle.Normal, "#A8BBB1", 574, -632);

            RectTransform restart = Rectangle("Restart indicator", root.transform, new Vector2(0.265f, 0f), new Vector2(1f, 0f),
                new Vector2(26f, 26f), new Vector2(-26f, 88f));
            Tint(restart, "#223633");
            TextAt("Restart label", restart, font, "Удерживайте Tab, чтобы начать заново", 17, FontStyle.Bold, "#F3E2C0", 6, -34);
            RectTransform track = Rectangle("Track", restart, new Vector2(0, 0), new Vector2(1, 0), new Vector2(18, 12), new Vector2(-18, 18));
            Tint(track, "#354B46");
            RectTransform fillRect = Rectangle("Progress", track, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fill = Tint(fillRect, "#E3B861");
            fillRect.anchorMax = Vector2.up;
            restart.gameObject.SetActive(false);

            var hud = root.GetComponent<BoardHud>();
            hud.SetElements(side, turn, prompt, marker, restart.gameObject, fill);
            return hud;
        }

        private static RectTransform Rectangle(string name, Transform parent, Vector2 minimum, Vector2 maximum,
            Vector2 offsetMinimum, Vector2 offsetMaximum)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = minimum;
            rect.anchorMax = maximum;
            rect.offsetMin = offsetMinimum;
            rect.offsetMax = offsetMaximum;
            return rect;
        }

        private static Text TextAt(string name, RectTransform parent, Font font, string content, int size, FontStyle style,
            string color, float top, float bottom, float inset = 18f)
        {
            RectTransform rect = Rectangle(name, parent, Vector2.up, Vector2.one, new Vector2(inset, bottom), new Vector2(-17f, -top));
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = ColorFrom(color);
            text.alignment = TextAnchor.UpperLeft;
            text.lineSpacing = 1.25f;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(11, size - 5);
            text.resizeTextMaxSize = size;
            text.raycastTarget = false;
            return text;
        }

        private static Image Tint(RectTransform rect, string color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = ColorFrom(color);
            image.raycastTarget = false;
            return image;
        }

        private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool interactive)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            if (!interactive)
                Object.DestroyImmediate(cube.GetComponent<Collider>());
            return cube;
        }

        private static MeshRenderer MeshObject(string name, Transform parent, Mesh mesh, Material material)
        {
            var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static void Coordinate(Transform parent, Font font, string content, Vector3 position)
        {
            var label = new GameObject(content);
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var text = label.AddComponent<TextMesh>();
            text.text = content;
            text.font = font;
            text.fontSize = 32;
            text.characterSize = 0.1f;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = ColorFrom("#EAC890");
            label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        private static Color ColorFrom(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }
    }
}
