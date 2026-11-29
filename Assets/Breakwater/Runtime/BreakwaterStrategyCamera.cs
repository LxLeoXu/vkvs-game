using UnityEngine;

namespace BreakwaterKit
{
    /// <summary>
    /// Optional prototype RTS camera: mouse drag/scroll on desktop,
    /// single-finger pan and two-finger pinch on Android (legacy/both Input mode).
    /// Scene remains viewable without this component if the Input System is new-only.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class BreakwaterStrategyCamera : MonoBehaviour
    {
        public float panSpeed = 1.0f;
        public float pinchZoomSpeed = 0.07f;
        public float scrollZoomSpeed = 12f;
        public float minSize = 40f;
        public float maxSize = 260f;
        public Vector2 xBounds = new Vector2(-195, 195);
        public Vector2 zBounds = new Vector2(-220, 135);
        private Camera cam;
        private Vector2 previousMouse;

        void Awake() { cam = GetComponent<Camera>(); }

        private Vector3 PlanePoint(Vector2 screen)
        {
            Ray r = cam.ScreenPointToRay(screen);
            Plane plane = new Plane(Vector3.up, Vector3.zero);
            float d;
            return plane.Raycast(r, out d) ? r.GetPoint(d) : Vector3.zero;
        }

        private void MoveWithDrag(Vector2 before, Vector2 after)
        {
            transform.position += (PlanePoint(before) - PlanePoint(after)) * panSpeed;
        }

        private void ClampToMap()
        {
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x,xBounds.x,xBounds.y);
            p.z = Mathf.Clamp(p.z,zBounds.x,zBounds.y);
            transform.position = p;
        }

        void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (cam == null) return;
            if (Input.touchCount >= 2)
            {
                Touch a=Input.GetTouch(0), b=Input.GetTouch(1);
                float oldDist = Vector2.Distance(a.position-a.deltaPosition,b.position-b.deltaPosition);
                float newDist = Vector2.Distance(a.position,b.position);
                cam.orthographicSize = Mathf.Clamp(cam.orthographicSize -
                    (newDist-oldDist)*pinchZoomSpeed,minSize,maxSize);
            }
            else if (Input.touchCount==1)
            {
                Touch t=Input.GetTouch(0);
                if (t.phase == TouchPhase.Moved)
                    MoveWithDrag(t.position-t.deltaPosition,t.position);
            }
            else
            {
                Vector2 mouse = Input.mousePosition;
                if (Input.GetMouseButton(1)) MoveWithDrag(previousMouse,mouse);
                previousMouse=mouse;
                float scroll=Input.mouseScrollDelta.y;
                if (Mathf.Abs(scroll)>.01f)
                    cam.orthographicSize=Mathf.Clamp(cam.orthographicSize-
                        scroll*scrollZoomSpeed,minSize,maxSize);
            }
            ClampToMap();
#endif
        }
    }
}
