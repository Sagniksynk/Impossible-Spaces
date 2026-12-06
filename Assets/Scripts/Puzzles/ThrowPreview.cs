using System.Collections.Generic;
using ImpossibleSpaces.Core;
using ImpossibleSpaces.Portals;
using UnityEngine;

namespace ImpossibleSpaces.Puzzles
{
    /// <summary>Dotted arc for the held sphere, drawn through every portal it would cross.</summary>
    [RequireComponent(typeof(ClosetCubeCarry))]
    [DefaultExecutionOrder(180)]
    public sealed class ThrowPreview : MonoBehaviour
    {
        private const int Legs = 4;
        private const int Steps = 150;

        [SerializeField] private PortalTraversal[] portals;
        [SerializeField] private Material lineMaterial;

        private readonly List<Vector3>[] _points = new List<Vector3>[Legs];
        private readonly LineRenderer[] _lines = new LineRenderer[Legs];
        private ClosetCubeCarry _carry;

        internal int VisibleLegs { get; private set; }

        private void Awake()
        {
            _carry = GetComponent<ClosetCubeCarry>();
            for (int i = 0; i < Legs; i++)
            {
                _points[i] = new List<Vector3>(Steps + 2);
                var line = new GameObject("Throw Preview " + (i + 1)).AddComponent<LineRenderer>();
                line.sharedMaterial = lineMaterial;
                line.widthMultiplier = 0.035f;
                line.textureMode = LineTextureMode.Tile;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.enabled = false;
                _lines[i] = line;
            }
        }

        private void LateUpdate()
        {
            VisibleLegs = 0;
            TurningSphere sphere = _carry.HeldSphere;
            if (sphere != null && GameSettings.ThrowPreview)
            {
                var body = sphere.GetComponent<Rigidbody>();
                float radius = sphere.GetComponent<SphereCollider>().radius * sphere.transform.lossyScale.x;
                VisibleLegs = TrajectoryPredictor.Predict(body.position, _carry.AimDirection * TurningSphere.LaunchSpeed,
                    sphere.Room, portals, radius * 0.95f, Time.fixedDeltaTime, Steps, _points);
            }

            for (int i = 0; i < Legs; i++)
            {
                bool visible = i < VisibleLegs && _points[i].Count > 1;
                _lines[i].enabled = visible;
                if (!visible)
                    continue;

                _lines[i].positionCount = _points[i].Count;
                for (int p = 0; p < _points[i].Count; p++)
                    _lines[i].SetPosition(p, _points[i][p]);
            }
        }
    }
}
