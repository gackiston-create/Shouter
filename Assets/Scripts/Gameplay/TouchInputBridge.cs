using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using InputGyroscope = UnityEngine.InputSystem.Gyroscope;
using UnityEngine.InputSystem.EnhancedTouch;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class TouchInputBridge : MonoBehaviour
    {
        [SerializeField] private FirstPersonExplorer explorer;
        [SerializeField] private float moveRadius = 90f;
        [SerializeField] private bool gyroAimEnabled;
        [SerializeField] private float gyroSensitivity = 1f;
        private enum Owner { Move, Joystick, Look, Fire, Ads, Reload, Crouch, Sprint, LeanLeft, LeanRight, Editor, LayoutToggle, RangeReturn, Ui }
        private readonly Dictionary<int, Owner> owners = new Dictionary<int, Owner>(10);
        private readonly HashSet<int> seen = new HashSet<int>();
        private readonly List<int> stale = new List<int>(10);
        private readonly HashSet<int> fire = new HashSet<int>();
        private readonly HashSet<int> joystick = new HashSet<int>();
        private readonly HashSet<int> reload = new HashSet<int>();
        private readonly HashSet<int> ads = new HashSet<int>();
        private readonly HashSet<int> sprint = new HashSet<int>();
        private readonly HashSet<int> leanLeft = new HashSet<int>();
        private readonly HashSet<int> leanRight = new HashSet<int>();
        private int moveFinger = -1;
        private Vector2 moveOrigin;
        private bool crouchToggled;
        private float fireBufferUntil;
        private WeaponController weapon;
        private ShootingRangeSession range;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private ShouterTestBridge automationBridge;
#endif
        public bool HasMoveTouch => moveFinger >= 0;
        public Vector2 MoveOrigin => moveOrigin;
        public bool CrouchToggled => crouchToggled;
        public int OwnedTouchCount => owners.Count;
        public int ActiveMoveTouchCount => moveFinger >= 0 ? 1 : 0;
        public int ActiveJoystickTouchCount => joystick.Count;
        public int ActiveFireTouchCount => fire.Count;
        public int ActiveReloadTouchCount => reload.Count;
        public int ActiveAdsTouchCount => ads.Count;
        public int ActiveSprintTouchCount => sprint.Count;
        public int ActiveLeanLeftTouchCount => leanLeft.Count;
        public int ActiveLeanRightTouchCount => leanRight.Count;

        private void Awake()
        {
            if (!explorer) explorer = GetComponent<FirstPersonExplorer>();
            weapon = GetComponentInChildren<WeaponController>();
            range = GetComponent<ShootingRangeSession>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            automationBridge = GetComponent<ShouterTestBridge>();
#endif
        }
        private void OnEnable()
        {
            if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable();
            if (gyroAimEnabled && InputGyroscope.current != null) InputSystem.EnableDevice(InputGyroscope.current);
        }
        private void OnDisable()
        {
            if (EnhancedTouchSupport.enabled) EnhancedTouchSupport.Disable();
        }
        public void SetGyroAimEnabled(bool value)
        {
            gyroAimEnabled = value;
            if (InputGyroscope.current == null) return;
            if (value) InputSystem.EnableDevice(InputGyroscope.current);
            else InputSystem.DisableDevice(InputGyroscope.current);
        }
        public bool IsControlHeld(TouchHudLayout.ControlId id)
        {
            switch (id)
            {
                case TouchHudLayout.ControlId.Fire:
                case TouchHudLayout.ControlId.LeftFire: return fire.Count > 0;
                case TouchHudLayout.ControlId.Ads: return ads.Count > 0;
                case TouchHudLayout.ControlId.Sprint: return sprint.Count > 0 || (HasMoveTouch && explorer && explorer.MoveInput.y >= 0.92f);
                case TouchHudLayout.ControlId.Crouch: return crouchToggled;
                case TouchHudLayout.ControlId.LeanLeft: return leanLeft.Count > 0;
                case TouchHudLayout.ControlId.LeanRight: return leanRight.Count > 0;
                default: return false;
            }
        }
        private void Update()
        {
            if (!Application.isMobilePlatform || !explorer) return;
            if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable();
            seen.Clear();
            foreach (var touch in EnhancedTouch.activeTouches)
            {
                int id = touch.finger.index;
                seen.Add(id);
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    BeginTouch(id, touch.screenPosition);
                    continue;
                }
                if (!owners.TryGetValue(id, out Owner owner)) continue;
                if (owner == Owner.Editor)
                {
                    bool ended = touch.phase == UnityEngine.InputSystem.TouchPhase.Ended || touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                    TouchHudLayout.HandleTouch(id, touch.screenPosition, false,
                        touch.phase == UnityEngine.InputSystem.TouchPhase.Moved, ended);
                    if (ended) EndTouch(id);
                    continue;
                }
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved)
                    UpdateTouch(id, owner, touch.screenPosition, touch.delta);
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                    touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled) EndTouch(id);
            }
            stale.Clear();
            foreach (var pair in owners) if (!seen.Contains(pair.Key)) stale.Add(pair.Key);
            for (int i = 0; i < stale.Count; i++) EndTouch(stale[i]);

            if (fire.Count > 0 || Time.unscaledTime <= fireBufferUntil) weapon?.RequestFire();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!automationBridge || !automationBridge.HasAutomationAimOverride)
                weapon?.SetAimingInput(ads.Count > 0);
#else
            weapon?.SetAimingInput(ads.Count > 0);
