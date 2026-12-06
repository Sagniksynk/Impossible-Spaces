using UnityEngine;

namespace ImpossibleSpaces.UI
{
    /// <summary>Slow sway for the title camera, so the portal behind the menu shows parallax.</summary>
    public sealed class TitleDrift : MonoBehaviour
    {
        [SerializeField] private Transform focus;
        [SerializeField] private float sway = 0.7f;

        private Vector3 _home;

        private void Awake() => _home = transform.position;

        private void LateUpdate()
        {
            float time = Time.unscaledTime;
            transform.position = _home + new Vector3(Mathf.Sin(time * 0.23f) * sway, Mathf.Sin(time * 0.31f) * 0.12f, 0f);
            transform.LookAt(focus.position);
        }
    }
}
