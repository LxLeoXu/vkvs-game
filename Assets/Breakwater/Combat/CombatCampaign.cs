using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Breakwater.Combat
{
    public sealed partial class CombatGameManager
    {
        [Serializable] public class CampaignState
        {
            public int mapVersion, nextShipId=1;
            public int[] structures;
            public Vector3[] rallyPoints;
            public List<ProductionJob> production=new List<ProductionJob>();
            public int supplies=160, alloy=80, hq=1, shipyard=1;
            public bool[] restored=new bool[3];
            public double storedSupplies, storedAlloy;
            public long tick;
            public List<ShipState> ships=new List<ShipState>();
            public int[] loadouts=new int[4];
        }
        [Serializable] public class ShipState
        {
            public string id;
            public float health,x,z,yaw;
            public bool docked, purchased;
            public ShipClass shipClass;
        }
        sealed class Island
        {
            public string name;
            public Vector3 position;
            public float radius=58, capture;
            public int index;
            public LineRenderer ring;
        }
        sealed class PatrolFleet
        {
            public readonly List<CombatUnit> ships=new List<CombatUnit>();
            public Vector3 a,b;
            public float respawn;
        }
        CampaignState campaign;
        readonly List<Island> islands=new List<Island>();
        readonly List<PatrolFleet> patrols=new List<PatrolFleet>();
        readonly int[] supplyRates={6,2,8}, alloyRates={2,6,4};
        int selectedIsland;
        float campaignSaveClock,incomeClock;
        public static string ValidationSavePath;
        string CampaignPath=>ValidationSavePath ?? Path.Combine(Application.persistentDataPath,"breakwater-island-campaign-v1.json");
        bool Friendly(Island island)=>island.index<0||campaign.restored[island.index];
        bool Threatened(Island island)=>units.Exists(u=>u.Alive&&u.enemy&&CombatUnit.FlatDistance(u.transform.position,island.position)<190);
        bool AtPort(CombatUnit unit,Island island)=>unit.Alive&&!unit.enemy&&!unit.Air&&CombatUnit.FlatDistance(unit.transform.position,island.position)<155;
        bool CanService(Island island)=>Friendly(island)&&!Threatened(island)&&units.Exists(u=>AtPort(u,island));

        void StartCampaign()
        {
            campaign=new CampaignState();
            try
            {
                if(File.Exists(CampaignPath))campaign=JsonUtility.FromJson<CampaignState>(File.ReadAllText(CampaignPath))??new CampaignState();
            }
            catch(Exception e){Debug.LogWarning("Campaign save could not be read: "+e.Message);}
            if(campaign.restored==null||campaign.restored.Length!=3)campaign.restored=new bool[3];
            if(campaign.loadouts==null||campaign.loadouts.Length!=4)campaign.loadouts=new int[4];
            if(campaign.ships==null)campaign.ships=new List<ShipState>();
            campaign.hq=Mathf.Clamp(campaign.hq,1,3);campaign.shipyard=Mathf.Clamp(campaign.shipyard,1,3);
            AddIsland("Home Harbor",new Vector3(-780,0,-690),-1);
            AddIsland("North Lighthouse",new Vector3(-750,0,690),0);
            AddIsland("Iron Bay",new Vector3(735,0,675),1);
            AddIsland("Quiet Harbor",new Vector3(750,0,-720),2);
            foreach(var u in units)if(!u.Air){u.transform.position+=new Vector3(-750,0,-710);u.destination=u.transform.position;}
            CreateArchipelago();
            AddPatrol(new Vector3(-1170,0,120),new Vector3(90,0,330));
            AddPatrol(new Vector3(180,0,1140),new Vector3(1200,0,120));
            AddPatrol(new Vector3(1170,0,-210),new Vector3(60,0,-1260));
            CreateIslandGuards();
            AddPatrolVariety();
            RestorePurchasedShips();
            ApplyUpgrades();
            for(int i=0;i<carrier.squadrons.Count;i++)
            {
                var squad=carrier.squadrons[i];squad.aircraftType=Mathf.Clamp(campaign.loadouts[i],0,aircraftTypes.Length-1);
                foreach(var a in squad.aircraft){a.stats=aircraftTypes[squad.aircraftType];a.health=a.stats.health;}
            }
            RestoreCampaignFleet();
            cameraRig.focus=islands[0].position+Vector3.back*100;cameraRig.size=260;
            cameraRig.transform.position=cameraRig.focus-cameraRig.transform.forward*3000;
            InitializeCommandBases();
            SelectFleet();AccrueCampaign();
            notice="Build your island base, produce ships, and capture all three enemy islands.";
        }

        void AddIsland(string title,Vector3 position,int index)
        {
            var island=new Island{name=title,position=position,index=index};islands.Add(island);terrain.Add(island);
            var rock=Material("Coastal stone",new Color(.25f,.31f,.29f));
            var green=Material("Island vegetation",new Color(.20f,.35f,.24f));
            var sand=Material("Shore",new Color(.64f,.60f,.41f));
            IslandShape(title+" shore",position+Vector3.down*2,new Vector3(116,10,116),sand,PrimitiveType.Cylinder);
            IslandShape(title+" rock",position+Vector3.up*2,new Vector3(104,14,104),rock,PrimitiveType.Cylinder);
            IslandShape(title+" grass",position+Vector3.up*9,new Vector3(96,2,96),green,PrimitiveType.Cylinder);
            IslandShape(title+" pier",position+new Vector3(0,3,-58),new Vector3(18,6,40),rock,PrimitiveType.Cube);
            // Reuse the base kit already referenced by the combat scene.
            string key=index==1?"BW_Base_Shipyard":index==0?"BW_Base_Radar_Station":"BW_Base_Headquarters";
            if(models.TryGetValue(key,out var prefab))
            {
                var model=Instantiate(prefab);model.name=title+" facilities";model.transform.position=position+Vector3.up*10;
                var renderers=model.GetComponentsInChildren<Renderer>();
                if(renderers.Length>0)
                {
                    var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    float scale=40/Mathf.Max(.1f,Mathf.Max(bounds.size.x,bounds.size.z));
                    model.transform.localScale*=scale;
                    model.transform.position+=new Vector3(position.x-bounds.center.x,position.y+10-bounds.min.y,position.z-bounds.center.z)*scale;
                }
                foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
            }
            island.ring=Line(title+" service radius",Friendly(island)?friendlyMat:enemyMat,.7f,65);
            for(int i=0;i<65;i++){float angle=i*Mathf.PI*2/64;island.ring.SetPosition(i,position+new Vector3(Mathf.Cos(angle)*155,.3f,Mathf.Sin(angle)*155));}
        }
        void IslandShape(string title,Vector3 position,Vector3 scale,Material material,PrimitiveType primitive)
        {
            var obj=GameObject.CreatePrimitive(primitive);obj.name=title;obj.transform.position=position;obj.transform.localScale=scale;
            obj.GetComponent<Renderer>().sharedMaterial=material;Destroy(obj.GetComponent<Collider>());
        }
        void AddPatrol(Vector3 a,Vector3 b)
        {
            a=ClearLand(a,15);b=ClearLand(b,15);
            var fleet=new PatrolFleet{a=a,b=b};patrols.Add(fleet);
            fleet.ships.Add(Spawn("Patrol "+patrols.Count+" / Cruiser","BW_Ship_Neonwake_Cruiser",cruiser,ClearLand(a,cruiser.radius),true,26));
            fleet.ships.Add(Spawn("Patrol "+patrols.Count+" / Escort","BW_Ship_Deepcurrent_Destroyer",destroyer,ClearLand(a+Vector3.right*35,destroyer.radius),true,23));
        }
        void TickCampaign()
        {
            TickProduction(Time.deltaTime);
            incomeClock+=Time.deltaTime;
            if(incomeClock>=1){incomeClock=0;AccrueCampaign();}
            foreach(var fleet in patrols)
            {
                if(fleet.ships.TrueForAll(u=>!u.Alive))
                {
                    fleet.respawn+=Time.deltaTime;
                    if(fleet.respawn>120&&!units.Exists(u=>u.Alive&&!u.enemy&&CombatUnit.FlatDistance(u.transform.position,fleet.a)<220))
                    {
                        for(int i=0;i<fleet.ships.Count;i++){var u=fleet.ships[i];u.health=u.stats.health;u.transform.position=ClearLand(fleet.a+Vector3.right*i*35,u.stats.radius);u.order=UnitOrder.Idle;u.target=null;u.gameObject.SetActive(true);}
                        fleet.respawn=0;
                    }
                    continue;
                }
                fleet.respawn=0;
                var leader=fleet.ships.Find(u=>u.Alive);
                var target=NearestEnemy(leader,175);
                for(int i=0;i<fleet.ships.Count;i++)
                {
                    var u=fleet.ships[i];if(!u.Alive)continue;
                    if(target)u.Command(UnitOrder.Attacking,target.transform.position,target);
                    else if(u.order!=UnitOrder.Patrol)
                    {
                        u.Command(UnitOrder.Patrol,fleet.b+Vector3.right*i*35);
                        u.patrolOrigin=fleet.a+Vector3.right*i*35;
                    }
                }
            }
            foreach(var island in islands)
            {
                if(Friendly(island))continue;
                if(!Threatened(island)&&units.Exists(u=>AtPort(u,island)))island.capture+=Time.deltaTime;
                else island.capture=0;
                if(island.capture>=12)
                {
                    AccrueCampaign();campaign.restored[island.index]=true;campaign.supplies+=130;campaign.alloy+=60;
                    island.ring.sharedMaterial=friendlyMat;notice=island.name+" restored! +130 supplies / +60 alloy. Services now available.";SaveCampaign();
                }
            }
            campaignSaveClock+=Time.deltaTime;
            if(campaignSaveClock>=10){campaignSaveClock=0;SaveCampaign();}
        }
        void AccrueCampaign()
        {
            long now=DateTime.UtcNow.Ticks;
            double minutes=campaign.tick==0?0:Math.Max(0,Math.Min(480,(now-campaign.tick)/(double)TimeSpan.TicksPerMinute));
            int supplies=6,alloy=3;
            if(campaign.structures!=null)for(int p=0;p<4;p++)if(p==0||campaign.restored[p-1]){supplies+=StructureCount(p,1)*12;alloy+=StructureCount(p,1)*6;}
            for(int i=0;i<3;i++)if(campaign.restored[i]){supplies+=supplyRates[i];alloy+=alloyRates[i];}
            campaign.storedSupplies=Math.Min(supplies*480,campaign.storedSupplies+supplies*minutes);
            campaign.storedAlloy=Math.Min(alloy*480,campaign.storedAlloy+alloy*minutes);campaign.tick=now;
            // Retain fractional income; transfer whole resources directly to the wallet.
            int earnedSupplies=(int)campaign.storedSupplies,earnedAlloy=(int)campaign.storedAlloy;
            campaign.supplies+=earnedSupplies;campaign.alloy+=earnedAlloy;
            campaign.storedSupplies-=earnedSupplies;campaign.storedAlloy-=earnedAlloy;
        }
        void SaveCampaign()
        {
            if(!campaignMode||campaign==null)return;
            AccrueCampaign();campaign.mapVersion=2;campaign.ships.Clear();
            foreach(var u in units)campaign.ships.Add(new ShipState{id=u.name,purchased=u.purchased,shipClass=u.stats.type,health=u.health,x=u.transform.position.x,z=u.transform.position.z,yaw=u.transform.eulerAngles.y,docked=u.Docked});
            for(int i=0;i<carrier.squadrons.Count;i++)campaign.loadouts[i]=carrier.squadrons[i].aircraftType;
            try{File.WriteAllText(CampaignPath,JsonUtility.ToJson(campaign,true));}
            catch(Exception e){notice="Could not save campaign: "+e.Message;Debug.LogWarning(notice);}
        }
        void OnApplicationQuit(){SaveCampaign();}
        void OnApplicationPause(bool paused){if(paused)SaveCampaign();}
        void ApplyUpgrades()
        {
            foreach(var u in units)
            {
                if(u.enemy||u.Air)continue;
                var original=ShipProfile(u.stats.type);
                float condition=u.health/u.stats.health;
                u.stats=new UnitStats(original.type,original.health*(1+.2f*(campaign.hq-1)),original.speed,original.turnSpeed,original.range,original.cooldown,original.damage*(1+.2f*(campaign.shipyard-1)),original.radius);
                u.health=u.stats.health*condition;
            }
        }
        bool BuyUpgrade(bool hull,Island island)
        {
            int level=hull?campaign.hq:campaign.shipyard,supplies=(hull?160:140)*level,alloy=(hull?70:85)*level;
            if(!CanService(island)||level>=3||campaign.supplies<supplies||campaign.alloy<alloy)return false;
            campaign.supplies-=supplies;campaign.alloy-=alloy;if(hull)campaign.hq++;else campaign.shipyard++;
            ApplyUpgrades();notice=hull?"Hull upgrade installed across the fleet.":"Weapon upgrade installed across the fleet.";SaveCampaign();return true;
        }
        List<CombatUnit> ServiceUnits(Island island)
        {
            return units.FindAll(u=>u.Alive&&!u.enemy&&(AtPort(u,island)||(u.Air&&u.Docked&&AtPort(carrier.unit,island)))&&u.health<u.stats.health-.01f);
        }
        int RepairCost(Island island)
        {
            float missing=0;foreach(var u in ServiceUnits(island))missing+=u.stats.health-u.health;
            return Mathf.CeilToInt(missing*.12f);
        }
        bool Resupply(Island island)
        {
            int cost=RepairCost(island);if(!CanService(island)||cost<=0||campaign.supplies<cost)return false;
            campaign.supplies-=cost;foreach(var u in ServiceUnits(island))u.health=u.stats.health;
            notice="Ships in port repaired; docked aircraft serviced with their carrier.";SaveCampaign();return true;
        }
        void ReplaceLosses(Island island)
        {
            if(!CanReplaceLosses(island))return;
            var lost=units.FindAll(u=>!u.enemy&&!u.Alive);
            int cost=lost.Count*60,alloy=lost.Count*30;
            if(lost.Count==0||campaign.supplies<cost||campaign.alloy<alloy)return;
            campaign.supplies-=cost;campaign.alloy-=alloy;
            for(int i=0;i<lost.Count;i++)
            {
                var u=lost[i];u.health=u.stats.health;u.target=null;u.follow=null;
                u.transform.position=island.position+new Vector3(-60+i%5*30,u.Altitude,-115-i/5*30);
                u.destination=u.transform.position;u.order=u.Air?UnitOrder.Docked:UnitOrder.Idle;u.gameObject.SetActive(!u.Air);
                if(u.Air)u.squadron.order=UnitOrder.Docked;
            }
            notice="Lost ships and aircraft replaced at Home Harbor.";SaveCampaign();
        }
        bool CanReplaceLosses(Island island)=>CanService(island)&&island.index==-1
            &&(!carrier.unit.Alive||AtPort(carrier.unit,island))
            &&!units.Exists(u=>u.Alive&&!u.enemy&&u.Air&&!u.Docked);
        public Vector3 ClearLand(Vector3 point,float radius)
        {
            foreach(var island in terrain)
            {
                Vector3 away=point-island.position;away.y=0;float clearance=island.radius+radius+18;
                if(away.sqrMagnitude<clearance*clearance){if(away.sqrMagnitude<.01f)away=Vector3.back;point=island.position+away.normalized*clearance;}
            }
            return point;
        }
        public Vector3 SteerAroundLand(CombatUnit unit,Vector3 goal)
        {
            var start=unit.transform.position;var delta=goal-start;delta.y=0;float distance=delta.magnitude;
            if(distance<1)return goal;var direction=delta/distance;
            foreach(var island in terrain)
            {
                var relative=island.position-start;relative.y=0;float along=Vector3.Dot(relative,direction);
                float clearance=island.radius+unit.stats.radius+30;
                if(along<=0||along>=distance|| (relative-direction*along).sqrMagnitude>=clearance*clearance)continue;
                var away=(start-island.position).normalized;
                var side=Vector3.Cross(Vector3.up,away);
                if(Vector3.Dot(side,goal-start)<0)side=-side;
                return island.position+away*clearance+side*clearance;
            }
            return goal;
        }
        void RecoverFleet()
        {
            if(units.Exists(u=>u.Alive&&!u.enemy&&!u.Air))return;
            EnterRTS();int slot=0;
            foreach(var u in units)if(!u.enemy)
            {
                u.health=u.stats.health;u.target=null;u.follow=null;
                u.transform.position=islands[0].position+(u.Air?new Vector3(30,15,-120):new Vector3(-70+slot++*35,0,-120));
                u.destination=u.transform.position;u.order=u.Air?UnitOrder.Docked:UnitOrder.Idle;u.gameObject.SetActive(!u.Air);
            }
            foreach(var squad in carrier.squadrons)squad.order=UnitOrder.Docked;
            cameraRig.focus=islands[0].position+Vector3.back*120;SelectFleet();notice="Fleet recovered at Home Harbor.";SaveCampaign();
        }
        void DrawIslandLabels()
        {
            foreach(var island in islands)
            {
                var p=View.WorldToScreenPoint(island.position+Vector3.up*25);
                if(p.z<=0||p.x<0||p.x>Screen.width*.77f||p.y<Screen.height*.07f)continue;
                GUI.Label(new Rect(p.x-100,Screen.height-p.y-24,200,50),island.name+"\n"+(Friendly(island)?"Friendly port":island.capture>0?"Securing "+Mathf.FloorToInt(island.capture)+" / 12s":"Unsecured"),small);
            }
        }
    }
}
