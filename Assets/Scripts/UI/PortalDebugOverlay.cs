using System.Collections.Generic;
using System.Text;
using ImpossibleSpaces.Portals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;

namespace ImpossibleSpaces.UI
{
    /// <summary>
    /// F3: render cost and crossing history. F4: clip planes and split copies. F5: cycle recursion depth.
    /// </summary>
    internal sealed class PortalDebugOverlay : MonoBehaviour
    {
        private const int Samples = 180;
        private static readonly int ViewId = Shader.PropertyToID("_PortalDebugView");

        private readonly float[] _frames = new float[Samples];
        private readonly List<string> _crossings = new List<string>();
        private readonly List<LineRenderer> _outlines = new List<LineRenderer>();
        private readonly StringBuilder _text = new StringBuilder();
        private PortalRenderCoordinator _coordinator;
        private Material _lineMaterial;
        private GUIStyle _style;
        private int _cursor;
        private bool _visible;
        private bool _clipView;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var overlay = new GameObject(nameof(PortalDebugOverlay)).AddComponent<PortalDebugOverlay>();
            DontDestroyOnLoad(overlay.gameObject);
        }

        private void OnEnable() => PortalTraveller.AnyTransferred += OnTransferred;

        private void OnDisable()
        {
            PortalTraveller.AnyTransferred -= OnTransferred;
            Shader.SetGlobalFloat(ViewId, 0f);
        }

        private void OnTransferred(PortalTraveller traveller, PortalTraversal source, PortalTraversal destination)
        {
            _crossings.Add($"{Time.timeSinceLevelLoad,7:0.00}s  {traveller.name}  {source.name} > {destination.name}");
            if (_crossings.Count > 6)
                _crossings.RemoveAt(0);
        }

        private void Update()
        {
            _frames[_cursor++ % Samples] = Time.unscaledDeltaTime * 1000f;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.f3Key.wasPressedThisFrame)
                _visible = !_visible;
            if (keyboard.f4Key.wasPressedThisFrame)
                SetClipView(!_clipView);

            if (_coordinator == null)
            {
                _coordinator = FindAnyObjectByType<PortalRenderCoordinator>();
                if (_clipView && _coordinator != null)
                    SetClipView(true);
            }

            if (keyboard.f5Key.wasPressedThisFrame && _coordinator != null)
                _coordinator.DepthOverride = (_coordinator.RenderDepth + 1) % 5;
        }

        private void SetClipView(bool on)
        {
            _clipView = on;
            Shader.SetGlobalFloat(ViewId, on ? 1f : 0f);
            foreach (LineRenderer outline in _outlines)
            {
                if (outline != null)
                    Destroy(outline.gameObject);
            }
            _outlines.Clear();
            if (!on || _coordinator == null)
                return;

            if (_lineMaterial == null)
                _lineMaterial = new Material(Shader.Find("Sprites/Default"));

            // The aperture (green) and its inward normal (yellow): the exact plane used to clip and to cross.
            foreach (PortalView portal in _coordinator.Portals)
            {
                var box = portal.GetComponent<BoxCollider>();
                Vector3 half = box.size * 0.5f;
                Vector3 c = box.center;
                Outline(portal.transform, Color.green, true,
                    c + new Vector3(-half.x, -half.y), c + new Vector3(half.x, -half.y),
                    c + new Vector3(half.x, half.y), c + new Vector3(-half.x, half.y));
                Outline(portal.transform, Color.yellow, false, c, c + Vector3.forward);
            }
        }

        private void Outline(Transform frame, Color color, bool loop, params Vector3[] points)
        {
            var line = new GameObject("Portal Debug").AddComponent<LineRenderer>();
            line.sharedMaterial = _lineMaterial;
            line.startColor = line.endColor = color;
            line.widthMultiplier = 0.04f;
            line.loop = loop;
            line.positionCount = points.Length;
            for (int i = 0; i < points.Length; i++)
                line.SetPosition(i, frame.TransformPoint(points[i]));
            _outlines.Add(line);
        }

        private void OnGUI()
        {
            if (!_visible)
                return;

            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, richText = false };
            float total = 0f, worst = 0f;
            foreach (float frame in _frames)
            {
                total += frame;
                worst = Mathf.Max(worst, frame);
            }

            _text.Clear();
            float average = total / Samples;
            _text.AppendLine($"frame  {average:0.00} ms avg   {worst:0.00} ms worst   {1000f / Mathf.Max(average, 0.01f):0} fps");
            if (_coordinator != null)
            {
                HashSet<RenderTexture> targets = _coordinator.AllocatedTargets();
                long bytes = 0;
                foreach (RenderTexture target in targets)
                    bytes += Profiler.GetRuntimeMemorySizeLong(target);

                _text.AppendLine($"recursion cap {_coordinator.RenderDepth}   deepest chain {_coordinator.LastDeepest}");
                _text.AppendLine($"portal passes this frame {_coordinator.LastPassCount}");
                _text.AppendLine($"portal targets {targets.Count}   {bytes / 1048576f:0.0} MiB");
            }

            _text.AppendLine("crossings");
            foreach (string crossing in _crossings)
                _text.AppendLine("  " + crossing);
            _text.Append($"F4 clip view {(_clipView ? "ON" : "off")}    F5 recursion depth");

            var panel = new Rect(Screen.width - 520f, 70f, 500f, 330f);
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 10f, panel.y + 8f, 480f, 250f), _text.ToString(), _style);

            // Frame-time graph; the faint line marks 16.7 ms.
            float baseline = panel.yMax - 8f;
            for (int i = 0; i < Samples; i++)
            {
                float value = _frames[(_cursor + i) % Samples];
                float height = Mathf.Min(value * 2.5f, 80f);
                GUI.color = value > 16.7f ? new Color(1f, 0.4f, 0.3f) : new Color(0.35f, 0.85f, 1f);
                GUI.DrawTexture(new Rect(panel.x + 10f + i * 2.6f, baseline - height, 2f, height), Texture2D.whiteTexture);
            }
            GUI.color = new Color(1f, 1f, 1f, 0.35f);
            GUI.DrawTexture(new Rect(panel.x + 10f, baseline - 16.7f * 2.5f, Samples * 2.6f, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
