using System.Collections;
using Nova;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>The experiment menu is controller-first and safe: it pauses the simulation, always keeps one row
    /// selected, spawns through the sandbox, and restores the chosen time scale when it closes.</summary>
    public class PlaygroundMenuTests : PlayModeTestBase
    {
        static ThirdPersonPlayer Player()
        {
            var p = Object.FindAnyObjectByType<ThirdPersonPlayer>();
            return p != null ? p : GameBoot.Build();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator OpenPausesAndCloseRestoresTheClock()
        {
            var player = Player();
            var playground = Playground.Active;
            Assert.IsNotNull(playground, "no playground");
            var menu = playground.Menu;
            Assert.IsNotNull(menu, "the playground has no experiment menu");
            yield return null;

            menu.Open();
            Assert.IsTrue(menu.IsOpen);
            Assert.AreEqual(0f, Time.timeScale, "the menu must pause the simulation");
            Assert.IsTrue(player.InputBlocked, "the player still reads input while the menu is open");

            yield return new WaitForSecondsRealtime(0.15f);
            menu.Close();
            Assert.IsFalse(menu.IsOpen);
            Assert.IsFalse(player.InputBlocked);
            yield return null;
            Assert.GreaterOrEqual(Time.timeScale, 0.99f, "closing the menu did not restore the clock");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator SelectionWrapsAndActivatesTheFocusedRow()
        {
            var player = Player();
            var playground = Playground.Active;
            var menu = playground.Menu;
            yield return null;

            menu.Open();
            Assert.AreEqual(0, menu.Selected, "the first row should be focused on open");
            menu.Move(-1);
            Assert.AreEqual(menu.Items.Length - 1, menu.Selected, "selection did not wrap backwards");
            menu.Move(1);
            Assert.AreEqual(0, menu.Selected, "selection did not wrap forwards");

            playground.ClearSpawned();
            int before = playground.SpawnedCount;
            menu.Activate();
            Assert.AreEqual(before + 1, playground.SpawnedCount, "the focused spawn row did nothing");
            Assert.IsFalse(string.IsNullOrEmpty(playground.LastAction));

            menu.Close();
            yield return null;
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator SlowMotionSurvivesCloseAndRestoreDefaultsResetsIt()
        {
            var player = Player();
            var playground = Playground.Active;
            var menu = playground.Menu;
            yield return null;

            menu.Open();
            while (menu.Selected != 4) menu.Move(1);
            menu.Activate();
            Assert.IsTrue(playground.SlowMotion, "slow motion was not enabled");
            Assert.AreEqual(0f, Time.timeScale, "the open menu should stay paused");

            menu.Close();
            yield return null;
            Assert.AreEqual(0.3f, Time.timeScale, 0.02f, "slow motion was not applied after closing");

            menu.Open();
            player.walkSpeed = 9f;
            while (menu.Selected != 6) menu.Move(1);
            menu.Activate();
            Assert.IsFalse(playground.SlowMotion, "restore defaults did not clear slow motion");
            Assert.AreEqual(2.2f, player.walkSpeed, 0.01f, "restore defaults did not reset the player tuning");
            Assert.AreEqual(0f, Time.timeScale, "the open menu should stay paused");
            menu.Close();
            yield return null;
            Assert.GreaterOrEqual(Time.timeScale, 0.99f, "restore defaults should use normal speed");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator PlayerCannotDriftWhileTheMenuIsOpen()
        {
            var player = Player();
            var playground = Playground.Active;
            var menu = playground.Menu;
            yield return null;

            player.Release();
            player.Respawn();
            yield return null;
            player.Drive(Vector2.up);
            yield return new WaitForSeconds(0.3f);
            Vector3 before = player.transform.position;

            menu.Open();
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.Less(Vector3.Distance(before, player.transform.position), 0.02f,
                "the player moved while the simulation was paused");

            menu.Close();
            player.Release();
            yield return null;
        }
    }
}
