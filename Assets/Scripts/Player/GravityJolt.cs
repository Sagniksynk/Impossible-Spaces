using ImpossibleSpaces.Audio;
using ImpossibleSpaces.Core;
using ImpossibleSpaces.Portals;
using UnityEngine;

namespace ImpossibleSpaces.Player
{
    /// <summary>
    /// You walk into a sideways room still obeying your own "down". A beat later the room's gravity grabs you:
    /// the view rolls, loose fragments drop, and you land on what was a wall.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(FirstPersonController), typeof(PortalTraveller))]
    public sealed class GravityJolt : MonoBehaviour
    {
        private const float Delay = 0.4f;
        private const float RollTime = 0.7f;
        private const float GentleRollTime = 1.3f;
        // Half the capsule's height plus a skin: closer than this to the new floor and it would clip.
        private const float Clearance = 1.05f;
        private const float ShakeSize = 0.035f;

        [SerializeField] private Material fragmentMaterial;

        private Rigidbody _body;
        private FirstPersonController _controller;
        private PortalTraveller _traveller;
        private ParticleSystem _fragments;
        private Vector3 _up;
        private Vector3 _axis;
        private float _wait;
        private float _progress;
        private float _duration;
        private float _angle;
        private Quaternion _from;
        private Vector3 _start;
        private Vector3 _end;

        internal bool Pending => _wait > 0f;
        internal bool Rolling { get; private set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _controller = GetComponent<FirstPersonController>();
            _traveller = GetComponent<PortalTraveller>();
        }

        private void OnEnable() => _traveller.Transferred += OnTransferred;
        private void OnDisable() => _traveller.Transferred -= OnTransferred;

        private void OnTransferred(PortalTraversal source, PortalTraversal destination)
        {
            _wait = 0f;
            if (!destination.TryGetComponent(out RoomGravity gravity)
                || Vector3.Angle(_body.rotation * Vector3.up, gravity.Up) < 5f)
                return;

            _up = gravity.Up;
            _axis = destination.transform.forward;
            _wait = Delay;
        }

        private void Update()
        {
            if (_wait > 0f)
            {
                _wait -= Time.deltaTime;
                if (_wait <= 0f)
                    Begin();
                return;
            }

            if (!Rolling)
                return;

            _progress = Mathf.Min(1f, _progress + Time.deltaTime / _duration);
            float eased = Mathf.SmoothStep(0f, 1f, _progress);
            Place(Vector3.Lerp(_start, _end, eased), Quaternion.AngleAxis(_angle * eased, _axis) * _from);
            _controller.Shake = GameSettings.GentleRoll ? 0f : ShakeSize * (1f - eased);

            if (_progress >= 1f)
                Finish();
        }

        private void Begin()
        {
            _from = _body.rotation;
            _angle = Vector3.SignedAngle(_from * Vector3.up, _up, _axis);
            _start = _end = _body.position;
            if (Physics.Raycast(_start, -_up, out RaycastHit floor, Clearance, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                _end += _up * (Clearance - floor.distance);

            _progress = 0f;
            _duration = GameSettings.GentleRoll ? GentleRollTime : RollTime;
            Rolling = true;
            _controller.Suspended = true;

            // Driven per rendered frame: physics-rate rotation would judder.
            _body.linearVelocity = Vector3.zero;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _body.isKinematic = true;
            _body.interpolation = RigidbodyInterpolation.None;

            AudioDirector.Play(Sfx.GravityShift, _start);
            DropFragments();
        }

        private void Finish()
        {
            Rolling = false;
            _controller.Shake = 0f;
            _controller.Suspended = false;
            _body.isKinematic = false;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _body.linearVelocity = Vector3.zero;
            _traveller.Rebase();
        }

        private void Place(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            _body.position = position;
            _body.rotation = rotation;
        }

        private void DropFragments()
        {
            if (fragmentMaterial == null)
                return;

            if (_fragments == null)
                _fragments = BuildFragments();

            _fragments.transform.position = _body.position;
            var force = _fragments.forceOverLifetime;
            force.x = -_up.x * 9f;
            force.y = -_up.y * 9f;
            force.z = -_up.z * 9f;
            _fragments.Emit(70);
        }

        private ParticleSystem BuildFragments()
        {
            var system = new GameObject("Gravity Fragments").AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.07f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.8f;
            var force = system.forceOverLifetime;
            force.enabled = true;
            force.space = ParticleSystemSimulationSpace.World;
            system.GetComponent<ParticleSystemRenderer>().sharedMaterial = fragmentMaterial;
            system.Play();
            return system;
        }
    }
}
