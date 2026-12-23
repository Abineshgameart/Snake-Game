using UnityEngine;

namespace SnakeGame
{
    /// <summary>
    /// Spawns short-lived, self-destroying particle bursts for gameplay feedback.
    /// Effects are visual only and never participate in gameplay collision.
    /// </summary>
    public class EffectsManager : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField, Tooltip("Optional parent for spawned effect instances. Defaults to this transform.")]
        private Transform effectsParent;

        [Header("Particle Effect Prefabs")]
        [SerializeField, Tooltip("Burst played at the food position when it is collected.")]
        private ParticleSystem foodCollectEffect;

        [SerializeField, Tooltip("Impact burst played when the snake hits a wall.")]
        private ParticleSystem wallImpactEffect;

        [SerializeField, Tooltip("Impact burst played when the snake hits its own body.")]
        private ParticleSystem selfCollisionEffect;

        public void PlayFoodCollect(Vector3 worldPosition)
        {
            Spawn(foodCollectEffect, worldPosition);
        }

        public void PlayWallImpact(Vector3 worldPosition)
        {
            Spawn(wallImpactEffect, worldPosition);
        }

        public void PlaySelfCollision(Vector3 worldPosition)
        {
            Spawn(selfCollisionEffect, worldPosition);
        }

        private void Spawn(ParticleSystem prefab, Vector3 worldPosition)
        {
            if (prefab == null)
            {
                return;
            }

            Transform parent = effectsParent != null ? effectsParent : transform;
            ParticleSystem instance = Instantiate(prefab, worldPosition, Quaternion.identity, parent);
            instance.gameObject.name = prefab.name + "(Clone)";

            ParticleSystem.MainModule main = instance.main;
            main.stopAction = ParticleSystemStopAction.Destroy;
            instance.Play(true);

            // Safety net: make sure the instance is cleaned up even if stopAction cannot fire.
            float lifetime = main.duration + main.startLifetime.constantMax + 0.5f;
            Destroy(instance.gameObject, lifetime);
        }
    }
}
