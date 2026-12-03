using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Breakwater.Skirmish
{
    public enum RTSKind { Headquarters,Power,Refinery,Shipyard,Radar,Tech,Turret,Harvester,Corvette,Frigate,Destroyer,Cruiser,Battleship,Carrier,Airfield,PatrolPlane }
    public enum RTSOrder { Hold,Move,Attack,Assault,Harvest,Return }
    [Serializable] public sealed class RTSQueueItem
    {
        public RTSKind kind;
        public float left,total;
        public int paid;
    }
    public sealed class RTSTeam
    {
        public int credits=1200;
        public readonly List<RTSQueueItem> ships=new List<RTSQueueItem>();
        public Vector3 home;
        public string status="Establishing base";
    }
    public sealed partial class NavalRTS:MonoBehaviour
    {
        public GameObject[] assets;
        public Shader oceanShader;
        public const float Limit=900;
        public readonly List<RTSActor> actors=new List<RTSActor>();
        public readonly List<RTSActor> selected=new List<RTSActor>();
        public readonly RTSTeam[] teams={new RTSTeam(),new RTSTeam()};
        readonly Dictionary<string,GameObject> models=new Dictionary<string,GameObject>();
        readonly Dictionary<int,List<RTSActor>> groups=new Dictionary<int,List<RTSActor>>();
        Camera view;
        Vector3 focus;
        float zoom=240,elapsed,brainClock=5;
        bool ended,won,dragging,panDragging,attackMove,rallyMode;
        Vector2 dragStart,lastPointer;
        string notice="";
        Material friendly,hostile,water,land,beam;
        GameObject placementGhost;
        LineRenderer orderMarker;
        RTSActor markedTarget;
        Vector3 markedPoint;
        readonly List<RTSActor> markedUnits=new List<RTSActor>();
        bool placing;
        RTSKind placementKind;
        int buildTab;
        Vector2 sidebarScroll;
        public static readonly string[] Names={"Construction yard","Power plant","Refinery","Shipyard","Radar station","Tech center","Coastal battery","Harvester","Corvette","Frigate","Destroyer","Cruiser","Battleship","Aircraft carrier","Airfield","Patrol plane"};
        public static readonly int[] Costs={0,150,300,350,250,450,220,250,150,220,280,420,650,900,0};
        public static readonly float[] Times={0,10,18,20,15,25,15,15,9,12,16,24,32,45,0};
        public static readonly string[] Roles={"Builds and places base structures","Generates 100 power","Receives cargo; includes a harvester","Produces ships and sets rally points","Reveals 900 range while powered","Unlocks cruisers, battleships and carriers","Powered defensive gun","Collects ore and delivers credits","Fast close-range raider","Rapid-fire escort","Versatile combat ship","Heavy escort","Long-range heavy hitter","Launches aircraft strikes","Capture to buy aircraft that patrol the airfield zone"};
        Vector2 Pointer=>Mouse.current==null?Vector2.zero:Mouse.current.position.ReadValue();
        bool Down(Key key)=>Keyboard.current!=null&&Keyboard.current[key].wasPressedThisFrame;
        bool Held(Key key)=>Keyboard.current!=null&&Keyboard.current[key].isPressed;
        bool Shift=>Held(Key.LeftShift)||Held(Key.RightShift);
        bool OnBattlefield(Vector2 p)=>view.pixelRect.Contains(p);
        bool Has(int team,RTSKind kind)=>actors.Exists(a=>a.Operational&&a.team==team&&a.kind==kind);
        int Count(int team,RTSKind kind)=>actors.FindAll(a=>a.Operational&&a.team==team&&a.kind==kind).Count;
        int ShipCount(int team)=>actors.FindAll(a=>a.Alive&&a.team==team&&!a.Building).Count;
        public int Power(int team)=>Count(team,RTSKind.Power)*100+Count(team,RTSKind.Headquarters)*20;
        public int Demand(int team)=>Count(team,RTSKind.Refinery)*25+Count(team,RTSKind.Shipyard)*40+Count(team,RTSKind.Radar)*20+Count(team,RTSKind.Tech)*40+Count(team,RTSKind.Turret)*20;
        bool Powered(int team)=>Power(team)>=Demand(team);
        public string Locked(int team,RTSKind kind)
        {
            if((int)kind<1||kind==RTSKind.Airfield||(int)kind>=Costs.Length)return "Invalid production type";
            if(ended)return "Match finished";
            if(kind<=RTSKind.Turret&&!Has(team,RTSKind.Headquarters))return "Construction yard required";
            if(kind>RTSKind.Turret&&!Has(team,RTSKind.Shipyard))return "Shipyard required";
            if((kind==RTSKind.Cruiser||kind==RTSKind.Battleship||kind==RTSKind.Carrier)&&!Has(team,RTSKind.Tech))return "Tech center required";
            if(kind>RTSKind.Turret&&ShipCount(team)+teams[team].ships.Count>=40)return "Fleet limit: 40";
            if(kind<=RTSKind.Turret&&actors.FindAll(a=>a.Alive&&a.team==team&&a.Constructing).Count>=5)return "Construction limit: 5";
            if(kind>RTSKind.Turret&&teams[team].ships.Count>=5)return "Queue full";
            return teams[team].credits<Costs[(int)kind]?"Insufficient credits":"";
        }
        public bool Queue(int team,RTSKind kind)
        {
            if(kind==RTSKind.Headquarters||Locked(team,kind)!="")return false;
            if(kind<=RTSKind.Turret)
            {
                if(team==0){placementKind=kind;placing=true;attackMove=rallyMode=false;return true;}
                return FindPlacement(team,kind,out var site)&&StartConstruction(team,kind,site);
            }
            teams[team].credits-=Costs[(int)kind];
            teams[team].ships.Add(new RTSQueueItem{kind=kind,left=Times[(int)kind],total=Times[(int)kind],paid=Costs[(int)kind]});
            if(team==0)notice=Names[(int)kind]+" queued.";return true;
        }
        void Cancel(int team,List<RTSQueueItem> queue,int index)
        {
            if(index<0||index>=queue.Count)return;
            teams[team].credits+=queue[index].paid;queue.RemoveAt(index);placing=false;
        }
        void Start()
        {
            LoadMenuSettings();
            foreach(var asset in assets)if(asset)models[asset.name]=asset;
            CreateWorld();
            teams[0].home=new Vector3(-580,0,-230);teams[1].home=new Vector3(580,0,230);
            for(int t=0;t<2;t++)
            {
                var h=teams[t].home;float sign=t==0?1:-1;
                Spawn(RTSKind.Headquarters,t,h);Spawn(RTSKind.Power,t,h+new Vector3(0,0,85));
                Spawn(RTSKind.Refinery,t,h+new Vector3(90*sign,0,0));
                Spawn(RTSKind.Harvester,t,h+new Vector3(120*sign,0,-60));
                Spawn(RTSKind.Corvette,t,h+new Vector3(60*sign,0,-100));
            }
            CreateAirfield();
            focus=teams[0].home;view.transform.position=focus-view.transform.forward*2500;
            Select(actors.Find(a=>a.team==0&&a.kind==RTSKind.Headquarters));
            CreateFog();
            Application.targetFrameRate=60;
            if(launchMatch){launchMatch=false;menu=MenuPage.None;matchStarted=true;}
            else menu=MenuPage.Main;
        }
        void Update()
        {
            if(Down(Key.Escape))
            {
                if(menu!=MenuPage.None){MenuBack();return;}
                if(placing||attackMove||rallyMode||dragging){placing=attackMove=rallyMode=dragging=false;return;}
                OpenMenu(MenuPage.Pause);return;
            }
            if(menu!=MenuPage.None)return;
            HandleCamera();HandleCommands();
            if(!ended)
            {
                elapsed+=Time.deltaTime;
                foreach(var a in actors.ToArray())if(a.Alive)TickActor(a,Time.deltaTime);
                TickAirfield(Time.deltaTime);
                TickCarrierFlights(Time.deltaTime);
                TickQueues(0,Time.deltaTime);TickQueues(1,Time.deltaTime);
                brainClock-=Time.deltaTime;if(brainClock<=0){brainClock=difficulty==0?2:difficulty==2?.6f:1;EnemyCommander();}
                if(!actors.Exists(a=>a.Alive&&a.team==0&&(a.kind==RTSKind.Headquarters||a.kind==RTSKind.Shipyard))){ended=true;won=false;}
                else if(!actors.Exists(a=>a.Alive&&a.team==1&&(a.kind==RTSKind.Headquarters||a.kind==RTSKind.Shipyard))){ended=true;won=true;}
            }
            UpdateVision(Time.deltaTime);
            TickVisuals(Time.deltaTime);
            TickCombatEffects(Time.deltaTime);
            selected.RemoveAll(a=>!a||!a.Alive);UpdateIndicators();
        }
        void TickQueues(int team,float dt)
        {
            var faction=teams[team];float speed=Powered(team)?1:.5f;
            if(faction.ships.Count>0&&Has(team,RTSKind.Shipyard))
            {
                var job=faction.ships[0];job.left=Mathf.Max(0,job.left-dt*speed);
                if(job.left==0&&ShipCount(team)<40)
                {
                    var yard=actors.Find(a=>a.Operational&&a.team==team&&a.kind==RTSKind.Shipyard);
                    if(FindLaunch(yard,out var point))
                    {
                        var ship=Spawn(job.kind,team,point);
                        if(job.kind!=RTSKind.Harvester){ship.order=RTSOrder.Move;ship.goal=yard.rally;}
                        faction.ships.RemoveAt(0);if(team==0)notice=Names[(int)job.kind]+" ready.";
                    }
                }
            }
        }
        void TickActor(RTSActor a,float dt)
        {
            if(a.team<0)return;
            if(a.Constructing){TickConstruction(a,dt);return;}
            a.shotClock-=dt;
            if(a.repair&&a.hp<a.maxHp&&teams[a.team].credits>0)
            {
                a.workClock+=dt;
                if(a.workClock>=1){a.workClock=0;teams[a.team].credits--;a.hp=Mathf.Min(a.maxHp,a.hp+10);}
            }
            if(!a.Building&&a.hp<a.maxHp&&actors.Exists(y=>y.Operational&&y.team==a.team&&y.kind==RTSKind.Shipyard&&Flat(a.transform.position,y.transform.position)<100))
            {
                a.serviceClock+=dt;
                if(a.serviceClock>=1&&teams[a.team].credits>=2){a.serviceClock=0;teams[a.team].credits-=2;a.hp=Mathf.Min(a.maxHp,a.hp+18);}
            }
            else a.serviceClock=0;
            if(a.kind==RTSKind.Harvester){TickHarvester(a,dt);return;}
            if(a.target&&(!a.target.Alive||a.target.team==a.team))a.target=null;
            if(a.target&&!CanSee(a.team,a.target)){a.target=null;if(a.order==RTSOrder.Attack)a.order=RTSOrder.Assault;}
            var threat=a.Armed?NearestEnemy(a,a.range):null;
            if(a.Building)
            {
                if((a.kind==RTSKind.Turret&&Powered(a.team))&&threat)Shoot(a,threat);
                return;
            }
            Vector3 goal=a.goal;bool move=a.order==RTSOrder.Move||a.order==RTSOrder.Assault||a.order==RTSOrder.Return;
            if(a.order==RTSOrder.Attack)
            {
                if(a.target){goal=a.target.transform.position;a.goal=goal;move=Flat(a.transform.position,goal)>a.range*.85f;Shoot(a,a.target);}
                else {a.order=RTSOrder.Hold;move=false;}
            }
            else if(threat){Shoot(a,threat);if(a.order==RTSOrder.Assault)move=false;}
            if(move)MoveActor(a,goal,dt);
        }
        RTSActor NearestEnemy(RTSActor a,float radius)
        {
            RTSActor best=null;float score=float.MaxValue;
            foreach(var other in actors)if(other.Alive&&other.kind!=RTSKind.Airfield&&other.team!=a.team&&CanSee(a.team,other))
            {
                float d=Flat(a.transform.position,other.transform.position);
                float value=d+(other.Building?15:0);
                if(d<=radius&&value<score){score=value;best=other;}
            }
            foreach(var patrol in airfieldPatrols)
            {
                var other=patrol.actor;
                if(!CanSee(a.team,other)||other.team==a.team)continue;
                float d=Flat(a.transform.position,other.transform.position);
                if(d<=radius&&d<score){score=d;best=other;}
            }
            return best;
        }
        void Shoot(RTSActor a,RTSActor target)
        {
            if(!target||!target.Alive||target.team==a.team||a.kind==RTSKind.Airfield||a.team<0||target.kind==RTSKind.Airfield||a.shotClock>0||!CanSee(a.team,target)||Flat(a.transform.position,target.transform.position)>a.range)return;
            if(a.kind==RTSKind.Carrier){LaunchCarrierStrike(a,target);return;}
            a.shotClock=a.cooldown;
            if(a.turretHead){var aim=target.transform.position-a.transform.position;aim.y=0;if(aim.sqrMagnitude>.01f)a.turretHead.rotation=Quaternion.LookRotation(aim);}
            if(CanSee(0,a)&&CanSee(0,target))
            {
            var pulse=NewLine("Weapon pulse",a.team==0?beam:hostile,.9f,2);
            pulse.SetPositions(new[]{a.muzzle?a.muzzle.position:a.transform.position+Vector3.up*7,target.transform.position+Vector3.up*(target.kind==RTSKind.PatrolPlane?0:7)});Destroy(pulse.gameObject,.12f);
            }
            ApplyWeaponDamage(target,a.damage,a.transform.position);
        }

        static float Flat(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
        void Select(RTSActor a,bool additive=false)
        {
            if(!additive)selected.Clear();if(a&&a.kind!=RTSKind.PatrolPlane&&a.team==0&&a.Alive&&!selected.Contains(a))selected.Add(a);
        }
        void AllCombat(){selected.Clear();selected.AddRange(actors.FindAll(a=>a.Alive&&a.team==0&&!a.Building&&a.Armed));}
        void Order(Vector3 point,RTSActor target=null,bool assault=false)
        {
            if(target&&target.kind==RTSKind.Airfield){point=target.transform.position;target=null;}
            if(target&&!CanSee(0,target))target=null;
            var ships=selected.FindAll(a=>a.Alive&&!a.Building);markedUnits.Clear();markedTarget=target;markedPoint=point;
            for(int i=0;i<ships.Count;i++)
            {
                int columns=Mathf.Min(5,ships.Count),rows=(ships.Count+4)/5;
                int rowCount=Mathf.Min(5,ships.Count-(i/5)*5);
                var offset=new Vector3((i%columns-(rowCount-1)*.5f)*28,0,((rows-1)*.5f-i/5)*28);
                var a=ships[i];a.target=target;a.goal=ClearPoint(point+offset,a.radius);
                a.order=target?RTSOrder.Attack:assault?RTSOrder.Assault:RTSOrder.Move;markedUnits.Add(a);
            }
            notice=target?"Attack":assault?"Attack move":"Move";
        }
    }
}
