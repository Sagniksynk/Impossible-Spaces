using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ImpossibleSpaces.Portals;
using ImpossibleSpaces.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ImpossibleSpaces.Tests
{
    /// <summary>The GDD acceptance cases for crossing: high speed, grazing angles, and no repeat transfer.</summary>
    public sealed class TraversalTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private PortalTraversal _entry;
        private PortalTraversal _exit;
        private Rigidbody _body;
        private int _transfers;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _entry = Portal("Entry", new Vector3(500f, 0f, 0f), Quaternion.identity, out PortalView entryView);
            _exit = Portal("Exit", new Vector3(540f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), out PortalView exitView);
            Link(entryView, exitView);
            Link(exitView, entryView);
            _entry.gameObject.SetActive(true);
            _exit.gameObject.SetActive(true);

            var traveller = new GameObject("Traveller");
            _made.Add(traveller);
            traveller.transform.position = new Vector3(500f, 1f, 3f);
            _body = traveller.AddComponent<Rigidbody>();
            _body.useGravity = false;
            traveller.AddComponent<SphereCollider>().radius = 0.25f;
            traveller.AddComponent<PortalTraveller>().Transferred += (_, __) => _transfers++;
            _transfers = 0;
            yield return new WaitForFixedUpdate();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
                Object.Destroy(made);
            _made.Clear();
        }

        private PortalTraversal Portal(string name, Vector3 position, Quaternion rotation, out PortalView view)
        {
            var portal = new GameObject(name);
            _made.Add(portal);
            portal.SetActive(false);
            // Every shipped portal sits under its room, which supplies local gravity.
            var room = new GameObject(name + " Room");
            _made.Add(room);
            portal.transform.SetParent(room.transform);
            portal.transform.SetPositionAndRotation(position, rotation);
            var box = portal.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1.4f, 0f);
            box.size = new Vector3(2.4f, 2.8f, 4f);
            view = portal.AddComponent<PortalView>();
            return portal.AddComponent<PortalTraversal>();
        }

        private static void Link(PortalView from, PortalView to)
        {
            typeof(PortalView).GetField("linkedPortal", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(from, to);
        }

        private IEnumerator Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
                yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator FastBodyCrossesOnceAndKeepsItsSpeed()
        {
            _body.linearVelocity = new Vector3(0f, 0f, -35f);
            yield return Run(0.3f);
            Assert.AreEqual(1, _transfers);
            Assert.That(_body.position.x, Is.GreaterThan(540f));
            Assert.That(Vector3.Distance(_body.linearVelocity, _exit.transform.forward * 35f), Is.LessThan(0.5f));
        }

        [UnityTest]
        public IEnumerator GrazingApproachCrossesExactlyOnce()
        {
            _body.position = new Vector3(499.2f, 1f, 0.15f);
            _body.transform.position = _body.position;
            _body.GetComponent<PortalTraveller>().Rebase();
            yield return Run(0.1f);
            _body.linearVelocity = new Vector3(4f, 0f, -0.8f);
            yield return Run(0.4f);
            Assert.AreEqual(1, _transfers);
        }

        [UnityTest]
        public IEnumerator ApproachFromBehindNeverTransfers()
        {
            _body.position = new Vector3(500f, 1f, -3f);
            _body.transform.position = _body.position;
            _body.GetComponent<PortalTraveller>().Rebase();
            _body.linearVelocity = new Vector3(0f, 0f, 8f);
            yield return Run(0.8f);
            Assert.AreEqual(0, _transfers);
        }

        [UnityTest]
        public IEnumerator MissingTheOpeningDoesNotTransfer()
        {
            _body.position = new Vector3(502f, 1f, 3f);
            _body.transform.position = _body.position;
            _body.GetComponent<PortalTraveller>().Rebase();
            _body.linearVelocity = new Vector3(0f, 0f, -8f);
            yield return Run(0.8f);
            Assert.AreEqual(0, _transfers);
        }

        [UnityTest]
        public IEnumerator PredictedThrowContinuesOutOfTheExitPortal()
        {
            var legs = new[] { new List<Vector3>(), new List<Vector3>() };
            int used = TrajectoryPredictor.Predict(new Vector3(500f, 1.4f, 3f), new Vector3(0f, 0f, -18f),
                _entry.Room, new[] { _entry }, 0.2f, Time.fixedDeltaTime, 30, legs);
            Assert.AreEqual(2, used);
            Assert.That(legs[1][legs[1].Count - 1].x, Is.GreaterThan(541f));
            yield return null;
        }
    }
}
