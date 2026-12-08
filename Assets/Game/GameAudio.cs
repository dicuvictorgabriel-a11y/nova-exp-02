using Nova;
using UnityEngine;

namespace Game
{
    /// <summary>Central one-shot audio pool: footsteps, jumps, landings, whiffs, hits, prop impacts and body falls.</summary>
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        [NovaTunable("audio", 0f, 1f, 0.01f, Label = "Master volume")] public float master = 0.8f;
        [NovaTunable("audio", 0f, 1f, 0.01f, Label = "Ambient volume")] public float ambientVolume = 0.12f;
        [NovaTunable("audio", 0f, 1f, 0.01f, Label = "Footstep volume")] public float footstepVolume = 0.32f;
        [NovaTunable("audio", 0f, 1f, 0.01f, Label = "Impact volume")] public float impactVolume = 0.55f;

        public int FootstepsPlayed { get; private set; }
        public int JumpsPlayed { get; private set; }
        public int LandingsPlayed { get; private set; }
        public int WhooshesPlayed { get; private set; }
        public int HitsPlayed { get; private set; }
        public int PropImpactsPlayed { get; private set; }
        public int BodyFallsPlayed { get; private set; }
        public int SourceCount => sources != null ? sources.Length : 0;
        public bool AmbientPlaying => sources != null && sources.Length > 0 && sources[0].isPlaying;
        public bool HasFootsteps => footsteps != null && footsteps.Length > 0;

        AudioSource[] sources;
        AudioClip[] footsteps;
        AudioClip jump, land, whoosh, hitLight, hitHeavy, propHit, bodyFall;
        int cursor = 1;
        float lastFootstep, lastJump, lastLand, lastWhoosh, lastHit, lastProp, lastBody;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildPool();
            LoadClips();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildPool()
        {
            sources = new AudioSource[6];
            for (int i = 0; i < sources.Length; i++)
            {
                var go = new GameObject("Source " + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = i == 0 ? 0f : 0.72f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 2f;
                src.maxDistance = 28f;
                src.dopplerLevel = 0f;
                sources[i] = src;
            }
        }

        void LoadClips()
        {
            var steps = new[]
            {
                Resources.Load<AudioClip>("Audio/footstep00"),
                Resources.Load<AudioClip>("Audio/footstep01"),
                Resources.Load<AudioClip>("Audio/footstep02"),
                Resources.Load<AudioClip>("Audio/footstep03")
            };
            var loaded = new System.Collections.Generic.List<AudioClip>();
            foreach (var clip in steps) if (clip != null) loaded.Add(clip);
            footsteps = loaded.ToArray();
            jump = Resources.Load<AudioClip>("Audio/jump_a");
            land = Resources.Load<AudioClip>("Audio/land");
            whoosh = Resources.Load<AudioClip>("Audio/cloth2");
            hitLight = Resources.Load<AudioClip>("Audio/metalPot1");
            hitHeavy = Resources.Load<AudioClip>("Audio/metalPot2");
            propHit = Resources.Load<AudioClip>("Audio/dropLeather");
            bodyFall = Resources.Load<AudioClip>("Audio/metalPot3");
            var ambient = Resources.Load<AudioClip>("Audio/spaceEngineLow_000");
            if (ambient != null)
            {
                sources[0].clip = ambient;
                sources[0].loop = true;
                sources[0].volume = master * ambientVolume;
                sources[0].Play();
            }
        }

        AudioSource Take()
        {
            for (int i = 1; i < sources.Length; i++) if (!sources[i].isPlaying) return sources[i];
            cursor = 1 + cursor % (sources.Length - 1);
            return sources[cursor];
        }

        void PlayAt(AudioClip clip, Vector3 at, float volume, float pitch, float minInterval, ref float last)
        {
            if (clip == null || Time.unscaledTime - last < minInterval) return;
            last = Time.unscaledTime;
            var src = Take();
            src.Stop();
            src.transform.position = at;
            src.clip = clip;
            src.volume = Mathf.Clamp01(master * volume);
            src.pitch = pitch;
            src.loop = false;
            src.Play();
        }

        public static void Footstep(Vector3 at, float speed)
        {
            var a = Instance;
            if (a == null || a.footsteps.Length == 0) return;
            var clip = a.footsteps[Random.Range(0, a.footsteps.Length)];
            float pitch = Mathf.Lerp(0.92f, 1.14f, Mathf.InverseLerp(2f, 8f, speed)) * Random.Range(0.96f, 1.04f);
            a.PlayAt(clip, at, a.footstepVolume * Mathf.Lerp(0.8f, 1.15f, Mathf.InverseLerp(2f, 8f, speed)), pitch, 0.08f, ref a.lastFootstep);
            a.FootstepsPlayed++;
        }

        public static void Jump(Vector3 at)
        {
            var a = Instance;
            if (a == null) return;
            a.PlayAt(a.jump, at, a.impactVolume * 0.6f, Random.Range(0.96f, 1.05f), 0.08f, ref a.lastJump);
            a.JumpsPlayed++;
        }

        public static void Land(Vector3 at, float speed)
        {
            var a = Instance;
            if (a == null) return;
            if (speed >= 0.5f)
                a.PlayAt(a.land, at, a.impactVolume * Mathf.Clamp01(speed / 9f), 1f, 0.12f, ref a.lastLand);
            a.LandingsPlayed++;
        }

        public static void Whoosh(Vector3 at, float strength)
        {
            var a = Instance;
            if (a == null) return;
            a.PlayAt(a.whoosh, at, a.impactVolume * 0.35f * strength, Random.Range(0.85f, 1.15f), 0.1f, ref a.lastWhoosh);
            a.WhooshesPlayed++;
        }

        public static void Hit(Vector3 at, bool heavy)
        {
            var a = Instance;
            if (a == null) return;
            a.PlayAt(heavy ? a.hitHeavy : a.hitLight, at, a.impactVolume * (heavy ? 1f : 0.7f),
                heavy ? Random.Range(0.82f, 0.94f) : Random.Range(1.05f, 1.2f), 0.05f, ref a.lastHit);
            a.HitsPlayed++;
        }

        public static void PropImpact(Vector3 at, float speed)
        {
            var a = Instance;
            if (a == null || speed < 1.2f) return;
            a.PlayAt(a.propHit, at, a.impactVolume * Mathf.Clamp01(speed / 8f), Random.Range(0.8f, 1.25f), 0.04f, ref a.lastProp);
            a.PropImpactsPlayed++;
        }

        public static void BodyFall(Vector3 at, float speed)
        {
            var a = Instance;
            if (a == null || speed < 1.5f) return;
            a.PlayAt(a.bodyFall, at, a.impactVolume * Mathf.Clamp01(speed / 9f), Random.Range(0.72f, 0.9f), 0.18f, ref a.lastBody);
            a.BodyFallsPlayed++;
        }

        public void ResetCounters()
        {
            FootstepsPlayed = JumpsPlayed = LandingsPlayed = WhooshesPlayed = 0;
            HitsPlayed = PropImpactsPlayed = BodyFallsPlayed = 0;
            lastFootstep = lastJump = lastLand = lastWhoosh = lastHit = lastProp = lastBody = -10f;
        }
    }
}
