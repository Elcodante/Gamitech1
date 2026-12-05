using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gamitech.Juice
{
    /// <summary>
    /// Object-pooled 2D square particle VFX, jump afterimage ghost pool, and ambient dust manager.
    /// </summary>
    public static class JuiceVFX
    {
        private const int PrewarmCount = 10;
        private const int MaxPoolSize = 24;
        private const int MaxAfterimagePool = 16;

        private static readonly Queue<PooledVFX> Pool = new Queue<PooledVFX>();
        private static readonly Queue<PooledAfterimage> AfterimagePool = new Queue<PooledAfterimage>();
        private static Transform _poolRoot;
        private static GameObject _ambientDustGo;
        private static Material _squareMaterial;
        private static Texture2D _fallbackWhiteTex;
        private static bool _hookedSceneUnload;

        /// <summary>
        /// Shared crisp white-square material for 2D particle systems.
        /// </summary>
        public static Material SharedSquareMaterial
        {
            get
            {
                if (_squareMaterial != null)
                {
                    return _squareMaterial;
                }

                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                }

                _squareMaterial = new Material(shader);
                if (_fallbackWhiteTex == null)
                {
                    _fallbackWhiteTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    Color[] pixels = new Color[16];
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        pixels[i] = Color.white;
                    }

                    _fallbackWhiteTex.SetPixels(pixels);
                    _fallbackWhiteTex.Apply();
                }

                _squareMaterial.mainTexture = _fallbackWhiteTex;
                return _squareMaterial;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Pool.Clear();
            AfterimagePool.Clear();
            _poolRoot = null;
            _ambientDustGo = null;
            _hookedSceneUnload = false;
        }

        /// <summary>
        /// Spawns a radial burst of crisp 2D square particles using the VFX pool.
        /// </summary>
        public static void SpawnBurst(
            Vector3 position,
            Color color,
            int count = 14,
            float speed = 4.5f,
            float startSize = 0.16f,
            float lifetime = 0.42f,
            float gravityModifier = 1.2f)
        {
            PlayPooledEffect("VFX_Burst", position, color, count, speed, startSize, lifetime, gravityModifier, 360f);
        }

        /// <summary>
        /// Spawns small low-velocity dust puffs at the player's feet using the VFX pool.
        /// </summary>
        public static void SpawnDust(Vector3 position, int count = 5, float speed = 1.6f, float startSize = 0.12f)
        {
            Color dustColor = new Color(0.82f, 0.87f, 0.94f, 0.7f);
            PlayPooledEffect("VFX_Dust", position, dustColor, count, speed, startSize, 0.28f, -0.15f, 140f);
        }

        /// <summary>
        /// Spawns a fading sprite afterimage ghost from the afterimage pool.
        /// </summary>
        public static void SpawnAfterimage(Sprite sprite, Vector3 position, Vector3 scale, bool flipX, Color tint, float duration = 0.18f)
        {
            if (sprite == null)
            {
                return;
            }

            EnsurePoolInitialized();

            PooledAfterimage item = null;
            while (AfterimagePool.Count > 0)
            {
                PooledAfterimage candidate = AfterimagePool.Dequeue();
                if (candidate != null)
                {
                    item = candidate;
                    break;
                }
            }

            if (item == null)
            {
                GameObject go = new GameObject("VFX_Afterimage");
                if (_poolRoot != null)
                {
                    go.transform.SetParent(_poolRoot, false);
                }

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 8;
                item = go.AddComponent<PooledAfterimage>();
                item.Initialize(sr);
            }

            item.Play(sprite, position, scale, flipX, tint, duration);
        }

        /// <summary>
        /// Ensures a gentle floating ambient dust particle system is active in the current scene.
        /// </summary>
        public static void EnsureAmbientDust()
        {
            if (_ambientDustGo != null)
            {
                return;
            }

            _ambientDustGo = new GameObject("AmbientDust");
            _ambientDustGo.transform.position = Vector3.zero;

            ParticleSystem ps = _ambientDustGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.10f);
            main.startColor = new Color(0.85f, 0.90f, 1.0f, 0.22f);
            main.gravityModifier = -0.02f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 8f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18f, 10f, 0.1f);

            ParticleSystemRenderer renderer = _ambientDustGo.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = SharedSquareMaterial;
            renderer.sortingOrder = 1;

            ps.Play();
        }

        private static void PlayPooledEffect(
            string effectName,
            Vector3 position,
            Color color,
            int count,
            float speed,
            float startSize,
            float lifetime,
            float gravityModifier,
            float coneAngle)
        {
            EnsurePoolInitialized();

            PooledVFX item = AcquireFromPool();
            item.gameObject.name = effectName;
            item.transform.position = position;
            item.gameObject.SetActive(true);

            ParticleSystem ps = item.ParticleSystem;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.65f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.6f, startSize);
            main.startColor = color;
            main.gravityModifier = gravityModifier;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Callback;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;
            shape.arc = coneAngle;

            ps.Play();
        }

        private static void EnsurePoolInitialized()
        {
            if (!_hookedSceneUnload)
            {
                _hookedSceneUnload = true;
                SceneManager.sceneUnloaded += _ =>
                {
                    Pool.Clear();
                    AfterimagePool.Clear();
                    _poolRoot = null;
                    _ambientDustGo = null;
                };
            }

            if (_poolRoot != null)
            {
                return;
            }

            GameObject rootGo = new GameObject("VFX_Pool");
            _poolRoot = rootGo.transform;

            for (int i = 0; i < PrewarmCount; i++)
            {
                PooledVFX item = CreateNewPooledVFX();
                item.gameObject.SetActive(false);
                Pool.Enqueue(item);
            }
        }

        private static PooledVFX AcquireFromPool()
        {
            while (Pool.Count > 0)
            {
                PooledVFX pooled = Pool.Dequeue();
                if (pooled != null)
                {
                    return pooled;
                }
            }

            return CreateNewPooledVFX();
        }

        private static PooledVFX CreateNewPooledVFX()
        {
            GameObject go = new GameObject("VFX_PooledItem");
            if (_poolRoot != null)
            {
                go.transform.SetParent(_poolRoot, false);
            }

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.1f;
            main.stopAction = ParticleSystemStopAction.Callback;

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = SharedSquareMaterial;
            renderer.sortingOrder = 15;

            PooledVFX pooled = go.AddComponent<PooledVFX>();
            pooled.Initialize(ps);
            return pooled;
        }

        internal static void ReturnToPool(PooledVFX item)
        {
            if (item == null)
            {
                return;
            }

            if (_poolRoot == null || Pool.Count >= MaxPoolSize)
            {
                Object.Destroy(item.gameObject);
                return;
            }

            item.gameObject.SetActive(false);
            Pool.Enqueue(item);
        }

        internal static void ReturnAfterimage(PooledAfterimage item)
        {
            if (item == null)
            {
                return;
            }

            if (_poolRoot == null || AfterimagePool.Count >= MaxAfterimagePool)
            {
                Object.Destroy(item.gameObject);
                return;
            }

            item.gameObject.SetActive(false);
            AfterimagePool.Enqueue(item);
        }
    }

    /// <summary>
    /// Helper component that returns a pooled ParticleSystem when all particles finish.
    /// </summary>
    public class PooledVFX : MonoBehaviour
    {
        public ParticleSystem ParticleSystem { get; private set; }

        public void Initialize(ParticleSystem ps)
        {
            ParticleSystem = ps;
        }

        private void OnParticleSystemStopped()
        {
            JuiceVFX.ReturnToPool(this);
        }
    }

    /// <summary>
    /// Helper component that fades out a sprite afterimage and returns it to the pool.
    /// </summary>
    public class PooledAfterimage : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Color _startColor;
        private float _timer;
        private float _duration;

        public void Initialize(SpriteRenderer sr)
        {
            _sr = sr;
        }

        public void Play(Sprite sprite, Vector3 pos, Vector3 scale, bool flipX, Color tint, float duration)
        {
            transform.position = pos;
            transform.localScale = scale;
            _sr.sprite = sprite;
            _sr.flipX = flipX;
            _startColor = tint;
            _sr.color = tint;
            _duration = Mathf.Max(0.05f, duration);
            _timer = _duration;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_timer <= 0f)
            {
                return;
            }

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                JuiceVFX.ReturnAfterimage(this);
                return;
            }

            Color c = _startColor;
            c.a = _startColor.a * (_timer / _duration);
            _sr.color = c;
        }
    }
}
