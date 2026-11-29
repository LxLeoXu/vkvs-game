#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BreakwaterKit.Editor
{
    /// <summary>
    /// Original modular sci-fi island base for Project Breakwater.
    /// Creates a real editable Unity scene AND a reusable island prefab.
    /// Existing prefabs from the BreakwaterKit are reused when available.
    /// </summary>
    public static class BreakwaterIslandBaseBuilder
    {
        private const string Kit = "Assets/BreakwaterKit";
        private const string Prefabs = Kit + "/Prefabs";
        private const string Materials = Kit + "/Materials";
        private const string Meshes = Kit + "/Meshes";
        private const string Scenes = Kit + "/Scenes";
        private const string Generated = Prefabs + "/Generated";
        private const float GroundY = 4f;
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        private static readonly Vector2[] Shoreline = {
            new Vector2(-132,-78), new Vector2(-120,-99), new Vector2(120,-99),
            new Vector2(133,-77), new Vector2(133,75), new Vector2(118,99),
            new Vector2(-116,99), new Vector2(-132,76)
        };

        private static void Folder(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }

        private static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString("#" + hex, out c);
            return c;
        }

        private static Material Mat(string id, string hex, bool emission = false)
        {
            if (Cache.ContainsKey(id) && Cache[id]) return Cache[id];
            string path = Materials + "/BW_Layout_" + id + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) shader = Shader.Find("Standard");
                if (!shader) shader = Shader.Find("Diffuse");
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            Color color = Hex(hex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.32f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.32f);
            if (emission && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * 2.8f);
            }
            EditorUtility.SetDirty(m);
            Cache[id] = m;
            return m;
        }

        private static GameObject Group(Transform parent, string name, Vector3 pos)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            return obj;
        }

        private static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private static GameObject Cylinder(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private static Mesh MakeIslandMesh()
        {
            // Convex octagon. X/Z corner bevels are deliberate for top-down strategy visibility.
            int n = Shoreline.Length;
            var verts = new List<Vector3>();
            var triangles = new List<int>();
            verts.Add(new Vector3(0, GroundY, 0));
            for (int i = 0; i < n; ++i)
                verts.Add(new Vector3(Shoreline[i].x, GroundY, Shoreline[i].y));
            int bottomCenter = verts.Count;
            verts.Add(new Vector3(0, -7, 0));
            for (int i = 0; i < n; ++i)
                verts.Add(new Vector3(Shoreline[i].x * 1.018f, -7, Shoreline[i].y * 1.045f));
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                // XZ winding is opposite the X/Y winding: reverse top cap.
                triangles.Add(0); triangles.Add(next + 1); triangles.Add(i + 1);
                triangles.Add(bottomCenter); triangles.Add(bottomCenter + 1 + i); triangles.Add(bottomCenter + 1 + next);
                int t0 = i + 1, t1 = next + 1;
                int b0 = bottomCenter + 1 + i, b1 = bottomCenter + 1 + next;
                triangles.Add(t0); triangles.Add(b1); triangles.Add(t1);
                triangles.Add(t0); triangles.Add(b0); triangles.Add(b1);
            }
            Mesh m = new Mesh();
            m.name = "BW_Layout_Island_Octagon";
            m.SetVertices(verts);
            m.SetTriangles(triangles, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void CreateIsland(Transform parent)
        {
            string meshPath = Meshes + "/BW_Layout_Island_Octagon.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (!mesh) { mesh = MakeIslandMesh(); AssetDatabase.CreateAsset(mesh, meshPath); }
            var go = Group(parent, "ISLAND | sculpted platform", Vector3.zero);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat("Island", "596E68");
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            // Extra top surface creates a subtle futuristic 'manufactured island' rim.
            Cube(parent, "Land | central grass/steel inlay", new Vector3(0, 4.015f, 0),
                new Vector3(226, .025f, 166), Mat("Ground", "6A8277"));
        }

        private static void Roads(Transform parent)
        {
            Material road = Mat("Road", "303D49");
            Material edging = Mat("RoadEdge", "85A5A4");
            // Shared east/west avenues; south lane connects three major shipyard pads.
            Road(parent, "West-East / avenue", new Vector3(0, GroundY + .11f, 5), new Vector3(240,.11f,10), road, edging, true);
            Road(parent, "South harbor avenue", new Vector3(0, GroundY + .11f, -47), new Vector3(240,.11f,11), road, edging, true);
            Road(parent, "North access west", new Vector3(-45, GroundY + .11f, 48), new Vector3(10,.11f,82), road, edging, false);
            Road(parent, "North access east", new Vector3(47, GroundY + .11f, 47), new Vector3(10,.11f,83), road, edging, false);
            Road(parent, "HQ service lane", new Vector3(0, GroundY + .11f, 68), new Vector3(95,.11f,9), road, edging, true);
            Road(parent, "Harbor west connector", new Vector3(-80, GroundY + .11f, -57), new Vector3(9,.11f,12), road, edging, false);
            Road(parent, "Harbor central connector", new Vector3(0, GroundY + .11f, -57), new Vector3(9,.11f,12), road, edging, false);
            Road(parent, "Harbor east connector", new Vector3(81, GroundY + .11f, -57), new Vector3(9,.11f,12), road, edging, false);
        }

        private static void Road(Transform parent, string name, Vector3 pos, Vector3 size,
            Material road, Material edge, bool eastWest)
        {
            var root = Group(parent, name, Vector3.zero);
            Cube(root.transform, "Asphalt", pos, size, road);
            if (eastWest)
            {
                Cube(root.transform, "Edge A", pos + new Vector3(0, .065f, size.z/2-.45f),
                    new Vector3(size.x, .035f,.3f), edge);
                Cube(root.transform, "Edge B", pos + new Vector3(0, .065f, -size.z/2+.45f),
                    new Vector3(size.x, .035f,.3f), edge);
            }
            else
            {
                Cube(root.transform, "Edge A", pos + new Vector3(size.x/2-.45f, .065f, 0),
                    new Vector3(.3f,.035f,size.z), edge);
                Cube(root.transform, "Edge B", pos + new Vector3(-size.x/2+.45f, .065f, 0),
                    new Vector3(.3f,.035f,size.z), edge);
            }
        }

        private static GameObject Imported(Transform parent, string prefabName, Vector3 localPosition, float scale = 1f)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + prefabName + ".prefab");
            if (!source) source = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "/Models/Buildings/" + prefabName + ".obj");
            if (!source) source = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "/Models/Ships/" + prefabName + ".obj");
            if (!source) source = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "/Models/Terrain/" + prefabName + ".obj");
            if (!source) source = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "/Models/Aircraft/" + prefabName + ".obj");
            if (!source) return null;
            GameObject go = PrefabUtility.InstantiatePrefab(source) as GameObject;
            if (!go) return null;
            go.name = prefabName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        private static void Building(Transform parent, string key, string model, Vector2 coords, Vector2 footprint, Material pad, Material light)
        {
            GameObject root = Group(parent, key, new Vector3(coords.x, 0, coords.y));
            var data = root.AddComponent<BreakwaterBuildingSpot>();
            data.buildingId = key;
            data.modelId = model;
            data.currentLevel = 1;
            data.isUpgradeable = true;
            data.footprint = footprint;
            Cube(root.transform, "Concrete foundation", new Vector3(0, 4.20f, 0),
                 new Vector3(footprint.x,.31f, footprint.y), pad);
            // Narrow emissive border to make zones unmistakable from an aerial camera.
            Cube(root.transform, "Glowing front strip", new Vector3(0,4.37f,-footprint.y/2+.7f),
                 new Vector3(footprint.x-1f,.07f,.25f), light);
            GameObject modelObject = Imported(root.transform, model, new Vector3(0,4.37f,0));
            if (!modelObject)
                Cube(root.transform, "MODEL PLACEHOLDER | import previous asset kit", new Vector3(0,6.3f,0),
                     new Vector3(footprint.x*.62f,4f,footprint.y*.62f), Mat("Placeholder", "778B91"));
        }

        private static void Buildings(Transform parent)
        {
            Material pad = Mat("BuildingPad", "8B9E9B");
            Material cyan = Mat("Cyan", "39DCE5", true);
            Material gold = Mat("Gold", "F0C37A", true);
            Material violet = Mat("Violet", "AB94F5", true);

            // 11 separate prefab slots: convenient anchors for future upgrades and production.
            Building(parent, "HQ_Command", "BW_Base_Headquarters", new Vector2(0,39), new Vector2(24,23), pad, cyan);
            Building(parent, "Radar_01", "BW_Base_Radar_Station", new Vector2(-102,75), new Vector2(19,19), pad, cyan);
            Building(parent, "Comms_01", "BW_Base_Communications_Center", new Vector2(96,36), new Vector2(21,20), pad, cyan);
            Building(parent, "Power_Reactor", "BW_Base_Power_Plant", new Vector2(96,76), new Vector2(25,22), pad, violet);
            Building(parent, "Barracks_01", "BW_Base_Barracks", new Vector2(-100,36), new Vector2(23,20), pad, gold);
            Building(parent, "Aircraft_Hangar", "BW_Base_Aircraft_Hangar", new Vector2(-100,-24), new Vector2(27,23), pad, cyan);
            Building(parent, "Storage_Depot", "BW_Base_Storage_Depot", new Vector2(100,-24), new Vector2(25,21), pad, gold);
            Building(parent, "Logistics_Yard", "BW_Base_Logistics_Yard", new Vector2(6,-22), new Vector2(28,22), pad, cyan);
            Building(parent, "Shipyard_Main", "BW_Base_Shipyard", new Vector2(-79,-77), new Vector2(32,26), pad, cyan);
            Building(parent, "Repair_Dock", "BW_Base_Repair_Dock", new Vector2(0,-77), new Vector2(30,26), pad, gold);
            Building(parent, "Naval_Hangar", "BW_Base_Aircraft_Hangar", new Vector2(81,-77), new Vector2(29,26), pad, cyan);

            // Landing pad, pilots and a simple room for future expansion.
            GameObject helipad = Group(parent, "Helipad / expansion", new Vector3(-28, 0, -25));
            Cube(helipad.transform, "Foundation", new Vector3(0,4.22f,0), new Vector3(22,.35f,22),pad);
            Imported(helipad.transform, "BW_Terrain_Helipad_Tile", new Vector3(0,4.40f,0));
            Imported(helipad.transform, "BW_Air_Harborwing_Helicopter", new Vector3(0,5.1f,0), .78f);

            // Buildable empty pad, not an invented fully functioning game system.
            var empty = Group(parent, "Future build slot / available", new Vector3(41,0,-23));
            Cube(empty.transform, "Free construction foundation", new Vector3(0,4.20f,0), new Vector3(27,.30f,22), pad);
            var spot = empty.AddComponent<BreakwaterBuildingSpot>();
            spot.buildingId="Free_Slot_01"; spot.modelId=""; spot.currentLevel=0;
            spot.isUpgradeable=true; spot.footprint = new Vector2(27,22);
        }

        private static void DefenseBeacon(Transform parent, string name, float x, float z, Material metal, Material light)
        {
            GameObject root = Group(parent, name, new Vector3(x, 0, z));
            Cylinder(root.transform, "Pylon", new Vector3(0,6.4f,0), new Vector3(3.5f,2.3f,3.5f),metal);
            Cylinder(root.transform, "Sensor", new Vector3(0,9.3f,0), new Vector3(2.0f,.5f,2.0f),light);
            Cube(root.transform, "Antenna", new Vector3(0,11.0f,0), new Vector3(.35f,3.4f,.35f),metal);
        }

        private static void ScenicDetails(Transform parent)
        {
            Material metal = Mat("Pylon", "40535E");
            Material light = Mat("Cyan", "39DCE5", true);
            Material gold = Mat("Gold", "F0C37A", true);
            Material crate = Mat("Crates", "74857C");
            // Not functional weaponry: purely decorative protective sensor nodes.
            Vector2[] towers = {
                new Vector2(-120,62),new Vector2(-122,-66),new Vector2(121,62),
                new Vector2(121,-65),new Vector2(-48,90),new Vector2(45,90)
            };
            for (int i=0;i<towers.Length;i++)
                DefenseBeacon(parent,"Perimeter sensor " + (i+1), towers[i].x,towers[i].y,metal,light);

            for (int i=0;i<10;i++)
            {
                float x = -107 + i*23;
                Cube(parent,"North edge neon " + i,new Vector3(x,4.33f,91),new Vector3(12,.12f,.5f),light);
            }
            for (int i=0;i<7;i++)
            {
                float z = -65+i*21;
                Cube(parent,"East edge neon " + i,new Vector3(126,4.32f,z),new Vector3(.5f,.12f,10),light);
                Cube(parent,"West edge neon " + i,new Vector3(-125,4.32f,z),new Vector3(.5f,.12f,10),light);
            }
            for (int i = 0; i < 7; i++)
            {
                float x = 67 + (i%4)*8;
                float z = -5 - (i/4)*8;
                Cube(parent,"Cargo boxes " + i,new Vector3(x,5.0f,z),new Vector3(5,1.7f,5),crate);
            }
            Cylinder(parent,"Plaza centerpiece", new Vector3(0, 4.3f, 83), new Vector3(8,.25f,8), metal);
            Cylinder(parent,"Plaza glowing crest",new Vector3(0,4.67f,83), new Vector3(6,.10f,6), gold);
        }

        private static void Port(Transform parent)
        {
            Material dock = Mat("Dock", "596A72");
            Material deck = Mat("Deck", "293D49");
            Material light = Mat("Cyan", "39DCE5",true);
            Material signal = Mat("Gold", "F0C37A",true);

            // South-facing open harbor with four physically separated 27–30m-wide berths.
            Cube(parent, "Main seawall promenade", new Vector3(0, 2.3f, -101),
                new Vector3(257, 4.6f, 8), dock);
            float[] pierXs = { -132f, -65f, 3f, 72f, 136f };
            for (int i=0;i<pierXs.Length;i++)
            {
                float x = pierXs[i];
                var pier = Group(parent, "Pier " + (i+1), new Vector3(x,0,0));
                Cube(pier.transform,"Concrete pier",new Vector3(0,.72f,-144),new Vector3(5.4f,3.1f,91),dock);
                Cube(pier.transform,"Navigation rail",new Vector3(0,2.32f,-144),new Vector3(2.8f,.12f,87),deck);
                for (int j = 0; j < 5; j++)
                {
                    float z = -107 - j*19;
                    Cube(pier.transform,"Blue edge marker " + j,new Vector3(0,2.48f,z),
                        new Vector3(2.5f,.20f,2.2f), j%2==0 ? light : signal);
                }
            }
            Cube(parent,"Dock services / bridge",new Vector3(0,1.7f,-108),new Vector3(248,2.3f,5),deck);
            // These moored models remain editable; they are not active combat AI.
            Vessel(parent,"Berth A / Obsidian battleship","BW_Ship_Obsidian_Battleship",new Vector3(-98,0,-156));
            Vessel(parent,"Berth B / Neonwake cruiser","BW_Ship_Neonwake_Cruiser",new Vector3(-31,0,-151));
            Vessel(parent,"Berth C / Horizon carrier","BW_Ship_Horizon_Carrier",new Vector3(38,0,-152));
            Vessel(parent,"Berth D / Eclipse cruiser","BW_Ship_Eclipse_Cruiser",new Vector3(104,0,-151));
        }

        private static void Vessel(Transform parent, string label, string model, Vector3 pos)
        {
            var berth = Group(parent,label,pos);
            var ship = Imported(berth.transform, model, Vector3.zero);
            if (!ship)
                Cube(berth.transform,"SHIP PLACEHOLDER | import 31-asset kit",new Vector3(0,1.4f,0),
                    new Vector3(13,2.8f,45),Mat("Placeholder", "778B91"));
        }

        [MenuItem("Tools/Breakwater/5. Generate Island Base + Layout")]
        public static void Generate()
        {
            Folder(Kit); Folder(Prefabs); Folder(Materials); Folder(Meshes);
            Folder(Scenes); Folder(Generated);
            AssetDatabase.Refresh();
            Cache.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            GameObject root = new GameObject("PROJECT BREAKWATER | Sci-Fi Island Base");
            Transform environment = Group(root.transform,"01 / Island and Sea",Vector3.zero).transform;
            Transform roads = Group(root.transform,"02 / Roads",Vector3.zero).transform;
            Transform facilities = Group(root.transform,"03 / Building Slots",Vector3.zero).transform;
            Transform details = Group(root.transform,"04 / Details and Sensors",Vector3.zero).transform;
            Transform harbor = Group(root.transform,"05 / Harbor and Fleet",Vector3.zero).transform;
            Cube(environment,"Sea surface | large and flat",new Vector3(0,-1.0f,-57),
                 new Vector3(510,.14f,475),Mat("Water", "185A76"));
            CreateIsland(environment);
            Roads(roads);
            Buildings(facilities);
            ScenicDetails(details);
            Port(harbor);
            string prefabPath = Generated + "/BW_SciFiIslandBase_Layout.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            if (prefab) PrefabUtility.InstantiatePrefab(prefab);

            Camera cam = Camera.main;
            if (!cam)
            {
                var cameraObj = new GameObject("Main Camera"); cameraObj.tag="MainCamera";
                cam = cameraObj.AddComponent<Camera>();
                cameraObj.AddComponent<AudioListener>();
            }
            cam.orthographic=true;
            cam.orthographicSize=212;
            cam.transform.position = new Vector3(218, 246, -265);
            cam.transform.LookAt(new Vector3(0,2,-44));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor=Hex("102536");
            cam.gameObject.AddComponent<BreakwaterStrategyCamera>();
            GameObject sun = GameObject.Find("Directional Light");
            if (sun) sun.transform.rotation=Quaternion.Euler(47,-35,0);
            EditorSceneManager.SaveScene(scene,Scenes + "/BW_SciFiIslandBase_Layout.unity");
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Project Breakwater | Sci-Fi Base",
                "Created editable island base, 11 building slots, 4 berths, docks, roads and a scene camera.\n\n" +
                "Scene: " + Scenes + "/BW_SciFiIslandBase_Layout.unity\n" +
                "Prefab: " + prefabPath + "\n\n" +
                "If models show as placeholders, first run menu item 1 and Sci-Fi / 3, then regenerate.","OK");
        }
    }
}
#endif
