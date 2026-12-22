using UnityEngine;
using UnityEngine.EventSystems;

namespace Shouter.Gameplay
{
    public sealed class TouchInputBridge : MonoBehaviour
    {
        [SerializeField] private FirstPersonExplorer explorer;
        [SerializeField] private float moveRadius = 90f;
        [SerializeField] private float lookScale = 0.16f;
        private int moveFinger = -1;
        private int lookFinger = -1;
        private Vector2 moveOrigin;

        private void Awake()
        {
            if (!explorer) explorer = GetComponent<FirstPersonExplorer>();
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
                    else if (touch.position.y < Screen.height * 0.30f &&
                             touch.position.x > Screen.width * 0.56f)
                    {
                        // Reserve the lower-right corner for the on-screen HUD buttons.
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
