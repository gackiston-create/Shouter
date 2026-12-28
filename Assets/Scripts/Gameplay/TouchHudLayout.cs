using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shouter.Gameplay
{
    public static class TouchHudLayout
    {
        public enum ControlId { Joystick, Fire, LeftFire, Ads, Reload, Crouch, Sprint, LeanLeft, LeanRight, Heal, Interact, FireMode, Pause }

        [Serializable] public sealed class Item
        {
            public ControlId id;
            public Vector2 anchor;
            public float size = 1f;
            public float opacity = 0.72f;
            public bool visible = true;
        }
        [Serializable] private sealed class Profile
        {
            public string name = "Default";
            public List<Item> items = new List<Item>();
            public float globalOpacity = 1f;
        }
        [Serializable] private sealed class SaveData
        {
            public int activeProfile;
            public List<Profile> profiles = new List<Profile>();
        }

        private const string SaveKey = "Shouter.TouchHudLayout.v1";
        private const float Snap = 8f;
        private static SaveData data;
        private static readonly Stack<string> undo = new Stack<string>();
        private static ControlId selected = ControlId.Fire;
        private static bool initialized;
        private static bool dragging;
        private static int dragFingerId = -1;
        private static Vector2 dragOffset;
        private static string notice;
        private static float noticeUntil;
        private static bool editing;
        private static string editSnapshot;
        private static float sensitivity = 0.105f;
        private enum EditorGesture { None, Move, Size, Opacity, Sensitivity }
        private static EditorGesture editorGesture;

        public static bool EditorOpen { get; private set; }
        public static float SelectedSize => Get(selected).size;
        public static float SelectedOpacity => Get(selected).opacity;
        public static float SelectedAlpha => GetAlpha(selected);
        public static Vector2 SelectedAnchor => Get(selected).anchor;
        public static string SelectedControlName => selected.ToString();
        public static float SelectedSensitivity { get { Ensure(); return sensitivity; } }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static void AdjustSelectedForTest(float sizeDelta, float opacityDelta)
        {
            ChangeSize(sizeDelta);
            ChangeOpacity(opacityDelta);
        }
        public static void MoveSelectedForTest(Vector2 normalizedDelta)
        {
            PushUndo();
            Item item = Get(selected);
            item.anchor = new Vector2(Mathf.Clamp01(item.anchor.x + normalizedDelta.x),
                                      Mathf.Clamp01(item.anchor.y + normalizedDelta.y));
            Save();
        }
        public static void SelectForTest(ControlId id)
        {
            Ensure();
            selected = id;
        }
        public static void ReloadForTest()
        {
            data = null;
            initialized = false;
            editing = false;
            editSnapshot = null;
            EditorOpen = false;
            Ensure();
            ApplySensitivity();
        }
#endif
        public static float GlobalOpacity { get { Ensure(); return Active.globalOpacity; } }
        private static Profile Active { get { Ensure(); return data.profiles[Mathf.Clamp(data.activeProfile, 0, data.profiles.Count - 1)]; } }

        public static void Ensure()
        {
            if (initialized) return;
            initialized = true;
            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try { data = JsonUtility.FromJson<SaveData>(json); } catch { data = null; }
            }
            if (data == null || data.profiles == null || data.profiles.Count == 0)
                data = CreateDefaults();
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Shouter.LookSensitivity", 0.105f), 0.03f, 0.25f);
            while (data.profiles.Count < 4) data.profiles.Add(CloneProfile(data.profiles[0], "Custom " + data.profiles.Count));
            data.activeProfile = Mathf.Clamp(data.activeProfile, 0, data.profiles.Count - 1);
            foreach (Profile profile in data.profiles) EnsureItems(profile);
        }

        private static SaveData CreateDefaults()
        {
            var profile = new Profile { name = "Two Finger" };
            Add(profile, ControlId.Joystick, 300, 300, 260);
            Add(profile, ControlId.Fire, 2100, 320, 200);
            Add(profile, ControlId.LeftFire, 220, 640, 150);
            Add(profile, ControlId.Ads, 2250, 560, 150);
            Add(profile, ControlId.Reload, 1880, 170, 130);
            Add(profile, ControlId.Crouch, 2250, 140, 130);
            Add(profile, ControlId.Sprint, 440, 300, 118);
            Add(profile, ControlId.LeanLeft, 420, 720, 110);
            Add(profile, ControlId.LeanRight, 580, 720, 110);
            Add(profile, ControlId.Heal, 620, 170, 130);
            Add(profile, ControlId.Interact, 1650, 170, 120);
            Add(profile, ControlId.FireMode, 1780, 350, 110);
            Add(profile, ControlId.Pause, 2320, 1010, 90);
            profile.items.Find(x => x.id == ControlId.Heal).visible = false;
            profile.items.Find(x => x.id == ControlId.Interact).visible = false;
            profile.items.Find(x => x.id == ControlId.FireMode).visible = false;
            profile.items.Find(x => x.id == ControlId.Pause).visible = false;
            return new SaveData { activeProfile = 0, profiles = new List<Profile> { profile } };
        }

        private static void Add(Profile profile, ControlId id, float x, float y, float diameter)
        {
            profile.items.Add(new Item { id = id, anchor = new Vector2(x / 2400f, y / 1080f), size = diameter / 200f, opacity = 0.72f });
        }
        private static void EnsureItems(Profile profile)
        {
            foreach (ControlId id in Enum.GetValues(typeof(ControlId)))
                if (profile.items.Find(x => x.id == id) == null)
                    profile.items.Add(new Item { id = id, anchor = new Vector2(0.5f, 0.5f), visible = id == ControlId.LeftFire || id == ControlId.LeanLeft || id == ControlId.LeanRight || id == ControlId.Heal || id == ControlId.Interact || id == ControlId.FireMode || id == ControlId.Pause });
        }
        private static Profile CloneProfile(Profile source, string name)
        {
            var clone = JsonUtility.FromJson<Profile>(JsonUtility.ToJson(source));
            clone.name = name;
            return clone;
        }
        private static Item Get(ControlId id) { Ensure(); return Active.items.Find(x => x.id == id); }
        private static float Scale { get { return Mathf.Min(Screen.width / 2400f, Screen.height / 1080f); } }

        public static Rect GetRect(ControlId id)
        {
            Item item = Get(id);
            float scale = Scale;
            float diameter = (id == ControlId.Joystick ? 260f : id == ControlId.Fire ? 200f : id == ControlId.LeftFire ? 150f :
                id == ControlId.Ads ? 150f : id == ControlId.Reload || id == ControlId.Crouch || id == ControlId.Heal ? 130f :
                id == ControlId.Pause ? 90f : id == ControlId.Sprint ? 118f : id == ControlId.Interact ? 120f : id == ControlId.FireMode ? 110f : 110f) * item.size * scale;
            Vector2 center = new Vector2(item.anchor.x * Screen.width, Screen.height - item.anchor.y * Screen.height);
            Rect safe = Screen.safeArea;
            float safeTop = Screen.height - safe.yMax;
            center.x = Mathf.Clamp(center.x, safe.xMin + diameter * 0.5f, safe.xMax - diameter * 0.5f);
            center.y = Mathf.Clamp(center.y, safeTop + diameter * 0.5f, Screen.height - safe.yMin - diameter * 0.5f);
            return new Rect(center.x - diameter * 0.5f, center.y - diameter * 0.5f, diameter, diameter);
        }
        public static float GetAlpha(ControlId id) { return Get(id).opacity * Active.globalOpacity; }
        public static bool IsVisible(ControlId id) { return Get(id).visible; }
        public static bool IsPointOnJoystick(Vector2 bottomLeftPoint)
        {
            Vector2 guiPoint = new Vector2(bottomLeftPoint.x, Screen.height - bottomLeftPoint.y);
            return GetRect(ControlId.Joystick).Contains(guiPoint);
        }

        public static bool IsPointOnControl(Vector2 bottomLeftPoint)
        {
            Vector2 guiPoint = new Vector2(bottomLeftPoint.x, Screen.height - bottomLeftPoint.y);
            float dpiScale = Screen.dpi > 0f ? Screen.dpi / 220f : 1f;
            float maxFitScale = Mathf.Max(1f, Screen.height / 300f);
            float uiScale = Mathf.Clamp(Mathf.Max(Screen.height / 560f, dpiScale), 1f, Mathf.Min(1.65f, maxFitScale));
            if (!EditorOpen && new Rect(Screen.width - 64f * uiScale, 18f * uiScale,
                44f * uiScale, 44f * uiScale).Contains(guiPoint)) return true;
            foreach (ControlId id in Enum.GetValues(typeof(ControlId)))
                if (IsVisible(id) && id != ControlId.Joystick && GetRect(id).Contains(guiPoint)) return true;
            return false;
        }
        public static bool IsOverlapping(ControlId id)
        {
            Rect a = GetRect(id);
            foreach (ControlId other in Enum.GetValues(typeof(ControlId)))
                if (other != id && IsVisible(other) && a.Overlaps(GetRect(other))) return true;
            return false;
        }

        public static void ToggleEditor()
        {
            if (EditorOpen) { SaveEditor(); return; }
            Ensure();
            editSnapshot = JsonUtility.ToJson(data);
            editing = true;
            EditorOpen = true;
            dragging = false;
            dragFingerId = -1;
            editorGesture = EditorGesture.None;
        }
        public static void CloseEditor() => SaveEditor();
        public static void SaveEditor()
        {
            if (!EditorOpen) return;
            editing = false;
            EditorOpen = false;
            dragging = false;
            dragFingerId = -1;
            editorGesture = EditorGesture.None;
            SaveNow();
            editSnapshot = null;
            SetNotice("Settings saved");
        }
        public static void CancelEditor()
        {
            if (!EditorOpen) return;
            if (!string.IsNullOrEmpty(editSnapshot))
            {
                data = JsonUtility.FromJson<SaveData>(editSnapshot);
                initialized = true;
            }
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Shouter.LookSensitivity", 0.105f), 0.03f, 0.25f);
            ApplySensitivity();
            editing = false;
            EditorOpen = false;
            dragging = false;
            dragFingerId = -1;
            editorGesture = EditorGesture.None;
            editSnapshot = null;
            SetNotice("Changes cancelled");
        }
        private static void PushUndo() { undo.Push(JsonUtility.ToJson(data)); if (undo.Count > 20) { var keep = undo.ToArray(); undo.Clear(); for (int i = keep.Length - 1; i >= 0; i--) undo.Push(keep[i]); } }
        private static void Save() { if (!editing) SaveNow(); }
        private static void SaveNow() { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data)); PlayerPrefs.SetFloat("Shouter.LookSensitivity", sensitivity); PlayerPrefs.Save(); }
        public static void SetSensitivity(float value)
        {
            Ensure();
            sensitivity = Mathf.Clamp(value, 0.03f, 0.25f);
            ApplySensitivity();
            Save();
        }
        private static void ApplySensitivity()
        {
            FirstPersonExplorer player = UnityEngine.Object.FindFirstObjectByType<FirstPersonExplorer>();
            if (player) player.SetLookSensitivity(sensitivity);
        }
        private static void SetNotice(string value) { notice = value; noticeUntil = Time.unscaledTime + 2.2f; }

        private static Rect GetEditorPanel(Rect safe)
        {
            float width = Mathf.Min(460f, safe.width - 24f);
            float height = Mathf.Min(390f, safe.height - 24f);
            return new Rect(safe.center.x - width * 0.5f, safe.center.y - height * 0.5f, width, height);
        }

        private static Rect EditorSliderRect(Rect panel, EditorGesture kind)
        {
            float y = kind == EditorGesture.Size ? 116f :
                      kind == EditorGesture.Opacity ? 172f : 228f;
            return new Rect(panel.x + 26f, panel.y + y, panel.width - 52f, 18f);
        }

        private static Rect EditorButtonRect(Rect panel, bool save)
        {
            float width = (panel.width - 66f) * 0.5f;
            return new Rect(panel.x + (save ? 22f : 44f + width), panel.y + panel.height - 66f, width, 42f);
        }

        private static void DrawWhiteButton(Rect rect, string title, GUIStyle style)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.black;
            GUI.Label(rect, title, style);
            GUI.color = Color.white;
        }

        private static void DrawEditorSlider(Rect panel, EditorGesture kind, string title, float value, float min, float max, GUIStyle textStyle)
        {
            float y = kind == EditorGesture.Size ? 86f : kind == EditorGesture.Opacity ? 142f : 198f;
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 24f, panel.y + y, panel.width - 48f, 24f),
                title + "   " + Mathf.RoundToInt(value * 100f) + "%", textStyle);
            Rect track = EditorSliderRect(panel, kind);
            GUI.color = new Color(0.35f, 0.35f, 0.35f, 1f);
            GUI.DrawTexture(track, Texture2D.whiteTexture);
            float t = Mathf.InverseLerp(min, max, value);
            Rect fill = new Rect(track.x, track.y + 5f, track.width * t, 8f);
            GUI.color = Color.white;
            GUI.DrawTexture(fill, Texture2D.whiteTexture);
            Rect knob = new Rect(track.x + track.width * t - 8f, track.y - 3f, 16f, 24f);
            GUI.DrawTexture(knob, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public static void DrawEditor()
        {
            Ensure();
            if (!EditorOpen) return;
            Rect rawSafe = Screen.safeArea;
            Rect safe = new Rect(rawSafe.xMin, Screen.height - rawSafe.yMax, rawSafe.width, rawSafe.height);
            Rect panel = GetEditorPanel(safe);
            GUI.color = Color.black;
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUIStyle heading = new GUIStyle(GUI.skin.label)
            {
                fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            GUIStyle label = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13, alignment = TextAnchor.MiddleLeft,
                normal = { textColor = Color.white }
            };
            GUIStyle buttonStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.black }
            };
            GUI.Label(new Rect(panel.x + 20f, panel.y + 14f, panel.width - 40f, 30f),
                "CONTROL SETTINGS", heading);
            GUI.Label(new Rect(panel.x + 24f, panel.y + 54f, panel.width - 48f, 24f),
                "Selected: " + selected + (IsOverlapping(selected) ? "  • OVERLAP" : ""), label);

            DrawEditorSlider(panel, EditorGesture.Size, "BUTTON SIZE", Get(selected).size, 0.6f, 1.6f, label);
            DrawEditorSlider(panel, EditorGesture.Opacity, "BUTTON OPACITY", Get(selected).opacity, 0.1f, 1f, label);
            DrawEditorSlider(panel, EditorGesture.Sensitivity, "LOOK SENSITIVITY", sensitivity, 0.03f, 0.25f, label);
            DrawWhiteButton(EditorButtonRect(panel, true), "SAVE", buttonStyle);
            DrawWhiteButton(EditorButtonRect(panel, false), "CANCEL", buttonStyle);
            GUI.Label(new Rect(panel.x + 22f, panel.y + panel.height - 20f, panel.width - 44f, 18f),
                "Tap a control to select it, then drag to reposition.", label);

            DrawEditorControls(safe, panel);
            HandleEditorMouse(safe, panel);
        }

        private static void DrawEditorControls(Rect safe, Rect panel)
        {
            foreach (ControlId id in Enum.GetValues(typeof(ControlId)))
            {
                if (!IsVisible(id)) continue;
                Rect r = GetRect(id);
                r.x = Mathf.Clamp(r.x, safe.xMin, safe.xMax - r.width);
                r.y = Mathf.Clamp(r.y, safe.yMin, safe.yMax - r.height);
                if (panel.Overlaps(r)) continue;
                GUI.color = id == selected ? Color.white : new Color(1f, 1f, 1f, 0.58f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.black;
                GUI.Label(r, id.ToString(), new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10, alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.black }
                });
            }
            GUI.color = Color.white;
        }

        private static void ApplyEditorSlider(EditorGesture kind, Rect panel, Vector2 point)
        {
            Rect track = EditorSliderRect(panel, kind);
            float t = Mathf.Clamp01((point.x - track.x) / Mathf.Max(1f, track.width));
            if (kind == EditorGesture.Size) { PushUndo(); Get(selected).size = Mathf.Lerp(0.6f, 1.6f, t); }
            else if (kind == EditorGesture.Opacity) { PushUndo(); Get(selected).opacity = Mathf.Lerp(0.1f, 1f, t); }
            else if (kind == EditorGesture.Sensitivity) sensitivity = Mathf.Lerp(0.03f, 0.25f, t);
            ApplySensitivity();
        }

        private static void HandleEditorMouse(Rect safe, Rect panel)
        {
            Event e = Event.current;
            if (e == null) return;
            Vector2 point = e.mousePosition;
            if (e.type == EventType.MouseDown)
            {
                if (EditorButtonRect(panel, true).Contains(point)) { SaveEditor(); e.Use(); return; }
                if (EditorButtonRect(panel, false).Contains(point)) { CancelEditor(); e.Use(); return; }
                foreach (EditorGesture kind in new[] { EditorGesture.Size, EditorGesture.Opacity, EditorGesture.Sensitivity })
                    if (EditorSliderRect(panel, kind).Contains(point))
                    { editorGesture = kind; ApplyEditorSlider(kind, panel, point); e.Use(); return; }
                if (!panel.Contains(point) && safe.Contains(point))
                {
                    foreach (ControlId id in Enum.GetValues(typeof(ControlId)))
                        if (IsVisible(id) && GetRect(id).Contains(point))
                        { PushUndo(); selected = id; editorGesture = EditorGesture.Move; dragging = true; dragOffset = GetRect(id).center - point; e.Use(); return; }
                }
            }
            else if (e.type == EventType.MouseDrag)
            {
                if (editorGesture == EditorGesture.Size || editorGesture == EditorGesture.Opacity || editorGesture == EditorGesture.Sensitivity)
                    ApplyEditorSlider(editorGesture, panel, point);
                else if (editorGesture == EditorGesture.Move && dragging)
                    MoveSelected(point + dragOffset, safe);
                e.Use();
            }
            else if (e.type == EventType.MouseUp)
            {
                editorGesture = EditorGesture.None;
                dragging = false;
                e.Use();
            }
        }

        private static void MoveSelected(Vector2 center, Rect safe)
        {
            Rect r = GetRect(selected);
            center.x = Mathf.Clamp(center.x, safe.xMin + r.width * 0.5f, safe.xMax - r.width * 0.5f);
            center.y = Mathf.Clamp(center.y, safe.yMin + r.height * 0.5f, safe.yMax - r.height * 0.5f);
            Get(selected).anchor = new Vector2(center.x / Screen.width, 1f - center.y / Screen.height);
        }

        public static void HandleTouch(int fingerId, Vector2 screenPosition, bool began, bool moved, bool ended)
        {
            if (!EditorOpen) return;
            Rect rawSafe = Screen.safeArea;
            Rect safe = new Rect(rawSafe.xMin, Screen.height - rawSafe.yMax, rawSafe.width, rawSafe.height);
            Rect panel = GetEditorPanel(safe);
            Vector2 point = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            if (began && dragFingerId < 0)
            {
                if (EditorButtonRect(panel, true).Contains(point)) { SaveEditor(); return; }
                if (EditorButtonRect(panel, false).Contains(point)) { CancelEditor(); return; }
                foreach (EditorGesture kind in new[] { EditorGesture.Size, EditorGesture.Opacity, EditorGesture.Sensitivity })
                {
                    if (!EditorSliderRect(panel, kind).Contains(point)) continue;
                    dragFingerId = fingerId;
                    editorGesture = kind;
                    ApplyEditorSlider(kind, panel, point);
                    return;
                }
                if (panel.Contains(point) || !safe.Contains(point)) return;
                foreach (ControlId id in Enum.GetValues(typeof(ControlId)))
                {
                    if (!IsVisible(id) || !GetRect(id).Contains(point)) continue;
                    PushUndo();
                    selected = id;
                    dragging = true;
                    dragFingerId = fingerId;
                    editorGesture = EditorGesture.Move;
                    dragOffset = GetRect(id).center - point;
                    return;
                }
                return;
            }
            if (fingerId != dragFingerId) return;
            if (moved)
            {
                if (editorGesture == EditorGesture.Size || editorGesture == EditorGesture.Opacity || editorGesture == EditorGesture.Sensitivity)
                    ApplyEditorSlider(editorGesture, panel, point);
                else if (editorGesture == EditorGesture.Move && dragging)
                    MoveSelected(point + dragOffset, safe);
            }
            if (ended)
            {
                dragging = false;
                dragFingerId = -1;
                editorGesture = EditorGesture.None;
            }
        }

        public static ControlId? GetControlAtScreenPoint(Vector2 bottomLeftPoint)
        {
            Vector2 guiPoint = new Vector2(bottomLeftPoint.x, Screen.height - bottomLeftPoint.y);
            foreach (ControlId id in Enum.GetValues(typeof(ControlId)))
                if (IsVisible(id) && GetRect(id).Contains(guiPoint)) return id;
            return null;
        }

        private static void Undo()
        {
            if (undo.Count == 0) { SetNotice("Nothing to undo"); return; }
            data = JsonUtility.FromJson<SaveData>(undo.Pop()); initialized = true; Save();
        }
        private static void ChangeSize(float delta) { PushUndo(); Get(selected).size = Mathf.Clamp(Get(selected).size + delta, 0.6f, 1.6f); Save(); }
        private static void ChangeOpacity(float delta) { PushUndo(); Get(selected).opacity = Mathf.Clamp(Get(selected).opacity + delta, 0.1f, 1f); Save(); }
        private static void ResetSelected()
        {
            PushUndo(); Profile defaults = CreateDefaults().profiles[0];
            Item d = defaults.items.Find(x => x.id == selected);
            Item item = Get(selected); item.anchor = d.anchor; item.size = d.size; item.opacity = d.opacity; item.visible = d.visible; Save();
        }
        private static void ResetAll() { PushUndo(); Active.items = CreateDefaults().profiles[0].items; Active.globalOpacity = 1f; Save(); }
        private static void ToggleSelected() { PushUndo(); Get(selected).visible = !Get(selected).visible; Save(); }
        private static void SnapSelected()
        {
            PushUndo(); Rect r = GetRect(selected); Vector2 c = r.center;
            c.x = Mathf.Round(c.x / Snap) * Snap; c.y = Mathf.Round(c.y / Snap) * Snap;
            Get(selected).anchor = new Vector2(c.x / Screen.width, 1f - c.y / Screen.height); Save();
        }
        private static void SelectProfile(int index) { PushUndo(); data.activeProfile = Mathf.Clamp(index, 0, 2); Save(); }
        private static void CopyProfile()
        {
            PushUndo();
            int target = data.activeProfile == 0 ? 1 : (data.activeProfile + 1) % 3;
            data.profiles[target] = CloneProfile(Active, "Custom " + (target + 1));
            data.activeProfile = target;
            Save();
            SetNotice("Profile copied");
        }
        private static void ApplyPreset(int preset)
        {
            PushUndo();
            Profile defaults = CreateDefaults().profiles[0];
            Active.items = defaults.items;
            if (preset == 0)
            {
                Get(ControlId.LeftFire).visible = false;
                Get(ControlId.LeanLeft).visible = false;
                Get(ControlId.LeanRight).visible = false;
            }
            if (preset == 1)
            {
                Get(ControlId.Fire).anchor = new Vector2(0.91f, 0.31f);
                Get(ControlId.Ads).anchor = new Vector2(0.94f, 0.72f);
                Get(ControlId.LeftFire).visible = true;
                Get(ControlId.LeanLeft).visible = false;
                Get(ControlId.LeanRight).visible = false;
            }
            if (preset == 2)
            {
                Get(ControlId.Fire).anchor = new Vector2(0.12f, 0.76f);
                Get(ControlId.Ads).anchor = new Vector2(0.88f, 0.76f);
                Get(ControlId.LeftFire).visible = true;
                Get(ControlId.LeanLeft).visible = true;
                Get(ControlId.LeanRight).visible = true;
            }
            if (preset == 3)
            {
                Get(ControlId.LeftFire).visible = true;
                Get(ControlId.LeanLeft).visible = true;
                Get(ControlId.LeanRight).visible = true;
                Get(ControlId.Sprint).visible = true;
                Get(ControlId.Ads).anchor = new Vector2(0.91f, 0.72f);
                Get(ControlId.Fire).anchor = new Vector2(0.91f, 0.31f);
                Get(ControlId.Sprint).anchor = new Vector2(0.26f, 0.31f);
            }
            Save();
        }
    }
}
