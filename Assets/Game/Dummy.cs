using Nova;
using UnityEngine;

namespace Game
{
    /// <summary>Physical sparring dummy: takes a hit once per strike, tips under impulse, then gets back up.</summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class Dummy : MonoBehaviour, INovaState
    {
        [NovaTunable("combat", 20f, 120f, 1f)] public float mass = 58f;
        [NovaTunable("combat", 1f, 300f, 1f)] public float health = 100f;
        [NovaTunable("combat", 0.2f, 3f, 0.05f)] public float knockdownForce = 0.95f;
        [NovaTunable("combat", 0.5f, 6f, 0.1f)] public float downSeconds = 2.2f;
        [NovaTunable("combat", 0.1f, 2f, 0.05f)] public float getUpSeconds = 0.7f;

        public int Hits { get; private set; }
        public float LastHitTime { get; private set; } = -10f;
        public bool Down { get; private set; }
        public bool Recovered { get; private set; }

        Rigidbody body;
        Transform model;
        Vector3 modelHome;
        Vector3 spawn;
        Quaternion spawnRot;
        float downUntil;
        float getUpStart;
        Vector3 getUpFrom;
        Quaternion getUpRotFrom;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = mass;
            body.linearDamping = 0.35f;
            body.angularDamping = 0.55f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            spawn = transform.position;
            spawnRot = transform.rotation;
            model = transform.childCount > 0 ? transform.GetChild(0) : null;
            if (model != null) modelHome = model.localPosition;
        }

        public bool TakeHit(Vector3 point, Vector3 direction, float damage, float impulse, bool heavy)
        {
            if (Down) return false;
            Hits++;
            LastHitTime = Time.time;
            health -= damage;
            Recovered = false;
            body.AddForceAtPosition((direction.normalized + Vector3.up * 0.18f) * impulse, point, ForceMode.Impulse);
            body.AddTorque(Vector3.Cross(Vector3.up, direction).normalized * impulse * (heavy ? 1.8f : 0.8f), ForceMode.Impulse);
            if (heavy || health <= 0f || impulse > knockdownForce * 300f) Knockdown();
            return true;
        }

        void Knockdown()
        {
            Down = true;
            downUntil = Time.time + downSeconds;
            GameAudio.BodyFall(transform.position, Mathf.Max(2f, body.linearVelocity.magnitude));
        }

        void Update()
        {
            if (model != null && !Down)
            {
                float bob = Mathf.Sin(Time.time * 1.7f + transform.position.x) * 0.012f;
                model.localPosition = modelHome + Vector3.up * bob;
            }

            if (!Down) return;

            if (Time.time >= downUntil)
            {
                if (getUpStart <= 0f)
                {
                    getUpStart = Time.time;
                    getUpFrom = transform.position;
                    getUpRotFrom = transform.rotation;
                    body.isKinematic = true;
                }
                float t = Mathf.Clamp01((Time.time - getUpStart) / getUpSeconds);
                float ease = t * t * (3f - 2f * t);
                transform.position = Vector3.Lerp(getUpFrom, new Vector3(getUpFrom.x, spawn.y, getUpFrom.z), ease);
                transform.rotation = Quaternion.Slerp(getUpRotFrom, Quaternion.Euler(0f, getUpRotFrom.eulerAngles.y, 0f), ease);
                if (t >= 1f)
                {
                    transform.rotation = Quaternion.Euler(0f, getUpRotFrom.eulerAngles.y, 0f);
                    body.isKinematic = false;
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    Down = false;
                    Recovered = true;
                    getUpStart = 0f;
                    health = Mathf.Max(health, 45f);
                }
            }
        }

        public void ResetDummy()
        {
            body.isKinematic = true;
            transform.SetPositionAndRotation(spawn, spawnRot);
            body.isKinematic = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            health = 100f;
            Hits = 0;
            Down = false;
            Recovered = false;
            getUpStart = 0f;
        }

        public void NovaState(NovaJson json)
        {
            json.Int("hits", Hits);
            json.Num("health", health);
            json.Bool("down", Down);
        }
    }
}
