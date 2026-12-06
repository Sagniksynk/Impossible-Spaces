using ImpossibleSpaces.Audio;
using ImpossibleSpaces.Core;
using ImpossibleSpaces.Player;
using ImpossibleSpaces.Puzzles;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImpossibleSpaces.UI
{
    /// <summary>Title screen and pause menu, with the comfort and performance options.</summary>
    internal sealed class GameMenu : MonoBehaviour
    {
        private static GameMenu _instance;
        private Canvas _canvas;

        internal static bool IsPaused { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            IsPaused = false;
            if (_instance != null)
                return;

            _instance = new GameObject(nameof(GameMenu)).AddComponent<GameMenu>();
            DontDestroyOnLoad(_instance.gameObject);
            SceneManager.sceneLoaded += _instance.OnSceneLoaded;
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Close();
            if (scene.name == Chambers.Title)
                ShowTitle();
        }

        internal static void Load(string scene)
        {
            Time.timeScale = 1f;
            IsPaused = false;
            SceneManager.LoadScene(scene);
        }

        internal static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
                return;

            var module = new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame
                || SceneManager.GetActiveScene().name == Chambers.Title
                || (Hud.Existing != null && Hud.Existing.CompletionShown))
                return;

            if (IsPaused)
                Resume();
            else if (FindAnyObjectByType<FirstPersonController>() != null)
                Pause();
        }

        internal void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            FirstPersonController.SetCursorLocked(false);
            ShowPause();
        }

        private void Resume()
        {
            Close();
            FirstPersonController.SetCursorLocked(true);
        }

        private void Close()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (_canvas != null)
                Destroy(_canvas.gameObject);
        }

        private Transform Open(string heading, float shade, Vector2 position)
        {
            if (_canvas != null)
                Destroy(_canvas.gameObject);

            EnsureEventSystem();
            _canvas = UiKit.Canvas("Menu", 20);
            var center = new Vector2(0.5f, 0.5f);
            Image back = UiKit.Box(_canvas.transform, "Shade", center, Vector2.zero, new Vector2(4000f, 3000f), new Color(0f, 0f, 0f, shade));
            back.raycastTarget = shade > 0.1f;
            Image card = UiKit.Box(_canvas.transform, "Card", center, position, new Vector2(760f, 900f), UiKit.Panel);
            UiKit.Box(card.transform, "Accent", center, new Vector2(0f, 447f), new Vector2(760f, 6f), UiKit.Accent);
            TextMeshProUGUI title = UiKit.Text(card.transform, "Heading", center, new Vector2(0f, 372f), new Vector2(720f, 80f),
                52f, Color.white, TextAlignmentOptions.Center);
            title.text = heading;
            title.characterSpacing = 6f;
            return card.transform;
        }

        private void ShowTitle()
        {
            FirstPersonController.SetCursorLocked(false);
            Transform card = Open("IMPOSSIBLE SPACES", 0f, new Vector2(-520f, 0f));
            UiKit.Text(card, "Tagline", new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(700f, 40f), 24f,
                UiKit.Accent, TextAlignmentOptions.Center).text = "Four chambers that disobey geometry";
            UiKit.Button(card, "Play", new Vector2(0f, 160f), () => Load(Chambers.Order[0])).Select();
            for (int i = 0; i < Chambers.Order.Length; i++)
            {
                string scene = Chambers.Order[i];
                string[] labels = { "I  The Closet", "II  The Turning House", "III  The Infinite Chamber", "IV  The Endless Hall" };
                UiKit.Button(card, labels[i], new Vector2(0f, 60f - i * 74f), () => Load(scene));
            }

            UiKit.Button(card, "Settings", new Vector2(0f, -270f), () => ShowSettings(ShowTitle, 0f));
            UiKit.Button(card, "Quit", new Vector2(0f, -350f), Application.Quit);
        }

        private void ShowPause()
        {
            Transform card = Open("PAUSED", 0.55f, Vector2.zero);
            UiKit.Button(card, "Resume", new Vector2(0f, 180f), Resume).Select();
            UiKit.Button(card, "Restart chamber", new Vector2(0f, 90f), () => Load(SceneManager.GetActiveScene().name));
            UiKit.Button(card, "Settings", new Vector2(0f, 0f), () => ShowSettings(ShowPause, 0.55f));
            UiKit.Button(card, "Main menu", new Vector2(0f, -90f), () => Load(Chambers.Title));
            UiKit.Button(card, "Quit", new Vector2(0f, -180f), Application.Quit);
        }

        private void ShowSettings(System.Action back, float shade)
        {
            Transform card = Open("SETTINGS", shade, Vector2.zero);
            UiKit.Slider(card, "Look speed", new Vector2(0f, 250f), 0.03f, 0.4f, GameSettings.Sensitivity, v => GameSettings.Sensitivity = v).Select();
            UiKit.Slider(card, "Field of view", new Vector2(0f, 180f), 60f, 100f, GameSettings.FieldOfView, v => GameSettings.FieldOfView = v);
            UiKit.Slider(card, "Volume", new Vector2(0f, 110f), 0f, 1f, GameSettings.Volume, v => GameSettings.Volume = v);
            Toggle(card, new Vector2(0f, 44f), "Head bob", () => GameSettings.HeadBob, v => GameSettings.HeadBob = v);
            Toggle(card, new Vector2(0f, -18f), "Motion blur", () => GameSettings.MotionBlur, v => GameSettings.MotionBlur = v);
            Toggle(card, new Vector2(0f, -80f), "VSync", () => GameSettings.VSync, v => GameSettings.VSync = v);
            Toggle(card, new Vector2(0f, -142f), "Captions", () => GameSettings.Captions, v => GameSettings.Captions = v);
            Toggle(card, new Vector2(0f, -204f), "Throw preview", () => GameSettings.ThrowPreview, v => GameSettings.ThrowPreview = v);
            Toggle(card, new Vector2(0f, -266f), "Gentle gravity roll", () => GameSettings.GentleRoll, v => GameSettings.GentleRoll = v);

            Button depth = null;
            depth = UiKit.Button(card, DepthLabel(), new Vector2(0f, -328f), () =>
            {
                int cap = GameSettings.PortalDepthCap;
                GameSettings.PortalDepthCap = cap >= 8 ? 1 : cap >= 3 ? 8 : cap + 1;
                depth.GetComponentInChildren<TextMeshProUGUI>().text = DepthLabel();
            });
            UiKit.Button(card, "Back", new Vector2(0f, -400f), back);
        }

        private static string DepthLabel()
        {
            int cap = GameSettings.PortalDepthCap;
            return "Portal recursion: " + (cap >= 8 ? "full" : cap.ToString());
        }

        private static void Toggle(Transform card, Vector2 position, string label, System.Func<bool> get, System.Action<bool> set)
        {
            Button button = null;
            button = UiKit.Button(card, label + ": " + (get() ? "on" : "off"), position, () =>
            {
                set(!get());
                button.GetComponentInChildren<TextMeshProUGUI>().text = label + ": " + (get() ? "on" : "off");
                AudioDirector.Play(Sfx.UiClick, Vector3.zero);
            });
        }
    }
}
