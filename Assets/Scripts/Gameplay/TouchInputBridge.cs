using UnityEngine;

namespace Shouter.Gameplay
{
    public sealed class TouchInputBridge : MonoBehaviour
    {
        [SerializeField] private FirstPersonExplorer explorer;
        [SerializeField] private float moveRadius = 90f;
        [SerializeField] private float lookScale = 1.5f;
        private int moveFinger = -1;
        private int lookFinger = -1;
        private Vector2 moveOrigin;

        private void Awake()
        {
            if (!explorer) explorer = GetComponent<FirstPersonExplorer>();
        }


        private static bool IsTouchOnHudControl(Vector2 screenPosition)
        {
            return TouchHudLayout.IsPointOnControl(screenPosition);
        }

        private void Update()
        {
            if (!Application.isMobilePlatform || !explorer) return;
            if (TouchHudLayout.EditorOpen)
            {
                foreach (Touch editorTouch in Input.touches) TouchHudLayout.HandleTouch(editorTouch);
                return;
            }
            foreach (Touch touch in Input.touches)
            {
                if (touch.phase == TouchPhase.Began)
                {
                    if (TouchHudLayout.IsPointOnJoystick(touch.position) && moveFinger < 0)
                    {
                        moveFinger = touch.fingerId;
                        moveOrigin = touch.position;
                    }
                    else if (IsTouchOnHudControl(touch.position))
                    {
                        // HUD controls own their exact configurable hit rectangles.
                        continue;
                    }
                    else if (touch.position.x < Screen.width * 0.48f && moveFinger < 0)
                    {
                        moveFinger = touch.fingerId;
                        moveOrigin = touch.position;
                    }
                    else if (lookFinger < 0) lookFinger = touch.fingerId;
                }

                if (touch.fingerId == moveFinger)
                {
                    Vector2 delta = Vector2.ClampMagnitude((touch.position - moveOrigin) / moveRadius, 1f);
                    explorer.SetMoveInput(delta);
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        moveFinger = -1;
                        explorer.SetMoveInput(Vector2.zero);
                    }
                }
                else if (touch.fingerId == lookFinger)
                {
                    if (touch.phase == TouchPhase.Moved)
                        explorer.AddLookInput(touch.deltaPosition * lookScale);
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        lookFinger = -1;
                }
            }
        }
    }
}
