using SnowyLib;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using WearableItemsAPI;
using static PowerRing.Plugin;
using static PowerRing.PowerRing;

namespace PowerRing;

internal partial class PowerRing : WearableObject // Turret raycast: Player, Room, InteractableObject, Colliders, PlayerRagdoll
{
    private void EnergyShieldKeyPressed(InputAction.CallbackContext context)
    {
        if (!CanUseRing(withAnimation: true) || !AbilityEnabled[(int)Ability.EnergyShield]) { return; }

        if (AbilityToggle[(int)Ability.EnergyShield]) // SELF CAST TOGGLE
        {
            if (context.canceled) { return; }

            CastAbilitySynced(() =>
            {
                var shield = this.GetConstruct<EnergyShield>();
                if (shield != null && shield.IsActivated)
                {
                    StopCastRpc();
                    shield.DeactivateRpc();
                    return;
                }

                if (!CanCastAbility(Ability.EnergyShield)) { CastAbilityFailedRpc(); return; }
                CastEnergyShieldRpc();
            });
        }
        else // SELF CAST HOLD
        {
            if (context.started)
            {
                CastAbilitySynced(() =>
                {
                    if (!CanCastAbility(Ability.EnergyShield)) { CastAbilityFailedRpc(); return; }
                    CastEnergyShieldRpc();
                }, doPlayerCastAnimation: false);
            }
            else
            {
                StopCastRpc();

                var shield = this.GetConstruct<EnergyShield>();
                if (shield != null && shield.IsActivated)
                {
                    shield.DeactivateRpc();
                }
            }
        }
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    public void CastEnergyShieldRpc()
    {
        if (!IsServer) { return; }
        var shieldObj = Instantiate(PowerRingContentHandler.Instance.PowerRing!.EnergyShieldPrefab, transform);
        shieldObj.GetComponent<NetworkObject>().Spawn(destroyWithScene: true, (netObj) =>
        {
            if (netObj == null) { logger.LogError("netObj is null"); return; }
            if (this.NetworkObject == null) { logger.LogError("this.NetworkObject is null"); return; }
            netObj.GetComponent<EnergyShield>().ActivateRpc(this.NetworkObject);
        });
    }
}

internal class EnergyShield : PowerRingConstruct
{
    public override Ability Ability => Ability.EnergyShield;

    [StaticConfig] static Vector3 positionOffsetLocal => PluginInstance.Config.Bind("Energy Shield", "Position Offset Local", new Vector3(0f, 0.2f, 0.5f), "Position offset of the energy shield relative to the ring wearers ring. This is what the player wearing the ring sees.").Value;
    [StaticConfig] static Vector3 rotationOffsetLocal => PluginInstance.Config.Bind("Energy Shield", "Rotation Offset Local", new Vector3(0f, 0f, -90f), "Rotation offset of the energy shield relative to the ring wearers ring. This is what the player wearing the ring sees.").Value;
    [StaticConfig] static Vector3 positionOffset => PluginInstance.Config.Bind("Energy Shield", "Position Offset", new Vector3(0f, 0f, 1f), "Position offset of the energy shield relative to the ring wearers gameplay camera. This is what players not wearing the ring see.").Value;
    [StaticConfig] static Vector3 rotationOffset => PluginInstance.Config.Bind("Energy Shield", "Rotation Offset", new Vector3(0f, 0f, 0f), "Rotation offset of the energy shield relative to the ring wearers gameplay camera. This is what players not wearing the ring see.").Value;

    public Transform? parentObject => localPlayer == ring?.playerWornBy ? ring?.transform : ring?.playerWornBy?.gameplayCamera.transform;

    public override void Awake()
    {
        base.Awake();
        collider = gameObject.GetComponent<Collider>();
    }

    public override void Update()
    {
        base.Update();
        if (ring == null) { return; }
        if (ring.playerWornBy == null || !ring.inCastingAnimation)
        {
            Deactivate();
        }
    }

    public void LateUpdate()
    {
        if (parentObject != null)
        {
            base.transform.rotation = parentObject.rotation;
            base.transform.Rotate(localPlayer == ring?.playerWornBy ? rotationOffsetLocal : rotationOffset);
            base.transform.position = parentObject.position;
            Vector3 _positionOffset = localPlayer == ring?.playerWornBy ? positionOffsetLocal : positionOffset;
            _positionOffset = parentObject.rotation * _positionOffset;
            base.transform.position += _positionOffset;
        }
    }
}