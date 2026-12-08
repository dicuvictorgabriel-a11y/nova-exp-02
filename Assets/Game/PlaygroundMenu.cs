using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>Controller-first Playground experiment menu: one row is always focused, D-pad moves, A activates, B closes.
    /// The same actions are clickable with the mouse. Time is paused while it is open and the selected speed is restored.</summary>
    public class PlaygroundMenu : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        public int Selected { get; private set; }
        public string[] Items { get; } =
        {
            "Spawn Crate", "Spawn Ball", "Spawn Dummy", "Clear Spawned",
            "Slow Motion 0.3x", "Reset Player", "Restore Defaults", "Close"
        };

        Playground playground;
        float stickLatch;
        Texture2D white;

        public void Init(Playground owner)
        {
            playground = owner;
            white = Texture2D.whiteTexture;
        }

        public void Open()
        {
            IsOpen = true;
            Selected = 0;
            stickLatch = 0f;
            if (playground != null)
            {
                playground.SetMenuOpen(true);
                if (playground.Player != null) playground.Player.InputBlocked = true;
            }
        }

        public void Close()
        {
            IsOpen = false;
            if (playground != null)
            {
                playground.SetMenuOpen(false);
                if (playground.Player != null) playground.Player.InputBlocked = false;
            }
        }

        public void Toggle()
        {
            if (IsOpen) Close(); else Open();
        }

        public void Move(int delta)
        {
            Selected = (Selected + delta + Items.Length) % Items.Length;
        }

        public void Back()
        {
            Close();
        }

        public void Activate()
        {
            if (playground == null) return;
            switch (Selected)
            {
                case 0: playground.SpawnCrate(); break;
                case 1: playground.SpawnBall(); break;
                case 2: playground.SpawnDummy(); break;
                case 3: playground.ClearSpawned(); break;
                case 4: playground.ToggleSlowMotion(); break;
                case 5: playground.ResetPlayer(); break;
                case 6: playground.RestoreDefaults(); break;
                default: Close(); break;
            }
        }

        void Update()
        {
            var menu = Object.FindAnyObjectByType<MainMenu>();
            if (menu != null && menu.IsOpen) return;

            var pad = Gamepad.current;
            var kb = Keyboard.current;
            bool toggle = (pad != null && pad.selectButton.wasPressedThisFrame) ||
                          (kb != null && (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame));
            if (toggle)
            {
                Toggle();
                return;
            }
            if (!IsOpen) return;

            bool up = false, down = false, accept = false, back = false;
            if (pad != null)
            {
                up |= pad.dpad.up.wasPressedThisFrame;
                down |= pad.dpad.down.wasPressedThisFrame;
                float stick = pad.leftStick.ReadValue().y;
                if (Mathf.Abs(stick) > 0.55f && Time.unscaledTime > stickLatch)
                {
                    stickLatch = Time.unscaledTime + 0.22f;
                    up |= stick > 0f;
                    down |= stick < 0f;
                }
                accept |= pad.buttonSouth.wasPressedThisFrame;
                back |= pad.buttonEast.wasPressedThisFrame;
            }
            if (kb != null)
            {
                up |= kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                down |= kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
                accept |= kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                back |= kb.backspaceKey.wasPressedThisFrame;
            }
            if (up) Move(-1);
            if (down) Move(1);
            if (accept) Activate();
            if (back) Back();
        }

        void OnGUI()
        {
            var main = Object.FindAnyObjectByType<MainMenu>();
            if (main != null && main.IsOpen) return;
            float scale = Mathf.Clamp(Screen.height / 900f, 0.8f, 1.8f);
            if (!IsOpen)
            {
                var tip = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.RoundToInt(13f * scale),
                    alignment = TextAnchor.MiddleLeft
                };
                tip.normal.textColor = new Color(0.86f, 0.88f, 0.90f, 0.75f);
                GUI.Label(new Rect(22f * scale, Screen.height - 38f * scale, 420f * scale, 24f * scale),
                    "VIEW / TAB    EXPERIMENTS", tip);
                return;
            }
            float w = 540f * scale;
            float rowH = 52f * scale;
            float h = 132f * scale + rowH * Items.Length;
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUI.depth = -200;
            DrawRect(panel, new Color(0.055f, 0.065f, 0.075f, 0.94f));
            DrawRect(new Rect(panel.x, panel.y, 5f * scale, panel.height), new Color(0.92f, 0.34f, 0.10f, 1f));

            var title = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(26f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            title.normal.textColor = new Color(0.96f, 0.94f, 0.90f);
            GUI.Label(new Rect(panel.x + 28f * scale, panel.y + 18f * scale, panel.width, 34f * scale), "PLAYGROUND", title);

            var sub = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(14f * scale),
                alignment = TextAnchor.MiddleLeft
            };
            sub.normal.textColor = new Color(0.62f, 0.69f, 0.75f);
            string status = playground != null ? playground.LastAction : "";
            GUI.Label(new Rect(panel.x + 29f * scale, panel.y + 54f * scale, panel.width - 40f * scale, 24f * scale),
                string.IsNullOrEmpty(status) ? "Experiment with physics, combat and time." : status, sub);

            for (int i = 0; i < Items.Length; i++)
            {
                var row = new Rect(panel.x + 18f * scale, panel.y + (104f * scale) + i * rowH, panel.width - 36f * scale, rowH - 6f * scale);
                bool selected = i == Selected;
                if (selected) DrawRect(row, new Color(0.92f, 0.34f, 0.10f, 0.92f));
                var style = new GUIStyle(GUI.skin.button)
                {
                    fontSize = Mathf.RoundToInt(18f * scale),
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(Mathf.RoundToInt(22f * scale), 0, 0, 0)
                };
                style.normal.background = null;
                style.hover.background = null;
                style.active.background = null;
                style.normal.textColor = selected ? new Color(0.08f, 0.07f, 0.06f) : new Color(0.84f, 0.86f, 0.87f);
                style.hover.textColor = style.normal.textColor;
                string label = i == 4 && playground != null && playground.SlowMotion ? "Slow Motion 0.3x  [ON]" : Items[i];
                if (GUI.Button(row, label, style))
                {
                    Selected = i;
                    Activate();
                }
                if (row.Contains(Event.current.mousePosition)) Selected = i;
            }

            var hint = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(13f * scale),
                alignment = TextAnchor.MiddleCenter
            };
            hint.normal.textColor = new Color(0.58f, 0.65f, 0.71f);
            GUI.Label(new Rect(panel.x, panel.yMax - 34f * scale, panel.width, 24f * scale),
                "D-pad / stick: move    A: select    B: back", hint);
        }

        void DrawRect(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }
    }
}
