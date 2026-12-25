using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SpriteStudio.Runtime;
using SpriteStudio.SsRuntime;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SpriteStudio.Runtime.Tests
{
    /// <summary>
    /// An independently played instance or effect moves only while the top-level animation plays: it holds under a
    /// pause, a stop and the end of the last loop, whatever other tracks go on doing, and the tick the animation
    /// ends on still reaches it. Run through the update manager, in the parallel pass and in the serial one.
    ///
    /// Uses the "overall/Instance" and "overall/Effect" fixtures, which the conversion that produces the
    /// clipping-mask fixture writes alongside it; without them the tests are ignored.
    /// </summary>
    public class SpriteStudioIndependentPlaybackTests
    {
        private const string Instance = "Instance";
        private const string Effect = "Effect";
        private const int Held = 10; // ticks a held character is watched for

        private readonly List<Object> _objects = new List<Object>();
        private bool _parallel;

        [SetUp]
        public void SetUp()
        {
            _parallel = SpriteStudioUpdateManager.ParallelFrameData;
            Time.captureDeltaTime = 1f / 60f;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _objects) if (o != null) Object.DestroyImmediate(o);
            _objects.Clear();
            SpriteStudioUpdateManager.ParallelFrameData = _parallel;
            Time.captureDeltaTime = 0f;
        }

        // ---- the top-level animation is not playing: the children hold ----

        [UnityTest]
        public IEnumerator Pause_HoldsTheChildren_AndResumeCarriesThemOn(
            [Values(Instance, Effect)] string fixture, [Values(true, false)] bool parallel)
        {
            var players = Play(fixture, parallel);
            yield return Ticks(20);
            foreach (var p in players) p.Pause();
            yield return null;

            ulong held = Drawn(players[0]);
            for (int i = 0; i < Held; i++)
            {
                yield return null;
                Assert.AreEqual(held, Drawn(players[0]), $"paused tick {i} moved a child");
                Assert.IsTrue(players[0].InternalPlayer._geometryBuilder._frameSkipped, $"paused tick {i} was built again");
            }

            foreach (var p in players) p.Resume();
            yield return Ticks(3);
            Assert.AreNotEqual(held, Drawn(players[0]), "the resumed character did not move");
        }

        [UnityTest]
        public IEnumerator Stop_HoldsTheChildren(
            [Values(Instance, Effect)] string fixture, [Values(true, false)] bool parallel)
        {
            var players = Play(fixture, parallel);
            yield return Ticks(20);
            foreach (var p in players) p.Stop();
            yield return null;

            ulong held = Drawn(players[0]);
            for (int i = 0; i < Held; i++)
            {
                yield return null;
                Assert.AreEqual(held, Drawn(players[0]), $"stopped tick {i} moved a child");
            }
        }

        /// <summary>
        /// The tick the animation ends on still carries the children, and none after it does, though an overlay
        /// keeps the stack moving and so keeps the character drawing.
        /// </summary>
        [UnityTest]
        public IEnumerator TrackZeroEnding_MovesTheChildrenOnItsLastTick_AndHoldsThemUnderAnOverlay(
            [Values(true, false)] bool parallel)
        {
            var players = Play(Instance, parallel);
            foreach (var p in players)
            {
                p.LoopCount = 1;
                Assume.That(p.SetTrackAnimation(1, p.CurrentAnimation), Is.True);
                p.Play();
            }
            var player = players[0];
            yield return Ticks(5); // past the first keys, which say which children play independently

            float[] before = null;
            int guard = 0;
            while (!player.IsFinished && guard++ < 5000)
            {
                before = IndependentFrames(player);
                yield return null;
            }
            Assume.That(player.IsFinished, Is.True, "the animation never ended");
            float[] ended = IndependentFrames(player);
            CollectionAssert.AreNotEqual(before, ended, "the tick the animation ended on did not reach the children");

            for (int i = 0; i < Held; i++)
            {
                yield return null;
                Assume.That(player.InternalPlayer.StackMoved, Is.True, "the overlay stopped, so this proves nothing");
                CollectionAssert.AreEqual(ended, IndependentFrames(player), $"tick {i} after track 0 ended moved a child");
            }
        }

        /// <summary>
        /// Only the top-level animation decides. An instance child is built with the time its parent hands it,
        /// so one whose own playback has ended still moves the children it has. No fixture nests independent
        /// instances, so this builds a stopped character the way a parent builds its child.
        /// </summary>
        [UnityTest]
        public IEnumerator AChildThatHasEnded_StillMovesItsOwnChildren()
        {
            var player = Play(Instance, false)[0];
            yield return Ticks(5);
            player.Stop();
            yield return Ticks(2);

            float[] held = IndependentFrames(player);
            player.InternalPlayer.ScheduleChildMeshUpdate(1f / 60f, false);
            CollectionAssert.AreNotEqual(held, IndependentFrames(player), "the children were held by their own parent's end");
        }

        // ---- a held character is still drawn again when what it shows changes ----

        [UnityTest]
        public IEnumerator SeekWhilePaused_IsDrawn([Values(Instance, Effect)] string fixture, [Values(true, false)] bool parallel)
        {
            var players = Play(fixture, parallel);
            yield return Ticks(20);
            foreach (var p in players) p.Pause();
            yield return Ticks(2);

            ulong held = Drawn(players[0]);
            players[0].FrameNo += 15f;
            yield return null;
            Assert.AreNotEqual(held, Drawn(players[0]), "a child that follows the parent's frame did not follow the seek");
        }

        /// <summary>
        /// Play() starts the independent children over. Paused again before a tick, on the frame already
        /// drawn, nothing but the call itself says there is something new to draw.
        /// </summary>
        [UnityTest]
        public IEnumerator PlayThenPause_OnTheFrameAlreadyDrawn_StartsTheChildrenOver([Values(true, false)] bool parallel)
        {
            var players = Play(Instance, parallel);
            yield return Ticks(20);
            var player = players[0];
            player.Pause();
            yield return Ticks(2);
            float frame = player.FrameNo;
            ulong held = Drawn(player);
            float[] children = IndependentFrames(player);

            player.Play(frame);
            player.Pause();
            yield return null;
            Assert.AreEqual(frame, player.FrameNo, "the seek moved the frame, so this proves nothing");
            Assert.AreNotEqual(held, Drawn(player), "the children's new start was not drawn");
            CollectionAssert.AreNotEqual(children, IndependentFrames(player), "no child was started over");
        }

        /// <summary>
        /// Setting an animation up without playing it, as a Timeline clip and an edit preview do, starts from its own
        /// keys. A slot that remembers the key it last started takes one on the same frame for that key.
        /// </summary>
        [UnityTest]
        public IEnumerator SetupWithoutPlay_StartsTheChildrenFromItsOwnKeys([Values(true, false)] bool parallel)
        {
            var players = Play(Instance, parallel);
            var player = players[0];
            string animation = player.InternalPlayer.CurrentAnimationName;
            // On the internal player: the fixture has one animation, and the component's SetAnimation() leaves the
            // one already set up alone.
            Assert.IsTrue(player.InternalPlayer.SetupAnimation(animation));
            yield return Ticks(2);
            float[] fresh = IndependentFrames(player);

            player.Play();
            yield return Ticks(20);
            CollectionAssert.AreNotEqual(fresh, IndependentFrames(player), "no child moved, so this proves nothing");
            Assert.IsTrue(player.InternalPlayer.SetupAnimation(animation));
            yield return Ticks(2);
            CollectionAssert.AreEqual(fresh, IndependentFrames(player), "a child was left where the last playback had it");
        }

        /// <summary>
        /// Turned off under a pause, Sub Frame puts a child standing between two frames onto a whole one, while
        /// the parent, on a whole frame already, keeps its frame number.
        /// </summary>
        [UnityTest]
        public IEnumerator SubFrameTurnedOff_WhilePausedOnAWholeFrame_IsDrawn([Values(true, false)] bool parallel)
        {
            var players = Play(Instance, parallel);
            foreach (var p in players) p.SubFrameEnabled = true;
            yield return Ticks(20);
            var player = players[0];
            for (int i = 0; i < 10 && !StandsBetweenFrames(player); i++) yield return null;
            Assume.That(StandsBetweenFrames(player), Is.True, "no child stands between two frames");
            player.Pause();
            player.FrameNo = Mathf.Floor(player.FrameNo);
            yield return Ticks(2);
            Assume.That(StandsBetweenFrames(player), Is.True, "the seek moved the children onto whole frames");

            ulong held = Drawn(player);
            player.SubFrameEnabled = false;
            yield return null;
            Assert.AreNotEqual(held, Drawn(player), "the children are still drawn between frames");
        }

        // ---- helpers ----

        private static bool StandsBetweenFrames(SpriteStudioPlayer player)
        {
            foreach (float frame in IndependentFrames(player))
                if (Mathf.Abs(frame - Mathf.Round(frame)) > 0.1f) return true;
            return false;
        }

        // Three players: the parallel pass needs at least ParallelMinCount.
        private SpriteStudioPlayer[] Play(string fixture, bool parallel)
        {
            SpriteStudioUpdateManager.ParallelFrameData = parallel;
            var asset = Load(fixture);
            var players = new SpriteStudioPlayer[3];
            for (int i = 0; i < players.Length; i++)
            {
                var go = new GameObject("Independent" + i);
                _objects.Add(go);
                players[i] = go.AddComponent<SpriteStudioPlayer>();
                players[i].AnimeAsset = asset;
                Assume.That(players[i].SetAnimation(players[i].InternalPlayer.GetAnimationName(0)), Is.True);
                players[i].Play();
            }
            return players;
        }

        private SpriteStudioAnimeAsset Load(string fixture)
        {
            var asset = Resources.Load<SpriteStudioAnimeAsset>("overall/" + fixture);
            if (asset != null && asset.SsabData != null && asset.SsabData.Length > 0) return asset;
            Assert.Ignore($"overall/{fixture} is unavailable (converted with the clipping-mask fixture from the SDK's overall.sspj).");
            return null;
        }

        private static IEnumerator Ticks(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        // The frame each independently played instance stands on.
        private static unsafe float[] IndependentFrames(SpriteStudioPlayer player)
        {
            var ip = player.InternalPlayer;
            var frames = new List<float>();
            for (int k = 0; k < ip._instancePartCount; k++)
            {
                var child = ip._instanceChildren[ip._instancePartIndices[k]];
                if (child.Player != null && NativeMethods.ss_instance_slot_is_independent((void*)child.InstanceSlot))
                    frames.Add(child.Player.GetFrame());
            }
            Assume.That(frames, Is.Not.Empty, "the fixture plays no instance independently");
            return frames.ToArray();
        }

        // A hash of every vertex the player drew, its children's included.
        private static unsafe ulong Drawn(SpriteStudioPlayer player)
        {
            var ip = player.InternalPlayer;
            NativeArray<SsVertex> vertices = ip.MeshVertices;
            int count = ip.VertexCount;
            Assume.That(count, Is.GreaterThan(0), "nothing was drawn");
            ulong h = 1469598103934665603UL;
            byte* b = (byte*)NativeArrayUnsafeUtility.GetUnsafeBufferPointerWithoutChecks(vertices);
            long length = (long)count * sizeof(SsVertex);
            for (long k = 0; k < length; k++) h = (h ^ b[k]) * 1099511628211UL;
            return h;
        }
    }
}
