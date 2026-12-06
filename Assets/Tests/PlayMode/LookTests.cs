using System.Collections;
using ImpossibleSpaces.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ImpossibleSpaces.Tests
{
    public sealed class LookTests
    {
        /// <summary>
        /// Yaw once went through the Rigidbody and only reached the camera on the next physics step, which
        /// made turning stutter. It has to land on the camera immediately.
        /// </summary>
        [UnityTest]
        public IEnumerator MouseYawReachesTheCameraWithoutWaitingForPhysics()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("TheCloset");
            yield return null;
            yield return null;
            var controller = Object.FindAnyObjectByType<FirstPersonController>();
            Transform camera = Camera.main.transform;
            Vector3 before = camera.forward;

            controller.Look(new Vector2(30f, 0f));

            Assert.That(Vector3.SignedAngle(before, camera.forward, Vector3.up), Is.EqualTo(30f).Within(0.5f));
            Assert.That(Vector3.Angle(controller.Heading * Vector3.forward, camera.forward), Is.LessThan(0.5f));
        }
    }
}
