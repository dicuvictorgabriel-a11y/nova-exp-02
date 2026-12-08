using UnityEngine;

namespace Game
{
    /// <summary>Plays one prop-impact sound per real collision, ignoring soft grazes and rapid repeats.</summary>
    public sealed class ImpactAudio : MonoBehaviour
    {
        public float minSpeed = 1.2f;
        public float loudSpeed = 8f;
        public float repeatSeconds = 0.05f;

        float lastPlayed;

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < minSpeed || Time.unscaledTime - lastPlayed < repeatSeconds) return;
            lastPlayed = Time.unscaledTime;
            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            GameAudio.PropImpact(point, speed);
        }
    }
}
