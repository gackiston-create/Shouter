using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class BodycamHUD : MonoBehaviour
    {
        [SerializeField] private FirstPersonExplorer explorer;
        private WeaponController weapon;
        private BodycamCameraEffects cameraEffects;
        private CombatTarget hostile;
        private Texture2D pixel;
        private Texture2D recDot;
        private Texture2D joystickRing;
        private Texture2D roundedButtonTexture;
        private Texture2D circularButtonTexture;
        private GUIStyle label;
        private GUIStyle small;
        private GUIStyle button;
        private GUIStyle fireButton;
        private GUIStyle reloadButton;
        private GUIStyle centered;
        private bool crouchToggle;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private ShouterTestBridge automationBridge;
#endif

        private void Awake()
        {
            if (!explorer) explorer = GetComponent<FirstPersonExplorer>();
            weapon = GetComponentInChildren<WeaponController>();
            cameraEffects = GetComponentInChildren<BodycamCameraEffects>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            automationBridge = GetComponent<ShouterTestBridge>();
#endif
            hostile = FindFirstObjectByType<CombatTarget>();
            pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            pixel.SetPixel(0, 0, Color.white);
            pixel.Apply(false, true);
            recDot = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float dx = x - 7.5f;
                float dy = y - 7.5f;
                recDot.SetPixel(x, y, dx * dx + dy * dy <= 49f ? Color.white : Color.clear);
            }
            recDot.Apply(false, true);
            joystickRing = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float dx = x - 31.5f;
                float dy = y - 31.5f;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                bool ring = radius >= 27f && radius <= 31f;
                joystickRing.SetPixel(x, y, ring ? Color.white : Color.clear);
            }
            joystickRing.Apply(false, true);
            roundedButtonTexture = CreateRoundedButtonTexture();
            circularButtonTexture = CreateCircularButtonTexture();
        }

        private void OnDestroy()
        {
            if (pixel) Destroy(pixel);
            if (recDot) Destroy(recDot);
            if (joystickRing) Destroy(joystickRing);
            if (roundedButtonTexture) Destroy(roundedButtonTexture);
            if (circularButtonTexture) Destroy(circularButtonTexture);
        }

        private void OnGUI()
        {
            if (!explorer || !pixel) return;
            // Scale for both render resolution and physical touch density. A
            // resolution-only scale made controls too small on high-DPI phones.
            // Base the HUD on the short screen edge, not the long landscape width.
            // This keeps labels and touch targets readable on wide phones and tablets.
            float dpiScale = Screen.dpi > 0f ? Screen.dpi / 220f : 1f;
            float maxFitScale = Mathf.Max(1f, Screen.height / 300f);
            float scale = Mathf.Clamp(Mathf.Max(Screen.height / 560f, dpiScale),
                1f, Mathf.Min(1.65f, maxFitScale));
            EnsureStyles(scale);

            DrawRect(new Rect(0, 0, Screen.width, 9f * scale), new Color(0f, 0f, 0f, 0.72f));
            DrawRect(new Rect(0, Screen.height - 10f * scale, Screen.width, 10f * scale), new Color(0f, 0f, 0f, 0.72f));
            DrawRect(new Rect(0, 0, 7f * scale, Screen.height), new Color(0f, 0f, 0f, 0.42f));
            DrawRect(new Rect(Screen.width - 7f * scale, 0, 7f * scale, Screen.height), new Color(0f, 0f, 0f, 0.42f));

            DrawRecordingIndicator(scale);
            DrawObjective(scale);
            DrawPlayerHealth(scale);

            if (Application.isMobilePlatform)
            {
                DrawTouchButtons(scale);
                Rect layoutButton = new Rect(Screen.width - 112f * scale, 18f * scale, 94f * scale, 34f * scale);
                if (GUI.Button(layoutButton, "LAYOUT", button)) TouchHudLayout.ToggleEditor();
                TouchHudLayout.DrawEditor();
            }
            else
                DrawPrompt(new Rect(Screen.width * 0.5f - 150f * scale,
                    Screen.height * 0.5f + 36f * scale, 300f * scale, 28f * scale),
                    "LMB  /  FIRE          R  /  RELOAD", scale);
        }

        private void EnsureStyles(float scale)
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(17f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.9f, 0.94f, 0.96f) }
            };
            small = new GUIStyle(label)
            {
                fontSize = Mathf.RoundToInt(11f * scale),
                fontStyle = FontStyle.Normal
            };
            centered = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(13f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white },
                hover = { textColor = Color.white },
                active = { textColor = Color.white },
                border = new RectOffset(14, 14, 14, 14),
                padding = new RectOffset(8, 8, 4, 4)
            };
            if (roundedButtonTexture)
            {
                button.normal.background = roundedButtonTexture;
                button.hover.background = roundedButtonTexture;
                button.active.background = roundedButtonTexture;
                button.focused.background = roundedButtonTexture;
            }

            fireButton = new GUIStyle(button)
            {
                fontSize = Mathf.RoundToInt(14f * scale),
                alignment = TextAnchor.MiddleCenter
            };
            reloadButton = new GUIStyle(button)
            {
                fontSize = Mathf.RoundToInt(11f * scale),
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            if (circularButtonTexture)
            {
                fireButton.normal.background = circularButtonTexture;
                fireButton.hover.background = circularButtonTexture;
                fireButton.active.background = circularButtonTexture;
                fireButton.focused.background = circularButtonTexture;
                reloadButton.normal.background = circularButtonTexture;
                reloadButton.hover.background = circularButtonTexture;
                reloadButton.active.background = circularButtonTexture;
                reloadButton.focused.background = circularButtonTexture;
            }
        }


        private static Texture2D CreateRoundedButtonTexture()
        {
            const int size = 64;
            const float radius = 12f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "HUD Rounded Button",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x - 31.5f) - (32f - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(y - 31.5f) - (32f - radius), 0f);
                float distanceSquared = dx * dx + dy * dy;
                if (distanceSquared > radius * radius) continue;
                bool edge = distanceSquared > (radius - 2f) * (radius - 2f);
                pixels[y * size + x] = edge
                    ? new Color(0.72f, 0.78f, 0.82f, 1f)
                    : Color.white;
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }


        private static Texture2D CreateCircularButtonTexture()
        {
            const int size = 64;
            const float radius = 30f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "HUD Circular Button",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - 31.5f;
                float dy = y - 31.5f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                if (distance > radius) continue;
                pixels[y * size + x] = distance > radius - 2f
                    ? new Color(0.72f, 0.78f, 0.82f, 1f)
                    : Color.white;
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void DrawRecordingIndicator(float scale)
        {
            float alpha = 0.68f + 0.32f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.4f));
            Color red = new Color(0.94f, 0.08f, 0.07f, alpha);
            float dot = 9f * scale;
            Color previous = GUI.color;
            GUI.color = red;
            GUI.DrawTexture(new Rect(25f * scale, 24f * scale, dot, dot), recDot);
            GUI.color = previous;
            string recordingText = cameraEffects && cameraEffects.RecordingStopped ? "REC STOPPED" : "REC";
            GUI.Label(new Rect(41f * scale, 17f * scale, 150f * scale, 24f * scale), recordingText, label);
            GUI.Label(new Rect(25f * scale, 42f * scale, 260f * scale, 20f * scale),
                "UNIT 01  |  " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), small);
        }

        private void DrawObjective(float scale)
        {
            float center = Screen.width * 0.5f;
            int enemiesLeft = hostile && !hostile.IsDefeated ? 1 : 0;
            string targetState = enemiesLeft == 0 ? "AREA CLEAR" : "HOSTILE CONTACT";

            GUI.Label(new Rect(center - 220f * scale, 14f * scale, 440f * scale, 24f * scale),
                "NEUTRALIZE FIELD OPERATOR", centered);
            GUI.Label(new Rect(center - 220f * scale, 36f * scale, 440f * scale, 22f * scale),
                targetState + "  |  ENEMIES " + enemiesLeft.ToString("00") +
                "  |  " + FormatClock(Time.timeSinceLevelLoad), centered);
        }

        private void DrawPlayerHealth(float scale)
        {
            var vitals = explorer.GetComponent<PlayerVitals>();
            if (!vitals) return;

            float right = Screen.width - 26f * scale;
            float x = right - 150f * scale;
            float y = 62f * scale;

            GUI.Label(new Rect(x, y, 150f * scale, 22f * scale),
                vitals.IsDown ? "OPERATOR DOWN" : "HP  " + Mathf.CeilToInt(vitals.Health) + "%", small);
        }

        private void DrawTouchButtons(float scale)
        {
            TouchHudLayout.Ensure();
            if (TouchHudLayout.EditorOpen) return;
            Color previous = GUI.color;
            Rect stick = TouchHudLayout.GetRect(TouchHudLayout.ControlId.Joystick);
            GUI.color = new Color(0.82f, 0.9f, 0.95f, 0.24f * TouchHudLayout.GlobalOpacity);
            GUI.DrawTexture(stick, joystickRing);
            Vector2 stickOffset = explorer.MoveInput * (stick.width * 0.27f);
            float knobSize = stick.width * 0.27f;
            Rect knob = new Rect(stick.center.x + stickOffset.x - knobSize * 0.5f,
                stick.center.y - stickOffset.y - knobSize * 0.5f, knobSize, knobSize);
            GUI.color = new Color(0.92f, 0.96f, 1f, 0.58f * TouchHudLayout.GlobalOpacity);
            GUI.DrawTexture(knob, recDot);

            Color oldBackground = GUI.backgroundColor;
            if (TouchHudLayout.IsVisible(TouchHudLayout.ControlId.Sprint))
            {
                Rect r = TouchHudLayout.GetRect(TouchHudLayout.ControlId.Sprint);
                GUI.color = new Color(1f, 1f, 1f, TouchHudLayout.GetAlpha(TouchHudLayout.ControlId.Sprint));
                GUI.backgroundColor = new Color(0.10f, 0.16f, 0.21f, 1f);
                explorer.SetSprintInput(GUI.RepeatButton(r, "SPRINT", button));
            }
            if (TouchHudLayout.IsVisible(TouchHudLayout.ControlId.Crouch))
            {
                Rect r = TouchHudLayout.GetRect(TouchHudLayout.ControlId.Crouch);
                GUI.color = new Color(1f, 1f, 1f, TouchHudLayout.GetAlpha(TouchHudLayout.ControlId.Crouch));
                GUI.backgroundColor = new Color(0.10f, 0.16f, 0.21f, 1f);
                if (GUI.Button(r, crouchToggle ? "STAND" : "CROUCH", button)) crouchToggle = !crouchToggle;
                explorer.SetCrouchInput(crouchToggle);
            }
            if (TouchHudLayout.IsVisible(TouchHudLayout.ControlId.Ads))
            {
                Rect r = TouchHudLayout.GetRect(TouchHudLayout.ControlId.Ads);
                GUI.color = new Color(1f, 1f, 1f, TouchHudLayout.GetAlpha(TouchHudLayout.ControlId.Ads));
                GUI.backgroundColor = new Color(0.10f, 0.16f, 0.21f, 1f);
                bool aimHeld = GUI.RepeatButton(r, "ADS", button);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (weapon && (!automationBridge || !automationBridge.HasAutomationAimOverride)) weapon.SetAimingInput(aimHeld);
#else
                if (weapon) weapon.SetAimingInput(aimHeld);
#endif
            }
            DrawLayoutButton(TouchHudLayout.ControlId.Reload, "RELOAD", new Color(0.12f, 0.34f, 0.43f, 1f), false);
            DrawLayoutButton(TouchHudLayout.ControlId.Fire, "FIRE", new Color(0.64f, 0.13f, 0.10f, 1f), true);
            DrawLayoutButton(TouchHudLayout.ControlId.LeftFire, "FIRE", new Color(0.64f, 0.13f, 0.10f, 1f), true);
            bool leanLeft = DrawHoldLayoutButton(TouchHudLayout.ControlId.LeanLeft, "LEAN L");
            bool leanRight = DrawHoldLayoutButton(TouchHudLayout.ControlId.LeanRight, "LEAN R");
            explorer.SetLeanInput(leanRight ? 1f : leanLeft ? -1f : 0f);
            GUI.backgroundColor = oldBackground;
            GUI.color = previous;
        }

        private void DrawLayoutButton(TouchHudLayout.ControlId id, string caption, Color tint, bool repeat)
        {
            if (!TouchHudLayout.IsVisible(id)) return;
            Rect rect = TouchHudLayout.GetRect(id);
            GUI.color = new Color(1f, 1f, 1f, TouchHudLayout.GetAlpha(id));
            GUI.backgroundColor = tint;
            bool pressed = repeat ? GUI.RepeatButton(rect, caption, id == TouchHudLayout.ControlId.Fire || id == TouchHudLayout.ControlId.LeftFire ? fireButton : button)
                                  : GUI.Button(rect, caption, reloadButton);
            if (!pressed) return;
            if (id == TouchHudLayout.ControlId.Reload && weapon) weapon.RequestReload();
            if ((id == TouchHudLayout.ControlId.Fire || id == TouchHudLayout.ControlId.LeftFire) && weapon) weapon.RequestFire();
        }

        private bool DrawHoldLayoutButton(TouchHudLayout.ControlId id, string caption)
        {
            if (!TouchHudLayout.IsVisible(id)) return false;
            Rect rect = TouchHudLayout.GetRect(id);
            GUI.color = new Color(1f, 1f, 1f, TouchHudLayout.GetAlpha(id));
            GUI.backgroundColor = new Color(0.10f, 0.16f, 0.21f, 1f);
            return GUI.RepeatButton(rect, caption, button);
        }

        private void DrawPrompt(Rect rect, string text, float scale)
        {
            DrawRect(rect, new Color(0.015f, 0.035f, 0.045f, 0.72f));
            GUI.Label(rect, text, small);
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, pixel);
            GUI.color = previous;
        }

        private static string FormatClock(float seconds)
        {
            int whole = Mathf.FloorToInt(seconds);
            return (whole / 60).ToString("00") + ":" + (whole % 60).ToString("00");
        }

    }
}
