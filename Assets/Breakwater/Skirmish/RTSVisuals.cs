using System.Collections.Generic;
using UnityEngine;

namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        Material stoneVisual, sandVisual, grassVisual, trunkVisual, leafVisual, steelVisual, deckVisual, oreVisual, foamVisual;
        readonly List<Material> visualMaterials=new List<Material>();
        readonly List<Mesh> visualMeshes=new List<Mesh>();
        readonly Dictionary<Material,Material> surfaceMaterials=new Dictionary<Material,Material>();
        readonly List<ShipWake> shipWakes=new List<ShipWake>();
        sealed class ShipWake { public RTSActor actor; public LineRenderer left,right; public Vector3 previous; public float strength,length; }

        Material Surface(string name,Color color,float metal=0,float smooth=.2f)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.color=color;
            m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);visualMaterials.Add(m);return m;
        }
        void CreateVisualMaterials()
        {
            stoneVisual=Surface("Coastal slate",new Color(.28f,.34f,.36f));
            sandVisual=Surface("Shore sand",new Color(.66f,.61f,.43f));
            grassVisual=Surface("Island ground",new Color(.25f,.37f,.23f));
            trunkVisual=Surface("Tree bark",new Color(.27f,.22f,.15f));
            leafVisual=Surface("Coastal foliage",new Color(.13f,.29f,.22f));
            steelVisual=Surface("Marine steel",new Color(.15f,.21f,.25f),.65f,.4f);
            deckVisual=Surface("Platform concrete",new Color(.4f,.46f,.47f),.15f,.3f);
            oreVisual=Surface("Mineral amber",new Color(.94f,.57f,.12f),.45f,.65f);
            oreVisual.EnableKeyword("_EMISSION");oreVisual.SetColor("_EmissionColor",new Color(.18f,.065f,.008f));
            foamVisual=Mat("Sea foam",new Color(.47f,.73f,.75f));visualMaterials.Add(foamVisual);
        }

        GameObject Detail(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
        {
            var go=Shape(name,type,Vector3.zero,scale,material);go.transform.SetParent(parent,false);go.transform.localPosition=position;return go;
        }

        // All shoreline geometry stays inside the island's existing navigation radius.
        void CreateIslandVisual(Vector3 center,float radius,int seed)
        {
            var root=new GameObject("Rocky island");root.transform.position=center;
            const int segments=36;
            var vertices=new List<Vector3>();var triangles=new List<int>();
            var bands=new[]{1f,.88f,.69f,.38f,0f};var heights=new[]{-.5f,1.3f,7f,21f,29f};
            for(int ring=0;ring<bands.Length;ring++)for(int i=0;i<segments;i++)
            {
                float angle=i*Mathf.PI*2/segments;
                float contour=.88f+.065f*Mathf.Sin(angle*3+seed)+.045f*Mathf.Cos(angle*7+seed*2);
                float height=heights[ring]+(ring>1?Mathf.Sin(angle*3+seed)*4*bands[ring]:0);
                vertices.Add(new Vector3(Mathf.Sin(angle)*radius*bands[ring]*contour,height,Mathf.Cos(angle)*radius*bands[ring]*contour));
            }
            var mesh=new Mesh{name="Layered island coast"};mesh.SetVertices(vertices);mesh.subMeshCount=3;
            for(int band=0;band<3;band++)
            {
                triangles.Clear();
                for(int ring=0;ring<4;ring++)if((ring==0?0:ring==1?1:2)==band)for(int i=0;i<segments;i++)
                {
                    int a=ring*segments+i,b=ring*segments+(i+1)%segments,c=a+segments,d=b+segments;
                    triangles.AddRange(new[]{a,b,c,b,d,c});
                }
                mesh.SetTriangles(triangles,band);
            }
            mesh.RecalculateNormals();mesh.RecalculateBounds();visualMeshes.Add(mesh);
            root.AddComponent<MeshFilter>().sharedMesh=mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials=new[]{sandVisual,stoneVisual,grassVisual};
            var coast=NewLine("Shore break",foamVisual,.65f,segments+1);coast.transform.SetParent(root.transform,false);coast.useWorldSpace=false;
            for(int i=0;i<=segments;i++){var p=vertices[i%segments];p.y=-.15f;coast.SetPosition(i,p);}
            for(int i=0;i<14;i++)
            {
                float angle=i*2.39996f+seed;float r=10+(i%4)*4;
                var p=new Vector3(Mathf.Sin(angle)*r,24,Mathf.Cos(angle)*r);
                Detail(root.transform,"Trunk",PrimitiveType.Cylinder,p,new Vector3(1.2f,4,1.2f),trunkVisual);
                var crown=Detail(root.transform,"Canopy",PrimitiveType.Sphere,p+Vector3.up*5,new Vector3(9,11,8),leafVisual);
                crown.transform.localRotation=Quaternion.Euler(i*13,i*41,10);
            }
            for(int i=0;i<9;i++)
            {
                float angle=i*2.4f+seed;var p=new Vector3(Mathf.Sin(angle)*39,7,Mathf.Cos(angle)*39);
                var boulder=Detail(root.transform,"Shore rock",PrimitiveType.Cube,p,new Vector3(9,11,13),stoneVisual);
                boulder.transform.localRotation=Quaternion.Euler(15,i*31,24);
            }
        }

        Mesh CrystalMesh()
        {
            var mesh=new Mesh{name="Faceted mineral"};var v=new List<Vector3>();var t=new List<int>();
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3,b=(i+1)*Mathf.PI/3;
                var p=new Vector3(Mathf.Sin(a),.25f,Mathf.Cos(a));var q=new Vector3(Mathf.Sin(b),.25f,Mathf.Cos(b));
                int n=v.Count;v.AddRange(new[]{p,q,new Vector3(.15f,2.2f,0),q,p,Vector3.down*.5f});
                t.AddRange(new[]{n,n+1,n+2,n+3,n+4,n+5});
            }
            mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();visualMeshes.Add(mesh);return mesh;
        }
        Mesh mineralMesh;
        void CreateResourceVisual(OreField field,int seed)
        {
            field.root.transform.position=field.position;
            if(!mineralMesh)mineralMesh=CrystalMesh();
            for(int i=0;i<12;i++)
            {
                float angle=i*2.4f+seed;float r=8+(i%3)*7;
                var p=new Vector3(Mathf.Sin(angle)*r,.4f,Mathf.Cos(angle)*r);
                var cluster=new GameObject("Mineral cluster");cluster.transform.SetParent(field.root.transform,false);cluster.transform.localPosition=p;
                Detail(cluster.transform,"Rock base",PrimitiveType.Sphere,Vector3.zero,new Vector3(9,4,10),stoneVisual);
                for(int j=0;j<3;j++)
                {
                    var crystal=new GameObject("Crystal",typeof(MeshFilter),typeof(MeshRenderer));crystal.transform.SetParent(cluster.transform,false);
                    crystal.transform.localPosition=new Vector3(j*2-2,1,j%2*2);
                    crystal.transform.localScale=new Vector3(2.2f,3.2f+j,2.2f);
                    crystal.transform.localRotation=Quaternion.Euler(j*12,i*37,j*9-9);
                    crystal.GetComponent<MeshFilter>().sharedMesh=mineralMesh;crystal.GetComponent<MeshRenderer>().sharedMaterial=oreVisual;
                }
            }
            for(int i=0;i<4;i++)
            {
                float angle=i*Mathf.PI*.5f;var p=new Vector3(Mathf.Sin(angle)*34,0,Mathf.Cos(angle)*34);
                Detail(field.root.transform,"Marker buoy",PrimitiveType.Cylinder,p,new Vector3(4,1,4),steelVisual);
                Detail(field.root.transform,"Buoy light",PrimitiveType.Sphere,p+Vector3.up*3,new Vector3(1.6f,2,1.6f),oreVisual);
            }
        }
        void UpdateResourceVisual(OreField field)
        {
            int visible=Mathf.CeilToInt(field.remaining/6000f*12);
            for(int i=0;i<12;i++)field.root.transform.GetChild(i).gameObject.SetActive(i<visible);
        }

        void DressActor(RTSActor a,float length)
        {
            foreach(var renderer in a.visual.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;renderer.receiveShadows=true;
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var original=materials[i];if(!original||!original.HasProperty("_Smoothness"))continue;
                    if(!surfaceMaterials.TryGetValue(original,out var polished))
                    {
                        polished=new Material(original);polished.name=original.name+" / naval finish";
                        string surface=original.name.ToLowerInvariant();
                        bool glass=surface.Contains("glass"),rough=surface.Contains("concrete")||surface.Contains("deck")||surface.Contains("rubber");
                        polished.SetFloat("_Smoothness",glass?.8f:rough?.2f:.42f);
                        if(polished.HasProperty("_Metallic"))polished.SetFloat("_Metallic",glass||rough?0:.35f);
                        surfaceMaterials.Add(original,polished);visualMaterials.Add(polished);
                    }
                    materials[i]=polished;
                }
                renderer.sharedMaterials=materials;
            }
            var accent=a.team==0?friendly:hostile;
            if(a.Building)
            {
                Detail(a.visual,"Platform hull",PrimitiveType.Cube,new Vector3(0,-1,0),new Vector3(55,3,55),steelVisual);
                Detail(a.visual,"Platform deck",PrimitiveType.Cube,new Vector3(0,.15f,0),new Vector3(53,.5f,53),deckVisual);
                for(int side=-1;side<=1;side+=2)
                {
                    Detail(a.visual,"Dock edge",PrimitiveType.Cube,new Vector3(side*26,1,0),new Vector3(.8f,1,53),steelVisual);
                    Detail(a.visual,"Team stripe",PrimitiveType.Cube,new Vector3(side*23,.5f,0),new Vector3(.8f,.2f,44),accent);
                    for(int i=-2;i<=2;i++)Detail(a.visual,"Dock bollard",PrimitiveType.Cylinder,new Vector3(side*25,1.3f,i*11),new Vector3(1.5f,1,1.5f),steelVisual);
                }
                if(a.kind==RTSKind.Shipyard)
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        Detail(a.visual,"Crane tower",PrimitiveType.Cube,new Vector3(side*21,12,-14),new Vector3(2,24,2),steelVisual);
                        Detail(a.visual,"Crane beam",PrimitiveType.Cube,new Vector3(side*12,24,-14),new Vector3(20,2,2),deckVisual);
                    }
                }

            }
            else
            {
                var wake=new ShipWake{actor=a,previous=a.transform.position,length=length};
                wake.left=NewLine("Port wake",foamVisual,.8f,7);wake.right=NewLine("Starboard wake",foamVisual,.8f,7);
                foreach(var line in new[]{wake.left,wake.right}){line.transform.SetParent(a.transform,false);line.useWorldSpace=false;line.startWidth=.7f;line.endWidth=.05f;line.enabled=false;}
                shipWakes.Add(wake);
                for(int side=-1;side<=1;side+=2)Detail(a.visual,"Navigation light",PrimitiveType.Sphere,new Vector3(side*length*.17f,3,-length*.2f),Vector3.one*.65f,side<0?hostile:friendly);
            }
        }
        void TickVisuals(float dt)
        {
            TickBatteryVisuals(dt);
            foreach(var wake in shipWakes)
            {
                if(!wake.actor||!wake.actor.Alive)continue;
                float speed=Vector3.Distance(wake.previous,wake.actor.transform.position)/Mathf.Max(.001f,dt);wake.previous=wake.actor.transform.position;
                wake.strength=Mathf.MoveTowards(wake.strength,Mathf.Clamp01(speed/12),dt*2);
                wake.left.enabled=wake.right.enabled=wake.strength>.05f&&CanSee(0,wake.actor);
                for(int i=0;i<7;i++)
                {
                    float t=i/6f;float x=wake.length*.14f+t*wake.length*.3f*wake.strength;
                    float z=-wake.length*.3f-t*wake.length*1.1f*wake.strength;
                    wake.left.SetPosition(i,new Vector3(-x,.15f,z));wake.right.SetPosition(i,new Vector3(x,.15f,z));
                }
            }
        }
        void DisposeVisuals()
        {
            foreach(var m in visualMaterials)if(m)Destroy(m);
            foreach(var mesh in visualMeshes)if(mesh)Destroy(mesh);
        }
    }
}
