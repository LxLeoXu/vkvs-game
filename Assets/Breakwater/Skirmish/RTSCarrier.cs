using System.Collections.Generic;
using UnityEngine;

namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        sealed class CarrierFlight
        {
            public RTSActor carrier,target;
            public GameObject plane;
            public Renderer[] renderers;
            public bool returning;
            public int slot;
        }
        readonly List<CarrierFlight> carrierFlights=new List<CarrierFlight>();

        void LaunchCarrierStrike(RTSActor carrier,RTSActor target)
        {
            if(carrierFlights.Exists(f=>f.carrier==carrier))return;
            carrier.shotClock=carrier.cooldown;
            for(int i=0;i<3;i++)
            {
                var plane=new GameObject("Carrier strike aircraft");
                plane.transform.position=carrier.transform.position+Vector3.up*12+carrier.transform.right*((i-1)*4);
                plane.transform.rotation=carrier.transform.rotation;
                if(models.TryGetValue("BW_Air_Skyray_Fighter",out var prefab))
                {
                    var model=Instantiate(prefab,plane.transform,false);
                    var renderers=model.GetComponentsInChildren<Renderer>();
                    if(renderers.Length>0)
                    {
                        var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                        float scale=7/Mathf.Max(.1f,Mathf.Max(bounds.size.x,bounds.size.z));
                        var offset=plane.transform.InverseTransformPoint(bounds.center);
                        model.transform.localScale*=scale;model.transform.localPosition=-offset*scale;
                    }
                    foreach(var collider in model.GetComponentsInChildren<Collider>())collider.enabled=false;
                }
                else
                {
                    Detail(plane.transform,"Fuselage",PrimitiveType.Capsule,Vector3.zero,new Vector3(1,1,6),steelVisual);
                    Detail(plane.transform,"Wings",PrimitiveType.Cube,Vector3.zero,new Vector3(7,.3f,2),deckVisual);
                }
                carrierFlights.Add(new CarrierFlight{carrier=carrier,target=target,plane=plane,renderers=plane.GetComponentsInChildren<Renderer>(),slot=i});
            }
        }

        void TickCarrierFlights(float dt)
        {
            for(int i=carrierFlights.Count-1;i>=0;i--)
            {
                var flight=carrierFlights[i];
                if(!flight.carrier||!flight.carrier.Alive)
                {Destroy(flight.plane);carrierFlights.RemoveAt(i);continue;}
                if(!flight.returning&&!CanSee(flight.carrier.team,flight.target))flight.returning=true;
                var destination=flight.returning?flight.carrier.transform.position+Vector3.up*12:flight.target.transform.position+Vector3.up*(18+flight.slot*3);
                var direction=destination-flight.plane.transform.position;
                if(direction.sqrMagnitude>.01f)flight.plane.transform.rotation=Quaternion.RotateTowards(flight.plane.transform.rotation,Quaternion.LookRotation(direction),240*dt);
                flight.plane.transform.position=Vector3.MoveTowards(flight.plane.transform.position,destination,150*dt);
                bool visible=flight.carrier.team==0||InVision(0,flight.plane.transform.position);
                foreach(var renderer in flight.renderers)renderer.enabled=visible;
                if(Vector3.Distance(flight.plane.transform.position,destination)>2)continue;
                if(flight.returning){Destroy(flight.plane);carrierFlights.RemoveAt(i);continue;}
                var target=flight.target;
                if(CanSee(flight.carrier.team,target))
                {
                    if(visible&&CanSee(0,target))
                    {
                        var tracer=NewLine("Aircraft strike",beam,.7f,2);
                        tracer.SetPositions(new[]{flight.plane.transform.position,target.transform.position+Vector3.up*5});Destroy(tracer.gameObject,.15f);
                    }
                    ApplyWeaponDamage(target,flight.carrier.damage/3,flight.plane.transform.position);
                }
                flight.returning=true;
            }
        }
    }
}
