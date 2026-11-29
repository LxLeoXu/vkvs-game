#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BreakwaterKit.Editor
{
    /// <summary>
    /// Sets up the four ORIGINAL sci-fi ships. This file can be copied into
    /// an existing Project Breakwater kit without changing its original setup tool.
    /// Unity 2022.3+; both URP and built-in materials supported.
    /// </summary>
    public static class BreakwaterSciFiSetup
    {
        private const string Root = "Assets/BreakwaterKit";
        private const string Ships = Root + "/Models/Ships";
        private const string Materials = Root + "/Materials";
        private const string Prefabs = Root + "/Prefabs";
        private const string Scenes = Root + "/Scenes";

        private static readonly string[] ShipNames =
        {
            "BW_Ship_Obsidian_Battleship", "BW_Ship_Aurora_Battleship",
            "BW_Ship_Neonwake_Cruiser", "BW_Ship_Eclipse_Cruiser"
        };

        // Match these palette values to the OBJ's included BW_Palette.mtl.
        private static readonly Dictionary<string, string> Hex = new Dictionary<string, string>
        {
            {"Navy", "273F54"}, {"DeepNavy", "152B3B"}, {"Slate", "536F7C"},
            {"Steel", "8AA4AD"}, {"LightSteel", "B6CDD0"}, {"White", "DDE8E3"},
            {"Deck", "637A79"}, {"DarkDeck", "3B535D"}, {"Glass", "1BA5A5"},
            {"DarkGlass", "1B566B"}, {"Yellow", "E8B955"}, {"Orange", "CD714C"},
            {"Red", "BA655B"}, {"Shadow", "26343D"},
            {"NeonCyan", "25DDF0"}, {"NeonViolet", "8A77ED"},
            {"NeonAmber", "FFD06D"}, {"ReactorWhite", "C6FAFF"}
        };

        private static bool IsGlowing(string key)
        {
            return key == "NeonCyan" || key == "NeonViolet" ||
                   key == "NeonAmber" || key == "ReactorWhite";
        }

        private static Color ColorFromHex(string hex)
        {
            Color result;
            ColorUtility.TryParseHtmlString("#" + hex, out result);
            return result;
        }

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }

        private static Dictionary<string, Material> BuildMaterials()
        {
            EnsureFolder(Root);
            EnsureFolder(Materials);
            EnsureFolder(Prefabs);
            EnsureFolder(Scenes);
            AssetDatabase.Refresh();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Diffuse");
            var result = new Dictionary<string, Material>();
            foreach (KeyValuePair<string, string> entry in Hex)
            {
                string path = Materials + "/BW_" + entry.Key + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat)
                {
                    mat = new Material(shader);
                    mat.name = "BW_" + entry.Key;
                    AssetDatabase.CreateAsset(mat, path);
                }
                Color baseColor = ColorFromHex(entry.Value);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", IsGlowing(entry.Key) ? 0.50f : 0.25f);
                if (IsGlowing(entry.Key))
                {
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", baseColor * 2.2f);
                    }
                }
                result[entry.Key] = mat;
                EditorUtility.SetDirty(mat);
            }
            return result;
        }

        private static string IdentifyMaterial(string materialName, string objectName)
        {
            foreach (string key in Hex.Keys)
            {
                if (materialName.Equals(key, StringComparison.OrdinalIgnoreCase) ||
                    materialName.Equals("BW_" + key, StringComparison.OrdinalIgnoreCase) ||
                    materialName.StartsWith(key + " (", StringComparison.OrdinalIgnoreCase) ||
                    materialName.EndsWith("__" + key, StringComparison.OrdinalIgnoreCase) ||
                    objectName.EndsWith("__" + key, StringComparison.OrdinalIgnoreCase))
                    return key;
            }
            return "Navy";
        }

        [MenuItem("Tools/Breakwater/Sci-Fi/3. Build Ship Prefabs")]
        public static void BuildShipPrefabs()
        {
            Dictionary<string, Material> mats = BuildMaterials();
            int made = 0;
            foreach (string ship in ShipNames)
            {
                string sourcePath = Ships + "/" + ship + ".obj";
                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                if (!source)
                {
                    Debug.LogWarning("Sci-Fi ship model not found: " + sourcePath);
                    continue;
                }
                GameObject go = UnityEngine.Object.Instantiate(source);
                go.name = ship;
                foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] original = renderer.sharedMaterials;
                    for (int i = 0; i < original.Length; i++)
                    {
                        string name = original[i] ? original[i].name : "";
                        string palette = IdentifyMaterial(name, renderer.gameObject.name);
                        original[i] = mats[palette];
                    }
                    renderer.sharedMaterials = original;
                }
                PrefabUtility.SaveAsPrefabAsset(go, Prefabs + "/" + ship + ".prefab");
                UnityEngine.Object.DestroyImmediate(go);
                ++made;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Project Breakwater sci-fi: created " + made + " prefabs in " + Prefabs);
            EditorUtility.DisplayDialog("Sci-Fi Fleet", "Created " + made + "/4 ship prefabs. You can now create the showcase scene.", "OK");
        }

        [MenuItem("Tools/Breakwater/Sci-Fi/4. Create Showcase Scene")]
        public static void CreateShowcase()
        {
            EnsureFolder(Scenes);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Vector3[] positions = {
                new Vector3(-38, 0, 47), new Vector3(38, 0, 47),
                new Vector3(-38, 0, -47), new Vector3(38, 0, -47)
            };
            for (int i = 0; i < ShipNames.Length; i++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + ShipNames[i] + ".prefab");
                if (!prefab)
                {
                    Debug.LogWarning("Missing prefab " + ShipNames[i] + "; first use Build Ship Prefabs.");
                    continue;
                }
                GameObject inst = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (inst) inst.transform.position = positions[i];
                GameObject plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plinth.name = "Prototype_Display_Base_" + i;
                plinth.transform.position = positions[i] + Vector3.down * 4.4f;
                plinth.transform.localScale = new Vector3(29f, .35f, 73f);
                Material dark = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/BW_DarkDeck.mat");
                if (dark) plinth.GetComponent<Renderer>().sharedMaterial = dark;
            }
            GameObject sunlight = GameObject.Find("Directional Light");
            if (sunlight) sunlight.transform.rotation = Quaternion.Euler(38, -29, 0);
            Camera camera = Camera.main;
            if (camera)
            {
                camera.transform.position = new Vector3(135, 130, 160);
                camera.transform.LookAt(new Vector3(0, 1, 0));
                camera.orthographic = true;
                camera.orthographicSize = 104;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = ColorFromHex("112537");
            }
            string path = Scenes + "/Breakwater_SciFi_Fleet_Showcase.unity";
            EditorSceneManager.SaveScene(scene, path);
            EditorUtility.DisplayDialog("Sci-Fi Fleet", "Saved the demo scene:\n" + path, "OK");
        }
    }
}
#endif
