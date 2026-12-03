using System.Collections.Generic;
using UnityEngine;

namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        sealed class CombatEffect
        {
            public GameObject root;
            public Vector3 position;
            public float age,lifetime;
            public bool alwaysVisible,building,aircraft;
            public Transform wreck;
            public Vector3 wreckScale;
            public LineRenderer ripple;
            public readonly List<EffectPiece> pieces=new List<EffectPiece>();
        }
        sealed class EffectPiece
        {
            public Transform transform;
            public Vector3 origin,velocity,scale,spin;
            public float delay,lifetime,gravity;
            public bool smoke;
        }
        readonly List<CombatEffect> combatEffects=new List<CombatEffect>();
        Material effectFlame,effectFlash,effectSmoke;

        void ApplyWeaponDamage(RTSActor target,float damage,Vector3 origin)
        {
            if(!target||!target.Alive||target.kind==RTSKind.Airfield)return;
            bool visible=CanSee(0,target);
            target.hp=Mathf.Max(0,target.hp-damage);
            if(visible)CreateCombatEffect(target,!target.Alive,damage,origin);
            if(target.Alive)return;
            target.gameObject.SetActive(false);selected.Remove(target);
            if(target.team==0)notice=Names[(int)target.kind]+" destroyed!";
            if(target.kind==RTSKind.PatrolPlane)RemoveDestroyedPatrol(target);
        }

        void AddEffectPiece(CombatEffect effect,string name,PrimitiveType shape,Vector3 origin,Vector3 scale,Vector3 velocity,Material material,float life,float delay=0,float gravity=0,bool smoke=false)
        {
            var go=Detail(effect.root.transform,name,shape,origin,scale,material);
            go.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            effect.pieces.Add(new EffectPiece{transform=go.transform,origin=origin,scale=scale,velocity=velocity,lifetime=life,delay=delay,gravity=gravity,smoke=smoke,spin=Random.insideUnitSphere*180});
        }

        void CreateCombatEffect(RTSActor target,bool destroyed,float damage,Vector3 origin)
        {
            if(!effectFlame)
            {
                effectFlame=Mat("Explosion orange",new Color(1,.32f,.035f));
                effectFlash=Mat("Impact white-hot",new Color(1,.92f,.62f));
                effectSmoke=Surface("Explosion smoke",new Color(.14f,.16f,.18f));
                visualMaterials.Add(effectFlame);visualMaterials.Add(effectFlash);
            }
            // Bound transient geometry during large fleet battles.
            if(combatEffects.Count>=48){Destroy(combatEffects[0].root);combatEffects.RemoveAt(0);}
            var effect=new CombatEffect{root=new GameObject(destroyed?"Destruction":"Impact"),position=target.transform.position,lifetime=destroyed?5:1.5f,alwaysVisible=target.team==0||target.Building,building=target.Building,aircraft=target.kind==RTSKind.PatrolPlane};
            effect.root.transform.position=effect.position;combatEffects.Add(effect);
            float size=destroyed?(target.Building?14:Mathf.Max(8,target.radius)):Mathf.Clamp(Mathf.Sqrt(damage)*.6f,1.5f,5);
            var offset=destroyed?Vector3.up*6:(origin-target.transform.position).normalized*Mathf.Min(target.radius*.5f,8)+Vector3.up*5;
            AddEffectPiece(effect,"Impact flash",PrimitiveType.Sphere,offset,Vector3.one*size,Vector3.zero,effectFlash,.16f);
            AddEffectPiece(effect,"Fireball",PrimitiveType.Sphere,offset,Vector3.one*size*1.3f,Vector3.up*2,effectFlame,destroyed?.7f:.3f,.04f);
            int count=destroyed?10:4;
            for(int i=0;i<count;i++)
            {
                var velocity=Random.insideUnitSphere*(destroyed?20:9);velocity.y=Mathf.Abs(velocity.y)+5;
                AddEffectPiece(effect,destroyed?"Debris":"Spark",PrimitiveType.Cube,offset,Vector3.one*(destroyed?Random.Range(.7f,2):.35f),velocity,destroyed?steelVisual:effectFlash,destroyed?2.3f:.5f,0,18);
            }
            for(int i=0;i<(destroyed?8:2);i++)
                AddEffectPiece(effect,"Smoke",PrimitiveType.Sphere,offset+Random.insideUnitSphere*size*.35f,Vector3.one*size*.6f,new Vector3(Random.Range(-2f,2f),destroyed?7:4,Random.Range(-2f,2f)),effectSmoke,destroyed?3.5f:1.1f,.12f+i*.12f,0,true);
            if(!destroyed)return;
            // Keep a render-only copy: the destroyed actor and its hitboxes disappear immediately.
            effect.wreck=Instantiate(target.visual,effect.root.transform,false);
            effect.wreck.gameObject.SetActive(true);
            effect.wreck.localPosition=Vector3.zero;effect.wreck.localRotation=target.transform.rotation;
            effect.wreckScale=effect.wreck.localScale;
            foreach(var collider in effect.wreck.GetComponentsInChildren<Collider>())collider.enabled=false;
            if(effect.aircraft)return;
            effect.ripple=NewLine(target.Building?"Collapse splash":"Sinking wake",foamVisual,1,65);
            effect.ripple.transform.SetParent(effect.root.transform,false);effect.ripple.useWorldSpace=false;
        }

        void TickCombatEffects(float dt)
        {
            for(int i=combatEffects.Count-1;i>=0;i--)
            {
                var effect=combatEffects[i];effect.age+=dt;
                if(effect.age>=effect.lifetime){Destroy(effect.root);combatEffects.RemoveAt(i);continue;}
                effect.root.SetActive(effect.alwaysVisible||InVision(0,effect.position));
                foreach(var piece in effect.pieces)
                {
                    float age=effect.age-piece.delay,t=Mathf.Clamp01(age/piece.lifetime);
                    piece.transform.gameObject.SetActive(age>=0&&age<piece.lifetime);
                    if(age<0||age>=piece.lifetime)continue;
                    piece.transform.localPosition=piece.origin+piece.velocity*age-Vector3.up*(piece.gravity*age*age*.5f);
                    float scale=piece.smoke?Mathf.Lerp(.6f,2.8f,t)*Mathf.Clamp01((1-t)*4):Mathf.Clamp01((1-t)*4);
                    piece.transform.localScale=piece.scale*scale;
                    if(!piece.smoke)piece.transform.Rotate(piece.spin*dt,Space.Self);
                }
                if(effect.wreck)
                {
                    float t=Mathf.Clamp01(effect.age/4);
                    effect.wreck.localPosition=Vector3.down*(effect.aircraft?8*effect.age*effect.age:(effect.building?20:14)*t);
                    if(effect.building)effect.wreck.localScale=new Vector3(effect.wreckScale.x,effect.wreckScale.y*(1-t*.9f),effect.wreckScale.z);
                    else effect.wreck.Rotate(new Vector3(3,0,11)*dt,Space.Self);
                }
                if(effect.ripple)
                {
                    float radius=8+effect.age*10;effect.ripple.startWidth=effect.ripple.endWidth=Mathf.Max(.02f,1-effect.age/5);
                    for(int j=0;j<=64;j++){float angle=j*Mathf.PI/32;effect.ripple.SetPosition(j,new Vector3(Mathf.Sin(angle)*radius,.65f,Mathf.Cos(angle)*radius));}
                }
            }
        }
    }
}
