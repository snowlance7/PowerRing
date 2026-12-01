using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using WearableItemsAPI;
using static PowerRing.Plugin;

namespace PowerRing;

internal partial class PowerRing : WearableObject
{
    public AudioClip greenLightActivateSFX = null!;
    public AudioClip greenLightDeactivateSFX = null!;

    private void GreenLightKeyPressed(InputAction.CallbackContext context) // Green Light
    {
        if (!CanUseRing(withAnimation: true) || !AbilityEnabled[(int)Ability.GreenLight]) { return; }

        if (AbilityToggle[(int)Ability.GreenLight])
        {
            if (!context.started) { return; }

            if (greenLightObj.activeSelf)
            {
                ToggleGreenLightRpc(false);
                StopCast();
                return;
            }

            CastAbilitySynced(() =>
            {
                if (!CanCastAbility(Ability.GreenLight)) { CastAbilityFailedRpc(); return; }

                ToggleGreenLightRpc(true);

            });
        }
        else
        {
            if (context.started)
            {
                CastAbilitySynced(() =>
                {
                    if (!CanCastAbility(Ability.GreenLight)) { CastAbilityFailedRpc(); return; }

                    ToggleGreenLightRpc(true);

                });
            }
            else
            {
                ToggleGreenLightRpc(false);
                StopCast();
            }
        }
    }

    [Rpc(SendTo.Everyone, RequireOwnership = false)]
    public void ToggleGreenLightRpc(bool value)
    {
        if (greenLightObj.activeSelf == value && localPlayer == lastPlayerWornBy) { return; }
        if (greenLightCopyObj.activeSelf == value && localPlayer != lastPlayerWornBy) { return; }

        if (value)
        {
            UsePower(AbilityPowerUsageOnCast[(int)Ability.GreenLight]);
            SetCooldown(Ability.GreenLight);
            powerUsage += AbilityPowerUsagePerSecond[(int)Ability.GreenLight];
        }
        else
        {
            powerUsage -= AbilityPowerUsagePerSecond[(int)Ability.GreenLight];
            StopCast();
        }

        if (localPlayer == lastPlayerWornBy)
        {
            greenLightObj.SetActive(value);
        }
        else
        {
            greenLightCopyObj.SetActive(value);
        }
    }

    public void GreenLightUpdate()
    {
        if (playerWornBy == null) { return; }

        greenLightCopyObj.transform.position = playerWornBy.allHelmetLights[0].gameObject.transform.position;
        greenLightCopyObj.transform.rotation = playerWornBy.allHelmetLights[0].gameObject.transform.rotation; // TODO: Test this
    }
}