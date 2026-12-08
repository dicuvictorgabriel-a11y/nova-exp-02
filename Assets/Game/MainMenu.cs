// NOVA controller menu for the third-person template. The world and the player stay the template's; this component only
// gates the start of play (in builds) and proves the menu flow with the virtual Xbox pad in PlayMode tests.
// One item is selected and highlighted when the menu opens; the D-pad / left stick moves it, A activates it and B goes
// back. It is drawn with IMGUI so it needs no scene, prefab, font or extra package.
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    public enum MenuScreen
    {
        Main,
        Controls
    }

    public sealed class MainMenu : MonoBehaviour
    {
        public static MainMenu Instance { get; private set; }

        static readonly string[] MainItems = { "Start Game", "Controls", "Quit" };

        public bool IsOpen { get; private set; }
        public MenuScreen CurrentScreen { get; private set; }
        public int Selected { get; private set; }
        public string SelectedLabel => CurrentScreen == MenuScreen.Main ? MainItems[Selected] : "Back";
        public bool GameStarted { get; private set; }
        public ThirdPersonPlayer Player { get; private set; }

        bool stickLatch;

        /// <summary>Open the menu and hold the player until "Start Game" is chosen. Also used by the PlayMode test.</summary>
        public static MainMenu Open(ThirdPersonPlayer player)
        {
            if (Instance != null) Object.Destroy(Instance.gameObject);
            var go = new GameObject("Main Menu");
            var menu = go.AddComponent<MainMenu>();
            menu.Player = player;
            menu.IsOpen = true;
            menu.CurrentScreen = MenuScreen.Main;
            menu.Selected = 0;
            if (player != null) player.enabled = false;
            Instance = menu;
            return menu;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!IsOpen) return;

            var pad = Gamepad.current;
            var kb = Keyboard.current;
            bool up = false, down = false, accept = false, back = false;

            if (pad != null)
            {
                up |= pad.dpad.up.wasPressedThisFrame;
                down |= pad.dpad.down.wasPressedThisFrame;
                accept |= pad.buttonSouth.wasPressedThisFrame;
                back |= pad.buttonEast.wasPressedThisFrame;

                // Stick navigation with a latch so a held stick moves one item at a time.
                float y = pad.leftStick.ReadValue().y;
                if (Mathf.Abs(y) < 0.5f) stickLatch = false;
                else if (!stickLatch) { stickLatch = true; down |= y < 0f; up |= y > 0f; }
            }
            if (kb != null)
            {
                up |= kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                down |= kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
                accept |= kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                back |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
            }

            if (CurrentScreen == MenuScreen.Main)
            {
                if (up) Move(-1);
                else if (down) Move(1);
            }

            if (accept) Activate();
            else if (back) Back();
        }

        public void Move(int step)
        {
            Selected = (Selected + step + MainItems.Length) % MainItems.Length;
        }

        public void Activate()
        {
            if (CurrentScreen == MenuScreen.Controls)
            {
                Back();
                return;
            }

            switch (Selected)
            {
                case 0:
                    StartGame();
                    break;
                case 1:
                    CurrentScreen = MenuScreen.Controls;
                    Selected = 0;
                    break;
                default:
                    Quit();
                    break;
            }
        }

        public void Back()
        {
            if (CurrentScreen == MenuScreen.Controls)
            {
                CurrentScreen = MenuScreen.Main;
                Selected = 1;
            }
            // On the main screen there is nowhere to go back to; B is a no-op there.
        }

        public void StartGame()
        {
            GameStarted = true;
            IsOpen = false;
            if (Player != null) Player.enabled = true;
            gameObject.SetActive(false);
        }

        void Quit()
        {
#if UNITY_EDITOR
            IsOpen = false;
#else
            Application.Quit();
#endif
        }

        void OnGUI()
        {
            if (!IsOpen) return;

            float scale = Mathf.Clamp(Screen.height / 900f, 0.75f, 1.6f);
            float w = Mathf.Min(Screen.width * 0.84f, 560f * scale);
            float h = (CurrentScreen == MenuScreen.Main ? 390f : 430f) * scale;
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

            var old = GUI.color;
            GUI.color = new Color(0.04f, 0.06f, 0.09f, 0.93f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = old;

            var title = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(34f * scale),
                fontStyle = FontStyle.Bold
            };
            title.normal.textColor = Color.white;
            GUI.Label(new Rect(panel.x, panel.y + 20f * scale, panel.width, 58f * scale), "NOVA Third Person", title);

            if (CurrentScreen == MenuScreen.Main)
            {
                var item = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = Mathf.RoundToInt(25f * scale),
                    fontStyle = FontStyle.Bold
                };
                float top = panel.y + 120f * scale;
                float row = 60f * scale;
                for (int i = 0; i < MainItems.Length; i++)
                {
                    var r = new Rect(panel.x + 60f * scale, top + i * row, panel.width - 120f * scale, row - 8f * scale);
                    if (i == Selected)
                    {
                        GUI.color = new Color(0.15f, 0.55f, 0.95f, 1f);
                        GUI.DrawTexture(r, Texture2D.whiteTexture);
                        GUI.color = old;
                        item.normal.textColor = Color.white;
                        GUI.Label(new Rect(r.x + 14f * scale, r.y, r.width, r.height), "> " + MainItems[i], item);
                    }
                    else
                    {
                        item.normal.textColor = new Color(0.82f, 0.86f, 0.92f, 1f);
                        GUI.Label(new Rect(r.x + 14f * scale, r.y, r.width, r.height), "  " + MainItems[i], item);
                    }
                }
            }
            else
            {
                var line = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20f * scale) };
                line.normal.textColor = new Color(0.85f, 0.9f, 0.96f, 1f);
                string[] rows =
                {
                    "Left stick / WASD   move",
                    "Right stick / mouse   look",
                    "A / Space   jump",
                    "X / F / left mouse   punch",
                    "B / Ctrl / C   roll",
                    "LB or stick click / Shift   sprint",
                    "Esc   back to the menu"
                };
                for (int i = 0; i < rows.Length; i++)
                    GUI.Label(new Rect(panel.x + 50f * scale, panel.y + (125f + i * 38f) * scale,
                        panel.width - 100f * scale, 34f * scale), rows[i], line);
            }

            var hint = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(17f * scale)
            };
            hint.normal.textColor = new Color(0.62f, 0.7f, 0.8f, 1f);
            GUI.Label(new Rect(panel.x, panel.yMax - 58f * scale, panel.width, 30f * scale),
                "D-pad: move    A: select    B: back", hint);
        }
    }
}
