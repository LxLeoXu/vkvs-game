using UnityEngine;
namespace Breakwater.Combat
{
    public sealed partial class CombatGameManager
    {
        int dashboardTab;
        Vector2 commandScroll;
        GUIStyle section,muted,action;
        bool showAir;
        readonly Color accent=new Color(.9f,.74f,.3f),commandBlue=new Color(.28f,.8f,.86f);
        System.Collections.Generic.List<Island> AvailablePorts()=>islands.FindAll(port=>Friendly(port)&&units.Exists(u=>AtPort(u,port)));
        void DrawCommandDashboard()
        {
            EnsureCommandStyles();
            GUI.color=accent;GUI.DrawTexture(new Rect(1232,0,368,4),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(1252,16,328,30),"BREAKWATER COMMAND",heading);
            GUI.Label(new Rect(1252,53,328,27),"SUPPLIES  "+campaign.supplies+"     ALLOY  "+campaign.alloy,text);
            GUI.Label(new Rect(1252,84,328,24),"FLEET "+units.FindAll(u=>!u.enemy&&!u.Air&&u.Alive).Count+" / "+FleetCapacity+"    ISLANDS "+System.Array.FindAll(campaign.restored,x=>x).Length+" / 3",muted);
            DrawCommandMap(new Rect(1252,117,328,202));
            var ports=AvailablePorts();
            if(ports.Count==0&&dashboardTab>0)dashboardTab=0;
            if(ports.Count>0&&!ports.Contains(islands[selectedIsland]))selectedIsland=islands.IndexOf(ports[0]);
            if(ports.Count>0)
            {
                int next=GUI.SelectionGrid(new Rect(1252,334,328,36),dashboardTab,new[]{"ORDERS","BUILD","FLEET"},3,action);
                if(next!=dashboardTab){dashboardTab=next;commandScroll=Vector2.zero;pendingCommand="";settingRally=false;}
            }
            else GUI.Label(new Rect(1252,334,328,36),"Bring a ship into port to build and produce.",muted);
            GUILayout.BeginArea(new Rect(1252,382,328,431));commandScroll=GUILayout.BeginScrollView(commandScroll);
            if(dashboardTab==0)DrawTacticalOrders();else DrawConstructionSidebar(dashboardTab==2);
            GUILayout.EndScrollView();GUILayout.EndArea();GUI.enabled=true;
            GUI.Label(new Rect(1252,827,328,56),campaign.restored[0]&&campaign.restored[1]&&campaign.restored[2]?"SECTOR SECURED\nAll three islands are under your control.":"MISSION: SECURE THE ARCHIPELAGO\nCapture islands. Expand. Defeat their defenders.",muted);
            GUI.Label(new Rect(18,844,1200,26),settingRally?"Click water to place the rally point. Right-click or Esc cancels.":pendingCommand!=""?pendingCommand+": click a destination. Esc cancels.":notice,text);
            GUI.Label(new Rect(18,877,1200,20),controlled?"DIRECT: W/S speed | A/D turn | Hold left mouse to fire | Space: RTS":"Right-click: move / attack | Q: attack-move | X: stop | Tab: fleet | Middle drag / edges: pan | Wheel: zoom",muted);
        }
        void EnsureCommandStyles()
        {
            if(section!=null)return;
            section=new GUIStyle(text){fontSize=18,fontStyle=FontStyle.Bold};section.normal.textColor=accent;
            muted=new GUIStyle(small){normal={textColor=new Color(.66f,.74f,.77f)}};
            action=new GUIStyle(button){fontSize=14,wordWrap=true,padding=new RectOffset(8,8,7,7)};
            action.normal.background=DashboardTexture(new Color(.13f,.19f,.22f));action.hover.background=DashboardTexture(new Color(.22f,.3f,.33f));
            action.active.background=DashboardTexture(new Color(.35f,.31f,.16f));action.onNormal.background=action.active.background;action.onHover.background=action.hover.background;
            action.normal.textColor=action.hover.textColor=action.active.textColor=action.onNormal.textColor=Color.white;
        }
        Texture2D DashboardTexture(Color color){var t=new Texture2D(1,1);t.SetPixel(0,0,color);t.Apply();return t;}
        bool DashboardButton(string label,bool enabled=true)
        {
            GUI.enabled=enabled;bool result=GUILayout.Button(label,action,GUILayout.MinHeight(34));GUI.enabled=true;return result;
        }
        void DashboardSection(string label){GUILayout.Space(10);GUILayout.Label(label,section);GUILayout.Space(4);}
        void StopSelected()
        {
            foreach(var u in selection)if(u.Alive){if(u.squadron)u.squadron.Command(UnitOrder.Idle,u.transform.position);else u.Command(UnitOrder.Idle,u.transform.position);}
            pendingCommand="";notice="Selected units holding position.";
        }
        void FocusSelection()
        {
            EnterRTS();if(selection.Count==0)SelectFleet();if(selection.Count>0){cameraRig.focus=selection[0].transform.position;cameraRig.size=180;}
        }
        void DrawTacticalOrders()
        {
            GUILayout.Label(controlled?"DIRECT CONTROL":"TACTICAL ORDERS",section);
            GUILayout.Label(selection.Count+" selected",muted);
            GUILayout.BeginHorizontal();if(DashboardButton("All ships [Tab]")){EnterRTS();SelectFleet();}if(DashboardButton("Center view"))FocusSelection();GUILayout.EndHorizontal();
            bool ready=!controlled&&selection.Exists(u=>u.Alive&&!u.Docked);
            GUILayout.BeginHorizontal();if(DashboardButton("Move",ready))pendingCommand="Move";if(DashboardButton("Attack move [Q]",ready))pendingCommand="Attack move";GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();if(DashboardButton("Guard",ready))pendingCommand="Defend";if(DashboardButton("Stop [X]",ready))StopSelected();GUILayout.EndHorizontal();
            GUI.enabled=!controlled;formation=GUILayout.SelectionGrid(formation,formationNames,2,action);GUI.enabled=true;
            if(DashboardButton("Return to home port",ready&&selection.Exists(u=>!u.Air)))SailToPort(islands[0]);
            if(controlled&&DashboardButton("Return to RTS"))EnterRTS();
            DashboardSection("Selected units");
            foreach(var u in selection.ToArray())
            {
                if(!u||!u.Alive)continue;
                if(DashboardButton(u.DisplayName+"   "+Mathf.CeilToInt(u.health/u.stats.health*100)+"%")){Select(u);cameraRig.focus=u.transform.position;}
            }
            if(!units.Exists(u=>u.Alive&&!u.enemy&&!u.Air)&&DashboardButton("Recover defeated fleet"))RecoverFleet();
            showAir=GUILayout.Toggle(showAir,"Carrier aircraft");if(showAir)DrawAirDashboard();
            DashboardSection("Control groups");saveGroup=GUILayout.Toggle(saveGroup,"Assign current selection");
            GUILayout.BeginHorizontal();for(int i=1;i<=9;i++)if(GUILayout.Button(i.ToString(),GUILayout.Height(26))){UseGroup(i,saveGroup);saveGroup=false;}GUILayout.EndHorizontal();
        }
        void DrawConstructionSidebar(bool ships)
        {
            var ports=AvailablePorts();if(ports.Count==0)return;
            int current=Mathf.Max(0,ports.IndexOf(islands[selectedIsland]));
            if(ports.Count>1)current=GUILayout.SelectionGrid(current,ports.ConvertAll(p=>p.name).ToArray(),2,action);
            var port=ports[current];int p=islands.IndexOf(port);selectedIsland=p;
            GUILayout.Label(port.name.ToUpperInvariant(),section);
            GUILayout.Label("POWER "+PowerDemand(p)+" / "+PowerOutput(p)+(LowPower(p)?"  LOW POWER: half build speed":"  ONLINE"),muted);
            if(Threatened(port))GUILayout.Label("UNDER ATTACK - production paused",muted);
            if(DashboardButton("Set rally point")){EnterRTS();pendingCommand="";settingRally=true;rallyPort=p;}
            DrawProductionQueue(p);
            DashboardSection(ships?"NAVAL PRODUCTION":"CONSTRUCTION");
            for(int i=0;i<5;i++)
            {
                int supply=ships?shipSupplyCosts[i]:structureSupplyCosts[i],alloy=ships?shipAlloyCosts[i]:structureAlloyCosts[i];
                string title=ships?shopTypes[i].ToString():structureNames[i];
                string block=ProductionBlock(p,ships,i);
                if(DashboardButton(title+"\n"+supply+" supplies / "+alloy+" alloy  |  "+(ships?shipTimes[i]:structureTimes[i])+"s",block==""))QueueProduction(p,ships,i);
                GUILayout.Label(block!=""?block:ships?shipRoles[i]:structureRoles[i],muted);
            }
            DashboardSection("Support");int repair=RepairCost(port);
            if(DashboardButton("Repair local fleet: "+repair+" supplies",CanService(port)&&repair>0&&campaign.supplies>=repair))Resupply(port);
            int lost=units.FindAll(u=>!u.enemy&&!u.Alive).Count;
            if(DashboardButton("Replace losses: "+lost*60+" / "+lost*30,CanReplaceLosses(port)&&lost>0&&campaign.supplies>=lost*60&&campaign.alloy>=lost*30))ReplaceLosses(port);
            if(DashboardButton("Hull upgrade: "+campaign.hq*160+" / "+campaign.hq*70,CanService(port)&&campaign.hq<3&&campaign.supplies>=campaign.hq*160&&campaign.alloy>=campaign.hq*70))BuyUpgrade(true,port);
            if(DashboardButton("Weapon upgrade: "+campaign.shipyard*140+" / "+campaign.shipyard*85,CanService(port)&&campaign.shipyard<3&&campaign.supplies>=campaign.shipyard*140&&campaign.alloy>=campaign.shipyard*85))BuyUpgrade(false,port);
        }
        void DrawProductionQueue(int port)
        {
            var jobs=campaign.production.FindAll(j=>j.port==port);if(jobs.Count==0)return;
            DashboardSection("Production queue");
            for(int i=0;i<jobs.Count;i++)
            {
                var job=jobs[i];GUILayout.Label((i+1)+". "+(job.ship?shopTypes[job.index].ToString():structureNames[job.index])+"  "+Mathf.CeilToInt(job.remaining)+"s",muted);
                Rect bar=GUILayoutUtility.GetRect(100,6);GUI.color=new Color(.1f,.15f,.17f);GUI.DrawTexture(bar,Texture2D.whiteTexture);
                bar.width*=1-job.remaining/Mathf.Max(1,job.duration);GUI.color=accent;GUI.DrawTexture(bar,Texture2D.whiteTexture);GUI.color=Color.white;
                if(DashboardButton("Cancel / refund")){CancelProduction(job);break;}
            }
        }
        Vector2 MapPoint(Vector3 world,Rect area)=>new Vector2(area.x+(world.x+MapLimit)/(MapLimit*2)*area.width,area.y+(MapLimit-world.z)/(MapLimit*2)*area.height);
        void DrawCommandMap(Rect area)
        {
            GUI.color=new Color(.025f,.105f,.13f);GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=Color.white;
            foreach(var land in terrain)
            {
                var p=MapPoint(land.position,area);float radius=Mathf.Max(2,land.radius/(MapLimit*2)*area.width);
                GUI.color=new Color(.28f,.36f,.25f);GUI.DrawTexture(new Rect(p.x-radius,p.y-radius,radius*2,radius*2),Texture2D.whiteTexture);
            }
            foreach(var island in islands)
            {
                var p=MapPoint(island.position,area);GUI.color=Friendly(island)?commandBlue:new Color(.95f,.38f,.25f);
                GUI.DrawTexture(new Rect(p.x-4,p.y-4,8,8),Texture2D.whiteTexture);
            }
            foreach(var u in units)
            {
                if(!u.Alive||u.Docked)continue;var p=MapPoint(u.transform.position,area);GUI.color=u.enemy?new Color(.95f,.27f,.2f):selection.Contains(u)?Color.white:commandBlue;
                GUI.DrawTexture(new Rect(p.x-1.5f,p.y-1.5f,3,3),Texture2D.whiteTexture);
            }
            var center=MapPoint(cameraRig.focus,area);GUI.color=Color.white;GUI.DrawTexture(new Rect(center.x-4,center.y-1,8,2),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(center.x-1,center.y-4,2,8),Texture2D.whiteTexture);
            if(Event.current.type==EventType.MouseDown&&area.Contains(Event.current.mousePosition))
            {
                var cursor=Event.current.mousePosition;var world=new Vector3((cursor.x-area.x)/area.width*MapLimit*2-MapLimit,0,MapLimit-(cursor.y-area.y)/area.height*MapLimit*2);
                if(Event.current.button==0){EnterRTS();cameraRig.focus=world;}
                else if(Event.current.button==1){EnterRTS();if(selection.Count==0)SelectFleet();Issue(UnitOrder.Moving,world);}
                Event.current.Use();
            }
            GUI.color=Color.white;
        }
        void DrawAirDashboard()
        {
            GUILayout.Label("CARRIER AIR WING",section);
            GUILayout.Label(carrier.unit.Alive?"Carrier / "+ActiveSquadrons+" squadrons airborne":"Carrier lost. Replace losses at Home Harbor.",muted);
            var names=new string[carrier.squadrons.Count];for(int i=0;i<names.Length;i++)names[i]=carrier.squadrons[i].displayName;
            int current=carrier.squadrons.IndexOf(activeSquad),next=GUILayout.SelectionGrid(current,names,2,action);
            if(next!=current){activeSquad=carrier.squadrons[next];EnterRTS();Select(activeSquad.Leader);}
            DashboardSection(activeSquad.displayName+" / "+activeSquad.AliveCount+" aircraft");
            GUILayout.Label(activeSquad.order+" / Wingman "+activeSquad.wingmanOrder,muted);
            GUILayout.BeginHorizontal();
            if(DashboardButton("Launch [L]",activeSquad.Docked&&carrier.unit.Alive&&activeSquad.Leader))activeSquad.Launch();
            if(DashboardButton("Return [R]",!activeSquad.Docked&&carrier.unit.Alive))activeSquad.Return();
            GUILayout.EndHorizontal();
            if(DashboardButton("Control squadron [F]",activeSquad.Leader&&!activeSquad.Docked)){Select(activeSquad.Leader);EnterDirect();}
            if(controlled&&DashboardButton("Return to RTS [Space]"))EnterRTS();
            if(DashboardButton("Select squadron",activeSquad.Leader)){EnterRTS();Select(activeSquad.Leader);dashboardTab=0;}
            DashboardSection("Loadout");GUILayout.Label("Change profile while docked.",muted);
            GUI.enabled=activeSquad.Docked&&activeSquad.Leader;
            next=GUILayout.SelectionGrid(activeSquad.aircraftType,aircraftNames,1,action);GUI.enabled=true;
            if(next!=activeSquad.aircraftType)ChangeAircraftType(next);
            DashboardSection("Wingman orders");
            foreach(string wing in new[]{"FOLLOW","DEFEND","ATTACK"})if(DashboardButton(wing)){activeSquad.wingmanOrder=wing;if(controlled&&controlled.squadron==activeSquad)activeSquad.target=controlled.target;}
        }

    }
}
