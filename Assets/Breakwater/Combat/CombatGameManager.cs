using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Breakwater.Combat
{
    public sealed partial class CombatGameManager : MonoBehaviour
    {
        public GameObject[] assets;
        public Shader oceanShader;
        public bool campaignMode;
        public float MapLimit => campaignMode ? 1620 : 210;
        [Header("Editable gameplay profiles")]
        public UnitStats battleship=new UnitStats(ShipClass.Battleship,650,9,32,300,5f,95,10);
        public UnitStats destroyer=new UnitStats(ShipClass.Destroyer,340,15,60,72,1.2f,16,7);
        public UnitStats cruiser=new UnitStats(ShipClass.Cruiser,440,12,45,110,3.5f,52,8);
        public UnitStats carrierStats=new UnitStats(ShipClass.Carrier,800,8,27,340,6f,110,12);
        public UnitStats[] aircraftTypes={
            new UnitStats(ShipClass.Fighter,135,29,115,55,1.1f,13,3),
            new UnitStats(ShipClass.Fighter,100,36,140,50,.8f,10,3),
            new UnitStats(ShipClass.Fighter,190,23,85,68,2.5f,32,4)};
        public readonly List<CombatUnit> units=new List<CombatUnit>();
        public readonly List<CombatUnit> selection=new List<CombatUnit>();
        public CombatUnit controlled;
        public SquadronController alpha;
        public SquadronController activeSquad;
        [Range(1,6)] public int battleSquadronLimit=6;
        public int ActiveSquadrons => units.FindAll(u=>u.squadron&&u==u.squadron.Leader&&!u.squadron.Docked).Count;
        public CarrierController carrier;
        public CombatCameraManager cameraRig;
        public int formation;
        public string notice="Select your fleet. Right-click water to move. Enemies wait to the north.";
        public bool PointerOnUI => CombatInput.Pointer.x>Screen.width*.77f || CombatInput.Pointer.y<Screen.height*.07f;
        readonly Dictionary<int,List<CombatUnit>> controlGroups=new Dictionary<int,List<CombatUnit>>();
        readonly Dictionary<string,GameObject> models=new Dictionary<string,GameObject>();
        Material friendlyMat,enemyMat,enemyHullMat,selectionMat,beamMat;
        Vector2 dragStart;
        bool selecting;
        InputAction selectionAction;
        Vector2 pressPosition;
        bool pressQueued, releaseQueued;
        string pendingCommand="";
        readonly string[] formationNames={"Line","Column","Wedge","Defensive"};
        readonly string[] aircraftNames={"Multirole","Interceptor","Strike"};
        public Camera View => cameraRig.view;

        void OnEnable()
        {
            selectionAction=new InputAction("Selection",InputActionType.Button,"<Mouse>/leftButton");
            selectionAction.started+=context=>{pressPosition=CombatInput.Pointer;pressQueued=true;};
            selectionAction.canceled+=context=>{releaseQueued=true;};
            selectionAction.Enable();
        }
        void OnDisable(){selectionAction?.Dispose();selectionAction=null;pressQueued=releaseQueued=false;}

        void Start()
        {
            foreach(var a in assets)if(a)models[a.name]=a;
            friendlyMat=Material("Friendly",new Color(.1f,.6f,.75f));enemyMat=Material("Enemy",new Color(.9f,.22f,.1f));
            enemyHullMat=Material("Enemy hull",new Color(.43f,.36f,.35f));
            selectionMat=Material("Selection",new Color(.2f,1,.7f));beamMat=Material("Pulse",new Color(1,.7f,.2f));
            var sea=GameObject.CreatePrimitive(PrimitiveType.Plane);sea.name="Combat ocean";sea.transform.localScale=Vector3.one*(campaignMode?1100:120);sea.transform.position=Vector3.down*.4f;
            sea.GetComponent<Renderer>().sharedMaterial=oceanShader?new Material(oceanShader):Material("Water",new Color(.03f,.16f,.21f));Destroy(sea.GetComponent<Collider>());
            var sun=new GameObject("Battle sunlight").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.3f;sun.transform.rotation=Quaternion.Euler(48,-30,0);sun.shadows=LightShadows.Soft;
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.55f,.65f,.7f);RenderSettings.ambientEquatorColor=new Color(.25f,.3f,.35f);
            var camera=new GameObject("Combat camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=175;camera.nearClipPlane=.3f;camera.farClipPlane=campaignMode?8000:1000;camera.rect=new Rect(0,.07f,.77f,.93f);camera.gameObject.AddComponent<AudioListener>();
            cameraRig=camera.gameObject.AddComponent<CombatCameraManager>();cameraRig.game=this;cameraRig.view=camera;
            camera.transform.rotation=Quaternion.Euler(53,20,0);camera.transform.position=-camera.transform.forward*400;
            Spawn("Vanguard", "BW_Ship_Obsidian_Battleship", battleship,new Vector3(0,0,-65),false,29);
            Spawn("Falcon", "BW_Ship_Deepcurrent_Destroyer", destroyer,new Vector3(-40,0,-80),false,23);
            Spawn("Kestrel", "BW_Ship_Deepcurrent_Destroyer", destroyer,new Vector3(40,0,-80),false,23);
            Spawn("Sentinel", "BW_Ship_Eclipse_Cruiser", cruiser,new Vector3(-70,0,-110),false,26);
            var home=Spawn("Horizon", "BW_Ship_Horizon_Carrier",carrierStats,new Vector3(30,0,-130),false,38);
            carrier=home.gameObject.AddComponent<CarrierController>();carrier.unit=home;
            string[] squadNames={"Alpha","Bravo","Charlie","Delta"};
            foreach(var squadName in squadNames)
            {
                var squad=new GameObject("Squadron "+squadName).AddComponent<SquadronController>();
                squad.squadronId=squadName.ToLowerInvariant();squad.displayName=squadName;
                for(int i=0;i<2;i++)
                {
                    var fighter=Spawn(squadName+"-"+(i+1),"BW_Air_Skyray_Fighter",aircraftTypes[0],home.transform.position+Vector3.up*15,false,10);
                    fighter.squadron=squad;fighter.order=UnitOrder.Docked;squad.aircraft.Add(fighter);fighter.gameObject.SetActive(false);
                }
                carrier.Assign(squad);
            }
            alpha=carrier.squadrons[0];activeSquad=alpha;
            if(campaignMode) StartCampaign();
            else {
            Spawn("Raider One","BW_Ship_Neonwake_Cruiser",cruiser,new Vector3(-45,0,140),true,26);
            Spawn("Raider Two","BW_Ship_Deepcurrent_Destroyer",destroyer,new Vector3(55,0,165),true,23);
            var boundary=Line("Battlefield boundary",friendlyMat,.35f,5);
            boundary.SetPositions(new[]{new Vector3(-210,0,-210),new Vector3(-210,0,210),new Vector3(210,0,210),new Vector3(210,0,-210),new Vector3(-210,0,-210)});
            }
            Application.targetFrameRate=60;
        }
        Material Material(string name,Color color)
        {var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.name=name;m.color=color;return m;}
        public CombatUnit Spawn(string title,string key,UnitStats stats,Vector3 position,bool enemy,float length)
        {
            var root=new GameObject(title);root.transform.position=position;root.transform.rotation=Quaternion.Euler(0,enemy?180:0,0);
            var u=root.AddComponent<CombatUnit>();u.game=this;u.stats=stats;u.health=stats.health;u.enemy=enemy;u.destination=position;
            var holder=new GameObject("Visual");holder.transform.SetParent(root.transform,false);u.visual=holder.transform;
            if(models.TryGetValue(key,out var prefab))
            {
                var model=Instantiate(prefab,holder.transform,false);model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;
                // Normalize in an unrotated frame before restoring the unit heading.
                var heading=root.transform.rotation;root.transform.rotation=Quaternion.identity;
                var rs=model.GetComponentsInChildren<Renderer>();
                if(rs.Length>0)
                {
                    Bounds b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                    float scale=length/Mathf.Max(.1f,b.size.z);model.transform.localScale*=scale;
                    model.transform.localPosition=new Vector3(position.x-b.center.x,position.y-b.min.y,position.z-b.center.z)*scale;
                    if(enemy)foreach(var r in rs)
                    {
                        var materials=r.sharedMaterials;
                        for(int i=0;i<materials.Length;i++)
                        {
                            var material=materials[i];if(!material)continue;
                            string property=material.HasProperty("_BaseColor")?"_BaseColor":material.HasProperty("_Color")?"_Color":null;
                            if(property==null)continue;
                            var original=material.GetColor(property);
                            var tint=Color.Lerp(original,new Color(.7f,.23f,.15f,original.a),.15f);
                            var block=new MaterialPropertyBlock();r.GetPropertyBlock(block,i);
                            block.SetColor(property,tint);r.SetPropertyBlock(block,i);
                        }
                    }
                }
                root.transform.rotation=heading;foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
            }
            else {var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.transform.SetParent(holder.transform,false);cube.transform.localScale=new Vector3(length*.3f,3,length);cube.GetComponent<Renderer>().sharedMaterial=enemy?enemyHullMat:friendlyMat;Destroy(cube.GetComponent<Collider>());}
            var collider=root.AddComponent<BoxCollider>();collider.center=new Vector3(0,3,0);collider.size=new Vector3(Mathf.Max(8,length*.5f),8,length);
            u.ring=Line(title+" selection",selectionMat,.45f,49);u.ring.transform.SetParent(root.transform,false);u.ring.useWorldSpace=false;
            for(int i=0;i<49;i++){float a=i*Mathf.PI*2/48;u.ring.SetPosition(i,new Vector3(Mathf.Cos(a)*(stats.radius+3),.4f,Mathf.Sin(a)*(stats.radius+3)));}u.ring.enabled=false;
            units.Add(u);return u;
        }
        LineRenderer Line(string name,Material mat,float width,int count)
        {var line=new GameObject(name).AddComponent<LineRenderer>();line.sharedMaterial=mat;line.startWidth=line.endWidth=width;line.positionCount=count;line.shadowCastingMode=ShadowCastingMode.Off;return line;}
        public void Beam(CombatUnit from,CombatUnit to)
        {var line=Line("Arcade pulse",from.enemy?enemyMat:beamMat,.5f,2);line.SetPosition(0,from.transform.position+Vector3.up*4);line.SetPosition(1,to.transform.position+Vector3.up*3);Destroy(line.gameObject,.16f);}
        public CombatUnit NearestEnemy(CombatUnit source,float range)
        {
            CombatUnit best=null;float distance=float.MaxValue;
            foreach(var u in units)if(u.Alive&&!u.Docked&&u.enemy!=source.enemy)
            {
                float d=CombatUnit.FlatDistance(source.transform.position,u.transform.position);
                if(d>range)continue;
                float priority=d*(source.stats.type==ShipClass.Frigate&&u.Air?.45f:1);
                if(priority<distance){best=u;distance=priority;}
            }
            return best;
        }
        public void DestroyUnit(CombatUnit unit)
        {
            if(controlled==unit)EnterRTS();
            bool wasSelected=selection.Remove(unit);unit.gameObject.SetActive(false);
            if(wasSelected&&unit.squadron&&unit.squadron.Leader)Select(unit.squadron.Leader,true);
            notice=unit.DisplayName+" destroyed.";
            if(campaignMode && unit.enemy){campaign.supplies+=45;campaign.alloy+=20;}
            if(unit==carrier.unit)foreach(var squad in carrier.squadrons)if(squad.Docked)foreach(var aircraft in squad.aircraft)aircraft.health=0;
        }
        void Update()
        {
            HandleInput();
            foreach(var squad in carrier.squadrons)squad.Tick();
            if(campaignMode) TickIslandGuards();
            foreach(var u in units)u.Tick(Time.deltaTime);
            UpdateMoveMarkers();
            if(campaignMode) TickCampaign();
            selection.RemoveAll(u=>!u||!u.Alive);
            foreach(var u in units)
            {
                bool selected=u.Alive&&!u.Docked&&IsSelected(u);
                if(u.ring)u.ring.enabled=selected;
                UpdateRangeRing(u,selected&&!u.enemy&&!u.Air);
            }
        }
        void UpdateRangeRing(CombatUnit unit,bool visible)
        {
            if(!visible){if(unit.rangeRing)unit.rangeRing.enabled=false;return;}
            if(!unit.rangeRing)
            {
                unit.rangeRing=Line("Firing range",friendlyMat,.6f,97);
                unit.rangeRing.transform.SetParent(unit.transform,false);
                unit.rangeRing.useWorldSpace=false;
            }
            unit.rangeRing.enabled=true;
            unit.rangeRing.startWidth=unit.rangeRing.endWidth=Mathf.Clamp(View.orthographicSize*.003f,.4f,2.5f);
            for(int i=0;i<97;i++)
            {
                float angle=i*Mathf.PI*2/96;
                unit.rangeRing.SetPosition(i,new Vector3(Mathf.Cos(angle)*unit.stats.range,.7f,Mathf.Sin(angle)*unit.stats.range));
            }
        }
        bool IsSelected(CombatUnit u)=>selection.Contains(u)||(u.squadron&&selection.Exists(x=>x.squadron==u.squadron));
        CombatUnit Pick()
        {var ray=View.ScreenPointToRay(CombatInput.Pointer);return Physics.Raycast(ray,out var hit,View.farClipPlane)?hit.collider.GetComponentInParent<CombatUnit>():null;}
        public void Select(CombatUnit u,bool additive=false)
        {
            if(!additive)selection.Clear();
            if(!u||u.enemy)return;
            if(u.squadron)u=u.squadron.Leader;
            if(u&&u.Alive&&!selection.Contains(u))selection.Add(u);
            if(u&&u.squadron)activeSquad=u.squadron;
        }
        public void SelectFleet()
        {selection.Clear();foreach(var u in units)if(u.Alive&&!u.enemy&&!u.Air)selection.Add(u);}
        public void UseGroup(int index,bool save)
        {
            if(save){controlGroups[index]=new List<CombatUnit>(selection);notice="Saved group "+index+" ("+selection.Count+").";}
            else if(controlGroups.TryGetValue(index,out var group))
            {selection.Clear();foreach(var u in group)Select(u,true);notice="Selected group "+index+" ("+selection.Count+").";}
        }
        public void EnterDirect()
        {
            if(selection.Count==0)return;
            var u=selection[0];if(u.squadron)u=u.squadron.Leader;
            if(!u||!u.Alive)return;
            if(u.Docked){notice="Launch the squadron before taking direct control.";return;}
            controlled=u;selecting=false;pendingCommand="";notice="W/S speed, A/D turn. Right-click enemy to target; hold left mouse to fire.";
        }
        public void EnterRTS(){controlled=null;notice="RTS command restored. Previous orders resume.";}
        void HandleInput()
        {
            bool pressed=pressQueued,released=releaseQueued;
            pressQueued=releaseQueued=false;
            if(campaignMode&&HandleRallyInput(pressed))return;
            if(campaignMode&&!controlled&&CombatInput.Down(Key.Q))pendingCommand="Attack move";
            if(campaignMode&&!controlled&&CombatInput.Down(Key.X))StopSelected();
            if(CombatInput.Down(Key.Space))EnterRTS();
            if(CombatInput.Down(Key.F))EnterDirect();
            if(CombatInput.Down(Key.Escape)){pendingCommand="";selecting=false;}
            if(CombatInput.Down(Key.Tab)&&!controlled)SelectFleet();
            if(CombatInput.Down(Key.L))activeSquad.Launch();
            if(CombatInput.Down(Key.R))activeSquad.Return();
            if(controlled)
            {if(CombatInput.RightDown&&!PointerOnUI){var hit=Pick();controlled.target=hit&&hit.enemy?hit:null;}return;}
            for(int i=1;i<=9;i++)if(CombatInput.Down((Key)((int)Key.Digit1+i-1)))
            {
                UseGroup(i,CombatInput.Ctrl||CombatInput.Shift);
            }
            if(pressed && pressPosition.x<Screen.width*.77f && pressPosition.y>=Screen.height*.07f)
            {
                if(pendingCommand!="")
                {
                    var hit=Pick();var point=cameraRig.Ground(CombatInput.Pointer);
                    if(pendingCommand=="Attack") {if(hit&&hit.enemy){Issue(UnitOrder.Attacking,point,hit);pendingCommand="";}else notice="Click an enemy unit.";}
                    else {Issue(pendingCommand=="Attack move"?UnitOrder.Assault:pendingCommand=="Patrol"?UnitOrder.Patrol:pendingCommand=="Defend"?UnitOrder.Defending:UnitOrder.Moving,point);pendingCommand="";}
                }
                else {dragStart=pressPosition;selecting=true;}
            }
            if(released&&selecting)
            {
                selecting=false;if(PointerOnUI)return;
                if(Vector2.Distance(dragStart,CombatInput.Pointer)<8)Select(Pick(),CombatInput.Shift);
                else
                {
                    if(!CombatInput.Shift)selection.Clear();
                    Rect area=Rect.MinMaxRect(Mathf.Min(dragStart.x,CombatInput.Pointer.x),Mathf.Min(dragStart.y,CombatInput.Pointer.y),Mathf.Max(dragStart.x,CombatInput.Pointer.x),Mathf.Max(dragStart.y,CombatInput.Pointer.y));
                    foreach(var u in units)if(u.Alive&&!u.enemy&&!u.Docked){var p=View.WorldToScreenPoint(u.transform.position);if(p.z>0&&area.Contains(p))Select(u,true);}
                    notice="Rectangle selected "+selection.Count+" unit(s).";
                }
            }
            if(CombatInput.RightDown&&!PointerOnUI)
            {
                pendingCommand="";var hit=Pick();
                if(campaignMode&&!selection.Exists(u=>u.Alive&&!u.Docked))SelectFleet();
                Issue(hit&&hit.enemy?UnitOrder.Attacking:UnitOrder.Moving,cameraRig.Ground(CombatInput.Pointer),hit&&hit.enemy?hit:null);
            }
        }
        public static Vector3 FormationOffset(int index,int count,int style)
        {
            if(style==1)return new Vector3(0,0,-index*32);
            if(style==2){if(index==0)return Vector3.zero;int row=(index+1)/2;return new Vector3((index%2==1?-1:1)*row*32,0,-row*32);}
            if(style==3){float a=index*Mathf.PI*2/Mathf.Max(1,count);return new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*(count==1?0:38);}
            return new Vector3((index-(count-1)*.5f)*32,0,0);
        }
        public void Issue(UnitOrder order,Vector3 point,CombatUnit target=null)
        {
            if(controlled)return;
            var commanded=new List<CombatUnit>();
            for(int i=0;i<selection.Count;i++)
            {
                var u=selection[i];if(!u||!u.Alive||u.Docked)continue;
                Vector3 goal=point+FormationOffset(i,selection.Count,formation);goal.x=Mathf.Clamp(goal.x,-MapLimit+15,MapLimit-15);goal.z=Mathf.Clamp(goal.z,-MapLimit+15,MapLimit-15);
                if(campaignMode&&!u.Air)goal=ClearLand(goal,u.stats.radius);
                if(u.squadron)u.squadron.Command(order,goal,target);else u.Command(order,goal,target);
                commanded.Add(u);
            }
            if(commanded.Count==0){notice="Select an active unit first.";return;}
            SetMoveMarkers(order,commanded);
            notice=order+" order sent to "+commanded.Count+" selection(s).";
        }
        public bool ChangeAircraftType(int index)
        {
            if(!activeSquad||!activeSquad.Leader||!activeSquad.Docked||index<0||index>=aircraftTypes.Length)return false;
            activeSquad.aircraftType=index;foreach(var a in activeSquad.aircraft)if(a.Alive){float condition=a.health/a.stats.health;a.stats=aircraftTypes[index];a.health=a.stats.health*condition;}
            notice=activeSquad.displayName+" equipped: "+aircraftNames[index]+". Temporary shared fighter model.";return true;
        }
    }
}
