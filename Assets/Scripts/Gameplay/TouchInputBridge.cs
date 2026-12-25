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
            // Keep hit-testing mathematically identical to BodycamHUD.DrawTouchButtons.
            // Different DPI formulas or button dimensions make a press also become a
            // camera-look gesture, which is especially noticeable on high-density phones.
            float dpiScale = Screen.dpi > 0f ? Screen.dpi / 220f : 1f;
            float maxFitScale = Mathf.Max(1f, Screen.height / 300f);
            float scale = Mathf.Clamp(Mathf.Max(Screen.height / 560f, dpiScale),
                1f, Mathf.Min(1.65f, maxFitScale));

            Rect safe = Screen.safeArea;
            float margin = 22f * scale;
            float secondaryW = 104f * scale;
            float secondaryH = 66f * scale;
            float gap = 14f * scale;
            float fireSize = 142f * scale;
            float reloadSize = 86f * scale;
            float groupW = secondaryW + gap + fireSize;
            float groupH = reloadSize + gap + fireSize;
            float left = safe.xMax - margin - groupW;
            float top = Screen.height - safe.yMin - margin - groupH;
            float secondaryStackH = secondaryH * 3f + gap * 2f;
            float secondaryTop = top + (groupH - secondaryStackH) * 0.5f;

            // Convert Unity's bottom-left touch coordinates to OnGUI's top-left space.
            Vector2 guiPoint = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            Rect sprint = new Rect(left, secondaryTop, secondaryW, secondaryH);
            Rect crouch = new Rect(left, secondaryTop + secondaryH + gap, secondaryW, secondaryH);
            Rect ads = new Rect(left, secondaryTop + (secondaryH + gap) * 2f, secondaryW, secondaryH);
            Rect reload = new Rect(left + secondaryW + gap, top, reloadSize, reloadSize);
            Rect fire = new Rect(left + secondaryW + gap, top + reloadSize + gap, fireSize, fireSize);
            return sprint.Contains(guiPoint) || crouch.Contains(guiPoint) ||
                   ads.Contains(guiPoint) || reload.Contains(guiPoint) || fire.Contains(guiPoint);
        }

        private void Update()
        {
            if (!Application.isMobilePlatform || !explorer) return;
            foreach (Touch touch in Input.touches)
            {
                if (touch.phase == TouchPhase.Began)
                {
                    if (touch.position.x < Screen.width * 0.48f && moveFinger < 0)
                    {
                        moveFinger = touch.fingerId;
                        moveOrigin = touch.position;
                    }
                    else if (IsTouchOnHudControl(touch.position))
                    {
                        // HUD buttons own their exact hit rectangles; they must never
                        // be interpreted as camera-look gestures.
                        continue;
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
