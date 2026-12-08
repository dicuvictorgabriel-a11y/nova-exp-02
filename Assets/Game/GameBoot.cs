// NOVA Playground: the world is built from code at start-up from imported CC0 models (Assets/Resources/Models,
// recorded in assets.lock.json), so the project needs no hand-written scene, prefab or material files.
using Nova;
using UnityEngine;

namespace Game
{
    public static class GameBoot
    {
        public const string Character = "Models/Characters/Humanoid/AnimationLibrary_Unity_Standard";
        public const string Props = "Models/Props/";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<ThirdPersonPlayer>() != null) return;
            var player = Build();
            if (!Application.isEditor) MainMenu.Open(player);
        }

        /// <summary>Builds the playground, the animated Humanoid player, the camera and the experiment menu.</summary>
        public static ThirdPersonPlayer Build()
        {
            var root = new GameObject("NOVA Playground");
            if (GameAudio.Instance == null)
            {
                var audio = new GameObject("Game Audio");
                audio.transform.SetParent(root.transform, false);
                audio.AddComponent<GameAudio>();
            }

            var player = CreatePlayer(root.transform);
            PlaygroundWorld.Build(root.transform, player);

            var cam = PlayerCamera.Create(player.transform.Find("Camera Focus"));
            player.cameraTransform = cam.Output.transform;
            player.CameraRig = cam;

            var playground = root.AddComponent<Playground>();
            playground.Init(player, cam, root.transform);
            playground.SpawnInitialTargets();
            var menu = root.AddComponent<PlaygroundMenu>();
            menu.Init(playground);
            playground.Menu = menu;

            return player;
        }

        static ThirdPersonPlayer CreatePlayer(Transform parent)
        {
            var root = new GameObject("Player");
            root.transform.SetParent(parent, false);
            root.layer = 2;
            root.transform.position = new Vector3(0f, 0.08f, -8f);

            var body = root.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.32f;
            body.center = new Vector3(0f, 0.9f, 0f);
            body.stepOffset = 0.35f;
            body.skinWidth = 0.04f;

            var focus = new GameObject("Camera Focus").transform;
            focus.SetParent(root.transform, false);
            focus.localPosition = new Vector3(0f, 1.45f, 0f);

            root.AddComponent<NovaProbe>().probeName = "player";
            var player = root.AddComponent<ThirdPersonPlayer>();

            var prefab = Resources.Load<GameObject>(Character);
            if (prefab != null)
            {
                var model = Object.Instantiate(prefab, root.transform);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                FitHeight(model, 1.8f);
                if (model.GetComponent<Animator>() == null)
                    model.AddComponent<Animator>();
                player.Anim = model.AddComponent<HumanoidAnimator>();
            }
            else
            {
                Debug.LogWarning("NOVA Playground: " + Character + " is missing; using a stand-in.");
                var stand = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.Destroy(stand.GetComponent<Collider>());
                stand.transform.SetParent(root.transform, false);
                stand.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            }
            return player;
        }

        public static GameObject Place(string name, Vector3 at, float height, float yaw)
        {
            var prefab = Resources.Load<GameObject>(Props + name);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f));
            go.name = name;
            FitHeight(go, height);
            var b = Bounds(go);
            go.transform.position += new Vector3(0f, at.y - b.min.y, 0f);
            b = Bounds(go);
            if (go.GetComponentInChildren<Collider>() == null)
            {
                var col = new GameObject("Collider");
                col.transform.SetPositionAndRotation(b.center, Quaternion.identity);
                col.transform.SetParent(go.transform, true);
                var box = col.AddComponent<BoxCollider>();
                var size = b.size;
                if (go.name.StartsWith("tree")) size = new Vector3(Mathf.Max(0.3f, size.x * 0.12f), size.y, Mathf.Max(0.3f, size.z * 0.12f));
                var s = col.transform.lossyScale;
                box.size = new Vector3(size.x / Mathf.Max(1e-4f, s.x), size.y / Mathf.Max(1e-4f, s.y), size.z / Mathf.Max(1e-4f, s.z));
            }
            go.isStatic = true;
            return go;
        }

        public static void FitHeight(GameObject go, float height)
        {
            var b = Bounds(go);
            if (b.size.y < 1e-4f) return;
            float s = height / b.size.y;
            go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(s, s, s));
        }

        public static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
