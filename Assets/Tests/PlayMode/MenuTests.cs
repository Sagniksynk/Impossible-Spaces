using System.Collections;
using System.Linq;
using ImpossibleSpaces.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ImpossibleSpaces.Tests
{
    public sealed class MenuTests
    {
        /// <summary>Menu buttons are named after their label; invoking onClick is what a click does.</summary>
        private static void Click(string startsWith)
        {
            var button = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude)
                .First(b => b.name.StartsWith(startsWith));
            button.onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator TitleSettingsPlayAndPauseWork()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("TitleScreen");
            yield return null;
            yield return null;

            Click("Settings");
            yield return null;
            Assert.AreEqual(3, Object.FindObjectsByType<UnityEngine.UI.Slider>(FindObjectsInactive.Exclude).Length);
            Click("Back");
            yield return null;
            Click("Play");
            yield return null;
            yield return null;
            Assert.AreEqual("TheCloset", SceneManager.GetActiveScene().name);

            Object.FindAnyObjectByType<GameMenu>().Pause();
            yield return null;
            Assert.IsTrue(GameMenu.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
            Click("Resume");
            yield return null;
            Assert.IsFalse(GameMenu.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
