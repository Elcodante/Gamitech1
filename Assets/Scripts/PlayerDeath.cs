using System;
using System.Collections;
using Gamitech.Audio;
using Gamitech.Juice;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles player death on Hazard triggers or voluntary sacrifice (E key),
/// corpse spawning aligned to the player's collider bounds, hitstop & camera shake,
/// death burst VFX, remaining lives tracking, respawn at SpawnPoint, and R quick-restart.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerDeath : MonoBehaviour
{
    [Header("Lives & Respawn")]
    [SerializeField] private int maxLives = 2;
    [SerializeField] private Transform spawnPoint;

    [Header("Corpse Prefabs")]
    [SerializeField] private GameObject corpseStaticPrefab;
    [SerializeField] private GameObject corpseHeavyPrefab;
    [SerializeField] private bool selfSacrificeSpawnsHeavy = true;

    [Header("Juicing")]
    [SerializeField] private float hitstopDuration = 0.05f;
    [SerializeField] private float deathShakeDuration = 0.16f;
    [SerializeField] private float deathShakeMagnitude = 0.14f;

    [Header("Inputs")]
    [SerializeField] private InputAction selfSacrificeAction;
    [SerializeField] private InputAction restartAction;

    private Rigidbody2D _rb;
    private Collider2D _playerCollider;
    private playerMovement _movement;
    private Coroutine _hitstopCoroutine;
    private int _remainingLives;
    private bool _isOutOfLives;
    private float _lastDeathTime = -1f;

    public int MaxLives => maxLives;
    public int RemainingLives => _remainingLives;
    public bool IsOutOfLives => _isOutOfLives;

    public event Action<int, int> LivesChanged;
    public event Action OutOfLives;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _playerCollider = GetComponent<Collider2D>();
        _movement = GetComponent<playerMovement>();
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
        if (_hitstopCoroutine != null)
        {
            StopCoroutine(_hitstopCoroutine);
            _hitstopCoroutine = null;
            Time.timeScale = 1f;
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
        if (_isOutOfLives)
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
        HandleDeath(other, hazard, false);
    }

    /// <summary>
    /// Intentionally sacrifices the player at their current position without touching a hazard.
    /// </summary>
    public void TriggerSelfSacrifice()
    {
        if (_isOutOfLives)
        {
            return;
        }

        if (Time.time - _lastDeathTime < 0.05f)
        {
            return;
        }

        _lastDeathTime = Time.time;
        HandleDeath(null, null, true);
    }

    /// <summary>
    /// Reloads the active level immediately.
    /// </summary>
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void HandleDeath(Collider2D hazardCollider, Hazard hazard, bool isSelfSacrifice)
    {
        Vector2 preDeathVelocity = _rb != null ? _rb.linearVelocity : Vector2.zero;

        if (_movement != null)
        {
            _movement.ResetMovementState();
        }
        else if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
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
        Vector3 vfxPosition = _playerCollider != null ? _playerCollider.bounds.center : transform.position;

        if (prefabToSpawn != null)
        {
            Vector3 spawnPos = ComputeCorpseSpawnPosition(hazardCollider, prefabToSpawn, useHeavy, isSelfSacrifice);
            vfxPosition = spawnPos;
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

        Color burstColor = isSelfSacrifice
            ? new Color(0.35f, 0.82f, 1.0f, 1f)
            : (hazard != null && hazard.Type == Hazard.HazardType.Laser
                ? new Color(1.0f, 0.22f, 0.62f, 1f)
                : new Color(0.96f, 0.26f, 0.24f, 1f));

        JuiceVFX.SpawnBurst(vfxPosition, burstColor, 16, 4.8f, 0.16f, 0.42f, 1.1f);
        CameraShake.Trigger(deathShakeDuration, deathShakeMagnitude);
        AudioManager.Instance.PlaySFX("death");
        TriggerHitstop();

        _remainingLives = Mathf.Max(0, _remainingLives - 1);
        LivesChanged?.Invoke(_remainingLives, maxLives);

        if (_remainingLives <= 0)
        {
            _isOutOfLives = true;
            if (_movement != null)
            {
                _movement.SetControlsEnabled(false);
            }

            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.simulated = false;
            }

            OutOfLives?.Invoke();
            return;
        }

        RespawnPlayer();
    }

    private void TriggerHitstop()
    {
        if (hitstopDuration <= 0f || !gameObject.activeInHierarchy)
        {
            return;
        }

        if (_hitstopCoroutine != null)
        {
            StopCoroutine(_hitstopCoroutine);
            Time.timeScale = 1f;
        }

        _hitstopCoroutine = StartCoroutine(HitstopRoutine());
    }

    private IEnumerator HitstopRoutine()
    {
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(hitstopDuration);
        if (!Gamitech.UI.PauseMenuUI.IsGamePaused)
        {
            Time.timeScale = 1f;
        }
        _hitstopCoroutine = null;
    }

    private Vector3 ComputeCorpseSpawnPosition(Collider2D hazardCollider, GameObject prefab, bool useHeavy, bool isSelfSacrifice)
    {
        Physics2D.SyncTransforms();

        float corpseHalfHeight = 0.5f;
        if (prefab != null && prefab.TryGetComponent<BoxCollider2D>(out var corpseBox))
        {
            corpseHalfHeight = (corpseBox.size.y * Mathf.Abs(prefab.transform.localScale.y)) * 0.5f;
        }

        float playerMinY = _playerCollider != null ? _playerCollider.bounds.min.y : transform.position.y;
        float spawnX = _playerCollider != null ? _playerCollider.bounds.center.x : transform.position.x;

        if (isSelfSacrifice || useHeavy || hazardCollider == null)
        {
            return new Vector3(spawnX, playerMinY + corpseHalfHeight + 0.02f, transform.position.z);
        }

        float safeY = Mathf.Max(playerMinY + corpseHalfHeight, hazardCollider.bounds.max.y + corpseHalfHeight + 0.05f);
        return new Vector3(spawnX, safeY, transform.position.z);
    }

    private void RespawnPlayer()
    {
        if (_movement != null)
        {
            _movement.ResetMovementState();
        }
        else if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
        }

        if (spawnPoint != null)
        {
            transform.position = spawnPoint.position;
        }

        JuiceVFX.SpawnDust(transform.position, 6, 2.0f, 0.14f);
    }

    private void OnSelfSacrificePerformed(InputAction.CallbackContext context)
    {
        TriggerSelfSacrifice();
    }

    private void OnRestartPerformed(InputAction.CallbackContext context)
    {
        RestartLevel();
    }
}
