using System;
using Gamitech.Audio;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Level exit trigger. Can require one or more PressurePlates to be pressed before unlocking.
/// Triggers LevelCompleted, updates Point Light2D, and plays sparkle particles when unlocked.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ExitDoor : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "MainMenu";
    [SerializeField] private PressurePlate[] requiredPlates;
    [SerializeField] private Color lockedColor = new Color(0.45f, 0.45f, 0.5f, 1f);
    [SerializeField] private Color unlockedColor = new Color(0.2f, 0.85f, 0.95f, 1f);

    private SpriteRenderer _spriteRenderer;
    private Renderer _renderer;
    private Light2D _light2D;
    private ParticleSystem _sparkleParticles;
    private MaterialPropertyBlock _propBlock;
    private bool _isUnlocked;
    private bool _completed;

    public bool IsUnlocked => _isUnlocked;
    public string NextSceneName => nextSceneName;

    public event Action<string> LevelCompleted;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _renderer = GetComponent<Renderer>();
        _light2D = GetComponentInChildren<Light2D>(true);
        _sparkleParticles = GetComponentInChildren<ParticleSystem>(true);
        _propBlock = new MaterialPropertyBlock();

        if (_sparkleParticles == null)
        {
            CreateSparkleParticles();
        }
    }

    private void OnEnable()
    {
        if (requiredPlates != null)
        {
            foreach (PressurePlate plate in requiredPlates)
            {
                if (plate != null)
                {
                    plate.StateChanged += OnPlateStateChanged;
                }
            }
        }

        RefreshUnlockState();
    }

    private void OnDisable()
    {
        if (requiredPlates != null)
        {
            foreach (PressurePlate plate in requiredPlates)
            {
                if (plate != null)
                {
                    plate.StateChanged -= OnPlateStateChanged;
                }
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_isUnlocked || _completed)
        {
            return;
        }

        int playerLayer = LayerMask.NameToLayer("Player");
        if (other.gameObject.layer != playerLayer && !other.CompareTag("Player"))
        {
            return;
        }

        _completed = true;
        AudioManager.Instance.PlaySFX("win");

        if (LevelCompleted != null)
        {
            LevelCompleted.Invoke(nextSceneName);
            return;
        }

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    private void OnPlateStateChanged(bool _)
    {
        RefreshUnlockState();
    }

    private void RefreshUnlockState()
    {
        bool unlocked = true;
        if (requiredPlates != null && requiredPlates.Length > 0)
        {
            foreach (PressurePlate plate in requiredPlates)
            {
                if (plate == null || !plate.IsPressed)
                {
                    unlocked = false;
                    break;
                }
            }
        }

        _isUnlocked = unlocked;

        Color targetColor = _isUnlocked ? unlockedColor : lockedColor;
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = targetColor;
        }
        else if (_renderer != null)
        {
            _renderer.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_Color", targetColor);
            _propBlock.SetColor("_BaseColor", targetColor);
            _renderer.SetPropertyBlock(_propBlock);
        }

        if (_light2D != null)
        {
            _light2D.color = targetColor;
            _light2D.intensity = _isUnlocked ? 1.6f : 0.25f;
        }

        if (_sparkleParticles != null)
        {
            if (_isUnlocked && !_sparkleParticles.isPlaying)
            {
                _sparkleParticles.Play();
            }
            else if (!_isUnlocked && _sparkleParticles.isPlaying)
            {
                _sparkleParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    private void CreateSparkleParticles()
    {
        GameObject psGo = new GameObject("DoorSparkles");
        psGo.transform.SetParent(transform, false);
        psGo.transform.localPosition = Vector3.zero;

        _sparkleParticles = psGo.AddComponent<ParticleSystem>();
        _sparkleParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = _sparkleParticles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
        main.startColor = unlockedColor;
        main.gravityModifier = -0.25f;

        ParticleSystem.EmissionModule emission = _sparkleParticles.emission;
        emission.rateOverTime = 8f;

        ParticleSystem.ShapeModule shape = _sparkleParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.8f, 1.4f, 0.1f);

        ParticleSystemRenderer psRenderer = psGo.GetComponent<ParticleSystemRenderer>();
        psRenderer.sharedMaterial = Gamitech.Juice.JuiceVFX.SharedSquareMaterial;
        psRenderer.sortingOrder = 12;
    }
}
