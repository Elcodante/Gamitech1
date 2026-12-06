using Gamitech.Audio;
using UnityEngine;

/// <summary>
/// Identifies a 2D hazard (Spike or Laser) and defines how it spawns a corpse on player contact.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Hazard : MonoBehaviour
{
    public enum HazardType
    {
        Spike,
        Laser
    }

    [SerializeField] private HazardType hazardType = HazardType.Spike;
    [SerializeField] private bool disableColliderOnHit = true;
    [SerializeField] private bool spawnHeavyCorpse = false;
    [SerializeField] private bool inheritMomentum = false;
    [SerializeField] private float staticCorpseTopOffset = 0.08f;

    public HazardType Type => hazardType;
    public bool DisableColliderOnHit => disableColliderOnHit;
    public bool SpawnHeavyCorpse => spawnHeavyCorpse;
    public bool InheritMomentum => inheritMomentum;
    public float StaticCorpseTopOffset => staticCorpseTopOffset;

    private void OnEnable()
    {
        if (hazardType == HazardType.Laser && Application.isPlaying)
        {
            AudioManager.Instance.RegisterLaserSource(this);
        }
    }

    private void OnDisable()
    {
        if (hazardType == HazardType.Laser && Application.isPlaying)
        {
            AudioManager am = FindAnyObjectByType<AudioManager>();
            if (am != null)
            {
                am.UnregisterLaserSource(this);
            }
        }
    }

    /// <summary>
    /// Configures hazard behavior in code or editor setup.
    /// </summary>
    public void Configure(HazardType type, bool disableOnHit, bool heavyCorpse, bool keepMomentum)
    {
        hazardType = type;
        disableColliderOnHit = disableOnHit;
        spawnHeavyCorpse = heavyCorpse;
        inheritMomentum = keepMomentum;
    }
}

