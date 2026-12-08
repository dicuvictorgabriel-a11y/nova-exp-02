using System.Collections.Generic;
using Nova;
using UnityEngine;

namespace Game
{
    /// <summary>Experiment sandbox: spawns physical props in front of the player, caps the count, clears them, and owns
    /// the simulation clock (slow motion plus short hit-stop) so temporary effects always restore the selected speed.</summary>
    public class Playground : MonoBehaviour
    {
        public static Playground Active { get; private set; }

        [NovaTunable("playground", 4f, 60f, 1f)] public int spawnCap = 24;
        [NovaTunable("playground", 0.1f, 1f, 0.05f)] public float slowMotionScale = 0.3f;
        [NovaTunable("playground", 0.1f, 2f, 0.05f)] public float spawnDistance = 2.2f;

        public ThirdPersonPlayer Player { get; private set; }
        public PlayerCamera CameraRig { get; private set; }
        public bool SlowMotion { get; private set; }
        public PlaygroundMenu Menu { get; set; }
        public int SpawnedCount => spawned.Count;

        readonly List<GameObject> spawned = new List<GameObject>();
        Transform root;
        bool menuOpen;
        float hitStopUntil;
        float hitStopScale;
        float baseScale = 1f;
        string lastAction = "";

        public void Init(ThirdPersonPlayer player, PlayerCamera camera, Transform worldRoot)
        {
            Active = this;
            Player = player;
            CameraRig = camera;
            root = worldRoot;
        }

        public void SpawnInitialTargets()
        {
            SpawnDummyAt(new Vector3(0f, 0.05f, 5.8f));
            SpawnDummyAt(new Vector3(-4.2f, 0.05f, 4.4f));
        }

        public void SetMenuOpen(bool open)
        {
            menuOpen = open;
            if (open && Player != null) Player.StopRumble();
            ApplyClock();
        }

        public void SetSlowMotion(bool on)
        {
            SlowMotion = on;
            baseScale = on ? slowMotionScale : 1f;
            lastAction = on ? "Slow motion 0.3x" : "Normal speed";
            ApplyClock();
        }

        public void ToggleSlowMotion() => SetSlowMotion(!SlowMotion);

        public void HitStop(float seconds, float scale = 0.05f)
        {
            float now = Time.unscaledTime;
            if (now < hitStopUntil) return;
            hitStopUntil = now + seconds;
            hitStopScale = scale;
            ApplyClock();
        }

        void Update()
        {
            if (Time.unscaledTime >= hitStopUntil && Time.timeScale != (menuOpen ? 0f : baseScale)) ApplyClock();
        }

        void ApplyClock()
        {
            if (menuOpen) Time.timeScale = 0f;
            else if (Time.unscaledTime < hitStopUntil) Time.timeScale = hitStopScale;
            else Time.timeScale = baseScale;
        }

        public string LastAction => lastAction;

        public bool SpawnCrate() => SpawnProp("Models/Props/crate", 0.95f, 8f, false);
        public bool SpawnBall() => SpawnProp("Models/Props/cannon-ball", 0.42f, 1.1f, true);
        public bool SpawnDummy() => SpawnDummyInFront();

        public bool SpawnDummyInFront()
        {
            if (spawned.Count >= spawnCap) { lastAction = "Spawn cap reached"; return false; }
            var at = FindSpot(0.9f);
            return SpawnDummyAt(at);
        }

        public bool SpawnDummyAt(Vector3 at)
        {
            if (spawned.Count >= spawnCap) return false;
            var prefab = Resources.Load<GameObject>("Models/Characters/Robot");
            if (prefab == null) return false;
            var go = new GameObject("Sparring Dummy");
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var model = Object.Instantiate(prefab, go.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            GameBoot.FitHeight(model, 1.8f);
            var b = GameBoot.Bounds(model);
            model.transform.localPosition += new Vector3(0f, -b.min.y, 0f);

            var body = go.AddComponent<Rigidbody>();
            body.mass = 58f;
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.34f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            go.AddComponent<Dummy>();
            go.AddComponent<ImpactAudio>();
            go.AddComponent<NovaProbe>().probeName = "dummy";
            spawned.Add(go);
            lastAction = "Spawned dummy";
            return true;
        }

        bool SpawnProp(string path, float height, float mass, bool ball)
        {
            if (spawned.Count >= spawnCap) { lastAction = "Spawn cap reached"; return false; }
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return false;
            var go = Object.Instantiate(prefab, FindSpot(ball ? 0.3f : 0.55f), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            go.name = prefab.name;
            go.transform.SetParent(root, true);
            GameBoot.FitHeight(go, height);
            var b = GameBoot.Bounds(go);
            go.transform.position += new Vector3(0f, -b.min.y + 0.02f, 0f);
            b = GameBoot.Bounds(go);
            var body = go.AddComponent<Rigidbody>();
            body.mass = mass;
            body.linearDamping = 0.18f;
            body.angularDamping = 0.25f;
            go.AddComponent<ImpactAudio>();
            if (ball)
            {
                var sphere = go.AddComponent<SphereCollider>();
                sphere.radius = height * 0.5f;
            }
            else
            {
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(b.size.x, b.size.y, b.size.z);
                box.center = go.transform.InverseTransformPoint(b.center);
            }
            spawned.Add(go);
            lastAction = ball ? "Spawned ball" : "Spawned crate";
            return true;
        }

        Vector3 FindSpot(float clearance)
        {
            Transform t = Player != null ? Player.transform : transform;
            Vector3 fwd = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, fwd);
            for (int i = 0; i < 8; i++)
            {
                Vector3 offset = i == 0 ? Vector3.zero : side * ((i % 2 == 0 ? 1f : -1f) * (0.7f + i * 0.28f));
                Vector3 candidate = t.position + fwd * spawnDistance + offset + Vector3.up * (clearance + 0.2f);
                if (Physics.Raycast(candidate + Vector3.up * 2f, Vector3.down, out var hit, 8f, ~(1 << 2)))
                    candidate.y = hit.point.y + clearance;
                if (!Physics.CheckSphere(candidate, clearance * 0.85f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    return candidate;
            }
            return t.position + fwd * spawnDistance + Vector3.up * clearance;
        }

        public void ClearSpawned()
        {
            foreach (var go in spawned)
                if (go != null) Destroy(go);
            spawned.Clear();
            lastAction = "Cleared spawned objects";
        }

        public void ResetPlayer()
        {
            if (Player != null) Player.Respawn();
            lastAction = "Player returned to spawn";
        }

        public void RestoreDefaults()
        {
            ClearSpawned();
            SetSlowMotion(false);
            if (Player != null)
            {
                Player.Respawn();
                Player.ResetTuning();
            }
            if (CameraRig != null) CameraRig.ResetTuning();
            lastAction = "Default settings restored";
            SpawnInitialTargets();
        }

        void OnDisable() { Time.timeScale = 1f; }
        void OnDestroy() { if (Active == this) Active = null; Time.timeScale = 1f; }
    }
}
