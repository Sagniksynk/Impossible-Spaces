using ImpossibleSpaces.Audio;
using UnityEngine;
using UnityEngine.VFX;

namespace ImpossibleSpaces.Puzzles
{
    public sealed class BeamReceiver : MonoBehaviour
    {
        [SerializeField] private Collider target;
        [SerializeField] private MeshRenderer indicator;
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material litMaterial;
        [SerializeField] private VisualEffect lockBurst;

        public bool IsLit { get; private set; }
        internal Collider Target => target;

        internal void SetLit(bool lit)
        {
            if (lit == IsLit)
                return;

            IsLit = lit;
            indicator.sharedMaterial = lit ? litMaterial : idleMaterial;
            if (!lit)
                return;

            if (lockBurst != null)
                lockBurst.Play();
            AudioDirector.Play(Sfx.BeamLock, transform.position);
        }
    }
}
