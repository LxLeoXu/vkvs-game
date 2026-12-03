using System.Collections.Generic;
using UnityEngine;

namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        sealed class CarrierFlight
        {
            public RTSActor carrier,target;
            public GameObject plane;
            public Renderer[] renderers;
            public bool returning;
            public int slot;
        }
        readonly List<CarrierFlight> carrierFlights=new List<CarrierFlight>();

        Mesh strikeAircraftMesh;
        Material aircraftSkin,aircraftGlass,aircraftExhaust;

        // Shared by airfield and carrier squadrons; the nose points along local +Z.
        void CreateStrikeAircraft(Transform parent,int team)
        {
            if(!strikeAircraftMesh)CreateStrikeAircraftMesh();
            var hull=new GameObject("Skyray twin-engine fighter");hull.transform.SetParent(parent,false);
            hull.AddComponent<MeshFilter>().sharedMesh=strikeAircraftMesh;
            hull.AddComponent<MeshRenderer>().sharedMaterial=aircraftSkin;
            Detail(parent,"Cockpit frame",PrimitiveType.Sphere,new Vector3(0,.65f,1.9f),new Vector3(1.25f,.85f,3.2f),steelVisual);
            Detail(parent,"Tinted canopy",PrimitiveType.Sphere,new Vector3(0,.84f,2),new Vector3(1.02f,.75f,2.7f),aircraftGlass);
            var accent=team==0?friendly:hostile;
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*.85f;
                Detail(parent,"Engine nacelle",PrimitiveType.Sphere,new Vector3(x,-.1f,-2.3f),new Vector3(1.05f,.95f,4.6f),steelVisual);
                var intake=Detail(parent,"Engine intake",PrimitiveType.Cylinder,new Vector3(x,-.15f,-.15f),new Vector3(.74f,.12f,.74f),steelVisual);
                intake.transform.localRotation=Quaternion.Euler(90,0,0);
                var nozzle=Detail(parent,"Exhaust nozzle",PrimitiveType.Cylinder,new Vector3(x,-.1f,-4.45f),new Vector3(.85f,.28f,.85f),steelVisual);
                nozzle.transform.localRotation=Quaternion.Euler(90,0,0);
                var glow=Detail(parent,"Engine glow",PrimitiveType.Cylinder,new Vector3(x,-.1f,-4.74f),new Vector3(.57f,.025f,.57f),aircraftExhaust);
                glow.transform.localRotation=Quaternion.Euler(90,0,0);
                Detail(parent,"Wing identification stripe",PrimitiveType.Cube,new Vector3(side*3.1f,.14f,-1.55f),new Vector3(.45f,.04f,1),accent);
                Detail(parent,"Wingtip light",PrimitiveType.Sphere,new Vector3(side*4.85f,.06f,-2.25f),Vector3.one*.18f,side<0?hostile:friendly);
            }
        }

        void CreateStrikeAircraftMesh()
        {
            aircraftSkin=Surface("Skyray silver blue armor",new Color(.49f,.59f,.65f),.55f,.5f);
            aircraftGlass=Surface("Skyray blue canopy",new Color(.035f,.19f,.29f),.65f,.92f);
            aircraftExhaust=Surface("Skyray engine glow",new Color(.3f,.65f,1),.1f,.5f);
            aircraftExhaust.EnableKeyword("_EMISSION");aircraftExhaust.SetColor("_EmissionColor",new Color(.35f,.85f,1.8f));
            var vertices=new List<Vector3>();var triangles=new List<int>();
            // Elliptical sections form a tapered nose, broad center and narrow tail.
            float[] z={-4.6f,-3.5f,-1,1.7f,3.6f,5.6f};
            float[] width={.3f,.8f,1.05f,.75f,.42f,.02f};
            float[] height={.24f,.52f,.65f,.56f,.32f,.02f};
            const int sides=12;
            for(int ring=0;ring<z.Length;ring++)for(int i=0;i<sides;i++)
            {
                float angle=i*Mathf.PI*2/sides;
                vertices.Add(new Vector3(Mathf.Cos(angle)*width[ring],Mathf.Sin(angle)*height[ring],z[ring]));
            }
            for(int ring=0;ring<z.Length-1;ring++)for(int i=0;i<sides;i++)
            {
                int a=ring*sides+i,b=ring*sides+(i+1)%sides,c=a+sides,d=b+sides;
                triangles.AddRange(new[]{a,b,c,b,d,c});
            }
            for(int i=1;i<sides-1;i++)
            {
                triangles.AddRange(new[]{0,i+1,i});
                int end=(z.Length-1)*sides;triangles.AddRange(new[]{end,end+i,end+i+1});
            }
            for(int side=-1;side<=1;side+=2)
            {
                AddAircraftPanel(vertices,triangles,new[]{new Vector3(side*.65f,0,2.1f),new Vector3(side*5,0,-1.8f),new Vector3(side*4.8f,0,-2.6f),new Vector3(side*.65f,0,-2)},Vector3.up*.12f);
                AddAircraftPanel(vertices,triangles,new[]{new Vector3(side*.6f,.2f,-2.7f),new Vector3(side*2.7f,.2f,-4.1f),new Vector3(side*2.5f,.2f,-4.7f),new Vector3(side*.6f,.2f,-4.4f)},Vector3.up*.09f);
                AddAircraftPanel(vertices,triangles,new[]{new Vector3(side*.8f,.3f,-2),new Vector3(side*1.35f,2.25f,-3.25f),new Vector3(side*1.4f,2.1f,-4.2f),new Vector3(side*.8f,.3f,-4.4f)},Vector3.right*.08f);
            }
            strikeAircraftMesh=new Mesh{name="Skyray swept wings and twin tail"};
            strikeAircraftMesh.SetVertices(vertices);strikeAircraftMesh.SetTriangles(triangles,0);
            strikeAircraftMesh.RecalculateNormals();strikeAircraftMesh.RecalculateBounds();visualMeshes.Add(strikeAircraftMesh);
        }

        // Closed convex panels, with winding corrected for mirrored left/right parts.
        static void AddAircraftPanel(List<Vector3> vertices,List<int> triangles,Vector3[] outline,Vector3 thickness)
        {
            if(Vector3.Dot(Vector3.Cross(outline[1]-outline[0],outline[2]-outline[0]),thickness)<0)System.Array.Reverse(outline);
            int start=vertices.Count,n=outline.Length;
            foreach(var p in outline)vertices.Add(p+thickness);
            foreach(var p in outline)vertices.Add(p-thickness);
            for(int i=1;i<n-1;i++)triangles.AddRange(new[]{start,start+i,start+i+1,start+n,start+n+i+1,start+n+i});
            for(int i=0;i<n;i++)
            {
                int a=start+i,b=start+(i+1)%n;
                triangles.AddRange(new[]{a,a+n,b,b,a+n,b+n});
            }
        }

        void LaunchCarrierStrike(RTSActor carrier,RTSActor target)
        {
            if(carrierFlights.Exists(f=>f.carrier==carrier))return;
            carrier.shotClock=carrier.cooldown;
            for(int i=0;i<3;i++)
            {
                var plane=new GameObject("Carrier strike aircraft");
                plane.transform.position=carrier.transform.position+Vector3.up*12+carrier.transform.right*((i-1)*6);
                plane.transform.rotation=carrier.transform.rotation;
                CreateStrikeAircraft(plane.transform,carrier.team);
                carrierFlights.Add(new CarrierFlight{carrier=carrier,target=target,plane=plane,renderers=plane.GetComponentsInChildren<Renderer>(),slot=i});
            }
        }

        void TickCarrierFlights(float dt)
        {
            for(int i=carrierFlights.Count-1;i>=0;i--)
            {
                var flight=carrierFlights[i];
                if(!flight.carrier||!flight.carrier.Alive)
                {Destroy(flight.plane);carrierFlights.RemoveAt(i);continue;}
                if(!flight.returning&&!CanSee(flight.carrier.team,flight.target))flight.returning=true;
                var destination=flight.returning?flight.carrier.transform.position+Vector3.up*12:flight.target.transform.position+Vector3.up*(18+flight.slot*3);
                var direction=destination-flight.plane.transform.position;
                if(direction.sqrMagnitude>.01f)flight.plane.transform.rotation=Quaternion.RotateTowards(flight.plane.transform.rotation,Quaternion.LookRotation(direction),240*dt);
                flight.plane.transform.position=Vector3.MoveTowards(flight.plane.transform.position,destination,150*dt);
                bool visible=flight.carrier.team==0||InVision(0,flight.plane.transform.position);
                foreach(var renderer in flight.renderers)renderer.enabled=visible;
                if(Vector3.Distance(flight.plane.transform.position,destination)>2)continue;
                if(flight.returning){Destroy(flight.plane);carrierFlights.RemoveAt(i);continue;}
                var target=flight.target;
                if(CanSee(flight.carrier.team,target))
                {
                    if(visible&&CanSee(0,target))
                    {
                        var tracer=NewLine("Aircraft strike",beam,.7f,2);
                        tracer.SetPositions(new[]{flight.plane.transform.position,target.transform.position+Vector3.up*5});Destroy(tracer.gameObject,.15f);
                    }
                    ApplyWeaponDamage(target,flight.carrier.damage/3,flight.plane.transform.position);
                }
                flight.returning=true;
            }
        }
    }
}
