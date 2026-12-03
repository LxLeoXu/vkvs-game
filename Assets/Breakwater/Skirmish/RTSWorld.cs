using System.Collections.Generic;
using UnityEngine;
namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        sealed class OreField{public Vector3 position;public int remaining=6000;public GameObject root;}
        sealed class RockIsland{public Vector3 center;public float radius;}
        readonly List<OreField> ore=new List<OreField>();
        readonly List<RockIsland> rocks=new List<RockIsland>();
        Material Mat(string name,Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.name=name;m.color=color;return m;}
        LineRenderer NewLine(string name,Material material,float width,int count)
        {
            var line=new GameObject(name).AddComponent<LineRenderer>();line.sharedMaterial=material;line.positionCount=count;line.startWidth=line.endWidth=width;return line;
        }
        GameObject Shape(string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.position=position;go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=material;Destroy(go.GetComponent<Collider>());return go;
        }
        void CreateWorld()
        {
            CreateVisualMaterials();
            friendly=Mat("Alliance",new Color(.25f,.67f,.72f));hostile=Mat("Rival",new Color(.65f,.34f,.3f));beam=Mat("Pulse",new Color(1,.82f,.35f));land=Mat("Rock",new Color(.25f,.34f,.28f));
            water=oceanShader?new Material(oceanShader):Mat("Sea",new Color(.025f,.12f,.17f));
            if(water.HasProperty("_BaseColor"))water.SetColor("_BaseColor",new Color(.025f,.14f,.20f));
            if(water.HasProperty("_Shallow"))water.SetColor("_Shallow",new Color(.10f,.37f,.40f));
            Shape("Ocean",PrimitiveType.Plane,new Vector3(0,-1,0),Vector3.one*650,water);
            var light=new GameObject("Sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.25f;light.color=new Color(1,.93f,.81f);light.shadows=LightShadows.Soft;light.shadowStrength=.7f;light.transform.rotation=Quaternion.Euler(48,-35,0);RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.48f,.64f,.75f);RenderSettings.ambientEquatorColor=new Color(.3f,.39f,.43f);RenderSettings.ambientGroundColor=new Color(.17f,.22f,.24f);
            foreach(var p in new[]{new Vector3(-800,0,-580)*MapSpacing,new Vector3(800,0,580)*MapSpacing,AirfieldPosition,new Vector3(0,0,-550)*MapSpacing,new Vector3(-370,0,480)*MapSpacing,new Vector3(370,0,-480)*MapSpacing})
            {
                bool airfieldIsland=p==AirfieldPosition;
                rocks.Add(new RockIsland{center=p,radius=airfieldIsland?160:65});
                if(airfieldIsland)CreateAirfieldIsland(p);else CreateIslandVisual(p,65,rocks.Count);
            }
            foreach(var p in new[]{new Vector3(-430,0,-430),new Vector3(430,0,430),new Vector3(-300,0,0),new Vector3(180,0,-100),new Vector3(-650,0,250),new Vector3(650,0,-250)})
            {
                var field=new OreField{position=p*MapSpacing};field.root=new GameObject("Floating ore field");ore.Add(field);
                CreateResourceVisual(field,ore.Count);
            }
            view=new GameObject("RTS camera").AddComponent<Camera>();view.orthographic=true;view.orthographicSize=zoom;view.nearClipPlane=.3f;view.farClipPlane=6000;
            view.rect=new Rect(0,.19f,.78f,.75f);view.transform.rotation=Quaternion.Euler(55,20,0);view.gameObject.AddComponent<AudioListener>();
            orderMarker=NewLine("Command marker",friendly,1,65);orderMarker.enabled=false;
            placementGhost=Shape("Building placement",PrimitiveType.Cube,Vector3.zero,new Vector3(60,2,60),friendly);placementGhost.SetActive(false);
        }
        public RTSActor Spawn(RTSKind kind,int team,Vector3 position)
        {
            var root=new GameObject(Names[(int)kind]);root.transform.position=position;
            var a=root.AddComponent<RTSActor>();a.game=this;a.team=team;a.kind=kind;a.goal=position;a.rally=ClearPoint(position+Vector3.right*(team==0?130:-130),18);
            float[] hull={1800,600,850,1100,650,750,650,260,210,280,340,440,650,850};
            a.maxHp=a.hp=hull[(int)kind];a.radius=a.Building?30:kind==RTSKind.Carrier?16:kind==RTSKind.Battleship?12:kind==RTSKind.Harvester?10:8;
            if(!a.Building){a.speed=kind==RTSKind.Carrier?16:kind==RTSKind.Harvester?28:kind==RTSKind.Corvette?42:kind==RTSKind.Frigate?34:kind==RTSKind.Destroyer?30:kind==RTSKind.Cruiser?24:18;}
            switch(kind)
            {
                case RTSKind.Corvette:a.range=44;a.cooldown=.65f;a.damage=10;break;
                case RTSKind.Frigate:a.range=78;a.cooldown=.55f;a.damage=8;break;
                case RTSKind.Destroyer:a.range=72;a.cooldown=1.2f;a.damage=16;break;
                case RTSKind.Cruiser:a.range=110;a.cooldown=3.5f;a.damage=52;break;
                case RTSKind.Battleship:a.range=300;a.cooldown=5;a.damage=95;break;
                case RTSKind.Carrier:a.range=320;a.cooldown=6;a.damage=150;break;
                case RTSKind.Turret:a.range=200;a.cooldown=2;a.damage=32;break;
            }
            string[] keys={"BW_Base_Headquarters","BW_Base_Power_Plant","BW_Base_Storage_Depot","BW_Base_Shipyard","BW_Base_Radar_Station","BW_Base_Communications_Center","BW_Base_Radar_Station","BW_Ship_Ironbay_Supply","BW_Ship_Tideglass_Corvette","BW_Ship_Seaglass_Patrol","BW_Ship_Deepcurrent_Destroyer","BW_Ship_Eclipse_Cruiser","BW_Ship_Obsidian_Battleship","BW_Ship_Horizon_Carrier"};
            var holder=new GameObject("Visual");holder.transform.SetParent(root.transform,false);a.visual=holder.transform;
            float length=a.Building?48:kind==RTSKind.Carrier?44:kind==RTSKind.Battleship?34:kind==RTSKind.Cruiser?28:22;
            if(kind==RTSKind.Turret)CreateBatteryModel(a);
            else if(models.TryGetValue(keys[(int)kind],out var prefab))
            {
                var model=Instantiate(prefab,holder.transform,false);var renderers=model.GetComponentsInChildren<Renderer>();
                if(renderers.Length>0)
                {
                    var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    float scale=length/Mathf.Max(.1f,Mathf.Max(bounds.size.x,bounds.size.z));model.transform.localScale*=scale;
                    model.transform.localPosition=new Vector3(position.x-bounds.center.x,position.y-bounds.min.y,position.z-bounds.center.z)*scale;
                    if(team==1)foreach(var r in renderers)
                    {
                        var materials=r.sharedMaterials;
                        for(int i=0;i<materials.Length;i++)if(materials[i]&&materials[i].HasProperty("_BaseColor"))
                        {var block=new MaterialPropertyBlock();r.GetPropertyBlock(block,i);block.SetColor("_BaseColor",Color.Lerp(materials[i].GetColor("_BaseColor"),new Color(.7f,.25f,.2f),.15f));r.SetPropertyBlock(block,i);}
                    }
                }
                foreach(var collider in model.GetComponentsInChildren<Collider>())collider.enabled=false;
            }
            else {var box=Shape("Hull",PrimitiveType.Cube,position+Vector3.up*4,new Vector3(length*.5f,8,length),team==0?friendly:hostile);box.transform.SetParent(holder.transform,true);}
            DressActor(a,length);
            var hitbox=root.AddComponent<BoxCollider>();hitbox.center=Vector3.up*8;hitbox.size=new Vector3(a.radius*2,24,a.radius*2);
            a.selection=NewLine("Selection",friendly,.9f,65);a.rangeLine=NewLine("Weapon range",friendly,.5f,65);a.selection.enabled=a.rangeLine.enabled=false;
            a.selection.transform.SetParent(root.transform,true);a.rangeLine.transform.SetParent(root.transform,true);
            a.order=kind==RTSKind.Harvester?RTSOrder.Harvest:RTSOrder.Hold;actors.Add(a);return a;
        }
        Vector3 ClearPoint(Vector3 p,float radius)
        {
            p.x=Mathf.Clamp(p.x,-Limit+30,Limit-30);p.z=Mathf.Clamp(p.z,-Limit+30,Limit-30);p.y=0;
            foreach(var rock in rocks){var away=p-rock.center;float r=rock.radius+radius+10;if(away.sqrMagnitude<r*r)p=rock.center+(away.sqrMagnitude<.01f?Vector3.right:away.normalized)*r;}
            return p;
        }
        void MoveActor(RTSActor a,Vector3 goal,float dt)
        {
            if(dt<=0)return;
            goal=ClearPoint(goal,a.radius);var position=a.transform.position;
            // A move into a structure ends at its edge, rather than chasing an unreachable center.
            foreach(var building in actors)if(building.Alive&&building.Building)
            {
                var away=goal-building.transform.position;float clearance=building.radius+a.radius+6;
                if(away.sqrMagnitude<clearance*clearance)
                {
                    if(away.sqrMagnitude<.01f)away=position-building.transform.position;
                    goal=building.transform.position+(away.sqrMagnitude<.01f?Vector3.back:away.normalized)*clearance;
                }
            }
            if(Flat(position,goal)<4){if(a.order==RTSOrder.Move||a.order==RTSOrder.Assault)a.order=RTSOrder.Hold;return;}
            var direction=(goal-position).normalized;Vector3 waypoint=goal;float closest=float.MaxValue;
            foreach(var rock in rocks)
            {
                var delta=rock.center-position;float along=Vector3.Dot(delta,direction),r=rock.radius+a.radius+24;
                if(along<=0||along>=Flat(position,goal)||along>=closest||(delta-direction*along).sqrMagnitude>=r*r)continue;
                var away=(position-rock.center).normalized;var side=Vector3.Cross(Vector3.up,away);if(Vector3.Dot(side,goal-position)<0)side=-side;
                waypoint=rock.center+away*r+side*r;closest=along;
            }
            foreach(var building in actors)if(building.Alive&&building.Building)
            {
                var delta=building.transform.position-position;float along=Vector3.Dot(delta,direction),r=building.radius+a.radius+18;
                if(along<=0||along>=Flat(position,goal)-1||along>=closest||(delta-direction*along).sqrMagnitude>=r*r)continue;
                var away=(position-building.transform.position).normalized;var side=Vector3.Cross(Vector3.up,away);if(Vector3.Dot(side,goal-position)<0)side=-side;
                waypoint=building.transform.position+away*r+side*r;closest=along;
            }
            direction=(waypoint-position).normalized;
            Vector3 separation=Vector3.zero;
            foreach(var other in actors)if(other!=a&&other.Alive&&!other.Building)
            {
                var away=position-other.transform.position;float d=away.magnitude,min=a.radius+other.radius+6;
                if(d<min+6&&d>.01f)separation+=away.normalized*Mathf.Clamp01((min+6-d)/6);
            }
            // Avoidance must not reverse the desired heading or create a fleet-wide orbit.
            direction=(direction+Vector3.ClampMagnitude(separation,.65f)).normalized;
            if(direction.sqrMagnitude<.001f)return;
            a.transform.rotation=Quaternion.RotateTowards(a.transform.rotation,Quaternion.LookRotation(direction),80*dt);
            float distance=Flat(position,goal);
            float heading=Vector3.Dot(a.transform.forward,direction);
            // Turn in place for large errors; brake inside the turning radius on approach.
            float alignment=Mathf.Clamp01((heading-.5f)/.5f);
            float speed=Mathf.Min(a.speed,distance*1.5f)*alignment;
            var next=position+a.transform.forward*Mathf.Min(speed*dt,distance);
            foreach(var other in actors)if(other!=a&&other.Alive&&other.Building)
            {var away=next-other.transform.position;float r=a.radius+other.radius;if(away.sqrMagnitude<r*r)next=other.transform.position+(away.sqrMagnitude<.01f?Vector3.back:away.normalized)*r;}
            a.transform.position=ClearPoint(next,a.radius);
        }
        void TickHarvester(RTSActor a,float dt)
        {
            if(a.order==RTSOrder.Move||a.order==RTSOrder.Assault){MoveActor(a,a.goal,dt);return;}
            if(a.order!=RTSOrder.Harvest&&a.order!=RTSOrder.Return)return;
            if(a.cargo>=120||a.order==RTSOrder.Return)
            {
                RTSActor refinery=null;float best=float.MaxValue;
                foreach(var b in actors)if(b.Operational&&b.team==a.team&&b.kind==RTSKind.Refinery){float d=Flat(a.transform.position,b.transform.position);if(d<best){best=d;refinery=b;}}
                if(!refinery)return;
                if(best<70){teams[a.team].credits+=a.cargo;a.cargo=0;a.order=RTSOrder.Harvest;}
                else{a.order=RTSOrder.Return;MoveActor(a,refinery.transform.position,dt);}return;
            }
            OreField field=null;float distance=float.MaxValue;
            foreach(var f in ore)if(f.remaining>0){float d=Flat(a.transform.position,f.position);if(d<distance){distance=d;field=f;}}
            if(field==null){if(a.cargo>0)a.order=RTSOrder.Return;return;}
            if(distance>24){MoveActor(a,field.position,dt);return;}
            a.workClock+=dt;
            if(a.workClock>=.5f){a.workClock=0;int amount=Mathf.Min(12,Mathf.Min(120-a.cargo,field.remaining));a.cargo+=amount;field.remaining-=amount;UpdateResourceVisual(field);if(field.remaining<=0)field.root.SetActive(false);}
        }
        bool ValidPlacement(int team,Vector3 p)
        {
            if(Mathf.Abs(p.x)>Limit-70||Mathf.Abs(p.z)>Limit-70)return false;
            if(rocks.Exists(r=>Flat(r.center,p)<r.radius+42)||ore.Exists(f=>Flat(f.position,p)<80))return false;
            if(actors.Exists(a=>a.Alive&&Flat(a.transform.position,p)<a.radius+40))return false;
            return actors.Exists(a=>a.Operational&&a.kind!=RTSKind.Airfield&&a.team==team&&a.Building&&Flat(a.transform.position,p)<230);
        }
        bool FindPlacement(int team,RTSKind kind,out Vector3 point)
        {
            var bases=actors.FindAll(a=>a.Operational&&a.kind!=RTSKind.Airfield&&a.team==team&&a.Building);
            foreach(var b in bases)for(int ring=0;ring<2;ring++)for(int i=0;i<24;i++)
            {
                float angle=i*Mathf.PI/12;var p=b.transform.position+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(110+ring*80);
                if(ValidPlacement(team,p)){point=p;return true;}
            }
            point=Vector3.zero;return false;
        }
        bool PlaceBuilding(int team,Vector3 point)
        {
            return placing&&StartConstruction(team,placementKind,point);
        }
        bool FindLaunch(RTSActor building,out Vector3 point)
        {
            for(int i=0;i<24;i++){float angle=i*Mathf.PI/12;var p=building.transform.position+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*85;
                if(Flat(ClearPoint(p,14),p)<1&&!actors.Exists(a=>a.Alive&&Flat(a.transform.position,p)<a.radius+16)){point=p;return true;}}
            point=Vector3.zero;return false;
        }
    }
}
