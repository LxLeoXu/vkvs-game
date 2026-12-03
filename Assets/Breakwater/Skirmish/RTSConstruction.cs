using UnityEngine;

namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        bool StartConstruction(int team,RTSKind kind,Vector3 position)
        {
            if(kind<=RTSKind.Headquarters||kind>RTSKind.Turret||Locked(team,kind)!=""||!ValidPlacement(team,position))return false;
            teams[team].credits-=Costs[(int)kind];
            var site=Spawn(kind,team,position);
            site.constructionTotal=site.constructionLeft=Times[(int)kind];site.hp=site.maxHp*.2f;
            site.visual.localScale=new Vector3(1,.15f,1);
            site.scaffold=new GameObject("Construction frame");site.scaffold.transform.SetParent(site.transform,false);
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
            {
                Detail(site.scaffold.transform,"Scaffold post",PrimitiveType.Cube,new Vector3(x*23,10,z*23),new Vector3(1,20,1),oreVisual);
                Detail(site.scaffold.transform,"Scaffold crossbeam",PrimitiveType.Cube,new Vector3(0,10+x*7,z*23),new Vector3(47,1,1),steelVisual);
                Detail(site.scaffold.transform,"Scaffold side",PrimitiveType.Cube,new Vector3(x*23,10+z*7,0),new Vector3(1,1,47),steelVisual);
            }
            if(team==0)Select(site);
            return true;
        }
        void TickConstruction(RTSActor site,float dt)
        {
            float built=Mathf.Min(site.constructionLeft,dt*(Powered(site.team)?1:.5f));
            site.constructionLeft-=built;
            site.hp=Mathf.Min(site.maxHp,site.hp+site.maxHp*.8f*built/site.constructionTotal);
            float progress=1-site.constructionLeft/site.constructionTotal;
            site.visual.localScale=new Vector3(1,Mathf.Lerp(.15f,1,progress),1);
            if(site.Constructing)return;
            site.visual.localScale=Vector3.one;if(site.scaffold)Destroy(site.scaffold);
            if(site.kind==RTSKind.Refinery&&ShipCount(site.team)<40&&FindLaunch(site,out var launch))Spawn(RTSKind.Harvester,site.team,launch);
            if(site.team==0)notice=Names[(int)site.kind]+" complete.";
        }
        void CancelConstruction(RTSActor site)
        {
            if(!site.Constructing||!site.Alive)return;
            teams[site.team].credits+=Mathf.FloorToInt(Costs[(int)site.kind]*site.constructionLeft/site.constructionTotal);
            site.hp=0;site.gameObject.SetActive(false);selected.Remove(site);
        }
        void DrawConstructionSites()
        {
            foreach(var site in actors)if(site.Alive&&site.team==0&&site.Constructing)
            {
                if(Button(Names[(int)site.kind]+" / "+Mathf.RoundToInt((1-site.constructionLeft/site.constructionTotal)*100)+"%"))
                {Select(site);focus=site.transform.position;}
            }
        }
    }
}
