using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Tanks.Editor
{
    internal static class PlayerTankPrefab
    {
        private const string PrefabPath = "Assets/Prefabs/PlayerTank.prefab";
        private const string ModelPath = "Assets/Models/Tank/Tank_Model.FBX";
        private const string TransmissionPath = "Assets/Settings/Transmission.asset";

        [MenuItem("Tools/Tank Prototype/Create player tank chassis")]
        private static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                return;
            }

            var tank = new GameObject("PlayerTank");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(ModelPath), tank.transform);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var parts = model.GetComponentsInChildren<Transform>(true);
                Transform Part(string name) => parts.First(part => part.name == "TankFree_" + name);

                var hull = Part("Body").GetComponent<MeshFilter>();
                var hullCollider = tank.AddComponent<MeshCollider>();
                hullCollider.sharedMesh = hull.sharedMesh;
                hullCollider.convex = true;
                var hullTransform = hull.transform;
                if (hullTransform.position != tank.transform.position ||
                    hullTransform.rotation != tank.transform.rotation ||
                    hullTransform.lossyScale != Vector3.one)
                {
                    // A convex hull baked into root space keeps the Rigidbody and collider together.
                    hullCollider.sharedMesh = RootSpaceHull(hull, tank.transform);
                }

                var rigidbody = tank.AddComponent<Rigidbody>();
                rigidbody.mass = 1250f;
                rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
                rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                tank.AddComponent<PlayerInputController>();
                tank.AddComponent<BattleRam>();

                var wheels = new GameObject("Wheels").transform;
                wheels.SetParent(tank.transform, false);
                var wheelComponents = new[]
                {
                    AddWheel(wheels, "LeftFront", Part("Wheel_f_left")),
                    AddWheel(wheels, "RightFront", Part("Wheel_f_right")),
                    AddWheel(wheels, "LeftRear", Part("Wheel_b_left")),
                    AddWheel(wheels, "RightRear", Part("Wheel_b_right"))
                };
                var skid = tank.AddComponent<AudioSource>();
                skid.clip = Load<AudioClip>("Assets/Audio/SkidAudio.wav");
                skid.playOnAwake = false;
                skid.loop = true;
                skid.volume = .25f;

                var controller = new SerializedObject(tank.AddComponent<TankController>());
                var wheelArray = controller.FindProperty("_wheels");
                wheelArray.arraySize = wheelComponents.Length;
                for (var index = 0; index < wheelComponents.Length; index++)
                    wheelArray.GetArrayElementAtIndex(index).objectReferenceValue = wheelComponents[index];
                controller.FindProperty("_skidAudioSource").objectReferenceValue = skid;
                controller.FindProperty("_transmission").objectReferenceValue = GetTransmission();
                controller.FindProperty("_maxHandbrakeTorque").floatValue = 4000f;
                controller.ApplyModifiedPropertiesWithoutUndo();

                var engine = new GameObject("EngineAudio");
                engine.transform.SetParent(tank.transform, false);
                var motor = engine.AddComponent<AudioSource>();
                motor.playOnAwake = false;
                motor.loop = true;
                var audio = new SerializedObject(engine.AddComponent<TankAudioSystem>());
                audio.FindProperty("_motorAudioSource").objectReferenceValue = motor;
                audio.FindProperty("_workingAudioClip").objectReferenceValue = Load<AudioClip>("Assets/Audio/MotorAudio.wav");
                audio.FindProperty("_maxTankSpeed").floatValue = 56f;
                audio.ApplyModifiedPropertiesWithoutUndo();

                var tower = Part("Tower");
                var cannon = Part("Canon");
                if (cannon.parent != tower)
                    cannon.SetParent(tower, true);

                var prefab = PrefabUtility.SaveAsPrefabAsset(tank, PrefabPath);
                if (prefab == null)
                    throw new InvalidOperationException("Could not save player tank prefab.");
                AssetDatabase.SaveAssets();
                Selection.activeObject = prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tank);
            }
        }

        private static Wheel AddWheel(Transform assembly, string name, Transform visual)
        {
            var bounds = visual.GetComponentInChildren<MeshRenderer>().bounds;
            var node = new GameObject(name).transform;
            node.SetParent(assembly, false);
            node.position = visual.position;
            var collider = node.gameObject.AddComponent<WheelCollider>();
            collider.radius = bounds.extents.y;
            collider.suspensionDistance = .24f;
            var spring = collider.suspensionSpring;
            spring.spring = 30000f;
            spring.damper = 4400f;
            collider.suspensionSpring = spring;

            var wheel = visual.gameObject.AddComponent<Wheel>();
            var configuration = new SerializedObject(wheel);
            configuration.FindProperty("_collider").objectReferenceValue = collider;
            configuration.FindProperty("_mesh").objectReferenceValue = visual;
            configuration.ApplyModifiedPropertiesWithoutUndo();
            return wheel;
        }

        private static Mesh RootSpaceHull(MeshFilter source, Transform root)
        {
            const string path = "Assets/Models/Tank/PlayerTankHull.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
                return existing;

            var mesh = new Mesh { name = "PlayerTankHull" };
            mesh.CombineMeshes(new[]
            {
                new CombineInstance
                {
                    mesh = source.sharedMesh,
                    transform = root.worldToLocalMatrix * source.transform.localToWorldMatrix
                }
            });
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static TransmissionSettings GetTransmission()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TransmissionSettings>(TransmissionPath);
            if (existing != null)
                return existing;

            var transmission = ScriptableObject.CreateInstance<TransmissionSettings>();
            var configuration = new SerializedObject(transmission);
            var gears = configuration.FindProperty("_data");
            gears.arraySize = 3;
            gears.GetArrayElementAtIndex(0).animationCurveValue = AnimationCurve.Linear(0f, 740f, 16f, 590f);
            gears.GetArrayElementAtIndex(1).animationCurveValue = AnimationCurve.Linear(16f, 590f, 34f, 400f);
            gears.GetArrayElementAtIndex(2).animationCurveValue =
                new AnimationCurve(new Keyframe(34f, 400f), new Keyframe(60f, 0f), new Keyframe(300f, 0f));
            configuration.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(transmission, TransmissionPath);
            return transmission;
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(path)
                ?? throw new InvalidOperationException($"Missing asset: {path}");
        }
    }
}
