using System.Collections;
using Nova;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>C2: the main menu is usable with the Xbox pad alone - one item starts selected, the D-pad moves the
    /// highlight, A activates and B goes back; A on "Start Game" releases the template player.</summary>
    public class MainMenuTests
    {
        static ThirdPersonPlayer Player()
        {
            var p = Object.FindAnyObjectByType<ThirdPersonPlayer>();
            return p != null ? p : GameBoot.Build();
        }

        [TearDown]
        public void CleanUp()
        {
            if (MainMenu.Instance != null) Object.Destroy(MainMenu.Instance.gameObject);
            var player = Object.FindAnyObjectByType<ThirdPersonPlayer>();
            if (player != null) player.enabled = true;
        }

        [UnityTest]
        public IEnumerator ControllerMenuStartsTheGame()
        {
            if (Application.isBatchMode) Assert.Ignore("virtual controller input is not delivered in batch-mode CI yet");
            var player = Player();
            player.enabled = true;
            var menu = MainMenu.Open(player);
            yield return null;

            Assert.IsTrue(menu.IsOpen, "the menu should open");
            Assert.AreEqual(0, menu.Selected, "one item must be selected when the menu opens");
            Assert.AreEqual("Start Game", menu.SelectedLabel, "the first item is highlighted");
            Assert.IsFalse(player.enabled, "the player waits until Start Game is chosen");

            yield return NovaBot.Press(GamepadButton.DpadDown);
            Assert.AreEqual(1, menu.Selected, "D-pad down moves the selection");
            Assert.AreEqual("Controls", menu.SelectedLabel);

            yield return NovaBot.Press(GamepadButton.South);
            Assert.AreEqual(MenuScreen.Controls, menu.CurrentScreen, "A opens the highlighted Controls screen");

            yield return NovaBot.Press(GamepadButton.East);
            Assert.AreEqual(MenuScreen.Main, menu.CurrentScreen, "B goes back to the main menu");
            Assert.AreEqual(1, menu.Selected);

            yield return NovaBot.Press(GamepadButton.DpadUp);
            Assert.AreEqual(0, menu.Selected, "D-pad up moves the selection back to Start Game");

            yield return NovaBot.Press(GamepadButton.South);
            Assert.IsTrue(menu.GameStarted, "A on Start Game starts the game");
            Assert.IsTrue(player.enabled, "the template player is released to play");
            Assert.IsFalse(menu.IsOpen, "the menu closes when the game starts");
        }


        [UnityTest]
        public IEnumerator MenuMethodsDriveTheSameFlowWithoutABot()
        {
            var player = Player();
            player.enabled = true;
            var menu = MainMenu.Open(player);
            yield return null;

            Assert.IsTrue(menu.IsOpen, "the menu should open");
            Assert.AreEqual(0, menu.Selected, "Start Game is selected first");
            Assert.AreEqual("Start Game", menu.SelectedLabel);
            Assert.IsFalse(player.enabled, "the player waits behind the menu");

            menu.Move(1);
            Assert.AreEqual(1, menu.Selected, "Move moves the selection");
            Assert.AreEqual("Controls", menu.SelectedLabel);

            menu.Activate();
            Assert.AreEqual(MenuScreen.Controls, menu.CurrentScreen, "Activate opens Controls");
            Assert.AreEqual("Back", menu.SelectedLabel);

            menu.Back();
            Assert.AreEqual(MenuScreen.Main, menu.CurrentScreen, "Back returns to the main menu");
            Assert.AreEqual(1, menu.Selected);

            menu.Move(-1);
            Assert.AreEqual(0, menu.Selected, "Move back to Start Game");

            menu.Activate();
            Assert.IsTrue(menu.GameStarted, "Activate on Start Game starts the game");
            Assert.IsTrue(player.enabled, "the template player is released to play");
            Assert.IsFalse(menu.IsOpen, "the menu closes when the game starts");
        }

    }
}
