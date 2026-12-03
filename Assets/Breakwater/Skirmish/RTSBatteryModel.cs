using System.Collections.Generic;
using UnityEngine;

namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        void CreateBatteryModel(RTSActor actor)
        {
            var accent=actor.team==0?friendly:hostile;
            Detail(actor.visual,"Concrete emplacement",PrimitiveType.Cylinder,new Vector3(0,2.4f,0),new Vector3(36,2,36),deckVisual);
            Detail(actor.visual,"Armored pedestal",PrimitiveType.Cylinder,new Vector3(0,5.5f,0),new Vector3(25,2,25),steelVisual);
            Detail(actor.visual,"Traverse ring",PrimitiveType.Cylinder,new Vector3(0,7.8f,0),new Vector3(27,.5f,27),deckVisual);
            var head=new GameObject("Rotating gun turret");head.transform.SetParent(actor.visual,false);
            head.transform.localPosition=Vector3.up*8.2f;actor.turretHead=head.transform;
            BatteryArmor(head.transform);
            Detail(head.transform,"Roof hatch",PrimitiveType.Cylinder,new Vector3(0,9,-3),new Vector3(6,.4f,6),steelVisual);
            Detail(head.transform,"Optical sight",PrimitiveType.Cube,new Vector3(6,9,2),new Vector3(3,2,4),steelVisual);
            Detail(head.transform,"Sight lens",PrimitiveType.Cube,new Vector3(6,9,4.1f),new Vector3(1.7f,.8f,.2f),accent);
            for(int side=-1;side<=1;side+=2)
            {
                Detail(head.transform,"Team identification",PrimitiveType.Cube,new Vector3(side*10.6f,4,-1),new Vector3(.3f,1.1f,9),accent);
                for(int vent=0;vent<4;vent++)Detail(head.transform,"Cooling grille",PrimitiveType.Cube,new Vector3(side*6,3+vent,-8.4f),new Vector3(5,.35f,.3f),steelVisual);
            }
            var guns=new GameObject("Recoiling twin guns");guns.transform.SetParent(head.transform,false);actor.barrelAssembly=guns.transform;
            Detail(guns.transform,"Gun mantlet",PrimitiveType.Cube,new Vector3(0,4.5f,7),new Vector3(15,6,5),steelVisual);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*4;
                BatteryTube(guns.transform,"Breech sleeve",new Vector3(x,4.7f,11),3.7f,8,deckVisual);
                BatteryTube(guns.transform,"Long gun barrel",new Vector3(x,4.7f,20),2.1f,16,steelVisual);
                BatteryTube(guns.transform,"Muzzle brake",new Vector3(x,4.7f,28),3.1f,3,deckVisual);
                BatteryTube(guns.transform,"Dark bore",new Vector3(x,4.7f,29.55f),1.9f,.12f,steelVisual);
            }
            var muzzle=new GameObject("Gun muzzle");muzzle.transform.SetParent(guns.transform,false);
            muzzle.transform.localPosition=new Vector3(-4,4.7f,29.7f);actor.muzzle=muzzle.transform;
        }

        void BatteryTube(Transform parent,string name,Vector3 position,float diameter,float length,Material material)
        {
            var tube=Detail(parent,name,PrimitiveType.Cylinder,position,new Vector3(diameter,length*.5f,diameter),material);
            tube.transform.localRotation=Quaternion.Euler(90,0,0);
        }

        void BatteryArmor(Transform parent)
        {
            // Separate face vertices give the sloped armor crisp, readable edges.
            var outline=new[]{new Vector2(-8,-9),new Vector2(8,-9),new Vector2(12,-5),new Vector2(12,5),new Vector2(8,9),new Vector2(-8,9),new Vector2(-12,5),new Vector2(-12,-5)};
            var vertices=new List<Vector3>();var indices=new List<int>();
            for(int i=0;i<8;i++)
            {
                Vector2 a=outline[i],b=outline[(i+1)%8];int n=vertices.Count;
                vertices.AddRange(new[]{new Vector3(a.x,0,a.y),new Vector3(a.x*.78f,8,a.y*.78f),new Vector3(b.x*.78f,8,b.y*.78f),new Vector3(b.x,0,b.y)});
                indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                n=vertices.Count;
                vertices.AddRange(new[]{new Vector3(0,8,0),new Vector3(b.x*.78f,8,b.y*.78f),new Vector3(a.x*.78f,8,a.y*.78f)});
                indices.AddRange(new[]{n,n+1,n+2});
            }
            var mesh=new Mesh{name="Sloped battery armor"};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();visualMeshes.Add(mesh);
            var armor=new GameObject("Armored gun housing",typeof(MeshFilter),typeof(MeshRenderer));armor.transform.SetParent(parent,false);
            armor.GetComponent<MeshFilter>().sharedMesh=mesh;armor.GetComponent<MeshRenderer>().sharedMaterial=deckVisual;
        }

        void TickBatteryVisuals(float dt)
        {
            foreach(var actor in actors)if(actor.Operational&&actor.turretHead)
            {
                var target=Powered(actor.team)?NearestEnemy(actor,actor.range):null;
                if(target)
                {
                    var direction=target.transform.position-actor.transform.position;direction.y=0;
                    if(direction.sqrMagnitude>.01f)actor.turretHead.rotation=Quaternion.RotateTowards(actor.turretHead.rotation,Quaternion.LookRotation(direction),100*dt);
                }
                float recoil=Mathf.Clamp01((actor.shotClock-actor.cooldown+.25f)/.25f);
                actor.barrelAssembly.localPosition=Vector3.back*(recoil*1.6f);
            }
        }
    }
}
