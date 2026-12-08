using System.Collections;
using Nova;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Combat feel is measured, not assumed: the jab has real startup/active/recovery windows, lands exactly one
    /// hit per strike with hit-stop and impulse, and the second press inside the window becomes the heavier cross.</summary>
    public class CombatTests : PlayModeTestBase
    {
        static ThirdPersonPlayer Player()
        {
            var p = Object.FindAnyObjectByType<ThirdPersonPlayer>();
            return p != null ? p : GameBoot.Build();
        }

        static IEnumerator Fresh(ThirdPersonPlayer player)
        {
            var playground = Playground.Active;
            if (playground != null)
            {
                if (playground.Menu != null && playground.Menu.IsOpen) playground.Menu.Close();
                playground.SetSlowMotion(false);
            }
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.12f);
            player.Release();
            player.InputBlocked = false;
            player.Respawn();
            yield return null;
            yield return NovaPlaytest.WaitUntil(() => player.Grounded, 3f);
            Assert.IsTrue(NovaPlaytest.LastWaitOk, "player never grounded");
            yield return new WaitForSeconds(0.2f);
        }

        static Dummy placed;

        static IEnumerator PlaceDummy(ThirdPersonPlayer player)
        {
            var dummy = Object.FindAnyObjectByType<Dummy>();
            Assert.IsNotNull(dummy, "the playground has no sparring dummy");
            dummy.ResetDummy();
            yield return null;
            Vector3 forward = player.transform.forward;
            dummy.transform.position = player.transform.position + forward * 0.95f + Vector3.up * 0.02f;
            player.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            Physics.SyncTransforms();
            placed = dummy;
            yield return new WaitForSeconds(0.25f);
        }


        [UnityTest, Timeout(30000)]
        public IEnumerator JabHasStartupActiveRecoveryAndHitsOnce()
        {
            var player = Player();
            yield return Fresh(player);
            yield return PlaceDummy(player);
            var dummy = placed;
            int hitsBefore = dummy.Hits;
            Vector3 dummyStart = dummy.transform.position;

            float started = Time.realtimeSinceStartup;
            player.Punch();
            yield return null;
            bool sawStartup = false, sawActive = false, sawRecovery = false;
            float firstActive = -1f, firstHit = -1f, hitScale = -1f;

            while (Time.realtimeSinceStartup - started < 3f && player.AttackPhase != "Idle")
            {
                if (player.AttackPhase == "Startup") sawStartup = true;
                if (player.AttackPhase == "Active")
                {
                    sawActive = true;
                    if (firstActive < 0f) firstActive = Time.realtimeSinceStartup - started;
                }
                if (player.AttackPhase == "Recovery") sawRecovery = true;
                if (dummy.Hits > hitsBefore && firstHit < 0f)
                {
                    firstHit = Time.realtimeSinceStartup - started;
                    hitScale = Time.timeScale;
                }
                yield return null;
            }

            Assert.IsTrue(sawStartup, "no startup window");
            Assert.IsTrue(sawActive, "no active window");
            Assert.IsTrue(sawRecovery, "no recovery window");
            Assert.Greater(firstActive, 0.05f, "the jab became active too early");
            Assert.Less(firstActive, 0.25f, "the jab startup is too slow");
            Assert.GreaterOrEqual(dummy.Hits, hitsBefore + 1, "the jab never connected");
            Assert.AreEqual(1, player.HitsLanded, "one jab should count one hit");
            Assert.Less(hitScale, 0.5f, "no hit-stop was applied on impact");
            Assert.Greater(firstHit, firstActive - 0.02f, "hit landed before the active window");
            Assert.That(player.LastInputToHitMs, Is.InRange(60f, 300f), "input-to-hit is outside the feel target");
            Assert.That(player.LastHitStopMs, Is.InRange(30f, 120f), "hit-stop length is outside the feel target");
            Assert.IsFalse(dummy.Down, "a jab should stagger, not knock the dummy down");

            yield return NovaPlaytest.WaitUntil(() => player.AttackPhase == "Idle", 3f);
            Assert.AreEqual(hitsBefore + 1, dummy.Hits, "one strike hit the dummy more than once");
            Vector3 moved = dummy.transform.position - dummyStart;
            Assert.Greater(new Vector2(moved.x, moved.z).magnitude, 0.08f, "the jab did not push the dummy");
            yield return null;
            Assert.GreaterOrEqual(Time.timeScale, 0.99f, "the clock did not return to normal after hit-stop");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator SecondPressInWindowStartsTheCross()
        {
            var player = Player();
            yield return Fresh(player);
            yield return PlaceDummy(player);
            var rb = placed.GetComponent<Rigidbody>();
            rb.isKinematic = true;

            player.Punch();
            yield return NovaPlaytest.WaitUntil(() => player.AttackPhase == "Recovery", 2f);
            Assert.IsTrue(NovaPlaytest.LastWaitOk, "the jab never reached recovery");
            Assert.AreEqual("Jab", player.CurrentAttack);
            player.Punch();
            yield return NovaPlaytest.WaitUntil(() => player.CurrentAttack == "Cross" && player.AttackPhase != "Idle", 2f);
            Assert.IsTrue(NovaPlaytest.LastWaitOk, "the queued cross never started");
            Assert.AreEqual(2, player.Punches, "the combo should be exactly two attacks");
            yield return NovaPlaytest.WaitUntil(() => player.AttackPhase == "Idle", 3f);
            Assert.AreEqual("Cross", player.CurrentAttack);
            Assert.AreEqual(2, placed.Hits, "both combo strikes should connect");
            Assert.AreEqual(2, player.HitsLanded);
            Assert.GreaterOrEqual(player.Impulses, 1, "the heavy cross did not trigger the camera impulse");
            Assert.IsTrue(placed.Down, "the heavy cross should knock the dummy down");
            Assert.IsNotNull(GameAudio.Instance, "the audio pool is missing");
            Assert.GreaterOrEqual(GameAudio.Instance.HitsPlayed, 2, "both strikes should play hit sounds");
            Assert.GreaterOrEqual(GameAudio.Instance.BodyFallsPlayed, 1, "the knockdown should play a body-fall sound");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator PunchOutsideTheWindowStartsAJabAgain()
        {
            var player = Player();
            yield return Fresh(player);

            player.Punch();
            yield return NovaPlaytest.WaitUntil(() => player.AttackPhase != "Idle", 1f);
            yield return NovaPlaytest.WaitUntil(() => player.AttackPhase == "Idle", 2f);
            yield return new WaitForSeconds(0.6f);
            player.Punch();
            yield return NovaPlaytest.WaitUntil(() => player.AttackPhase != "Idle", 1f);
            Assert.AreEqual("Jab", player.CurrentAttack, "a late press must restart the combo");
            yield return NovaPlaytest.WaitUntil(() => player.AttackPhase == "Idle", 2f);
        }
    }
}
