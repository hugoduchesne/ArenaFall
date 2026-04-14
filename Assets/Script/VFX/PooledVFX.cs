using UnityEngine;
using System.Collections;

public class PooledVFX : MonoBehaviour
{
        [Header("Particle Systems")]
        [SerializeField] private ParticleSystem[] systems;

        [Header("Optional flash light (nice with Bloom)")]
        [SerializeField] private Light flashLight;
        [SerializeField] private float flashDuration = 0.08f;
        [SerializeField] private AnimationCurve flashIntensity = AnimationCurve.EaseInOut(0, 1, 1, 0);

        private VFXPool _pool;
        private Coroutine _releaseRoutine;
        private static bool s_isQuitting;

        public PooledVFX OriginPrefab { get; private set; }
        public bool IsReleased { get; private set; }

        private void Reset()
        {
            systems = GetComponentsInChildren<ParticleSystem>(true);
            flashLight = GetComponentInChildren<Light>(true);
        }

        public void OnSpawned(VFXPool pool, PooledVFX originPrefab)
        {
            _pool = pool;
            OriginPrefab = originPrefab;
            IsReleased = false;

            if (systems == null || systems.Length == 0)
                systems = GetComponentsInChildren<ParticleSystem>(true);

            // Reset propre (évite les “restes” de la dernière fois)
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] == null) continue;
                systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                systems[i].Clear(true);
                systems[i].Play(true);
            }

            if (_releaseRoutine != null)
                StopCoroutine(_releaseRoutine);

            if (s_isQuitting || !isActiveAndEnabled || !gameObject.activeInHierarchy)
                return;

            _releaseRoutine = StartCoroutine(WaitAndReleaseWhenDone());

            if (flashLight != null)
            {
                flashLight.gameObject.SetActive(true);
                StartCoroutine(FlashLightRoutine());
            }
        }

        public void OnReleased()
        {
            IsReleased = true;

            if (_releaseRoutine != null)
            {
                StopCoroutine(_releaseRoutine);
                _releaseRoutine = null;
            }

            if (flashLight != null)
                flashLight.gameObject.SetActive(false);

            // Stop/clear par sécurité (même si désactivé juste après)
            if (systems != null)
            {
                for (int i = 0; i < systems.Length; i++)
                {
                    if (systems[i] == null) continue;
                    systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    systems[i].Clear(true);
                }
            }
        }

        private IEnumerator WaitAndReleaseWhenDone()
        {
            // Attend une frame pour être sûr que Play() est pris en compte
            yield return null;

            // Attendre fin réelle: IsAlive(true) = inclut enfants
            while (AnyAlive())
                yield return null;

            if (_pool != null)
                _pool.Release(this);
        }

        private bool AnyAlive()
        {
            if (systems == null) return false;

            for (int i = 0; i < systems.Length; i++)
            {
                var ps = systems[i];
                if (ps != null && ps.IsAlive(true))
                    return true;
            }
            return false;
        }

        private IEnumerator FlashLightRoutine()
        {
            float t = 0f;
            float startIntensity = flashLight.intensity;

            while (t < flashDuration)
            {
                float a = t / flashDuration;
                flashLight.intensity = startIntensity * flashIntensity.Evaluate(a);
                t += Time.deltaTime;
                yield return null;
            }

            flashLight.intensity = 0f;
            flashLight.gameObject.SetActive(false);
        }
        
        
        private void OnApplicationQuit()
        {
            s_isQuitting = true;
        }

        private void OnDisable()
        {
            if (_releaseRoutine != null)
            {
                StopCoroutine(_releaseRoutine);
                _releaseRoutine = null;
            }
        }
        
        private void ReleaseToPoolImmediate()
        {
            if (_releaseRoutine != null)
            {
                StopCoroutine(_releaseRoutine);
                _releaseRoutine = null;
            }

            if (flashLight != null)
                flashLight.gameObject.SetActive(false);

            if (_pool != null)
                _pool.Release(this);
        }
        
        public void StopAndRelease()
        {
            if (IsReleased) return;
            
            if (s_isQuitting || !isActiveAndEnabled || !gameObject.activeInHierarchy)
            {
                ReleaseToPoolImmediate();
                return;
            }

            if (_releaseRoutine != null)
                StopCoroutine(_releaseRoutine);

            if (systems == null || systems.Length == 0)
                systems = GetComponentsInChildren<ParticleSystem>(true);

            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] == null) continue;
                systems[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            _releaseRoutine = StartCoroutine(WaitAndReleaseWhenDone());
        }
}