#endif
            explorer.SetSprintInput(sprint.Count > 0 || (HasMoveTouch && explorer.MoveInput.y >= 0.92f));
            explorer.SetCrouchInput(crouchToggled);
            explorer.SetLeanInput(leanRight.Count > 0 ? 1f : leanLeft.Count > 0 ? -1f : 0f);
            if (gyroAimEnabled && InputGyroscope.current != null)
            {
                Vector3 angular = InputGyroscope.current.angularVelocity.ReadValue();
                explorer.AddTouchLookDegrees(new Vector2(angular.y, -angular.x) *
                    (Mathf.Rad2Deg * gyroSensitivity * Time.unscaledDeltaTime));
            }
        }
        private void BeginTouch(int id, Vector2 position)
        {
            if (owners.ContainsKey(id)) return;
            Vector2 gui = new Vector2(position.x, Screen.height - position.y);
            if (range && range.IsActive && IsRangeReturnPoint(gui))
            {
                owners[id] = Owner.RangeReturn;
                range.ReturnToEditor();
                return;
            }
            if (TouchHudLayout.EditorOpen)
            {
                owners[id] = Owner.Editor;
                TouchHudLayout.HandleTouch(id, position, true, false, false);
                return;
            }
            if (IsLayoutTogglePoint(gui))
            {
                owners[id] = Owner.LayoutToggle;
                TouchHudLayout.ToggleEditor();
                return;
            }
            TouchHudLayout.ControlId? control = TouchHudLayout.GetControlAtScreenPoint(position);
            if (control.HasValue)
            {
                switch (control.Value)
                {
                    case TouchHudLayout.ControlId.Joystick: StartMove(id, position, true); return;
                    case TouchHudLayout.ControlId.Fire:
                    case TouchHudLayout.ControlId.LeftFire:
                        owners[id] = Owner.Fire; fire.Add(id); fireBufferUntil = Time.unscaledTime + 0.15f; return;
                    case TouchHudLayout.ControlId.Ads: owners[id] = Owner.Ads; ads.Add(id); return;
                    case TouchHudLayout.ControlId.Reload: owners[id] = Owner.Reload; reload.Add(id); weapon?.RequestReload(); return;
                    case TouchHudLayout.ControlId.Crouch: owners[id] = Owner.Crouch; crouchToggled = !crouchToggled; return;
                    case TouchHudLayout.ControlId.Sprint: owners[id] = Owner.Sprint; sprint.Add(id); return;
                    case TouchHudLayout.ControlId.LeanLeft: owners[id] = Owner.LeanLeft; leanLeft.Add(id); return;
                    case TouchHudLayout.ControlId.LeanRight: owners[id] = Owner.LeanRight; leanRight.Add(id); return;
                    default: owners[id] = Owner.Ui; return;
                }
            }
            if (position.x < Screen.width * 0.48f) { StartMove(id, position, false); return; }
            owners[id] = Owner.Look;
        }
        private void StartMove(int id, Vector2 position, bool fromJoystick)
        {
            if (moveFinger >= 0) { owners[id] = Owner.Ui; return; }
            moveFinger = id;
            moveOrigin = position;
            owners[id] = fromJoystick ? Owner.Joystick : Owner.Move;
            if (fromJoystick) joystick.Add(id);
            explorer.SetMoveInput(Vector2.zero);
        }
        private void UpdateTouch(int id, Owner owner, Vector2 position, Vector2 delta)
        {
            if ((owner == Owner.Move || owner == Owner.Joystick) && id == moveFinger)
            {
                explorer.SetMoveInput(Vector2.ClampMagnitude((position - moveOrigin) / moveRadius, 1f));
                return;
            }
            if (owner == Owner.Look || owner == Owner.Fire) ApplyTouchLook(delta);
        }
        private void ApplyTouchLook(Vector2 delta)
        {
            float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
            float pxPerCm = dpi / 2.54f;
            float degreesPerCm = weapon && weapon.IsAiming ? 10f : 20f;
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            float speedCurve = Mathf.Lerp(0.6f, 1.4f, Mathf.Clamp01(delta.magnitude / dt / 1800f));
            explorer.AddTouchLookDegrees(delta * (degreesPerCm / pxPerCm * speedCurve));
        }
        private void EndTouch(int id)
        {
            if (!owners.TryGetValue(id, out Owner owner)) return;
            owners.Remove(id);
            switch (owner)
            {
                case Owner.Move:
                case Owner.Joystick:
                    joystick.Remove(id);
                    if (moveFinger == id) { moveFinger = -1; explorer.SetMoveInput(Vector2.zero); }
                    break;
                case Owner.Fire: fire.Remove(id); break;
                case Owner.Reload: reload.Remove(id); break;
                case Owner.Ads: ads.Remove(id); break;
                case Owner.Sprint: sprint.Remove(id); break;
                case Owner.LeanLeft: leanLeft.Remove(id); break;
                case Owner.LeanRight: leanRight.Remove(id); break;
                case Owner.Editor: TouchHudLayout.HandleTouch(id, Vector2.zero, false, false, true); break;
            }
        }
        private static bool IsLayoutTogglePoint(Vector2 p)
        {
            float dpi = Screen.dpi > 0f ? Screen.dpi / 220f : 1f;
            float scale = Mathf.Clamp(Mathf.Max(Screen.height / 560f, dpi), 1f, Mathf.Min(1.65f, Mathf.Max(1f, Screen.height / 300f)));
            return new Rect(Screen.width - 112f * scale, 18f * scale, 94f * scale, 34f * scale).Contains(p);
        }
        private static bool IsRangeReturnPoint(Vector2 p)
        {
            float dpi = Screen.dpi > 0f ? Screen.dpi / 220f : 1f;
            float scale = Mathf.Clamp(Mathf.Max(Screen.height / 560f, dpi), 1f, Mathf.Min(1.65f, Mathf.Max(1f, Screen.height / 300f)));
            return new Rect(Screen.width * 0.5f - 160f * scale, 18f * scale, 320f * scale, 40f * scale).Contains(p);
        }
    }
}