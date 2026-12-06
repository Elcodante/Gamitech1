using System;
using System.Collections;
using Gamitech.Audio;
using Gamitech.Juice;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles player death (Hazard or E self-sacrifice), plays Dead animation before spawning corpse,
/// plays reversed Dead (Respawn) animation at SpawnPoint, tracks lives, and handles R quick-restart.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerDeath : MonoBehaviour
{
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");
    private static readonly int DieHash = Animator.StringToHash("Die");
    private static readonly int RespawnHash = Animator.StringToHash("Respawn");

    [Header("Lives & Respawn")]
    [SerializeField] private int maxLives = 2;
    [SerializeField] private Transform spawnPoint;

    [Header("Corpse Prefabs")]
    [SerializeField] private GameObject corpseStaticPrefab;
    [SerializeField] private GameObject corpseHeavyPrefab;
    [SerializeField] private bool selfSacrificeSpawnsHeavy = true;

    [Header("Animation & Juicing")]
    [SerializeField] private float deadAnimDuration = 0.625f;
    [SerializeField] private float respawnAnimDuration = 0.625f;
    [SerializeField] private float hitstopDuration = 0.05f;
    [SerializeField] private float deathShakeDuration = 0.16f;
    [SerializeField] private float deathShakeMagnitude = 0.14f;

    [Header("Inputs")]
    [SerializeField] private InputAction selfSacrificeAction;
    [SerializeField] private InputAction restartAction;

    private Rigidbody2D _rb;
    private Collider2D _playerCollider;
    private playerMovement _movement;
    private Animator _animator;
    private Coroutine _deathCoroutine;
    private int _remainingLives;
    private bool _isOutOfLives;
    private bool _isDyingOrRespawning;
    private float _lastDeathTime = -1f;

    public int MaxLives => maxLives;
    public int RemainingLives => _remainingLives;
    public bool IsOutOfLives => _isOutOfLives;
    public bool IsDyingOrRespawning => _isDyingOrRespawning;

    public event Action<int, int> LivesChanged;
    public event Action OutOfLives;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _playerCollider = GetComponent<Collider2D>();
        _movement = GetComponent<playerMovement>();
        _animator = GetComponent<Animator>();
        _remainingLives = maxLives;

        if (spawnPoint == null)
        {
            GameObject spawnObj = GameObject.Find("SpawnPoint");
            if (spawnObj != null)
            {
                spawnPoint = spawnObj.transform;
            }
        }

        if (selfSacrificeAction == null || selfSacrificeAction.bindings.Count == 0)
        {
            selfSacrificeAction = new InputAction("SelfSacrifice", InputActionType.Button, "<Keyboard>/e");
        }

        if (restartAction == null || restartAction.bindings.Count == 0)
        {
            restartAction = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
        }
    }

    private void OnEnable()
    {
        if (selfSacrificeAction != null)
        {
            selfSacrificeAction.performed += OnSelfSacrificePerformed;
            selfSacrificeAction.Enable();
        }

        if (restartAction != null)
        {
            restartAction.performed += OnRestartPerformed;
            restartAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (_deathCoroutine != null)
        {
            StopCoroutine(_deathCoroutine);
            _deathCoroutine = null;
            if (!Gamitech.UI.PauseMenuUI.IsGamePaused)
            {
                Time.timeScale = 1f;
            }
        }

        if (selfSacrificeAction != null)
        {
            selfSacrificeAction.performed -= OnSelfSacrificePerformed;
            selfSacrificeAction.Disable();
        }

        if (restartAction != null)
        {
            restartAction.performed -= OnRestartPerformed;
            restartAction.Disable();
        }
    }

    private void Start()
    {
        LivesChanged?.Invoke(_remainingLives, maxLives);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isOutOfLives || _isDyingOrRespawning)
        {
            return;
        }

        if (Time.time - _lastDeathTime < 0.05f)
        {
            return;
        }

        Hazard hazard = other.GetComponent<Hazard>();
        int hazardLayer = LayerMask.NameToLayer("Hazard");
        if (hazard == null && other.gameObject.layer != hazardLayer)
        {
            return;
        }

        _lastDeathTime = Time.time;
        BeginDeathSequence(other, hazard, false);
    }

    /// <summary>
    /// Intentionally sacrifices the player at their current position without touching a hazard.
    /// </summary>
    public void TriggerSelfSacrifice()
    {
        if (_isOutOfLives || _isDyingOrRespawning)
        {
            return;
        }

        if (Time.time - _lastDeathTime < 0.05f)
        {
            return;
        }

        _lastDeathTime = Time.time;
        BeginDeathSequence(null, null, true);
    }

    /// <summary>
    /// Reloads the active level immediately.
    /// </summary>
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        Gamitech.UI.SceneTransition.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void BeginDeathSequence(Collider2D hazardCollider, Hazard hazard, bool isSelfSacrifice)
    {
        _isDyingOrRespawning = true;
        Vector2 preDeathVelocity = _rb != null ? _rb.linearVelocity : Vector2.zero;

        if (_movement != null)
        {
            _movement.SetControlsEnabled(false);
            _movement.ResetMovementState();
        }

        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;
        }

        if (!isSelfSacrifice)
        {
            bool disableSpike = hazard == null || hazard.DisableColliderOnHit;
            if (disableSpike && hazardCollider != null)
            {
                hazardCollider.enabled = false;
            }
        }

        bool useHeavy = isSelfSacrifice
            ? (selfSacrificeSpawnsHeavy && corpseHeavyPrefab != null)
            : (hazard != null && hazard.SpawnHeavyCorpse);

        GameObject prefabToSpawn = useHeavy ? corpseHeavyPrefab : corpseStaticPrefab;
        Vector3 corpseSpawnPos = prefabToSpawn != null
            ? ComputeCorpseSpawnPosition(hazardCollider, prefabToSpawn, useHeavy, isSelfSacrifice)
            : transform.position;

        Color burstColor = isSelfSacrifice
            ? new Color(0.35f, 0.82f, 1.0f, 1f)
            : (hazard != null && hazard.Type == Hazard.HazardType.Laser
                ? new Color(1.0f, 0.22f, 0.62f, 1f)
                : new Color(0.96f, 0.26f, 0.24f, 1f));

        JuiceVFX.SpawnBurst(corpseSpawnPos, burstColor, 16, 4.8f, 0.16f, 0.42f, 1.1f);
        CameraShake.Trigger(deathShakeDuration, deathShakeMagnitude);
        AudioManager.Instance.PlaySFX(isSelfSacrifice ? "self_sacrifice" : "spike_hit");

        if (_animator != null)
        {
            _animator.SetBool(IsDeadHash, true);
            _animator.ResetTrigger(RespawnHash);
            _animator.SetTrigger(DieHash);
        }

        _deathCoroutine = StartCoroutine(DeathAndRespawnRoutine(
            prefabToSpawn, corpseSpawnPos, hazard, preDeathVelocity, useHeavy, isSelfSacrifice));
    }

    private IEnumerator DeathAndRespawnRoutine(
        GameObject prefabToSpawn,
        Vector3 corpseSpawnPos,
        Hazard hazard,
        Vector2 preDeathVelocity,
        bool useHeavy,
        bool isSelfSacrifice)
    {
        if (hitstopDuration > 0f)
        {
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(hitstopDuration);
            if (!Gamitech.UI.PauseMenuUI.IsGamePaused)
            {
                Time.timeScale = 1f;
            }
        }

        // Wait until the Dead animation completes before spawning the corpse and respawning.
        if (deadAnimDuration > 0f)
        {
            yield return new WaitForSeconds(deadAnimDuration);
        }

        SpawnCorpse(prefabToSpawn, corpseSpawnPos, hazard, preDeathVelocity, useHeavy, isSelfSacrifice);

        _remainingLives = Mathf.Max(0, _remainingLives - 1);
        LivesChanged?.Invoke(_remainingLives, maxLives);

        if (_remainingLives <= 0)
        {
            _isOutOfLives = true;
            _isDyingOrRespawning = false;
            _deathCoroutine = null;
            OutOfLives?.Invoke();
            yield break;
        }

        if (spawnPoint != null)
        {
            transform.position = spawnPoint.position;
        }

        JuiceVFX.SpawnDust(transform.position, 6, 2.0f, 0.14f);
        JuiceVFX.SpawnBurst(transform.position, new Color(0.45f, 0.90f, 1.0f, 0.75f), 8, 2.2f, 0.12f, 0.35f, -0.3f);
        AudioManager.Instance.PlaySFX("respawn");

        if (_animator != null)
        {
            _animator.ResetTrigger(DieHash);
            _animator.SetTrigger(RespawnHash);
        }

        if (respawnAnimDuration > 0f)
        {
            yield return new WaitForSeconds(respawnAnimDuration);
        }

        if (_animator != null)
        {
            _animator.SetBool(IsDeadHash, false);
        }

        if (_rb != null)
        {
            _rb.simulated = true;
            _rb.linearVelocity = Vector2.zero;
        }

        if (_movement != null)
        {
            _movement.ResetMovementState();
            _movement.SetControlsEnabled(true);
        }

        _isDyingOrRespawning = false;
        _deathCoroutine = null;
    }

    private void SpawnCorpse(
        GameObject prefabToSpawn,
        Vector3 spawnPos,
        Hazard hazard,
        Vector2 preDeathVelocity,
        bool useHeavy,
        bool isSelfSacrifice)
    {
        if (prefabToSpawn == null)
        {
            return;
        }

        GameObject corpse = Instantiate(prefabToSpawn, spawnPos, Quaternion.identity);

        if (corpse.TryGetComponent<Collider2D>(out var corpseCol))
        {
            corpseCol.enabled = true;
            corpseCol.isTrigger = false;
        }

        if (corpse.TryGetComponent<Rigidbody2D>(out var corpseRb))
        {
            if (useHeavy && hazard != null && hazard.InheritMomentum && !isSelfSacrifice)
            {
                corpseRb.linearVelocity = preDeathVelocity;
            }
            else
            {
                corpseRb.linearVelocity = Vector2.zero;
                corpseRb.angularVelocity = 0f;
                if (useHeavy)
                {
                    corpseRb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
                }
            }
        }
    }

    private Vector3 ComputeCorpseSpawnPosition(Collider2D hazardCollider, GameObject prefab, bool useHeavy, bool isSelfSacrifice)
    {
        Physics2D.SyncTransforms();

        float corpseHalfHeight = 0.5f;
        float corpseOffsetY = 0f;
        if (prefab != null && prefab.TryGetComponent<BoxCollider2D>(out var corpseBox))
        {
            float absScaleY = Mathf.Abs(prefab.transform.localScale.y);
            corpseHalfHeight = (corpseBox.size.y * absScaleY) * 0.5f;
            corpseOffsetY = corpseBox.offset.y * absScaleY;
        }

        float playerMinY = _playerCollider != null ? _playerCollider.bounds.min.y : transform.position.y;
        float spawnX = _playerCollider != null ? _playerCollider.bounds.center.x : transform.position.x;

        float targetBottomY;
        if (isSelfSacrifice || useHeavy || hazardCollider == null)
        {
            targetBottomY = playerMinY + 0.02f;
        }
        else
        {
            targetBottomY = Mathf.Max(playerMinY, hazardCollider.bounds.max.y + 0.05f);
        }

        return new Vector3(spawnX, targetBottomY + corpseHalfHeight - corpseOffsetY, transform.position.z);
    }

    private void OnSelfSacrificePerformed(InputAction.CallbackContext context)
    {
        if (Gamitech.UI.PauseMenuUI.IsGamePaused || Gamitech.UI.GameResultUI.IsResultOpen || Gamitech.UI.SceneTransition.IsFading)
        {
            return;
        }

        TriggerSelfSacrifice();
    }

    private void OnRestartPerformed(InputAction.CallbackContext context)
    {
        if (Gamitech.UI.PauseMenuUI.IsGamePaused || Gamitech.UI.GameResultUI.IsResultOpen || Gamitech.UI.SceneTransition.IsFading)
        {
            return;
        }

        RestartLevel();
    }
}
