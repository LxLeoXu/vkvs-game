using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace Breakwater.Base {
 [RequireComponent(typeof(Camera))]
 public sealed class NavalBaseCamera:MonoBehaviour {
  public Vector3 focus=new Vector3(0,0,35); public float size=235,yaw=25;
  public bool Tap {get;private set;} public Vector2 Pointer {get;private set;}
  public bool PointerOnUI=>Pointer.x>Screen.width*.78f||Pointer.y<Screen.height*.075f;
  Camera view;Vector2 start,last;bool down,dragged;float pinch;
  public static Vector3 Ground(Camera c,Vector2 p){var ray=c.ScreenPointToRay(p);return new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float d)?ray.GetPoint(d):Vector3.zero;}
  void Awake(){view=GetComponent<Camera>();view.orthographic=true;view.orthographicSize=size;Apply(true);}
  void Apply(bool instant=false){focus.x=Mathf.Clamp(focus.x,-180,180);focus.z=Mathf.Clamp(focus.z,-135,185);size=Mathf.Clamp(size,30,240);var rotation=Quaternion.Euler(53,yaw,0);var position=focus-rotation*Vector3.forward*400;float t=instant?1:1-Mathf.Exp(-12*Time.unscaledDeltaTime);transform.position=Vector3.Lerp(transform.position,position,t);transform.rotation=Quaternion.Slerp(transform.rotation,rotation,t);view.orthographicSize=Mathf.Lerp(view.orthographicSize,size,t);}
  void Update(){Tap=false;Vector2 movement=Vector2.zero;float scroll=0,rotate=0;bool held=false,right=false;int fingers=0;Vector2 second=Vector2.zero;
 #if ENABLE_INPUT_SYSTEM
   if(Mouse.current!=null){Pointer=Mouse.current.position.ReadValue();held=Mouse.current.leftButton.isPressed;right=Mouse.current.rightButton.isPressed||Mouse.current.middleButton.isPressed;scroll=Mouse.current.scroll.ReadValue().y/120f;}
   if(Keyboard.current!=null){var k=Keyboard.current;movement=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));rotate=(k.eKey.isPressed?1:0)-(k.qKey.isPressed?1:0);if(k.rKey.wasPressedThisFrame){focus=new Vector3(0,0,35);size=235;yaw=25;}}
   if(Touchscreen.current!=null)foreach(var t in Touchscreen.current.touches)if(t.press.isPressed){if(fingers==0)Pointer=t.position.ReadValue();if(fingers==1)second=t.position.ReadValue();fingers++;}if(fingers>0)held=true;
 #else
   Pointer=Input.mousePosition;held=Input.GetMouseButton(0);right=Input.GetMouseButton(1)||Input.GetMouseButton(2);scroll=Input.mouseScrollDelta.y;movement=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));rotate=(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0);if(Input.GetKeyDown(KeyCode.R)){focus=new Vector3(0,0,35);size=235;yaw=25;}fingers=Input.touchCount;if(fingers>0){Pointer=Input.GetTouch(0).position;held=true;}if(fingers>1)second=Input.GetTouch(1).position;
 #endif
   bool active=held||right;
   if(active&&!down){start=last=Pointer;dragged=PointerOnUI;}
   if(fingers>1){float distance=Vector2.Distance(Pointer,second);if(pinch>0&&!PointerOnUI)size*=Mathf.Clamp(pinch/Mathf.Max(distance,1),.8f,1.2f);pinch=distance;dragged=true;}else pinch=0;
   if(active&&down&&fingers<2&&!PointerOnUI){if(Vector2.Distance(start,Pointer)>9)dragged=true;if(right||(fingers==1&&dragged)){focus+=Ground(view,last)-Ground(view,Pointer);dragged=true;}}
   if(!active&&down&&!dragged&&!PointerOnUI)Tap=true;
   if(!PointerOnUI)size*=Mathf.Exp(-scroll*.12f);
   var forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;var side=Quaternion.Euler(0,yaw,0)*Vector3.right;focus+=(side*movement.x+forward*movement.y)*size*.65f*Time.unscaledDeltaTime;yaw+=rotate*55*Time.unscaledDeltaTime;
   last=Pointer;down=active;Apply();
  }
 }
}
