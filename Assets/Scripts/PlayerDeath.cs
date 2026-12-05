using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles player death on Hazard triggers, corpse spawning at the exact death position,
/// remaining lives tracking, respawn at SpawnPoint, and R quick-restart.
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

    [Header("Restart Input")]
    [SerializeField] private InputAction restartAction;

    private Rigidbody2D _rb;
    private playerMovement _movement;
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

        if (restartAction == null || restartAction.bindings.Count == 0)
        {
            restartAction = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
        }
    }

    private void OnEnable()
    {
        if (restartAction != null)
        {
            restartAction.performed += OnRestartPerformed;
            restartAction.Enable();
        }
    }

    private void OnDisable()
    {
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
        HandleDeath(other, hazard);
    }

    /// <summary>
    /// Reloads the active level immediately.
    /// </summary>
    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void HandleDeath(Collider2D hazardCollider, Hazard hazard)
    {
        Vector2 preDeathVelocity = _rb != null ? _rb.linearVelocity : Vector2.zero;

        bool disableSpike = hazard == null || hazard.DisableColliderOnHit;
        if (disableSpike && hazardCollider != null)
        {
            hazardCollider.enabled = false;
        }

        bool useHeavy = hazard != null && hazard.SpawnHeavyCorpse;
        GameObject prefabToSpawn = useHeavy ? corpseHeavyPrefab : corpseStaticPrefab;

        if (prefabToSpawn != null)
        {
            Vector3 spawnPos = ComputeCorpseSpawnPosition(hazardCollider, useHeavy);
            GameObject corpse = Instantiate(prefabToSpawn, spawnPos, Quaternion.identity);

            if (corpse.TryGetComponent<Collider2D>(out var corpseCol))
            {
                corpseCol.enabled = true;
                corpseCol.isTrigger = false;
            }

            if (useHeavy && hazard != null && hazard.InheritMomentum &&
                corpse.TryGetComponent<Rigidbody2D>(out var corpseRb))
            {
                corpseRb.linearVelocity = preDeathVelocity;
            }
        }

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

    private Vector3 ComputeCorpseSpawnPosition(Collider2D hazardCollider, bool useHeavy)
    {
        if (useHeavy || hazardCollider == null)
        {
            return transform.position;
        }

        // Spawn at the exact death position, ensuring it never gets placed below the trap's surface.
        float safeY = Mathf.Max(transform.position.y, hazardCollider.bounds.max.y + 0.05f);
        return new Vector3(transform.position.x, safeY, transform.position.z);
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
    }

    private void OnRestartPerformed(InputAction.CallbackContext context)
    {
        RestartLevel();
    }
}
