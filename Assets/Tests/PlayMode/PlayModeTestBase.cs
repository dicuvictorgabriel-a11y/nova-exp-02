using System.Collections;
using Nova;
using Nova.Studio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Shared reset for every PlayMode test: no test may leave the clock paused, a menu open, the Studio
    /// editing, or the player driven by a previous test.</summary>
    public abstract class PlayModeTestBase
    {
        [UnitySetUp]
        public IEnumerator ResetWorld()
        {
            Time.timeScale = 1f;
            NovaStudioTools.Shutdown();
            NovaBot.Remove();
            CloseMenus();
            var playground = Playground.Active;
            if (playground != null) playground.RestoreDefaults();
            else ResetDummies();
            var player = Object.FindAnyObjectByType<ThirdPersonPlayer>();
            if (player == null) player = GameBoot.Build();
            player.enabled = true;
            player.InputBlocked = false;
            player.Release();
            player.Respawn();
            player.transform.rotation = Quaternion.identity;
            if (playground == null)
            {
                player.ResetTuning();
                var camera = Object.FindAnyObjectByType<PlayerCamera>();
                if (camera != null) camera.ResetTuning();
            }
            Time.timeScale = 1f;
            yield return null;
            yield return new WaitForSecondsRealtime(0.05f);
        }

        [UnityTearDown]
        public IEnumerator CleanupWorld()
        {
            Time.timeScale = 1f;
            NovaStudioTools.Shutdown();
            NovaBot.Remove();
            CloseMenus();
            ResetDummies();
            var player = Object.FindAnyObjectByType<ThirdPersonPlayer>();
            if (player != null)
            {
                player.enabled = true;
                player.Release();
                player.InputBlocked = false;
            }
            Time.timeScale = 1f;
            yield return null;
            Time.timeScale = 1f;
        }

        static void CloseMenus()
        {
            var menu = MainMenu.Instance;
            if (menu != null)
            {
                menu.gameObject.SetActive(false);
                if (menu.Player != null) menu.Player.enabled = true;
            }
            var playground = Playground.Active;
            if (playground == null) return;
            if (playground.Menu != null) playground.Menu.Close();
            playground.SetMenuOpen(false);
            playground.SetSlowMotion(false);
            Time.timeScale = 1f;
        }

        static void ResetDummies()
        {
            foreach (var dummy in Object.FindObjectsByType<Dummy>(FindObjectsSortMode.None))
                dummy.ResetDummy();
        }
    }
}
