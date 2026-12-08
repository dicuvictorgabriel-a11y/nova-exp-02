using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game
{
    /// <summary>
    /// Plays Humanoid clips by name with cross-fades (Playables API: no Animator Controller asset to hand-write).
    /// Clips come from every model under Resources/<see cref="ClipFolder"/> (Quaternius' Universal Animation Library:
    /// Idle_Loop, Walk_Loop, Jog_Fwd_Loop, Sprint_Loop, Jump_Start, Jump_Loop, Jump_Land, Punch_Jab, Punch_Cross, Roll,
    /// Hit_Chest, Death01, Sword_Attack, …). Any Humanoid character plays them (Mecanim retargeting).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class HumanoidAnimator : MonoBehaviour
    {
        public const string ClipFolder = "Models/Characters/Humanoid";

        static AnimationClip[] library;

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly Dictionary<string, int> index = new Dictionary<string, int>();
        readonly List<AnimationClip> clips = new List<AnimationClip>();
        readonly List<AnimationClipPlayable> playables = new List<AnimationClipPlayable>();
        float[] weights = new float[0];
        int current = -1;
        float fade = 0.15f;
        bool locomotion;
        readonly int[] loco = new int[4];
        float[] locoTarget = new float[0];

        /// <summary>Name of the clip playing now ("" when none).</summary>
        public string Current => current >= 0 ? clips[current].name : "";
        /// <summary>Number of clips found (0: the character model or its clips were not imported).</summary>
        public int ClipCount => clips.Count;
        /// <summary>True once a one-shot clip started with <see cref="Play"/> has reached its end.</summary>
        public bool Finished => current >= 0 && !clips[current].isLooping && playables[current].GetTime() >= clips[current].length;

        public static AnimationClip[] Library()
        {
            if (library == null)
            {
                var all = Resources.LoadAll<AnimationClip>(ClipFolder);
                var keep = new List<AnimationClip>();
                foreach (var c in all)
                    if (c != null && !c.name.StartsWith("__preview__")) keep.Add(c);
                library = keep.ToArray();
            }
            return library;
        }

        void Awake()
        {
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create(name + " animation");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var lib = Library();
            mixer = AnimationMixerPlayable.Create(graph, lib.Length);
            for (int i = 0; i < lib.Length; i++)
            {
                var p = AnimationClipPlayable.Create(graph, lib[i]);
                graph.Connect(p, 0, mixer, i);
                mixer.SetInputWeight(i, 0f);
                clips.Add(lib[i]);
                playables.Add(p);
                index[Key(lib[i].name)] = i;
            }
            weights = new float[lib.Length];
            var output = AnimationPlayableOutput.Create(graph, "Animation", animator);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        static string Key(string clip)
        {
            int bar = clip.LastIndexOf('|');
            return (bar >= 0 ? clip.Substring(bar + 1) : clip).ToLowerInvariant();
        }

        /// <summary>Index of the first clip whose name matches one of the candidates (exact, then "contains").</summary>
        public int Find(params string[] names)
        {
            foreach (var n in names)
                if (index.TryGetValue(n.ToLowerInvariant(), out int i)) return i;
            foreach (var n in names)
            {
                string low = n.ToLowerInvariant();
                foreach (var kv in index)
                    if (kv.Key.Contains(low)) return kv.Value;
            }
            return -1;
        }

        public bool Has(params string[] names) => Find(names) >= 0;

        /// <summary>Cross-fades to the first clip found. Loops keep their time when already playing; one-shots restart
        /// when <paramref name="restart"/> is true. Returns false when no candidate exists.</summary>
        public bool Play(float fadeSeconds, bool restart, params string[] names)
        {
            int i = Find(names);
            if (i < 0) return false;
            locomotion = false;
            if (i == current && !restart) return true;
            if (restart || !clips[i].isLooping) playables[i].SetTime(0);
            playables[i].SetSpeed(1);
            current = i;
            fade = Mathf.Max(0.01f, fadeSeconds);
            return true;
        }

        /// <summary>Playback speed of the current clip (match the walk cycle to the movement speed).</summary>
        public void SetSpeed(float speed)
        {
            if (current >= 0) playables[current].SetSpeed(speed);
        }

        /// <summary>Continuous idle/walk/jog/sprint blend, so locomotion never snaps between clips.</summary>
        public bool SetLocomotion(float speed, float walkSpeed, float jogSpeed, float sprintSpeed, float fadeSeconds)
        {
            if (!locomotion)
            {
                loco[0] = Find("Idle_Loop", "Idle");
                loco[1] = Find("Walk_Loop", "Walk");
                loco[2] = Find("Jog_Fwd_Loop", "Jog", "Run");
                loco[3] = Find("Sprint_Loop", "Sprint");
                if (loco[0] < 0 || loco[1] < 0 || loco[2] < 0 || loco[3] < 0)
                {
                    if (speed < 0.15f) return Play(fadeSeconds, false, "Idle_Loop", "Idle");
                    if (speed < (walkSpeed + jogSpeed) * 0.5f) return Play(fadeSeconds, false, "Walk_Loop", "Walk");
                    if (speed < sprintSpeed * 0.82f) return Play(fadeSeconds, false, "Jog_Fwd_Loop", "Jog", "Run");
                    return Play(fadeSeconds, false, "Sprint_Loop", "Sprint", "Run");
                }
                locoTarget = new float[weights.Length];
                locomotion = true;
                fade = Mathf.Max(0.01f, fadeSeconds);
            }

            float idle = 0f, walk = 0f, jog = 0f, sprint = 0f;
            if (speed <= 0.08f) idle = 1f;
            else if (speed < walkSpeed) { float t = speed / Mathf.Max(0.01f, walkSpeed); idle = 1f - t; walk = t; }
            else if (speed < jogSpeed) { float t = (speed - walkSpeed) / Mathf.Max(0.01f, jogSpeed - walkSpeed); walk = 1f - t; jog = t; }
            else if (speed < sprintSpeed) { float t = (speed - jogSpeed) / Mathf.Max(0.01f, sprintSpeed - jogSpeed); jog = 1f - t; sprint = t; }
            else sprint = 1f;

            for (int i = 0; i < locoTarget.Length; i++) locoTarget[i] = 0f;
            locoTarget[loco[0]] = idle;
            locoTarget[loco[1]] = walk;
            locoTarget[loco[2]] = jog;
            locoTarget[loco[3]] = sprint;
            int dominant = idle >= walk && idle >= jog && idle >= sprint ? 0
                : walk >= jog && walk >= sprint ? 1
                : jog >= sprint ? 2 : 3;
            current = loco[dominant];
            playables[loco[1]].SetSpeed(Mathf.Clamp(speed / Mathf.Max(0.1f, walkSpeed), 0.55f, 1.6f));
            playables[loco[2]].SetSpeed(Mathf.Clamp(speed / Mathf.Max(0.1f, jogSpeed), 0.55f, 1.6f));
            playables[loco[3]].SetSpeed(Mathf.Clamp(speed / Mathf.Max(0.1f, sprintSpeed), 0.7f, 1.4f));
            return true;
        }

        public float Weight(params string[] names)
        {
            int i = Find(names);
            return i >= 0 ? weights[i] : 0f;
        }

        void Update()
        {
            if (!graph.IsValid()) return;
            float step = Time.deltaTime / fade;
            for (int i = 0; i < weights.Length; i++)
            {
                float target = locomotion ? locoTarget[i] : (i == current ? 1f : 0f);
                weights[i] = Mathf.MoveTowards(weights[i], target, step);
                mixer.SetInputWeight(i, weights[i]);
            }
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
