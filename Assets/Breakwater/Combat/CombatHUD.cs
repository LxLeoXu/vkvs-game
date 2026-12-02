using UnityEngine;
using UnityEngine.SceneManagement;
namespace Breakwater.Combat
{
    public sealed partial class CombatGameManager
    {
        GUIStyle heading,text,small,button;
        Texture2D panel;
        bool saveGroup;
        void OnGUI()
        {
            if(!cameraRig||!activeSquad)return;
            if(panel==null)
            {
                panel=new Texture2D(1,1);panel.SetPixel(0,0,new Color(.025f,.06f,.09f,.98f));panel.Apply();
                heading=new GUIStyle(GUI.skin.label){fontSize=23,fontStyle=FontStyle.Bold};
                text=new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true};small=new GUIStyle(text){fontSize=14};button=new GUIStyle(GUI.skin.button){fontSize=16};
            }
            GUI.matrix=Matrix4x4.identity;
            DrawAttackLabel();
            if(campaignMode) DrawIslandLabels();
            foreach(var u in units)
            {
                if(!u.Alive||u.Docked)continue;
                var p=View.WorldToScreenPoint(u.transform.position+Vector3.up*(u.Air?7:13));
                if(p.z<0||p.x<0||p.x>Screen.width*.77f||p.y<Screen.height*.07f||p.y>Screen.height)continue;
                var r=new Rect(p.x-27,Screen.height-p.y,54,5);
                GUI.color=Color.black;GUI.DrawTexture(r,Texture2D.whiteTexture);
                GUI.color=u.hitFlash>0?Color.white:u.enemy?new Color(1,.3f,.2f):new Color(.2f,.9f,.6f);
                r.width*=Mathf.Clamp01(u.health/u.stats.health);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
            }
            if(selecting&&Vector2.Distance(dragStart,CombatInput.Pointer)>8)
            {
                Vector2 a=new Vector2(dragStart.x,Screen.height-dragStart.y),b=new Vector2(CombatInput.Pointer.x,Screen.height-CombatInput.Pointer.y);
                Rect r=Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
                GUI.color=new Color(.15f,.9f,.7f,.2f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
            }
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1600f,Screen.height/900f,1));
            GUI.DrawTexture(new Rect(1232,0,368,900),panel);GUI.DrawTexture(new Rect(0,837,1232,63),panel);
            if(!campaignMode)GUI.Label(new Rect(1252,18,335,32),"BREAKWATER / COMBAT",heading);
            if(campaignMode){DrawCommandDashboard();return;}
            GUI.Label(new Rect(1252,55,330,28),controlled?(controlled.Air?"DIRECT FLIGHT":"DIRECT SHIP"):"RTS COMMAND",text);
            GUI.Label(new Rect(1252,87,330,80),controlled?controlled.DisplayName+"  |  "+controlled.stats.type+"\nHP "+Mathf.CeilToInt(controlled.health)+" / "+controlled.stats.health+"\nTarget: "+(controlled.target?controlled.target.DisplayName:"none"):"Selected: "+selection.Count+"\n"+(selection.Count>0?selection[0].DisplayName+"  |  "+selection[0].order:"Click or drag to select"),text);
            if(GUI.Button(new Rect(1252,173,155,32),"RTS [Space]",button))EnterRTS();
            if(GUI.Button(new Rect(1415,173,165,32),"Direct [F]",button))EnterDirect();
            if(GUI.Button(new Rect(1252,213,155,32),"Fleet [Tab]",button)){EnterRTS();SelectFleet();}
            if(GUI.Button(new Rect(1415,213,165,32),"Next squad",button)){EnterRTS();activeSquad=carrier.squadrons[(carrier.squadrons.IndexOf(activeSquad)+1)%carrier.squadrons.Count];Select(activeSquad.Leader);}
            GUI.enabled=!controlled;
            string[] cmds={"Move","Attack","Defend","Patrol"};for(int i=0;i<4;i++)if(GUI.Button(new Rect(1252+(i%2)*163,255+(i/2)*38,155,32),cmds[i],button))pendingCommand=cmds[i];
            if(GUI.Button(new Rect(1252,333,328,30),"Stop / hold position",button))foreach(var u in selection){if(u.squadron)u.squadron.Command(UnitOrder.Idle,u.transform.position);else u.Command(UnitOrder.Idle,u.transform.position);}
            GUI.Label(new Rect(1252,370,330,25),"Formation",small);
            formation=GUI.SelectionGrid(new Rect(1252,397,328,62),formation,formationNames,2,button);GUI.enabled=true;
            GUI.Label(new Rect(1252,470,330,28),activeSquad.displayName.ToUpperInvariant()+" / "+activeSquad.AliveCount+" aircraft",heading);
            GUI.Label(new Rect(1252,502,330,44),activeSquad.order+"  |  Wingman: "+activeSquad.wingmanOrder+"\nAirborne: "+ActiveSquadrons+" / "+battleSquadronLimit+" | Hangar: "+carrier.squadrons.Count+" / 4",small);
            GUI.enabled=activeSquad.Docked&&carrier.unit.Alive&&activeSquad.Leader;
            if(GUI.Button(new Rect(1252,552,155,32),"Launch [L]",button))activeSquad.Launch();
            GUI.enabled=!activeSquad.Docked&&carrier.unit.Alive;
            if(GUI.Button(new Rect(1415,552,165,32),"Return [R]",button))activeSquad.Return();
            GUI.enabled=activeSquad.Docked;
            int next=GUI.SelectionGrid(new Rect(1252,592,328,30),activeSquad.aircraftType,aircraftNames,3,button);if(next!=activeSquad.aircraftType)ChangeAircraftType(next);GUI.enabled=true;
            string[] wings={"FOLLOW","DEFEND","ATTACK"};for(int i=0;i<3;i++)if(GUI.Button(new Rect(1252+i*110,633,105,30),wings[i],small))
            {activeSquad.wingmanOrder=wings[i];if(controlled&&controlled.squadron==activeSquad)activeSquad.target=controlled.target;}
            int enemies=units.FindAll(u=>u.enemy&&u.Alive).Count;
            int friends=units.FindAll(u=>!u.enemy&&u.Alive&&!u.Docked).Count;
            GUI.Label(new Rect(1252,679,330,28),campaignMode?"Supplies "+campaign.supplies+" / Alloy "+campaign.alloy:enemies==0?"VICTORY — all enemies defeated":friends==0?"DEFEAT — no active units":"Enemies remaining: "+enemies,text);
            GUI.Label(new Rect(1252,715,330,42),pendingCommand!=""?"Click battlefield: "+pendingCommand+" (Esc cancels)":notice,small);
            saveGroup=GUI.Toggle(new Rect(1252,757,328,22),saveGroup,"Assign selection to group");
            for(int i=1;i<=9;i++)if(GUI.Button(new Rect(1252+(i-1)*36,782,32,25),i.ToString(),button)){UseGroup(i,saveGroup);saveGroup=false;}
            if(GUI.Button(new Rect(1252,814,328,34),"Restart test battle",button))RestartBattle();
            GUI.Label(new Rect(22,847,1200,45),"RTS: mouse edge camera · wheel zoom · right-click order · Shift add · Shift+1–9 save group · 1–9 recall\nDirect: W/S speed · A/D turn · right-click target · hold left mouse fire · Space RTS",small);
        }
        public void RestartBattle()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path,new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
#endif
        }
    }
}
