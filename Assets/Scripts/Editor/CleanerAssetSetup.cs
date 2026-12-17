
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Cleaner.AssetImport
{
    internal static class CleanerAssetSetup
    {
        private const string Menu = "Tools/Cleaner/Build VR Asset Prefabs";
        private static readonly string[] ModelNames =
        {
            "Table_Textured", "Door_Textured", "Observation_Wall",
            "Trash_Paper", "Trash_Cup", "Trash_FoodBox", "Room_Updated"
        };

        [MenuItem(Menu)]
        internal static void Build()
        {
            try
            {
                var pipeline = GraphicsSettings.currentRenderPipeline;
                bool urp = pipeline != null && pipeline.GetType().Name == "UniversalRenderPipelineAsset";
                if (pipeline != null && !urp)
                    throw new InvalidOperationException("The generator supports Built-in and URP. See README for other pipelines.");

                Shader lit = RequireShader(urp ? "Universal Render Pipeline/Lit" : "Standard");
                Shader glass = RequireShader("Cleaner/Observation Glass");
                Shader trash = urp ? lit : RequireShader("Cleaner/Trash Two Sided Built-in");

                foreach (string model in ModelNames)
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(model)) == null)
                        throw new InvalidOperationException("Missing model " + model + ".fbx");

                Texture2D tableTex = Texture("Table_BaseColor", 1024);
                Texture2D doorTex = Texture("Door_BaseColor", 1024);
                Texture2D wallTex = Texture("Wall_BaseColor", 512);
                Texture2D trashTex = Texture("Trash_Atlas_BaseColor", 512);

                string materialFolder = EnsureFolder("Assets", "Materials");
                string prefabFolder = EnsureFolder("Assets", "Prefabs");
                var mats = new Dictionary<string, Material>(StringComparer.Ordinal);

                Add("Table_Laminate", lit, .47f, 0, Color.white, tableTex);
                Add("Table_Steel", lit, .53f, .10f, Color.white, tableTex);
                Add("Door_PaintedSteel", lit, .59f, .03f, Color.white, doorTex);
                Add("Door_PowderCoat", lit, .49f, .03f, Color.white, doorTex);
                Add("Door_Hardware", lit, .66f, .73f, new Color(.60f, .61f, .60f));
                Add("Door_VisionInsert", lit, .77f, .43f, new Color(.29f, .34f, .35f));
                Add("Observation_WallPaint", lit, .16f, 0, Color.white, wallTex);
                Add("Observation_FrameMetal", lit, .58f, .25f, new Color(.26f, .286f, .301f));
                Add("Room_WallPaint", lit, .16f, 0, new Color(.51f, .51f, .50f));
                Add("Room_Floor", lit, .29f, 0, new Color(.38f, .39f, .39f));

                Material litter = Add("Trash_Shared", trash, .16f, 0, Color.white, trashTex);
                if (litter.HasProperty("_Cull"))
                    litter.SetFloat("_Cull", (float)CullMode.Off);
                litter.doubleSidedGI = true;

                Material dark = Add("Observation_Glass_Dark", glass, 0, 0, Color.white);
                dark.SetColor("_Tint", new Color(.165f, .205f, .226f, 1));
                dark.SetFloat("_Sheen", .54f);
                dark.SetFloat("_WriteDepth", 1);
                dark.SetOverrideTag("RenderType", "Opaque");
                dark.renderQueue = (int)RenderQueue.Geometry;

                Material clear = Add("Observation_Glass_Clear", glass, 0, 0, Color.white);
                clear.SetColor("_Tint", new Color(.42f, .56f, .61f, .12f));
                clear.SetFloat("_Sheen", .08f);
                clear.SetFloat("_WriteDepth", 0);
                clear.SetOverrideTag("RenderType", "Transparent");
                clear.renderQueue = (int)RenderQueue.Transparent;

                foreach (string name in ModelNames)
                    MakePrefab(prefabFolder, name, mats);
                AssetDatabase.SaveAssets();
                Debug.Log("Cleaner assets: 7 prefabs in " + prefabFolder + " and 13 materials in " + materialFolder);

                Material Add(string name, Shader shader, float smoothness, float metallic,
                             Color tint, Texture texture = null)
                {
                    string path = materialFolder + "/" + name + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null)
                    {
                        material = new Material(shader);
                        AssetDatabase.CreateAsset(material, path);
                    }
                    material.shader = shader;
                    material.name = name;
                    material.enableInstancing = true;
                    if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
                    if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
                    if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
                    if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                    if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
                    if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
                    if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
                    EditorUtility.SetDirty(material);
                    mats.Add(name, material);
                    return material;
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode)
                    throw;
                EditorUtility.DisplayDialog("Cleaner asset setup", exception.Message, "OK");
            }
        }

        private static void MakePrefab(string dest, string name, Dictionary<string, Material> mats)
        {
            string modelPath = ModelPath(name);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var contents = (GameObject)Object.Instantiate(model);
            try
            {
                contents.name = name;
                bool isTrash = name.StartsWith("Trash_", StringComparison.Ordinal);
                foreach (MeshRenderer renderer in contents.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string key = isTrash ? "Trash_Shared" : MaterialKey(renderer.name);
                    if (key == null && renderer.sharedMaterial != null)
                        key = renderer.sharedMaterial.name;
                    if (key == null || !mats.TryGetValue(key, out Material replacement))
                        throw new InvalidOperationException(name + "/" + renderer.name + " has an unmapped mesh.");
                    renderer.sharedMaterial = replacement;
                    if (renderer.name.StartsWith("Glass_", StringComparison.Ordinal))
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                    if (isTrash)
                        AddTrashCollider(renderer, name);
                }
                if (isTrash)
                {
                    var body = contents.AddComponent<Rigidbody>();
                    body.mass = name == "Trash_FoodBox" ? .025f : name == "Trash_Cup" ? .012f : .005f;
                    body.interpolation = RigidbodyInterpolation.Interpolate;
                    body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                }
                if (PrefabUtility.SaveAsPrefabAsset(contents, dest + "/" + name + ".prefab") == null)
                    throw new InvalidOperationException("Failed to save prefab " + name);
            }
            finally
            {
                Object.DestroyImmediate(contents);
            }
        }

        private static string ModelPath(string name)
        {
            switch (name)
            {
                case "Room_Updated": return "Assets/Models/Room.fbx";
                case "Door_Textured": return "Assets/Models/Door.fbx";
                case "Table_Textured": return "Assets/Models/Table.fbx";
                default: return "Assets/Models/" + name + ".fbx";
            }
        }

        private static string MaterialKey(string mesh)
        {
            switch (mesh)
            {
                case "Table_Top": return "Table_Laminate";
                case "Door_Leaf":
                case "Room_OpenDoor": return "Door_PaintedSteel";
                case "Door_Frame":
                case "Room_DoorFrame": return "Door_PowderCoat";
                case "Door_VisionInsert":
                case "Room_DoorInsert": return "Door_VisionInsert";
                case "Observation_Wall": return "Observation_WallPaint";
                case "Observation_Frame": return "Observation_FrameMetal";
                case "Glass_Interrogation": return "Observation_Glass_Dark";
                case "Glass_Observation": return "Observation_Glass_Clear";
                case "Room_EntryWall":
                case "Room_LeftWall":
                case "Room_RightWall": return "Room_WallPaint";
                case "Room_Floor": return "Room_Floor";
            }
            if (mesh.StartsWith("Table_Leg_", StringComparison.Ordinal)) return "Table_Steel";
            if (mesh.StartsWith("Trash_", StringComparison.Ordinal)) return "Trash_Shared";
            if (mesh.StartsWith("Door_", StringComparison.Ordinal) ||
                mesh.StartsWith("Room_Door", StringComparison.Ordinal)) return "Door_Hardware";
            return null;
        }

        private static void AddTrashCollider(MeshRenderer renderer, string name)
        {
            Bounds bounds = renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
            if (name != "Trash_Cup")
            {
                var box = renderer.gameObject.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
                return;
            }
            var capsule = renderer.gameObject.AddComponent<CapsuleCollider>();
            Vector3 size = bounds.size;
            int direction = size.y >= size.x && size.y >= size.z ? 1 : size.z > size.x ? 2 : 0;
            capsule.direction = direction;
            capsule.center = bounds.center;
            capsule.radius = .5f * Mathf.Max(size[(direction + 1) % 3], size[(direction + 2) % 3]);
            capsule.height = size[direction];
        }

        private static Texture2D Texture(string name, int size)
        {
            string path = "Assets/Textures/" + name + ".png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("Missing texture " + path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.maxTextureSize = size;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static string EnsureFolder(string parent, string folder)
        {
            string path = parent + "/" + folder;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, folder);
            return path;
        }

        private static Shader RequireShader(string name)
        {
            Shader shader = Shader.Find(name);
            if (shader == null)
                throw new InvalidOperationException("Shader not found: " + name);
            return shader;
        }
    }
}
