#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BreakwaterKit.Editor
{
    public static class BreakwaterKitSetup
    {
        private const string Kit = "Assets/BreakwaterKit";
        private const string Prefabs = Kit + "/Prefabs";
        private const string Materials = Kit + "/Materials";
        private const string Scenes = Kit + "/Scenes";

        private static readonly Dictionary<string, Color> Palette = new Dictionary<string, Color>
        {
            {"Navy", RGB("273F54")}, {"DeepNavy", RGB("152B3B")}, {"Slate", RGB("536F7C")},
            {"Steel", RGB("8AA4AD")}, {"LightSteel", RGB("B6CDD0")}, {"White", RGB("DDE8E3")},
            {"Deck", RGB("637A79")}, {"DarkDeck", RGB("3B535D")}, {"Glass", RGB("1BA5A5")},
            {"DarkGlass", RGB("1B566B")}, {"Yellow", RGB("E8B955")}, {"Orange", RGB("CD714C")},
            {"Red", RGB("BA655B")}, {"Grass", RGB("5B8874")}, {"Beach", RGB("D3BA86")},
            {"Rock", RGB("75877C")}, {"Concrete", RGB("A1ACA4")}, {"ConcreteDark", RGB("717C7A")},
            {"Water", RGB("347B8A")}, {"Foam", RGB("9CCDD0")}, {"Shadow", RGB("26343D")}
        };

        static Color RGB(string hex)
        {
            Color result;
            ColorUtility.TryParseHtmlString("#" + hex, out result);
            return result;
        }

        [MenuItem("Tools/Breakwater/1. Build Materials and Prefabs")]
        public static void BuildPrefabs()
        {
            MakeFolders();
            Dictionary<string, Material> mats = MakeMaterials();
            string[] modelPaths = Directory.GetFiles(Kit + "/Models", "*.obj", SearchOption.AllDirectories);
            int made = 0;
            foreach (string modelFile in modelPaths)
            {
                string path = modelFile.Replace('\\', '/');
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!model) continue;
                GameObject instance = UnityEngine.Object.Instantiate(model);
                instance.name = Path.GetFileNameWithoutExtension(path);
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] assigned = renderer.sharedMaterials;
                    for (int i = 0; i < assigned.Length; i++)
                    {
                        string mname = assigned[i] ? assigned[i].name : "";
                        foreach (string key in mats.Keys)
                        {
                            // Works with material names generated from OBJ usemtl.
                            if (mname.Equals(key, StringComparison.OrdinalIgnoreCase) ||
                                mname.StartsWith(key + " (", StringComparison.OrdinalIgnoreCase))
                            {
                                assigned[i] = mats[key]; break;
                            }
                        }
                        // Fallback: each OBJ part is named "Part__Palette".
                        if (assigned[i] == null || !AssetDatabase.GetAssetPath(assigned[i]).StartsWith(Materials))
                        {
                            string n = renderer.gameObject.name;
                            int pos = n.LastIndexOf("__", StringComparison.Ordinal);
                            if (pos >= 0 && mats.ContainsKey(n.Substring(pos + 2))) assigned[i] = mats[n.Substring(pos + 2)];
                        }
                    }
                    renderer.sharedMaterials = assigned;
                }
                string prefabpath = Prefabs + "/" + instance.name + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(instance, prefabpath);
                UnityEngine.Object.DestroyImmediate(instance);
                made++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Breakwater Kit: created " + made + " Unity prefabs. Check Assets/BreakwaterKit/Prefabs.");
            EditorUtility.DisplayDialog("Breakwater Kit", "Created " + made + " prefabs. Next: Tools > Breakwater > 2. Create Demo Scene", "OK");
        }

        private static Dictionary<string, Material> MakeMaterials()
        {
            var map = new Dictionary<string, Material>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Diffuse");
            foreach (var entry in Palette)
            {
                string file = Materials + "/BW_" + entry.Key + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(file);
                if (!mat)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, file);
                }
                mat.name = "BW_" + entry.Key;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", entry.Value);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", entry.Value);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", entry.Key == "Glass" ? 0.65f : 0.22f);
                map[entry.Key] = mat;
                EditorUtility.SetDirty(mat);
            }
            return map;
        }

        private static void MakeFolders()
        {
            foreach (string dir in new [] {Prefabs,Materials,Scenes})
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/Breakwater/2. Create Demo Scene")]
        public static void CreateDemoScene()
        {
            MakeFolders();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            float x = -54f, z = 0;
            // Terrain + headquarters on island.
            Spawn("BW_Terrain_Island_Tile", new Vector3(0,0,0));
            Spawn("BW_Base_Headquarters", new Vector3(-7,1.47f,-5));
            Spawn("BW_Base_Radar_Station", new Vector3(12,1.47f,10));
            Spawn("BW_Base_Communications_Center", new Vector3(11,1.47f,-8));
            Spawn("BW_Base_Harbor_Pier", new Vector3(17,-0.2f,27));
            // Separate showcase exhibits so no buildings or vessels overlap.
            string[] display = {
                "BW_Ship_Seaglass_Patrol", "BW_Ship_Tideglass_Corvette", "BW_Ship_Deepcurrent_Destroyer",
                "BW_Ship_Horizon_Carrier", "BW_Ship_Ghostfin_Submersible", "BW_Ship_Ironbay_Supply",
                "BW_Air_Skyray_Fighter", "BW_Air_Harborwing_Helicopter", "BW_Air_Seeker_Drone",
                "BW_Ground_Scout_Rover", "BW_Ground_Cargo_Truck", "BW_Ground_Personnel_Squad",
                "BW_Base_Shipyard", "BW_Base_Aircraft_Hangar", "BW_Base_Barracks", "BW_Base_Power_Plant",
                "BW_Base_Storage_Depot", "BW_Base_Repair_Dock", "BW_Base_Logistics_Yard",
                "BW_Terrain_Helipad_Tile", "BW_Terrain_Cargo_Stack"
            };
            for (int i = 0; i < display.Length; i++)
            {
                int col = i % 4, row = i / 4;
                Vector3 pos = new Vector3(-85 + col * 47,0,-68-row*53);
                if (display[i].StartsWith("BW_Ship_") || display[i].StartsWith("BW_Air_"))
                {
                    // Faux exhibition platform, so ships have some visual contrast.
                    GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = "Display_Pad_" + i;
                    tile.transform.position = pos + Vector3.down * .5f;
                    tile.transform.localScale = new Vector3(43, .5f, 48);
                }
                Spawn(display[i], pos);
            }
            GameObject sun = GameObject.Find("Directional Light");
            if (sun) sun.transform.rotation = Quaternion.Euler(44, -33, 0);
            Camera cam = Camera.main;
            if (cam)
            {
                cam.transform.position = new Vector3(20, 120, -120);
                cam.transform.LookAt(new Vector3(0,0,-55));
                cam.orthographic = true;
                cam.orthographicSize = 115;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = RGB("142B3D");
            }
            EditorSceneManager.SaveScene(scene, Scenes + "/Breakwater_Showcase.unity");
            EditorUtility.DisplayDialog("Breakwater Kit", "Saved Assets/BreakwaterKit/Scenes/Breakwater_Showcase.unity", "OK");
        }

        private static void Spawn(string name, Vector3 pos)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + name + ".prefab");
            if (!asset) { Debug.LogWarning("Missing prefab " + name + ". Run Build Materials and Prefabs first."); return; }
            GameObject go = PrefabUtility.InstantiatePrefab(asset) as GameObject;
            if (go) { go.name = name; go.transform.position = pos; }
        }
    }
}
#endif
