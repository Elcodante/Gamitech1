using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles player death on Hazard triggers or voluntary sacrifice (E key),
/// corpse spawning at the exact death position, remaining lives tracking,
/// respawn at SpawnPoint, and R quick-restart.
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

    [Header("Inputs")]
    [SerializeField] private InputAction selfSacrificeAction;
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
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void HandleDeath(Collider2D hazardCollider, Hazard hazard, bool isSelfSacrifice)
    {
        Vector2 preDeathVelocity = _rb != null ? _rb.linearVelocity : Vector2.zero;

        // Immediately halt the player so they cannot move past the hazard on death.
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

        if (prefabToSpawn != null)
        {
            Vector3 spawnPos = ComputeCorpseSpawnPosition(hazardCollider, useHeavy, isSelfSacrifice);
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

    private Vector3 ComputeCorpseSpawnPosition(Collider2D hazardCollider, bool useHeavy, bool isSelfSacrifice)
    {
        if (isSelfSacrifice || useHeavy || hazardCollider == null)
        {
            return transform.position;
        }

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

    private void OnSelfSacrificePerformed(InputAction.CallbackContext context)
    {
        TriggerSelfSacrifice();
    }

    private void OnRestartPerformed(InputAction.CallbackContext context)
    {
        RestartLevel();
    }
}
