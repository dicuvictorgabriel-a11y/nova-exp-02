using System;
using System.Collections;
using Nova;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Feel is measured, not guessed: turning, lean, variable jump, roll, landing dip, footsteps and stair scale.</summary>
    public class MovementFeelTests : PlayModeTestBase
    {
        static ThirdPersonPlayer Player()
        {
            var p = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
            return p != null ? p : GameBoot.Build();
        }

        static string State(ThirdPersonPlayer p) =>
            $"(speed {p.Speed:0.00}, pos {p.transform.position}, timeScale {Time.timeScale:0.00}, grounded {p.Grounded})";


        static IEnumerator Fresh(ThirdPersonPlayer player)
        {
            Time.timeScale = 1f;
            player.enabled = true;
            player.InputBlocked = false;
            player.Release();
            player.Respawn();
            player.transform.rotation = Quaternion.identity;
            yield return null;
            yield return NovaPlaytest.WaitUntil(() => player.Grounded, 3f);
            Assert.IsTrue(NovaPlaytest.LastWaitOk, "the player never stood on the ground");
            yield return new WaitForSeconds(0.2f);
        }

        static IEnumerator MeasureJump(ThirdPersonPlayer player, bool cut, Action<float> result)
        {
            player.Release();
            player.Respawn();
            yield return null;
            yield return NovaPlaytest.WaitUntil(() => player.Grounded, 3f);
            float floor = player.transform.position.y;
            float peak = floor;
            player.Jump();
            float t = 0f;
            bool released = false;
            while (t < 2.5f)
            {
                yield return null;
                t += Time.deltaTime;
                peak = Mathf.Max(peak, player.transform.position.y);
                if (cut && !released && t >= 0.12f) { player.ReleaseJump(); released = true; }
                if (t > 0.15f && player.Grounded) break;
            }
            result(peak - floor);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator JumpHeightIsVariableAndCutReleaseLowersTheHop()
        {
            var player = Player();
            float full = 0f, cut = 0f;
            yield return MeasureJump(player, false, v => full = v);
            yield return MeasureJump(player, true, v => cut = v);
            Assert.That(full, Is.InRange(0.9f, 1.6f), "the full jump height is off");
            Assert.Less(cut, full * 0.85f, "releasing jump early did not shorten the hop");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator RollMovesThePlayerAndReturnsControl()
        {
            var player = Player();
            yield return Fresh(player);
            var start = player.transform.position;
            player.Roll();
            yield return NovaPlaytest.WaitUntil(() => player.Rolling, 0.5f);
            Assert.IsTrue(NovaPlaytest.LastWaitOk, "the roll never started");
            yield return NovaPlaytest.WaitUntil(() => !player.Rolling, 2f);
            Assert.IsTrue(NovaPlaytest.LastWaitOk, "the roll never ended");
            float distance = Vector3.Distance(start, player.transform.position);
            Assert.That(distance, Is.InRange(1.4f, 3.2f), "the roll did not cover a readable distance " + State(player));
            Assert.AreEqual(1, player.Rolls);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator SlowMovementTurnsFasterAndLeansIntoTheTurn()
        {
            var player = Player();
            yield return Fresh(player);
            player.Drive(new Vector2(0.2f, 0.2f));
            yield return new WaitForSeconds(1.1f);
            Assert.That(player.TurnRate, Is.GreaterThan(player.turnSpeed + 80f), "slow movement is not turning faster");

            float yaw0 = player.transform.eulerAngles.y;
            player.Drive(new Vector2(0.2f, 1f));
            yield return new WaitForSeconds(0.25f);
            float turned = Mathf.Abs(Mathf.DeltaAngle(yaw0, player.transform.eulerAngles.y));
            Assert.Greater(turned, 20f, "the player did not turn while moving");
            Assert.Greater(Mathf.Abs(player.TurnLean), 0.8f, "the character did not lean into the turn " + State(player));

            player.Drive(new Vector2(0f, 1f), true);
            yield return new WaitForSeconds(1.2f);
            Assert.That(player.TurnRate, Is.LessThan(player.turnSpeed + 20f), "sprint is not turning with the faster rate");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator LandingDipsThenRecovers()
        {
            var player = Player();
            yield return Fresh(player);
            player.Jump();
            yield return NovaPlaytest.WaitUntil(() => !player.Grounded, 1f);
            yield return NovaPlaytest.WaitUntil(() => player.Grounded, 3f);
            Assert.IsTrue(NovaPlaytest.LastWaitOk, "the player never landed");
            Assert.Greater(player.LandingDip, 0.01f, "landing produced no dip");
            Assert.Greater(player.LastLandingSpeed, 1.5f, "landing speed was not measured");
            yield return new WaitForSeconds(0.8f);
            Assert.Less(player.LandingDip, 0.01f, "the landing dip never recovered");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator FootstepsJumpLandAndWhooshUseTheAudioPool()
        {
            var player = Player();
            yield return Fresh(player);
            var audio = GameAudio.Instance;
            Assert.IsNotNull(audio, "the GameAudio pool was not created");
            Assert.GreaterOrEqual(audio.SourceCount, 4, "the shared audio pool is too small");
            Assert.IsTrue(audio.HasFootsteps, "no footstep clips were loaded");
            Assert.IsTrue(audio.AmbientPlaying, "the ambient source is not playing");
            audio.ResetCounters();

            player.Drive(new Vector2(0f, 0.7f));
            yield return new WaitForSeconds(1.6f);
            player.Release();
            Assert.That(audio.FootstepsPlayed, Is.InRange(2, 12), "footsteps are missing or spamming " + State(player));

            player.Jump();
            yield return NovaPlaytest.WaitUntil(() => !player.Grounded, 1f);
            yield return NovaPlaytest.WaitUntil(() => player.Grounded, 3f);
            Assert.Greater(audio.JumpsPlayed, 0, "jumping produced no sound");
            Assert.Greater(audio.LandingsPlayed, 0, "landing produced no sound");

            player.Punch();
            yield return NovaPlaytest.WaitUntil(() => player.AttackPhase != "Idle", 1f);
            Assert.Greater(audio.WhooshesPlayed, 0, "the punch produced no whoosh");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator StylizedPropsAreImportedModels()
        {
            Player();
            yield return null;
            var lamp = GameObject.Find("Low Poly Lamp");
            var barrier = GameObject.Find("Low Poly Barrier");
            var football = GameObject.Find("Low Poly Football");
            Assert.IsNotNull(lamp, "the low-poly lamp is missing");
            Assert.IsNotNull(barrier, "the low-poly barrier is missing");
            Assert.IsNotNull(football, "the low-poly football is missing");
            Assert.IsNotNull(barrier.GetComponentInChildren<MeshRenderer>(), "the barrier is not an imported mesh");
            Assert.IsNotNull(football.GetComponentInChildren<MeshRenderer>(), "the football is not an imported mesh");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator StairsAreHumanScaleAndGiantStepsRemainAsACourse()
        {
            Player();
            yield return null;
            var s0 = GameObject.Find("Step 0");
            var s1 = GameObject.Find("Step 1");
            var g0 = GameObject.Find("Giant Step 0");
            var g1 = GameObject.Find("Giant Step 1");
            Assert.IsNotNull(s0, "the main stairs are missing");
            Assert.IsNotNull(s1, "the main stairs are missing");
            Assert.IsNotNull(g0, "the giant-step course is missing");
            Assert.IsNotNull(g1, "the giant-step course is missing");

            float rise = GameBoot.Bounds(s1).max.y - GameBoot.Bounds(s0).max.y;
            float tread = GameBoot.Bounds(s1).center.z - GameBoot.Bounds(s0).center.z;
            Assert.That(rise, Is.InRange(0.15f, 0.18f), "main stair rise is not 17 cm");
            Assert.That(tread, Is.InRange(0.27f, 0.31f), "main stair tread is not 29 cm");

            float giantRise = GameBoot.Bounds(g1).max.y - GameBoot.Bounds(g0).max.y;
            float giantTread = GameBoot.Bounds(g1).center.z - GameBoot.Bounds(g0).center.z;
            Assert.That(giantRise, Is.InRange(0.29f, 0.31f), "the obstacle-course step is not 30 cm");
            Assert.That(giantTread, Is.InRange(0.37f, 0.41f), "the obstacle-course tread is not 39 cm");
        }
    }
}
