using System.Collections.Generic;
using UnityEngine;

namespace Breakwater.Combat
{
    public sealed partial class CombatGameManager
    {
        readonly List<Island> terrain=new List<Island>();
        sealed class IslandGuard
        {
            public CombatUnit unit;
            public Island island;
            public Vector3 station;
        }
        readonly List<IslandGuard> islandGuards=new List<IslandGuard>();

        void CreateArchipelago()
        {
            var random=new System.Random(73129);
            var shore=Material("Archipelago sand",new Color(.61f,.59f,.42f));
            var slopes=Material("Archipelago cliffs",new Color(.29f,.34f,.32f));
            var uplands=Material("Archipelago uplands",new Color(.22f,.36f,.25f));
            var terrainShader=Shader.Find("Universal Render Pipeline/Lit");
            if(terrainShader)foreach(var material in new[]{shore,slopes,uplands})
            {
                var color=material.color;material.shader=terrainShader;material.color=color;material.SetFloat("_Smoothness",.12f);
            }
            int added=0;
            for(int attempt=0;attempt<4000&&added<36;attempt++)
            {
                float radius=32+(float)random.NextDouble()*78;
                var position=new Vector3((float)(random.NextDouble()*2860-1430),0,(float)(random.NextDouble()*2860-1430));
                // Leave broad approaches around ports and channels between terrain footprints.
                if(islands.Exists(i=>CombatUnit.FlatDistance(position,i.position)<radius+340))continue;
                if(terrain.Exists(i=>CombatUnit.FlatDistance(position,i.position)<radius+i.radius+110))continue;
                var island=new Island{position=position,radius=radius,index=-2};terrain.Add(island);
                BuildWildTerrain(island,random,shore,slopes,uplands,added++);
            }
        }
        void BuildWildTerrain(Island island,System.Random random,Material shore,Material slopes,Material uplands,int index)
        {
            const int segments=32,rings=4;
            float height=18+(float)random.NextDouble()*70;
            var vertices=new Vector3[segments*rings+1];
            var coast=new float[segments];
            for(int i=0;i<segments;i++)coast[i]=.82f+(float)random.NextDouble()*.18f;
            float[] radii={1,.84f,.62f,.22f};float[] heights={-.7f,3, height*.42f,height*.86f};
            for(int ring=0;ring<rings;ring++)for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments,r=island.radius*radii[ring]*coast[i];
                vertices[ring*segments+i]=new Vector3(Mathf.Cos(a)*r,heights[ring],Mathf.Sin(a)*r);
            }
            vertices[vertices.Length-1]=new Vector3(-island.radius*.08f,height,island.radius*.06f);
            var triangles=new List<int>[] {new List<int>(),new List<int>(),new List<int>()};
            for(int ring=0;ring<rings-1;ring++)for(int i=0;i<segments;i++)
            {
                int next=(i+1)%segments,a=ring*segments+i,b=ring*segments+next,c=(ring+1)*segments+i,d=(ring+1)*segments+next;
                triangles[ring].AddRange(new[]{a,c,b,b,c,d});
            }
            for(int i=0;i<segments;i++)triangles[2].AddRange(new[]{3*segments+i,vertices.Length-1,3*segments+(i+1)%segments});
            var mesh=new Mesh{name="Procedural island terrain"};mesh.vertices=vertices;mesh.subMeshCount=3;
            for(int i=0;i<3;i++)mesh.SetTriangles(triangles[i],i);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            var root=new GameObject("Unnamed terrain "+(index+1));root.transform.position=island.position;
            root.AddComponent<MeshFilter>().sharedMesh=mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials=new[]{shore,slopes,uplands};
            // Low outcrops use the same footprint and cannot create invisible navigation obstacles.
            if(index%3==0)IslandShape("Rocky summit",island.position+new Vector3(0,height-3,0),new Vector3(island.radius*.28f,15,island.radius*.24f),slopes,PrimitiveType.Sphere);
        }
        void CreateIslandGuards()
        {
            for(int index=1;index<islands.Count;index++)
            {
                var island=islands[index];
                for(int slot=0;slot<4;slot++)
                {
                    float angle=slot*Mathf.PI*.5f;
                    var station=island.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*132;
                    var stats=slot==0?battleship:slot==1?siegeCruiser:slot==2?frigate:destroyer;
                    string model=slot==0?"BW_Ship_Obsidian_Battleship":slot==1?"BW_Ship_Neonwake_Cruiser":"BW_Ship_Deepcurrent_Destroyer";
                    var unit=Spawn(island.name+" / Guard "+(slot+1),model,stats,station,true,slot==0?29:slot==1?26:23);
                    unit.islandGuard=true;unit.Command(UnitOrder.Defending,station);
                    if(Friendly(island)){unit.health=0;unit.gameObject.SetActive(false);}
                    islandGuards.Add(new IslandGuard{unit=unit,island=island,station=station});
                }
            }
        }
        void TickIslandGuards()
        {
            foreach(var guard in islandGuards)
            {
                var unit=guard.unit;if(!unit.Alive)continue;
                var target=NearestEnemy(unit,200);
                bool withinLeash=CombatUnit.FlatDistance(unit.transform.position,guard.island.position)<290;
                if(withinLeash&&target&&CombatUnit.FlatDistance(target.transform.position,guard.island.position)<270)
                    unit.Command(UnitOrder.Attacking,target.transform.position,target);
                else unit.Command(UnitOrder.Defending,guard.station);
            }
        }
        void RestoreCampaignFleet()
        {
            for(int i=0;i<units.Count;i++)
            {
                var unit=units[i];
                // Older saves used a fixed spawn order (13 friendly units, then six patrol ships).
                var saved=campaign.mapVersion<2?(i<campaign.ships.Count?campaign.ships[i]:null):campaign.ships.Find(s=>s.id==unit.name);
                if(saved==null)continue;
                unit.health=Mathf.Clamp(saved.health,0,unit.stats.health);
                float scale=campaign.mapVersion<2?3:1;
                var position=new Vector3(Mathf.Clamp(saved.x*scale,-MapLimit,MapLimit),unit.Altitude,Mathf.Clamp(saved.z*scale,-MapLimit,MapLimit));
                unit.transform.position=unit.Air?position:ClearLand(position,unit.stats.radius);
                unit.transform.rotation=Quaternion.Euler(0,saved.yaw,0);unit.destination=unit.transform.position;
                unit.order=unit.Air&&saved.docked?UnitOrder.Docked:UnitOrder.Idle;
                unit.gameObject.SetActive(unit.Alive&&!unit.Docked);
            }
            foreach(var squad in carrier.squadrons)squad.order=squad.aircraft.TrueForAll(a=>!a.Alive||a.Docked)?UnitOrder.Docked:UnitOrder.Idle;
        }
    }
}
