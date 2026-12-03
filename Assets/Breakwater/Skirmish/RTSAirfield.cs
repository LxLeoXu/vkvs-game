using UnityEngine;

namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        static readonly Vector3 AirfieldPosition=new Vector3(0,0,180);
        const float AirfieldScale=.5f,AirfieldRange=240;
        const float CaptureRadius=245*AirfieldScale,CaptureSeconds=20;
        RTSActor airfield;
        float airfieldCapture;
        int capturingTeam=-1;
        bool airfieldContested;
        Renderer[] airfieldFlags;
        LineRenderer airfieldCaptureRing;

        void CreateAirfieldIsland(Vector3 position)
        {
            var root=new GameObject("Airfield island");root.transform.position=position;root.transform.localScale=Vector3.one*AirfieldScale;
            Detail(root.transform,"Sand shoreline",PrimitiveType.Cylinder,Vector3.zero,new Vector3(320,2,320),sandVisual);
            Detail(root.transform,"Rock foundation",PrimitiveType.Cylinder,Vector3.up*2,new Vector3(302,2,302),stoneVisual);
            Detail(root.transform,"Flat island ground",PrimitiveType.Cylinder,Vector3.up*4,new Vector3(288,1,288),grassVisual);
            for(int i=0;i<24;i++)
            {
                float angle=i*Mathf.PI/12;var p=new Vector3(Mathf.Sin(angle)*148,1,Mathf.Cos(angle)*148);
                var rock=Detail(root.transform,"Coastal rocks",PrimitiveType.Cube,p,new Vector3(12,7,17),stoneVisual);
                rock.transform.localRotation=Quaternion.Euler(12,i*15,18);
            }
        }

        void CreateAirfield()
        {
            var root=new GameObject("Capturable airfield");root.transform.position=AirfieldPosition;
            airfield=root.AddComponent<RTSActor>();airfield.game=this;airfield.kind=RTSKind.Airfield;airfield.team=-1;
            airfield.maxHp=airfield.hp=2500;airfield.radius=145*AirfieldScale;airfield.range=AirfieldRange;airfield.damage=150;airfield.cooldown=8;
            airfield.visual=new GameObject("Airfield visual").transform;airfield.visual.SetParent(root.transform,false);
            var visual=airfield.visual;visual.localScale=Vector3.one*AirfieldScale;
            Detail(visual,"Concrete apron",PrimitiveType.Cube,new Vector3(25,5.3f,0),new Vector3(150,.5f,220),deckVisual);
            Detail(visual,"Runway",PrimitiveType.Cube,new Vector3(-28,5.7f,0),new Vector3(34,.3f,238),steelVisual);
            for(int i=-5;i<=5;i++)Detail(visual,"Runway center marking",PrimitiveType.Cube,new Vector3(-28,5.9f,i*20),new Vector3(1.2f,.15f,9),sandVisual);
            for(int side=-1;side<=1;side+=2)for(int i=-5;i<=5;i++)
                Detail(visual,"Runway edge light",PrimitiveType.Sphere,new Vector3(-28+side*18,6,i*22),Vector3.one*1.3f,beam);
            for(int i=-1;i<=1;i++)
            {
                Detail(visual,"Aircraft hangar",PrimitiveType.Cube,new Vector3(65,13,i*62),new Vector3(42,15,44),deckVisual);
                Detail(visual,"Hangar roof",PrimitiveType.Cube,new Vector3(65,21,i*62),new Vector3(46,2,48),steelVisual);
                Detail(visual,"Hangar doors",PrimitiveType.Cube,new Vector3(43.7f,12,i*62),new Vector3(.5f,11,34),steelVisual);
            }
            Detail(visual,"Control tower",PrimitiveType.Cube,new Vector3(15,18,83),new Vector3(12,25,14),deckVisual);
            Detail(visual,"Observation room",PrimitiveType.Cube,new Vector3(15,32,83),new Vector3(21,6,21),steelVisual);
            Detail(visual,"Tower roof",PrimitiveType.Cube,new Vector3(15,36,83),new Vector3(24,2,24),deckVisual);
            airfieldFlags=new Renderer[3];
            for(int i=0;i<3;i++)airfieldFlags[i]=Detail(visual,"Ownership stripe",PrimitiveType.Cube,new Vector3(65,22.2f,(i-1)*62),new Vector3(37,.3f,4),deckVisual).GetComponent<Renderer>();
            var collider=root.AddComponent<BoxCollider>();collider.center=Vector3.up*(18*AirfieldScale);collider.size=new Vector3(180,36,260)*AirfieldScale;
            airfield.selection=NewLine("Airfield selection",friendly,1,65);airfield.rangeLine=NewLine("Airfield patrol range",friendly,.6f,65);
            airfield.selection.transform.SetParent(root.transform,true);airfield.rangeLine.transform.SetParent(root.transform,true);
            airfield.selection.enabled=airfield.rangeLine.enabled=false;
            actors.Add(airfield);
            airfieldCaptureRing=NewLine("Airfield capture zone",deckVisual,1.3f,65);
            for(int i=0;i<=64;i++){float angle=i*Mathf.PI/32;airfieldCaptureRing.SetPosition(i,AirfieldPosition+new Vector3(Mathf.Sin(angle)*CaptureRadius,1,Mathf.Cos(angle)*CaptureRadius));}

        }

        void TickAirfield(float dt)
        {
            if(!airfield)return;
            foreach(var guard in actors)if(guard.Alive&&guard.airfieldGuard)
            {
                var target=NearestEnemy(guard,guard.range);
                if(target&&Flat(guard.transform.position,AirfieldPosition)<340*AirfieldScale){guard.target=target;guard.order=RTSOrder.Attack;}
                else {guard.target=null;guard.goal=guard.rally;guard.order=Flat(guard.transform.position,guard.rally)>6?RTSOrder.Move:RTSOrder.Hold;}
            }
            bool friendlyPresent=false,enemyPresent=false;
            foreach(var ship in actors)if(ship.Alive&&!ship.Building&&ship.Armed&&Flat(ship.transform.position,AirfieldPosition)<=CaptureRadius)
            {if(ship.team==0)friendlyPresent=true;else enemyPresent=true;}
            airfieldContested=friendlyPresent&&enemyPresent;
            int claimant=friendlyPresent&&!enemyPresent?0:enemyPresent&&!friendlyPresent?1:-1;
            if(!airfieldContested&&claimant>=0&&claimant!=airfield.team)
            {
                if(capturingTeam!=claimant){capturingTeam=claimant;airfieldCapture=0;}
                airfieldCapture+=dt/CaptureSeconds;
                if(airfieldCapture>=1)CaptureAirfield(claimant);
            }
            else if(!airfieldContested)
            {
                airfieldCapture=Mathf.Max(0,airfieldCapture-dt/CaptureSeconds);
                if(airfieldCapture==0)capturingTeam=-1;
            }
            TickAirfieldPatrols(dt);
        }

        void CaptureAirfield(int team)
        {
            ClearAirfieldPatrols();
            // In-flight attacks must not switch allegiance halfway through a strike.
            for(int i=carrierFlights.Count-1;i>=0;i--)if(carrierFlights[i].carrier==airfield)
            {Destroy(carrierFlights[i].plane);carrierFlights.RemoveAt(i);}
            airfield.team=team;airfieldCapture=0;capturingTeam=-1;airfield.target=null;airfield.shotClock=2;
            var color=team<0?deckVisual:team==0?friendly:hostile;
            foreach(var flag in airfieldFlags)flag.sharedMaterial=color;
            airfieldCaptureRing.sharedMaterial=color;
            selected.Remove(airfield);
            notice=team<0?"Airfield unclaimed.":team==0?"Airfield captured.":"Enemy captured the airfield.";
        }

        const int AirfieldPlaneCost=250,AirfieldPlaneLimit=6;
        sealed class AirfieldPatrol
        {
            public GameObject plane;
            public RTSActor actor;
            public Collider hitbox;
            public Renderer[] renderers;
            public int team;
            public float angle,shotClock;
        }
        readonly System.Collections.Generic.List<AirfieldPatrol> airfieldPatrols=new System.Collections.Generic.List<AirfieldPatrol>();

        string AirfieldPlaneLocked(int team)
        {
            if(team<0||team>=teams.Length)return "Invalid team";
            if(ended)return "Match finished";
            if(!airfield||!airfield.Operational||airfield.team!=team)return "Capture the airfield to buy patrol planes";
            if(airfieldPatrols.Count>=AirfieldPlaneLimit)return "Patrol squadron full";
            return teams[team].credits<AirfieldPlaneCost?"Insufficient credits":"";
        }

        bool BuyAirfieldPlane(int team)
        {
            if(AirfieldPlaneLocked(team)!="")return false;
            var plane=new GameObject("Airfield patrol aircraft");
            // Parent to the objective so scene teardown also removes its aircraft.
            plane.transform.SetParent(airfield.transform,false);
            plane.transform.localPosition=new Vector3(-14,12,25);
            var actor=plane.AddComponent<RTSActor>();actor.game=this;actor.kind=RTSKind.PatrolPlane;actor.team=team;
            actor.hp=actor.maxHp=100;actor.radius=5;
            actor.visual=new GameObject("Patrol plane visual").transform;actor.visual.SetParent(plane.transform,false);
            CreateStrikeAircraft(actor.visual,team);
            var hitbox=plane.AddComponent<BoxCollider>();hitbox.size=new Vector3(12,5,13);
            var patrol=new AirfieldPatrol{plane=plane,actor=actor,hitbox=hitbox,team=team,angle=airfieldPatrols.Count*Mathf.PI*2/AirfieldPlaneLimit,renderers=plane.GetComponentsInChildren<Renderer>()};
            airfieldPatrols.Add(patrol);teams[team].credits-=AirfieldPlaneCost;
            SetPatrolVisibility(patrol);
            if(team==0)notice="Patrol plane purchased. Automatically defending the airfield zone.";
            return true;
        }

        void BuyEnemyAirfieldPatrol()
        {
            // Keep a reserve for the AI's base and fleet; purchases use the player's rules.
            if(teams[1].credits>=AirfieldPlaneCost+300)BuyAirfieldPlane(1);
        }

        void ClearAirfieldPatrols()
        {
            foreach(var patrol in airfieldPatrols)if(patrol.plane){patrol.actor.hp=0;patrol.plane.SetActive(false);Destroy(patrol.plane);}
            airfieldPatrols.Clear();
        }

        void RemoveDestroyedPatrol(RTSActor actor)
        {
            int index=airfieldPatrols.FindIndex(p=>p.actor==actor);
            if(index<0)return;
            airfieldPatrols.RemoveAt(index);
            foreach(var unit in actors)if(unit.target==actor)unit.target=null;
            Destroy(actor.gameObject);
        }

        void DrawPatrolHealth()
        {
            foreach(var patrol in airfieldPatrols)if(CanSee(0,patrol.actor))
            {
                var p=view.WorldToScreenPoint(patrol.plane.transform.position+Vector3.up*7);
                if(p.z<=0||!view.pixelRect.Contains(p))continue;
                var rect=new Rect(p.x-22,Screen.height-p.y,44,5);
                GUI.color=Color.black;GUI.DrawTexture(rect,Texture2D.whiteTexture);
                rect.width*=patrol.actor.hp/patrol.actor.maxHp;
                GUI.color=patrol.team==0?new Color(.25f,.8f,.67f):new Color(.85f,.36f,.3f);
                GUI.DrawTexture(rect,Texture2D.whiteTexture);
            }
            GUI.color=Color.white;
        }

        void SetPatrolVisibility(AirfieldPatrol patrol)
        {
            bool visible=patrol.team==0||InVision(0,patrol.plane.transform.position);
            foreach(var renderer in patrol.renderers)renderer.enabled=visible;
            patrol.hitbox.enabled=visible&&patrol.actor.Alive;
        }

        void TickAirfieldPatrols(float dt)
        {
            if(!airfield.Operational||airfield.team<0){ClearAirfieldPatrols();return;}
            for(int i=0;i<airfieldPatrols.Count;i++)
            {
                var patrol=airfieldPatrols[i];
                patrol.shotClock=Mathf.Max(0,patrol.shotClock-dt);
                float radius=AirfieldRange*.75f,altitude=24+i*3;
                patrol.angle=Mathf.Repeat(patrol.angle+85/radius*dt,Mathf.PI*2);
                var destination=AirfieldPosition+new Vector3(Mathf.Sin(patrol.angle)*radius,altitude,Mathf.Cos(patrol.angle)*radius);
                // Acquire only inside the airfield's zone, never chase a target beyond it.
                var target=NearestEnemy(airfield,AirfieldRange);
                if(target)
                {
                    // Circle the contact rather than hovering above it between shots.
                    var offset=target.transform.position-AirfieldPosition+new Vector3(Mathf.Sin(patrol.angle)*30,0,Mathf.Cos(patrol.angle)*30);
                    offset.y=0;offset=Vector3.ClampMagnitude(offset,AirfieldRange-5);
                    destination=AirfieldPosition+offset+Vector3.up*altitude;
                }
                var direction=destination-patrol.plane.transform.position;
                if(direction.sqrMagnitude>.01f)patrol.plane.transform.rotation=Quaternion.RotateTowards(patrol.plane.transform.rotation,Quaternion.LookRotation(direction),180*dt);
                patrol.plane.transform.position=Vector3.MoveTowards(patrol.plane.transform.position,destination,85*dt);
                SetPatrolVisibility(patrol);
                if(!target||patrol.shotClock>0||Flat(patrol.plane.transform.position,target.transform.position)>45)continue;
                patrol.shotClock=3;
                if((patrol.team==0||InVision(0,patrol.plane.transform.position))&&CanSee(0,target))
                {
                    var tracer=NewLine("Patrol aircraft strike",beam,.5f,2);
                    tracer.SetPositions(new[]{patrol.plane.transform.position,target.transform.position+Vector3.up*5});Destroy(tracer.gameObject,.12f);
                }
                ApplyWeaponDamage(target,18,patrol.plane.transform.position);
            }
        }

        void DrawAirfieldProduction()
        {
            GUILayout.Label("AIRFIELD PATROL",label);
            GUILayout.Label("Auto-patrol / range "+AirfieldRange+" / "+(airfield.team==0?airfieldPatrols.Count:0)+" of "+AirfieldPlaneLimit+" planes",small);
            string reason=AirfieldPlaneLocked(0);
            if(Button("Buy patrol plane / $"+AirfieldPlaneCost,reason==""))BuyAirfieldPlane(0);
            if(reason!="")GUILayout.Label(reason,small);
            GUILayout.Space(10);
        }

        void DrawAirfieldStatus()
        {
            if(!airfield)return;
            string status="AIRFIELD: "+(airfield.team<0?"UNCLAIMED":airfield.team==0?"FRIENDLY":"ENEMY");
            if(airfieldContested)status+=" / CONTESTED";
            else if(airfieldCapture>0)status+=" / CAPTURE "+Mathf.FloorToInt(airfieldCapture*100)+"%";
            FitLabel(new Rect(18,65,620,26),status,label);
            FitLabel(new Rect(18,93,620,22),"Capture: combat ships inside the ring / 20 seconds uncontested",small);
        }
    }
}
