using Dawn;
using System.Linq;
using UnityEngine;

namespace PowerRing;

internal class PowerBattery : PhysicsProp
{
    public static bool IsEnabled => LethalContent.Items[PowerRingKeys.PowerBattery] != null;

    [SerializeField] AudioClip insertRingSFX = null!;
    [SerializeField] AudioClip chargeRingSFX = null!;

    Collider interactTriggerCollider = null!;
    AudioSource audioSource = null!;

    public void Awake()
    {
        interactTriggerCollider = gameObject.GetComponentInChildren<InteractTrigger>().gameObject.GetComponent<Collider>();
        audioSource = gameObject.GetComponent<AudioSource>();
    }

    public override void Update()
    {
        base.Update();
        //interactTrigger.interactable = PowerRing.Instances.Any(x => x.CanUseRing());
        interactTriggerCollider.enabled = PowerRing.Instances.Any(x => x.CanUseRing());
    }

    public void ChargeRing() // InteractTrigger
    {
        var ring = PowerRing.Instances.FirstOrDefault(x => x.CanUseRing());
        if (ring == null) { return; }

        audioSource.PlayOneShot(insertRingSFX);

        ring.QuickCastAbilitySynced(() =>
        {
            audioSource.PlayOneShot(chargeRingSFX);
            ring.ChargeRingRpc();
        });
    }
}