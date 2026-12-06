using System.Collections;
using System.Collections.Generic;
using ImpossibleSpaces.Player;
using ImpossibleSpaces.Portals;
using ImpossibleSpaces.Puzzles;
using ImpossibleSpaces.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ImpossibleSpaces.Tests
{
    /// <summary>
    /// Solves each shipped chamber with real physics, portals and carry code. Walking is scripted velocity;
    /// "Stand" relocates the player between interesting spots.
    /// </summary>
    public sealed class ChamberTests
    {
        private Rigidbody _player;
        private ClosetCubeCarry _carry;

        private IEnumerator Load(string scene)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            var controller = Object.FindAnyObjectByType<FirstPersonController>();
            controller.enabled = false;
            _player = controller.GetComponent<Rigidbody>();
            _player.linearVelocity = Vector3.zero;
            _carry = controller.GetComponent<ClosetCubeCarry>();
            yield return Wait(0.3f);
        }

        private static IEnumerator Wait(float seconds)
        {
            int steps = Mathf.CeilToInt(seconds / Time.fixedDeltaTime);
            for (int i = 0; i < steps; i++)
                yield return new WaitForFixedUpdate();
            yield return null;
        }

        private IEnumerator Stand(Vector3 position, Vector3 forward, Vector3? up = null, float settle = 1f)
        {
            Quaternion rotation = Quaternion.LookRotation(forward, up ?? Vector3.up);
            _player.linearVelocity = Vector3.zero;
            _player.position = position;
            _player.rotation = rotation;
            _player.transform.SetPositionAndRotation(position, rotation);
            _player.GetComponent<PortalTraveller>().Rebase();
            yield return Wait(settle);
        }

        /// <summary>Walks along the player's own forward, so it keeps going correctly after a portal turns them.</summary>
        private IEnumerator Walk(float metres, float speed = 3f)
        {
            int steps = Mathf.CeilToInt(metres / (speed * Time.fixedDeltaTime));
            // The final walk of a chamber ends in a scene load, which destroys the player.
            for (int i = 0; i < steps && _player != null; i++)
            {
                _player.linearVelocity = _player.rotation * Vector3.forward * speed;
                yield return new WaitForFixedUpdate();
            }
            if (_player != null)
                _player.linearVelocity = Vector3.zero;
            yield return Wait(0.8f);
        }

        private static Collider Find(string name) => GameObject.Find(name).GetComponent<Collider>();

        private IEnumerator PickUp(Collider prop)
        {
            _carry.PickUp(prop);
            yield return Wait(1f);
        }

        private IEnumerator Drop()
        {
            Assert.IsTrue(_carry.TryDrop(), "drop was blocked");
            yield return Wait(1.5f);
        }

        [UnityTest]
        public IEnumerator TheCloset_CarryTheHallCubeOutThroughTheTinyDoor()
        {
            yield return Load("TheCloset");
            var puzzle = Object.FindAnyObjectByType<ClosetPuzzle>();
            Collider cube = Find("PuzzleCube");

            yield return Walk(4f);
            Assert.That(_player.position.x, Is.GreaterThan(20f), "walking into the closet should arrive in the hall");

            yield return Stand(new Vector3(31.5f, 1f, -4.3f), Vector3.forward);
            yield return PickUp(cube);
            yield return Stand(new Vector3(30f, 1f, -5.5f), Vector3.back, settle: 1.5f);
            yield return Walk(4f);
            Assert.That(_player.position.x, Is.LessThan(10f), "player did not leave through the closet");
            Assert.That(cube.attachedRigidbody.position.x, Is.LessThan(10f), "cube did not follow through the doorway");
            Assert.IsFalse(puzzle.DoorOpen);

            yield return Stand(new Vector3(1.7f, 1f, -1.55f), Vector3.back, settle: 1.5f);
            yield return Drop();
            Assert.IsTrue(puzzle.PlatePressed);
            Assert.IsTrue(puzzle.DoorOpen);

            yield return Stand(new Vector3(0f, 1f, -3.2f), Vector3.back, settle: 0.8f);
            yield return Walk(2.6f);
            Assert.AreEqual("TheTurningHouse", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator TheTurningHouse_ThePreviewedThrowIsTheThrowThatLands()
        {
            yield return ThrowOntoThePlate(reachThroughTheDoor: false);
        }

        // Near the first doorway the held sphere is already in the hall while the player is not.
        [UnityTest]
        public IEnumerator TheTurningHouse_AThrowWithTheSphereAlreadyThroughTheDoorStillCounts()
        {
            yield return ThrowOntoThePlate(reachThroughTheDoor: true);
        }

        private IEnumerator ThrowOntoThePlate(bool reachThroughTheDoor)
        {
            yield return Load("TheTurningHouse");
            var puzzle = Object.FindAnyObjectByType<ClosetPuzzle>();
            var sphere = Object.FindAnyObjectByType<TurningSphere>();
            var body = sphere.GetComponent<Rigidbody>();
            Camera camera = Camera.main;
            Transform pivot = camera.transform.parent;
            var portals = new List<PortalTraversal>(Object.FindObjectsByType<PortalTraversal>(FindObjectsInactive.Exclude));
            BoxCollider sensor = GameObject.Find("LandingPlate").transform.Find("Sensor").GetComponent<BoxCollider>();

            // Search the aim with the same predictor that draws the arc.
            var legs = new[] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
            var good = new List<(float z, float pitch, float yaw)>();
            float solvedZ = 0f, solvedPitch = 0f, solvedYaw = 0f;
            foreach (float z in reachThroughTheDoor ? new[] { 0.6f } : new[] { -0.5f, -1.5f })
            {
                yield return Stand(new Vector3(0f, 1f, reachThroughTheDoor ? -1.5f : z), Vector3.forward, settle: 0.3f);
                if (!_carry.IsHolding)
                    yield return PickUp(sphere.GetComponent<Collider>());
                else
                    yield return Wait(0.8f);
                if (reachThroughTheDoor)
                {
                    yield return Walk(z + 1.5f, 2f);
                    Assert.AreEqual("LargeRoom", sphere.Room.name, "the sphere should be through the doorway");
                    Assert.That(_player.position.x, Is.LessThan(10f), "the player should not be");
                }

                for (float yaw = -8f; yaw <= 8f; yaw += 0.5f)
                for (float pitch = 5f; pitch >= -40f; pitch -= 0.5f)
                {
                    pivot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
                    int used = TrajectoryPredictor.Predict(body.position, camera.transform.forward * TurningSphere.LaunchSpeed,
                        sphere.Room, portals.ToArray(), 0.2375f, Time.fixedDeltaTime, 150, legs);
                    if (used >= 2 && sensor.bounds.SqrDistance(legs[used - 1][legs[used - 1].Count - 1]) < 0.15f)
                        good.Add((z, pitch, yaw));
                }

                if (good.Count == 0)
                    continue;

                (solvedZ, solvedPitch, solvedYaw) = good[good.Count / 2];
                break;
            }

            Assert.That(good.Count, Is.GreaterThan(0), "no aim in the start room reaches the plate");
            Debug.Log($"Turning House solution: stand z={solvedZ}, pitch={solvedPitch}, yaw={solvedYaw}, {good.Count} aim samples");
            pivot.localRotation = Quaternion.Euler(solvedPitch, solvedYaw, 0f);
            yield return Wait(0.2f);
            _carry.ThrowHeld();
            yield return Wait(4f);

            Assert.IsTrue(sphere.CompletedRoute, "sphere did not cross A then C");
            Assert.IsTrue(puzzle.PlatePressed, "sphere missed the plate");
            Assert.IsTrue(puzzle.DoorOpen);
        }

        [UnityTest]
        public IEnumerator TheTurningHouse_GravityGrabsYouAndLetsGo()
        {
            yield return Load("TheTurningHouse");
            var controller = _player.GetComponent<FirstPersonController>();
            Vector3 roomUp = GameObject.Find("LandingRoom").transform.up;

            yield return Stand(new Vector3(30f, 1f, 4f), Vector3.forward, settle: 0.3f);
            yield return Walk(1.3f);
            Assert.That(_player.position.x, Is.GreaterThan(55f), "did not cross into the landing room");
            controller.enabled = true;
            yield return new WaitForSeconds(2f);
            Assert.That(Vector3.Angle(_player.rotation * Vector3.up, roomUp), Is.LessThan(1f), "gravity never turned");
            Assert.IsTrue(controller.IsGrounded, $"not standing on the new floor: {_player.position}");
            Assert.IsFalse(_player.isKinematic);

            controller.enabled = false;
            yield return Stand(new Vector3(63f, -2.7f, -1.05f), Vector3.right, roomUp, 0.3f);
            yield return Walk(1.8f);
            Assert.That(_player.position.x, Is.LessThan(40f), "did not cross back into the hall");
            controller.enabled = true;
            yield return new WaitForSeconds(2f);
            Assert.That(Vector3.Angle(_player.rotation * Vector3.up, Vector3.up), Is.LessThan(1f), "gravity never turned back");
            Assert.IsTrue(controller.IsGrounded, $"not standing in the hall: {_player.position}");
        }

        [UnityTest]
        public IEnumerator TheInfiniteChamber_CarryThePrismOutAndTurnTheBeam()
        {
            yield return Load("TheInfiniteChamber");
            var puzzle = Object.FindAnyObjectByType<InfiniteChamberPuzzle>();
            var receiver = Object.FindAnyObjectByType<BeamReceiver>();
            var emitter = Object.FindAnyObjectByType<BeamEmitter>();
            Collider prism = Find("Prism");
            Assert.IsFalse(receiver.IsLit);

            yield return Stand(new Vector3(33f, 1f, -3.4f), Vector3.forward);
            yield return PickUp(prism);
            yield return Stand(new Vector3(30f, 1f, -5.5f), Vector3.back, settle: 1.5f);
            yield return Walk(4.5f);
            Assert.That(prism.attachedRigidbody.position.x, Is.LessThan(10f), "prism did not come out of the hall");

            yield return Stand(new Vector3(-0.5f, 1f, 0.2f), Vector3.back, settle: 1.5f);
            // Q/F steps are 15 degrees and the drop snaps to 45: try headings the way a player would.
            for (int attempt = 0; attempt < 8 && !receiver.IsLit; attempt++)
            {
                if (!_carry.IsHolding)
                    yield return PickUp(prism);
                _carry.Turn(3);
                yield return Wait(0.4f);
                yield return Drop();
            }

            Assert.AreEqual(2, emitter.LastHopCount);
            Assert.AreEqual(1, emitter.ReflectionCount);
            Assert.IsTrue(receiver.IsLit);
            Assert.IsTrue(puzzle.DoorOpen);
        }

        [UnityTest]
        public IEnumerator TheEndlessHall_LoopInvertAndWeighBothPlates()
        {
            yield return Load("TheEndlessHall");
            var puzzle = Object.FindAnyObjectByType<EndlessHallPuzzle>();
            Collider cubeA = Find("Cube A");
            Collider cubeB = Find("Cube B");

            // The corridor is a loop: walking out of one end arrives at the other.
            yield return Stand(new Vector3(0f, 1f, -10f), Vector3.back);
            yield return Walk(4f);
            Assert.That(_player.position.z, Is.GreaterThan(8f));

            // Cube A goes through the side doorway and onto the ceiling plate.
            yield return Stand(new Vector3(1.4f, 1f, -8.4f), Vector3.forward);
            yield return PickUp(cubeA);
            yield return Stand(new Vector3(-1.6f, 1f, -6f), Vector3.left, settle: 1.5f);
            yield return Walk(3.2f);
            Assert.That((_player.rotation * Vector3.up).y, Is.LessThan(-0.9f), "doorway should invert the player");
            Assert.That(cubeA.attachedRigidbody.position.y, Is.GreaterThan(2.5f), "cube should follow onto the ceiling");

            yield return Stand(new Vector3(-1.4f, 4f, -7.2f), Vector3.back, Vector3.down, 1.5f);
            yield return Drop();
            yield return Wait(1f);
            Assert.AreEqual(1, puzzle.PressedPlates, $"ceiling plate: cube at {cubeA.attachedRigidbody.position}");

            // Cube B sits behind the glass. The only way there and back is around the loop.
            yield return Stand(new Vector3(-1.2f, 1f, 7.4f), Vector3.back);
            yield return PickUp(cubeB);
            yield return Stand(new Vector3(0f, 1f, 9f), Vector3.forward, settle: 1.5f);
            yield return Walk(5f);
            Assert.That(_player.position.z, Is.LessThan(0f));
            Assert.That(cubeB.attachedRigidbody.position.z, Is.LessThan(0f), "cube B did not come round the loop");

            yield return Stand(new Vector3(2f, 1f, -7.8f), Vector3.back, settle: 1.5f);
            yield return Drop();
            Assert.AreEqual(2, puzzle.PressedPlates, $"floor plate: cube at {cubeB.attachedRigidbody.position}");
            Assert.IsTrue(puzzle.DoorOpen);

            yield return Stand(new Vector3(-2.4f, 1f, -0.5f), Vector3.left);
            yield return Walk(3f);
            Assert.IsTrue(puzzle.IsSolved);
            Assert.IsTrue(Hud.Current.CompletionShown);
        }
    }
}
