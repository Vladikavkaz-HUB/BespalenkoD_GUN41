using System;
using UnityEditor;
using UnityEngine;

namespace Tanks.Editor
{
    internal static class LevelBlockPrefabs
    {
        private const string Prefabs = "Assets/Prefabs/Blocks";
        private const string Materials = "Assets/Models/Blocks/Materials";

        [MenuItem("Tools/Tank Prototype/Create level block prefabs")]
        internal static void Create()
        {
            if (!AssetDatabase.IsValidFolder(Prefabs))
                AssetDatabase.CreateFolder("Assets/Prefabs", "Blocks");

            var single = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/SingleElement.prefab");
            if (single == null)
                single = CreateSingle();

            CreateBlock("GreenBlock", "Green", single, new[]
            {
                Vector3.zero, Vector3.right, Vector3.forward, Vector3.right + Vector3.forward
            });
            CreateBlock("RedBlock", "Red", single, new[]
            {
                Vector3.zero, Vector3.right, Vector3.right * 2f, Vector3.right * 3f
            });
            AssetDatabase.SaveAssets();
        }

        private static GameObject CreateSingle()
        {
            const string physicsPath = Prefabs + "/BlockSurface.physicMaterial";
            var physicsMaterial = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(physicsPath);
            if (physicsMaterial == null)
            {
                physicsMaterial = new PhysicMaterial("BlockSurface")
                {
                    frictionCombine = PhysicMaterialCombine.Average,
                    bounceCombine = PhysicMaterialCombine.Average,
                    bounciness = .3f,
                    staticFriction = .6f,
                    dynamicFriction = .5f
                };
                AssetDatabase.CreateAsset(physicsMaterial, physicsPath);
            }

            var instance = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                instance.name = "SingleElement";
                instance.layer = UnityConstants.ObstaclesLayerInt;
                instance.GetComponent<MeshRenderer>().sharedMaterial = LoadMaterial("White");
                instance.GetComponent<BoxCollider>().sharedMaterial = physicsMaterial;
                var body = instance.AddComponent<Rigidbody>();
                body.mass = 10f;
                body.drag = .1f;
                body.angularDrag = .1f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                return Save(instance);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void CreateBlock(string name, string color, GameObject single, Vector3[] positions)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/{name}.prefab") != null)
                return;

            var material = LoadMaterial(color);
            var root = new GameObject(name);
            try
            {
                foreach (var position in positions)
                {
                    var cube = (GameObject)PrefabUtility.InstantiatePrefab(single, root.transform);
                    cube.transform.localPosition = position;
                    var renderer = cube.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(cube.transform);
                }
                Save(root);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Material LoadMaterial(string color)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/Obstacle{color}Material.mat")
                ?? throw new InvalidOperationException($"Missing obstacle material: {color}.");
        }

        private static GameObject Save(GameObject instance)
        {
            return PrefabUtility.SaveAsPrefabAsset(instance, $"{Prefabs}/{instance.name}.prefab")
                ?? throw new InvalidOperationException($"Could not save {instance.name}.");
        }
    }
}
