using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
public sealed class CollectibleTrash : XRSimpleInteractable
{
    public event Action Collected;

    private bool _collected;

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        if (_collected)
            return;

        _collected = true;
        Collected?.Invoke();
        Destroy(gameObject);
    }
}
