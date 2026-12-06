using UnityEngine;

namespace ImpossibleSpaces.Puzzles
{
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class PlatePulse : MonoBehaviour
    {
        [SerializeField] private ClosetPuzzle puzzle;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MeshRenderer _indicator;
        private MaterialPropertyBlock _properties;
        private bool _wasPressed;
        private float _remaining;

        private void Awake()
        {
            _indicator = GetComponent<MeshRenderer>();
            _properties = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            bool pressed = puzzle.PlatePressed;
            if (pressed && !_wasPressed)
                _remaining = 0.42f;

            _wasPressed = pressed;
            if (_remaining <= 0f)
                return;

            _remaining = pressed ? Mathf.Max(0f, _remaining - Time.deltaTime) : 0f;
            _indicator.GetPropertyBlock(_properties);
            _properties.SetColor(EmissionId, new Color(0.16f, 0.90f, 0.28f) * (_remaining / 0.42f));
            _indicator.SetPropertyBlock(_properties);
        }

        private void OnDisable()
        {
            _remaining = 0f;
            _wasPressed = false;
            _indicator.GetPropertyBlock(_properties);
            _properties.SetColor(EmissionId, Color.black);
            _indicator.SetPropertyBlock(_properties);
        }
    }
}
