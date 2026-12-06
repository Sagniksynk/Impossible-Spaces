using UnityEngine;

namespace ImpossibleSpaces.Portals
{
    /// <summary>Ripple, rim flash and sparks on the doorway something just came out of.</summary>
    internal static class PortalFeedback
    {
        private static readonly int PulseId = Shader.PropertyToID("_PulseStart");
        private static MaterialPropertyBlock _properties;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            PortalTraveller.AnyTransferred -= OnTransferred;
            PortalTraveller.AnyTransferred += OnTransferred;
        }

        private static void OnTransferred(PortalTraveller traveller, PortalTraversal source, PortalTraversal destination)
        {
            Pulse(source);
            Pulse(destination);
            Transform burst = destination.transform.Find("Crossing Burst");
            if (burst != null && burst.TryGetComponent(out ParticleSystem particles))
                particles.Play();
        }

        private static void Pulse(PortalTraversal portal)
        {
            _properties ??= new MaterialPropertyBlock();
            foreach (Renderer renderer in portal.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.GetPropertyBlock(_properties);
                _properties.SetFloat(PulseId, Time.timeSinceLevelLoad);
                renderer.SetPropertyBlock(_properties);
            }
        }
    }
}
