using EnergyShieldEffect;
using GameNetcodeStuff;
using SnowyLib;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using static PowerRing.Plugin;
using static PowerRing.PowerRing;

namespace PowerRing;

[RequireComponent(typeof(ShieldCollisionDetect), typeof(Collider))]
internal abstract class PowerRingConstruct : NetworkBehaviour
{
    public static List<PowerRingConstruct> Instances = new List<PowerRingConstruct>();

    public abstract PowerRing.Ability Ability { get; }
    public float PowerUsageOnCast => AbilityPowerUsageOnCast[(int)Ability];
    public float PowerUsagePerSecond => AbilityPowerUsagePerSecond[(int)Ability];
    public float Duration => AbilityDuration[(int)Ability];

    [HideInInspector] public PowerRing? ring;
    [HideInInspector] public PlayerControllerB? player;
    [HideInInspector] public EnemyAI? enemy;

    [HideInInspector] public Shield? shield { get; private set; }
    [HideInInspector] public MeshRenderer? renderer { get; private set; }
    [HideInInspector] public Collider collider = null!;
    [HideInInspector] public AudioSource audioSource = null!;

    public AudioClip activateSFX = null!;
    public AudioClip deactivateSFX = null!;

    float timeActivated;

    public bool IsActivated => ring != null;

    public virtual void Awake()
    {
        shield = gameObject.GetComponent<Shield>();
        collider = gameObject.GetComponent<Collider>();
        audioSource = gameObject.GetComponent<AudioSource>();
        renderer = gameObject.GetComponent<MeshRenderer>();
        renderer ??= gameObject.GetComponentInChildren<MeshRenderer>();
    }

    public virtual void Start()
    {
        Instances.Add(this);
    }

    public override void OnDestroy()
    {
        Instances.Remove(this);
    }

    public virtual void Update()
    {
        if (IsActivated && Duration > 0)
        {
            timeActivated += Time.deltaTime;

            if (timeActivated > Duration)
            {
                Deactivate();
                return;
            }
        }

        if (ring == null) { return; }

        if (ring.power <= 0)
        {
            Deactivate();
            return;
        }
    }

    public void Activate(PowerRing sourceRing)
    {
        logger.LogDebug($"Activating {Ability.ToString()} ability casted from {sourceRing.lastPlayerWornBy!.playerUsername}");

        if (IsActivated && ring != null)
        {
            if (ring == sourceRing)
            {
                timeActivated = 0f;
                ring.UsePower(PowerUsageOnCast);
                ring.SetCooldown(Ability);
            }
            return;
        }

        ring = sourceRing;
        timeActivated = 0f;
        ring.UsePower(PowerUsageOnCast);
        ring.SetCooldown(Ability);
        ring.powerUsage += PowerUsagePerSecond;
        ring.lastConstruct = this;
        ActivateShield(true);
        audioSource.PlayOneShot(activateSFX);
        OnActivate();
    }

    public void ActivateShield(bool value)
    {
        if (shield == null)
        {
            renderer?.enabled = value;
            return;
        }

        //shield.enabled = value;
        shield.SetShieldActive(value);
    }

    public void SetShieldVisuallyActive(bool value)
    {
        if (shield == null)
        {
            renderer?.enabled = value;
            return;
        }
        shield.SetShieldVisuallyActive(value);
    }

    public void Deactivate()
    {
        ring?.powerUsage -= PowerUsagePerSecond;
        ring = null;
        ActivateShield(false);
        audioSource.PlayOneShot(deactivateSFX);
        OnDeactivate();

        if (!IsServer) { return; }
        NetworkObject.Despawn(destroy: true, 1f);
    }

    public void HitShield(Vector3 hitPos, Vector3 hitDirection, float hitScale = 1f, float hitDuration = 1f)
    {
        if (shield == null)
        {
            GameObject energyHitObj = Instantiate(PowerRingContentHandler.Instance.PowerRing!.EnergyHitPrefab, hitPos, Quaternion.identity);
            Destroy(energyHitObj, 1f);
            return;
        }

        shield.OnHit(collider.ClosestPoint(hitPos), hitDirection, hitScale, hitDuration);
    }

    public virtual void OnActivate() { }

    public virtual void OnDeactivate() { }

    [Rpc(SendTo.Everyone, RequireOwnership = false)]
    public void ActivateRpc(NetworkObjectReference powerRingRef)
    {
        logger.LogDebug("ActivatePowerRpc");
        if (!powerRingRef.TryGet(out NetworkObject netObj)) { logger.LogError("ActivatePowerRpc: Unable to get networkobject from networkobjectreference"); return; }
        if (!netObj.TryGetComponent(out PowerRing ring)) { logger.LogError("ActivatePowerRpc: Failed to get ring from networkobject"); return; }
        Activate(ring);
    }

    [Rpc(SendTo.Everyone, RequireOwnership = false)]
    public void ActivateRpc(NetworkObjectReference powerRingRef, ulong clientId)
    {
        logger.LogDebug("ActivatePowerRpc");
        if (!powerRingRef.TryGet(out NetworkObject netObj)) { logger.LogError("ActivatePowerRpc: Unable to get networkobject from networkobjectreference"); return; }
        if (!netObj.TryGetComponent(out PowerRing ring)) { logger.LogError("ActivatePowerRpc: Failed to get ring from networkobject"); return; }
        player = PlayerFromId(clientId);
        Activate(ring);
    }

    [Rpc(SendTo.Everyone, RequireOwnership = false)]
    public void ActivateRpc(NetworkObjectReference powerRingRef, NetworkObjectReference enemyNetRef)
    {
        logger.LogDebug("ActivatePowerRpc");
        if (!powerRingRef.TryGet(out NetworkObject netObj)) { logger.LogError("ActivatePowerRpc: Unable to get networkobject from networkobjectreference"); return; }
        if (!netObj.TryGetComponent(out PowerRing ring)) { logger.LogError("ActivatePowerRpc: Failed to get ring from networkobject"); return; }
        if (enemyNetRef.TryGet(out NetworkObject enemyNetObj)) { enemy = enemyNetObj.GetComponent<EnemyAI>(); }
        Activate(ring);
    }

    [Rpc(SendTo.Everyone, RequireOwnership = false)]
    public void DeactivateRpc()
    {
        Deactivate();
    }

    [Rpc(SendTo.Everyone, RequireOwnership = false)]
    public void HitShieldRpc(Vector3 hitPos, Vector3 hitDirection, float hitScale = 1f, float hitDuration = 1f)
    {
        HitShield(hitPos, hitDirection, hitScale, hitDuration);
    }
}