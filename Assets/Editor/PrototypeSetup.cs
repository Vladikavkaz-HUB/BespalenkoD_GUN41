using System;
using System.Linq;
using Cinemachine;
using Tanks.Interface;
using Tanks.Tank;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Tanks.Editor
{
    internal static class PrototypeSetup
    {
        private const string TankPath = "Assets/Prefabs/PlayerTank.prefab";
        private const string InstallerPath = "Assets/Prefabs/Installer.prefab";

        [MenuItem("Tools/Tank Prototype/Assemble playable prototype")]
        private static void Assemble()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            ConfigureTank();
            ConfigurePools();
            var preset = IndicatorPreset();
            BuildLevel("DrivingRange", false, preset);
            BuildLevel("CombatRange", true, preset);
            RefineLevel("DrivingRange", false);
            RefineLevel("CombatRange", true);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/DrivingRange.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/CombatRange.unity", true)
            };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Scenes/DrivingRange.unity");
        }

        private static void ConfigureTank()
        {
            var tank = PrefabUtility.LoadPrefabContents(TankPath);
            try
            {
                var existing = tank.GetComponentInChildren<TurretController>();
                if (existing != null)
                {
                    TuneTank(tank);
                    PrefabUtility.SaveAsPrefabAsset(tank, TankPath);
                    return;
                }
                var tower = Part(tank, "TankFree_Tower");
                var cannon = Part(tank, "TankFree_Canon");
                var muzzle = Child(cannon, "FirePoint");
                var barrel = cannon.GetComponent<MeshFilter>().sharedMesh.bounds;
                muzzle.localPosition = new Vector3(barrel.center.x, barrel.center.y, barrel.max.z + .08f);
                var line = muzzle.gameObject.AddComponent<LineRenderer>();
                line.sharedMaterial = Load<Material>("Assets/Effects/Misc Effects/Materials/FireFlyTrail.mat");
                line.startWidth = .035f;
                line.endWidth = .012f;
                var tracker = muzzle.gameObject.AddComponent<ProjectileTracker>();
                Reference(tracker, "_liner", line);
                var turret = tower.gameObject.AddComponent<TurretController>();
                Reference(turret, "_gunAxis", cannon);
                Reference(turret, "<FirePoint>k__BackingField", muzzle);
                Reference(turret, "_controller", tank.GetComponent<PlayerInputController>());
                Reference(turret, "_muzzleEffect", Effect(muzzle, "Assets/Effects/Weapon/MuzzleFlash01.prefab"));
                Reference(turret, "_smokeEffect", Effect(muzzle, "Assets/Effects/Smoke/SmokeEffect.prefab"));
                Reference(turret, "_hitEffect", Load<GameObject>("Assets/Effects/Explosion/SmallExplosion.prefab").GetComponentInChildren<ParticleSystem>(true));
                Reference(turret, "_fireSound", Load<AudioClip>("Assets/Audio/vystrel-tanka-1.mp3"));
                Reference(turret, "_hitSound", Load<AudioClip>("Assets/Audio/Explosion_Sound.mp3"));
                var settings = new SerializedObject(turret);
                var limits = settings.FindProperty("_gunAngleLimit");
                limits.FindPropertyRelative("Min").floatValue = -18f;
                limits.FindPropertyRelative("Max").floatValue = 10f;
                settings.FindProperty("_firePower").floatValue = 7000;
                settings.ApplyModifiedPropertiesWithoutUndo();

                var reload = new GameObject("Canvas3D", typeof(RectTransform), typeof(Canvas));
                reload.transform.SetParent(tower, false);
                reload.transform.localPosition = new Vector3(.65f, .9f, -.55f);
                reload.transform.localScale = Vector3.one * .006f;
                reload.GetComponent<RectTransform>().sizeDelta = new Vector2(70, 70);
                reload.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var ring = ImageAt(reload.transform, "Reload", "circlefillRy32px256px", new Vector2(.5f, .5f), Vector2.zero, new Vector2(50, 50));
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillClockwise = true;
                var indicator = reload.AddComponent<ReloadIndicator>();
                Reference(indicator, "_indicator", ring);
                SetGradient(indicator, "_color", Color.red, Color.yellow, Color.green);
                TuneTank(tank);
                PrefabUtility.SaveAsPrefabAsset(tank, TankPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(tank);
            }
        }

        private static void TuneTank(GameObject tank)
        {
            var body = tank.GetComponent<Rigidbody>();
            body.drag = .1f;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            var model = Part(tank, "Tank_Model");
            foreach (Transform item in model)
                if (!item.name.StartsWith("TankFree_", StringComparison.Ordinal))
                    item.gameObject.SetActive(false);
            // The imported model faces -Z. Wheel torque follows each collider's local +Z.
            foreach (var wheel in tank.GetComponentsInChildren<Wheel>())
            {
                var references = new SerializedObject(wheel);
                var collider = (WheelCollider)references.FindProperty("_collider").objectReferenceValue;
                var visual = (Transform)references.FindProperty("_mesh").objectReferenceValue;
                var meshCenter = visual.GetComponent<MeshFilter>().sharedMesh.bounds.center;
                collider.transform.position = visual.TransformPoint(meshCenter);
                collider.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                collider.radius = visual.GetComponent<MeshRenderer>().bounds.extents.y;
            }
            var controller = new SerializedObject(tank.GetComponent<TankController>());
            controller.FindProperty("_centreOfMass").vector3Value = tank.GetComponent<MeshCollider>().sharedMesh.bounds.center;
            controller.ApplyModifiedPropertiesWithoutUndo();
            var turret = new SerializedObject(tank.GetComponentInChildren<TurretController>());
            turret.FindProperty("_horRotateSpeed").floatValue = .12f;
            turret.FindProperty("_vertRotateSpeed").floatValue = .075f;
            turret.ApplyModifiedPropertiesWithoutUndo();
            var muzzle = Part(tank, "FirePoint");
            var line = muzzle.GetComponent<LineRenderer>();
            line.sharedMaterial = TransparentMaterial("AimLine", .55f);
            line.startColor = new Color(.52f, .98f, 1f, 1f);
            line.endColor = new Color(.52f, .98f, 1f, .16f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var effect in muzzle.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = effect.main;
                main.playOnAwake = false;
                main.loop = false;
                main.stopAction = ParticleSystemStopAction.None;
            }
        }

        private static void RefineLevel(string name, bool combat)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            var roots = scene.GetRootGameObjects();
            var tank = roots.First(root => root.name == "PlayerTank");
            tank.transform.position = new Vector3(0, .35f, combat ? 25 : 266);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tank.transform);
            var follow = roots.First(root => root.name == "Tank Camera").GetComponent<CinemachineVirtualCamera>();
            var transposer = follow.GetCinemachineComponent<CinemachineTransposer>();
            transposer.m_XDamping = .14f;
            transposer.m_YDamping = .24f;
            transposer.m_ZDamping = .16f;
            const string surfacePath = "Assets/Models/Blocks/Materials/RangeSurface.mat";
            var surface = AssetDatabase.LoadAssetAtPath<Material>(surfacePath);
            if (surface == null)
            {
                surface = new Material(Shader.Find("Standard")) { color = new Color(.27f, .32f, .34f) };
                surface.SetFloat("_Glossiness", .09f);
                AssetDatabase.CreateAsset(surface, surfacePath);
            }
            roots.First(root => root.name == "Floor").GetComponent<Renderer>().sharedMaterial = surface;
            var hud = roots.First(root => root.name == "HUD");
            var speed = Part(hud, "Speedometer").GetComponent<Image>();
            speed.sprite = null;
            var points = Part(hud, "PointsRoot").GetComponent<Image>();
            points.type = Image.Type.Filled;
            points.fillMethod = Image.FillMethod.Radial360;
            points.fillAmount = .8f;
            if (combat && roots.All(root => root.name != "Obstacle walls"))
            {
                var walls = new GameObject("Obstacle walls");
                foreach (var root in roots.Where(root => root.name == "RedBlock" || root.name == "GreenBlock"))
                    root.transform.SetParent(walls.transform, true);
                PrefabUtility.SaveAsPrefabAssetAndConnect(walls, "Assets/Prefabs/Blocks/Obstacle walls.prefab",
                    InteractionMode.AutomatedAction);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ConfigurePools()
        {
            var shell = EnsurePrefab("Projectile", root =>
            {
                var body = root.AddComponent<Rigidbody>();
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                root.AddComponent<SphereCollider>().radius = .1f;
                root.AddComponent<Projectile>();
                var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                visual.name = "Shell";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = new Vector3(.14f, .14f, .32f);
                UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
                var trail = visual.AddComponent<TrailRenderer>();
                trail.sharedMaterial = Load<Material>("Assets/Effects/Misc Effects/Materials/FireFlyTrail.mat");
                trail.time = .14f;
                trail.startWidth = .08f;
                trail.endWidth = .01f;
            });
            var audio = EnsurePrefab("PooledAudio", root =>
            {
                var source = root.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1;
            });
            ConfigureShellModel();

            var installer = PrefabUtility.LoadPrefabContents(InstallerPath);
            try
            {
                Reference(installer.GetComponentInChildren<ProjectilePool>(), "_prefab", shell.GetComponent<Projectile>());
                Reference(installer.GetComponentInChildren<AudioPool>(), "_prefab", audio.GetComponent<AudioSource>());
                PrefabUtility.SaveAsPrefabAsset(installer, InstallerPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(installer);
            }
        }

        private static void ConfigureShellModel()
        {
            const string path = "Assets/Prefabs/Projectile.prefab";
            var source = Load<GameObject>("Assets/Models/Tank/Tank_Model.FBX");
            var missile = source.GetComponentsInChildren<MeshFilter>(true)
                .First(part => part.name.EndsWith("_Missile", StringComparison.Ordinal));
            var projectile = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var visual = Part(projectile, "Shell");
                var bounds = missile.sharedMesh.bounds;
                var size = bounds.size;
                var axis = size.x > size.y && size.x > size.z ? Vector3.right
                    : size.y > size.z ? Vector3.up : Vector3.forward;
                visual.localRotation = Quaternion.FromToRotation(axis, Vector3.forward);
                visual.localScale = Vector3.one * (.32f / Mathf.Max(size.x, size.y, size.z));
                visual.localPosition = -(visual.localRotation * Vector3.Scale(bounds.center, visual.localScale));
                visual.GetComponent<MeshFilter>().sharedMesh = missile.sharedMesh;
                visual.GetComponent<MeshRenderer>().sharedMaterial =
                    Load<Material>("Assets/Models/Tank/Materials/CTF_Mat_AdElements_Yel.mat");
                var trail = visual.GetComponent<TrailRenderer>();
                trail.sharedMaterial = TransparentMaterial("ShellTrail", .9f);
                trail.time = .095f;
                trail.minVertexDistance = .12f;
                trail.startWidth = .12f;
                trail.endWidth = .015f;
                trail.startColor = new Color(1f, .91f, .65f, 1f);
                trail.endColor = new Color(1f, .47f, .12f, 0f);
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                projectile.GetComponent<SphereCollider>().center = Vector3.forward * .08f;
                PrefabUtility.SaveAsPrefabAsset(projectile, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(projectile);
            }
        }

        private static Material TransparentMaterial(string name, float alpha)
        {
            var path = "Assets/Effects/Misc Effects/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = new Color(1f, 1f, 1f, alpha);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildLevel(string name, bool combat, CarnageSettings preset)
        {
            var path = "Assets/Scenes/" + name + ".unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(Load<GameObject>(InstallerPath));
            var tank = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(TankPath));
            tank.transform.position = new Vector3(0, .35f, combat ? -18 : -266);
            var light = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(48, -32, 0);
            Cube("Floor", new Vector3(0, -.5f, 0), combat ? new Vector3(500, 1, 500) : new Vector3(24, 1, 560));
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain));
            camera.tag = "MainCamera";
            camera.GetComponent<Camera>().farClipPlane = 800f;
            var follow = new GameObject("Tank Camera", typeof(CinemachineVirtualCamera)).GetComponent<CinemachineVirtualCamera>();
            follow.Follow = Part(tank, "TankFree_Tower");
            follow.LookAt = Part(tank, "FirePoint");
            follow.AddCinemachineComponent<CinemachineTransposer>().m_FollowOffset = new Vector3(0, 3.8f, -8f);
            follow.AddCinemachineComponent<CinemachineComposer>().m_ScreenY = .51f;
            camera.transform.position = tank.transform.position + new Vector3(0, 4, -8);
            BuildHud(preset);
            if (combat)
            {
                var red = Load<GameObject>("Assets/Prefabs/Blocks/RedBlock.prefab");
                var green = Load<GameObject>("Assets/Prefabs/Blocks/GreenBlock.prefab");
                for (var index = 0; index < 40; index++)
                {
                    var block = (GameObject)PrefabUtility.InstantiatePrefab(index < 20 ? red : green);
                    block.transform.position = index < 20
                        ? new Vector3((index % 5 - 2) * 4, index / 5 + .5f, 0)
                        : new Vector3((index % 5 - 2) * 4, (index - 20) / 5 + .5f, 8);
                }
            }
            else
            {
                for (var index = 0; index <= 25; index++)
                {
                    var z = -250 + 20 * index;
                    Cube("Left marker", new Vector3(-9, 1.6f, z), new Vector3(.5f, 3.2f, .5f));
                    Cube("Right marker", new Vector3(9, 1.6f, z), new Vector3(.5f, 3.2f, .5f));
                }
            }
            EditorSceneManager.SaveScene(scene, path);
        }

        private static void BuildHud(CarnageSettings preset)
        {
            var canvas = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);

            var speed = ImageAt(canvas.transform, "Speedometer", "rect4pxRy8", Vector2.zero, new Vector2(97, 60), new Vector2(146, 72));
            speed.color = new Color(.08f, .12f, .17f, .92f);
            var meter = speed.gameObject.AddComponent<Speedometer>();
            Reference(meter, "_arrow", Rect(speed.transform, "Arrow", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero));
            Reference(meter, "_text", Label(speed.transform, "Speed", "0", new Vector2(.5f, .5f), new Vector2(0, 8), new Vector2(120, 45), 32));
            Label(speed.transform, "Units", "km/h", new Vector2(.5f, .5f), new Vector2(0, -21), new Vector2(120, 20), 14);

            var score = Rect(canvas.transform, "CarnageIndicator", new Vector2(.5f, 1), Vector2.zero, Vector2.zero);
            var controller = score.gameObject.AddComponent<CarnageIndicator>();
            var ticker = score.gameObject.AddComponent<AudioSource>();
            ticker.clip = Load<AudioClip>("Assets/Audio/TickerSum_Sound.mp3");
            ticker.playOnAwake = false;
            ticker.volume = .15f;
            ticker.priority = 200;
            var center = new Vector2(.5f, .5f);
            var size = new Vector2(480, 38);
            var background = ImageAt(score, "IndicatorBackground", "progressBar4", center, new Vector2(0, -40), size);
            background.color = new Color(.16f, .19f, .24f, .95f);
            var fill = ImageAt(background.transform, "Indicator", "progressBar4", center, Vector2.zero, size);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            for (var index = 0; index < 6; index++)
                Label(fill.transform, "Step" + (index + 1), "", center, new Vector2(-200 + index * 80, 0), new Vector2(80, 38), 19);
            var message = Label(score, "Message", "", center, new Vector2(0, -86), new Vector2(440, 42), 26);
            message.gameObject.AddComponent<Animation>().playAutomatically = false;
            var points = ImageAt(score, "PointsRoot", "circlefillRy86px512px", center, new Vector2(295, -51), new Vector2(96, 76));
            points.color = new Color(.1f, .16f, .21f, .83f);
            Reference(controller, "_sum", Label(points.transform, "SumText", "0", center, new Vector2(0, 14), new Vector2(92, 40), 25));
            Reference(controller, "_currentPointsText", Label(points.transform, "CurrentPointsText", "", center, new Vector2(0, -19), new Vector2(88, 25), 16));
            Reference(controller, "_message", message);
            Reference(controller, "_indicatorFill", fill);
            Reference(controller, "_tickerSum", ticker);
            Reference(controller, "_settings", preset);
            SetGradient(controller, "_indicatorGradient", Color.cyan, Color.yellow, new Color(1f, .29f, .12f));
            var serialized = new SerializedObject(controller);
            var sounds = serialized.FindProperty("_indicatorUpdateClips");
            sounds.arraySize = 2;
            sounds.GetArrayElementAtIndex(0).objectReferenceValue = Load<AudioClip>("Assets/Audio/whoosh1_Sound.mp3");
            sounds.GetArrayElementAtIndex(1).objectReferenceValue = Load<AudioClip>("Assets/Audio/whoosh2_Sound.mp3");
            serialized.FindProperty("_switchIndicatorVolume").floatValue = .24f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CarnageSettings IndicatorPreset()
        {
            const string path = "Assets/Settings/Indicator.asset";
            var preset = AssetDatabase.LoadAssetAtPath<CarnageSettings>(path);
            if (preset != null)
                return preset;
            preset = ScriptableObject.CreateInstance<CarnageSettings>();
            var labels = new[] { "", "GOOD!", "KEEP GOING!", "COMBO!", "RAMPAGE!", "CARNAGE!!!" };
            for (var index = 0; index < labels.Length; index++)
            {
                var entry = new CarnageSettings.CarnagePreset { Mult = 1 + .5f * index, Text = labels[index] };
                if (index > 0)
                {
                    var clip = new AnimationClip { legacy = true, name = "Carnage" + (index + 1) };
                    clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z", new AnimationCurve(
                        new Keyframe(0, -8), new Keyframe(.16f, 8), new Keyframe(.38f, 0)));
                    if (index == 5)
                    {
                        clip.SetCurve("", typeof(TextMeshProUGUI), "m_fontColor.r", AnimationCurve.Constant(0, .38f, 1));
                        clip.SetCurve("", typeof(TextMeshProUGUI), "m_fontColor.g", AnimationCurve.Linear(0, 1, .38f, .16f));
                        clip.SetCurve("", typeof(TextMeshProUGUI), "m_fontColor.b", AnimationCurve.Linear(0, .25f, .38f, .1f));
                    }
                    AssetDatabase.CreateAsset(clip, "Assets/Animations/" + clip.name + ".anim");
                    entry.Clip = clip;
                }
                preset.Settings[index] = entry;
            }
            AssetDatabase.CreateAsset(preset, path);
            return preset;
        }

        private static GameObject EnsurePrefab(string name, Action<GameObject> configure)
        {
            var path = "Assets/Prefabs/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;
            var root = new GameObject(name);
            try
            {
                configure(root);
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static ParticleSystem Effect(Transform parent, string path)
        {
            return ((GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(path), parent))
                .GetComponentInChildren<ParticleSystem>(true);
        }

        private static void Cube(string name, Vector3 position, Vector3 size)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetPositionAndRotation(position, Quaternion.identity);
            cube.transform.localScale = size;
            var color = name == "Floor" ? "White" : name == "Left marker" ? "Green" : "Red";
            cube.GetComponent<MeshRenderer>().sharedMaterial =
                Load<Material>("Assets/Models/Blocks/Materials/Obstacle" + color + "Material.mat");
        }

        private static Image ImageAt(Transform parent, string name, string sprite, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            image.sprite = Load<Sprite>("Assets/Sprites/" + sprite + ".png");
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI Label(Transform parent, string name, string value, Vector2 anchor, Vector2 position, Vector2 size, float fontSize)
        {
            var label = Rect(parent, name, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = value;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static Transform Part(GameObject root, string name)
            => root.GetComponentsInChildren<Transform>(true).First(part => part.name == name);

        private static void Reference(Component component, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(component);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetGradient(Component component, string property, Color start, Color middle, Color end)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[]
            {
                new GradientColorKey(start, 0), new GradientColorKey(middle, .5f),
                new GradientColorKey(end, 1)
            }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            var serialized = new SerializedObject(component);
            serialized.FindProperty(property).gradientValue = gradient;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
            => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing asset: " + path);
    }
}
