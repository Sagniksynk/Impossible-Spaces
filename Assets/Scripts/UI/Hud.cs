using ImpossibleSpaces.Core;
using ImpossibleSpaces.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImpossibleSpaces.UI
{
    /// <summary>One in-chamber HUD, built on first use and destroyed with its scene.</summary>
    internal sealed class Hud : MonoBehaviour
    {
        private static Hud _current;

        private TextMeshProUGUI _title;
        private TextMeshProUGUI _objective;
        private TextMeshProUGUI _hint;
        private TextMeshProUGUI _caption;
        private TextMeshProUGUI _gravity;
        private Image _dot;
        private GameObject _play;
        private Transform _player;
        private float _captionUntil;
        private float _reticleSize = 6f;
        private bool _interactive;

        internal static Hud Existing => _current;
        internal static Hud Current => _current != null ? _current : _current = Build();
        internal bool CompletionShown { get; private set; }
        internal string Objective => _objective.text;

        private static Hud Build()
        {
            Canvas canvas = UiKit.Canvas("HUD", 10);
            var hud = canvas.gameObject.AddComponent<Hud>();
            hud._play = UiKit.Rect(canvas.transform, "Play", Vector2.zero, Vector2.zero, Vector2.zero).gameObject;
            var play = (RectTransform)hud._play.transform;
            play.anchorMax = Vector2.one;
            play.sizeDelta = Vector2.zero;

            var topLeft = new Vector2(0f, 1f);
            var center = new Vector2(0.5f, 0.5f);
            var bottom = new Vector2(0.5f, 0f);

            UiKit.Box(play, "Backing", topLeft, new Vector2(40f, -36f), new Vector2(760f, 108f), new Color(0.02f, 0.03f, 0.05f, 0.55f));
            UiKit.Box(play, "Bar", topLeft, new Vector2(40f, -36f), new Vector2(5f, 108f), UiKit.Accent);
            hud._title = UiKit.Text(play, "Title", topLeft, new Vector2(66f, -48f), new Vector2(720f, 36f), 24f,
                UiKit.Accent, TextAlignmentOptions.Left);
            hud._title.characterSpacing = 8f;
            hud._objective = UiKit.Text(play, "Objective", topLeft, new Vector2(66f, -88f), new Vector2(720f, 50f), 25f,
                Color.white, TextAlignmentOptions.TopLeft);

            hud._hint = UiKit.Text(play, "Hint", bottom, new Vector2(0f, 190f), new Vector2(1100f, 44f), 28f,
                Color.white, TextAlignmentOptions.Center);
            hud._caption = UiKit.Text(play, "Caption", bottom, new Vector2(0f, 130f), new Vector2(1100f, 40f), 24f,
                new Color(0.75f, 0.85f, 0.95f), TextAlignmentOptions.Center);
            hud._gravity = UiKit.Text(play, "Gravity", new Vector2(1f, 1f), new Vector2(-44f, -48f), new Vector2(460f, 36f), 22f,
                new Color(1f, 0.72f, 0.3f), TextAlignmentOptions.Right);
            UiKit.Text(play, "Controls", Vector2.zero, new Vector2(40f, 26f), new Vector2(1200f, 30f), 18f,
                new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.Left).text =
                "WASD move    MOUSE look    E interact    R reset    ESC menu    F3 debug";

            hud._dot = UiKit.Box(play, "Reticle", center, Vector2.zero, new Vector2(6f, 6f), Color.white);
            hud._dot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var player = FindAnyObjectByType<FirstPersonController>();
            hud._player = player != null ? player.transform : null;
            return hud;
        }

        internal void Show(string title, string objective, string hint)
        {
            // Called every frame: only touch a label when it changes, so TextMeshPro does not rebuild its mesh.
            if (_title.text != title)
                _title.text = title;
            if (_objective.text != objective)
                _objective.text = objective;
            if (_hint.text != hint)
                _hint.text = hint;
        }

        internal void Reticle(bool interactive) => _interactive = interactive;

        internal void Caption(string text)
        {
            if (!GameSettings.Captions)
                return;

            _caption.text = text;
            _captionUntil = Time.unscaledTime + 2.2f;
        }

        private void Update()
        {
            if (!string.IsNullOrEmpty(_caption.text) && Time.unscaledTime > _captionUntil)
                _caption.text = "";

            _reticleSize = Mathf.MoveTowards(_reticleSize, _interactive ? 15f : 6f, Time.unscaledDeltaTime * 80f);
            _dot.rectTransform.sizeDelta = Vector2.one * _reticleSize;
            _dot.color = _interactive ? UiKit.Accent : Color.white;

            if (_player == null)
                return;

            float upright = Vector3.Dot(_player.up, Vector3.up);
            _gravity.text = upright > 0.9f ? "" : upright < -0.9f ? "GRAVITY INVERTED" : "GRAVITY TURNED";
        }

        internal void ShowCompletion()
        {
            if (CompletionShown)
                return;

            CompletionShown = true;
            _play.SetActive(false);
            var center = new Vector2(0.5f, 0.5f);
            Image shade = UiKit.Box(transform, "Completion", center, Vector2.zero, new Vector2(4000f, 3000f), new Color(0f, 0f, 0f, 0.65f));
            shade.raycastTarget = true;
            Image card = UiKit.Box(shade.transform, "Card", center, Vector2.zero, new Vector2(760f, 440f), UiKit.Panel);
            UiKit.Box(card.transform, "Accent", center, new Vector2(0f, 217f), new Vector2(760f, 6f), UiKit.Accent);
            UiKit.Text(card.transform, "Title", center, new Vector2(0f, 120f), new Vector2(700f, 80f), 56f, Color.white,
                TextAlignmentOptions.Center).text = "ALL CHAMBERS COMPLETE";
            UiKit.Button(card.transform, "Play again", new Vector2(0f, -20f), () => GameMenu.Load(Puzzles.Chambers.Order[0])).Select();
            UiKit.Button(card.transform, "Main menu", new Vector2(0f, -105f), () => GameMenu.Load(Puzzles.Chambers.Title));
            FirstPersonController.SetCursorLocked(false);
            GameMenu.EnsureEventSystem();
        }

        private void OnDestroy()
        {
            if (_current == this)
                _current = null;
        }
    }
}
