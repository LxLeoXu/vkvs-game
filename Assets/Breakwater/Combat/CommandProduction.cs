using System;
using System.Collections.Generic;
using UnityEngine;
namespace Breakwater.Combat
{
    public sealed partial class CombatGameManager
    {
        [Serializable] public class ProductionJob
        {
            public int port,index,supplies,alloy;
            public bool ship;
            public float remaining,duration;
        }
        readonly string[] structureNames={"Power station","Refinery","Shipyard","Radar station","Tech center"};
        readonly string[] structureModels={"BW_Base_Power_Plant","BW_Base_Storage_Depot","BW_Base_Shipyard","BW_Base_Radar_Station","BW_Base_Communications_Center"};
        readonly string[] structureRoles={"+100 power. Low power slows production.","+12 supplies / +6 alloy per minute.","Build corvettes, frigates and destroyers.","Required for the tech center.","Unlock cruisers and battleships."};
        readonly int[] structureSupplyCosts={80,100,180,120,240},structureAlloyCosts={30,40,80,50,120};
        readonly float[] structureTimes={12,18,24,18,30},shipTimes={10,14,18,25,35};
        readonly List<GameObject> baseVisuals=new List<GameObject>();
        bool settingRally;
        int rallyPort;
        LineRenderer rallyRing;
        int StructureCount(int port,int kind)=>campaign.structures==null?0:campaign.structures[port*5+kind];
        int PowerOutput(int port)=>StructureCount(port,0)*100;
        int PowerDemand(int port)=>StructureCount(port,1)*25+StructureCount(port,2)*40+StructureCount(port,3)*20+StructureCount(port,4)*50;
        bool LowPower(int port)=>PowerOutput(port)<PowerDemand(port);
        void InitializeCommandBases()
        {
            if(campaign.structures==null||campaign.structures.Length!=20)
            {
                campaign.structures=new int[20];campaign.structures[0]=1;campaign.structures[2]=1;
            }
            if(campaign.production==null)campaign.production=new List<ProductionJob>();
            campaign.production.RemoveAll(j=>j==null||j.port<0||j.port>=4||j.index<0||j.index>=5);
            if(campaign.rallyPoints==null||campaign.rallyPoints.Length!=4)
            {
                campaign.rallyPoints=new Vector3[4];
                for(int p=0;p<4;p++)campaign.rallyPoints[p]=islands[p].position+Vector3.back*210;
            }
            for(int p=0;p<4;p++)for(int k=0;k<5;k++)
            {
                campaign.structures[p*5+k]=Mathf.Clamp(StructureCount(p,k),0,k<2?3:1);
                if(StructureCount(p,k)>0)DrawBaseStructure(p,k);
            }
            rallyRing=Line("Production rally point",selectionMat,1,33);rallyRing.enabled=false;
        }
        string ProductionBlock(int port,bool ship,int index)
        {
            if(port<0||port>=islands.Count||index<0||index>=5)return "Invalid production order";
            if(!CanService(islands[port]))return "A ship must be in an uncontested friendly port";
            if(campaign.production.FindAll(j=>j.port==port).Count>=5)return "Queue full (5 orders)";
            if(ship)
            {
                if(StructureCount(port,2)==0)return "Build a shipyard first";
                if(index>=3&&StructureCount(port,4)==0)return "Requires tech center";
                if(FleetCount+campaign.production.FindAll(j=>j.ship).Count>=FleetCapacity)return "Fleet capacity reached";
            }
            else
            {
                int count=StructureCount(port,index)+campaign.production.FindAll(j=>j.port==port&&!j.ship&&j.index==index).Count;
                if(count>=(index<2?3:1))return "Maximum structures reached";
                if(index==4&&StructureCount(port,3)==0)return "Requires radar station";
            }
            int supplies=ship?shipSupplyCosts[index]:structureSupplyCosts[index],alloy=ship?shipAlloyCosts[index]:structureAlloyCosts[index];
            return campaign.supplies<supplies||campaign.alloy<alloy?"Insufficient resources":"";
        }
        bool QueueProduction(int port,bool ship,int index)
        {
            string blocked=ProductionBlock(port,ship,index);if(blocked!=""){notice=blocked;return false;}
            var job=new ProductionJob{port=port,ship=ship,index=index,supplies=ship?shipSupplyCosts[index]:structureSupplyCosts[index],alloy=ship?shipAlloyCosts[index]:structureAlloyCosts[index],duration=ship?shipTimes[index]:structureTimes[index]};
            job.remaining=job.duration;campaign.supplies-=job.supplies;campaign.alloy-=job.alloy;
            campaign.production.Add(job);notice=(ship?shopTypes[index].ToString():structureNames[index])+" queued.";SaveCampaign();return true;
        }
        void CancelProduction(ProductionJob job)
        {
            if(!campaign.production.Remove(job))return;
            campaign.supplies+=job.supplies;campaign.alloy+=job.alloy;notice="Production cancelled. Resources refunded.";SaveCampaign();
        }
        void TickProduction(float dt)
        {
            if(campaign.production==null)return;
            for(int port=0;port<4;port++)
            {
                var job=campaign.production.Find(j=>j.port==port);if(job==null)continue;
                if(!Friendly(islands[port])||Threatened(islands[port]))continue;
                job.remaining=Mathf.Max(0,job.remaining-dt*(LowPower(port)?.5f:1));
                if(job.remaining>0)continue;
                if(job.ship)
                {
                    if(FleetCount>=FleetCapacity||!DeployShip(job.index,islands[port]))continue;
                }
                else
                {
                    AccrueCampaign();campaign.structures[port*5+job.index]++;
                    if(StructureCount(port,job.index)==1)DrawBaseStructure(port,job.index);
                    notice=structureNames[job.index]+" construction complete.";
                }
                campaign.production.Remove(job);SaveCampaign();
            }
            if(rallyRing)
            {
                rallyRing.enabled=settingRally||(dashboardTab>0&&AvailablePorts().Count>0);
                if(rallyRing.enabled)
                {
                    var point=campaign.rallyPoints[settingRally?rallyPort:selectedIsland];
                    for(int i=0;i<33;i++){float a=i*Mathf.PI/16;rallyRing.SetPosition(i,point+new Vector3(Mathf.Cos(a)*14,1,Mathf.Sin(a)*14));}
                }
            }
        }
        bool HandleRallyInput(bool pressed)
        {
            if(!settingRally)return false;
            if(CombatInput.Down(UnityEngine.InputSystem.Key.Escape)||CombatInput.RightDown){settingRally=false;return true;}
            if(pressed&&!PointerOnUI)
            {
                var point=cameraRig.Ground(CombatInput.Pointer);
                point.x=Mathf.Clamp(point.x,-MapLimit+20,MapLimit-20);point.z=Mathf.Clamp(point.z,-MapLimit+20,MapLimit-20);
                campaign.rallyPoints[rallyPort]=ClearLand(point,12);settingRally=false;
                notice="Rally point set. New ships will move there.";SaveCampaign();
            }
            return true;
        }
        void DrawBaseStructure(int port,int kind)
        {
            float angle=kind*Mathf.PI*2/5;
            var point=islands[port].position+new Vector3(Mathf.Sin(angle)*38,11,Mathf.Cos(angle)*38);
            var root=new GameObject(structureNames[kind]);root.transform.position=point;baseVisuals.Add(root);
            if(models.TryGetValue(structureModels[kind],out var prefab))
            {
                var model=Instantiate(prefab,root.transform,false);var renderers=model.GetComponentsInChildren<Renderer>();
                if(renderers.Length>0)
                {
                    Bounds b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
                    float scale=15/Mathf.Max(.1f,Mathf.Max(b.size.x,b.size.z));model.transform.localScale*=scale;
                    model.transform.localPosition=new Vector3(point.x-b.center.x,point.y-b.min.y,point.z-b.center.z)*scale;
                }
                foreach(var collider in model.GetComponentsInChildren<Collider>())collider.enabled=false;
            }
            else
            {
                var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.transform.SetParent(root.transform,false);block.transform.localScale=new Vector3(12,12,12);block.GetComponent<Renderer>().sharedMaterial=friendlyMat;Destroy(block.GetComponent<Collider>());
            }
        }
    }
}
