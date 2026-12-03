using UnityEngine;

namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        static readonly Vector3 AirfieldPosition=new Vector3(0,0,180)*MapSpacing;
        const float CaptureRadius=245,CaptureSeconds=20;
        RTSActor airfield;
        float airfieldCapture;
        int capturingTeam=-1;
        bool airfieldContested;
        Renderer[] airfieldFlags;
        LineRenderer airfieldCaptureRing;

        void CreateAirfieldIsland(Vector3 position)
        {
            var root=new GameObject("Airfield island");root.transform.position=position;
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
            airfield.maxHp=airfield.hp=2500;airfield.radius=145;airfield.range=480;airfield.damage=150;airfield.cooldown=8;
            airfield.visual=new GameObject("Airfield visual").transform;airfield.visual.SetParent(root.transform,false);
            var visual=airfield.visual;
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
            var collider=root.AddComponent<BoxCollider>();collider.center=Vector3.up*18;collider.size=new Vector3(180,36,260);
            airfield.selection=NewLine("Airfield selection",friendly,1,65);airfield.rangeLine=NewLine("Airfield strike range",friendly,.6f,65);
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
                if(target&&Flat(guard.transform.position,AirfieldPosition)<340){guard.target=target;guard.order=RTSOrder.Attack;}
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
        }

        void CaptureAirfield(int team)
        {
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
