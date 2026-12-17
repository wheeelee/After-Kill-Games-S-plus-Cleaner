using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CleanupProgress : MonoBehaviour
{
    [SerializeField] private int totalCount;
    [SerializeField] private int cleanedCount;

    private readonly List<CollisionController> _cleanableItems = new();
    private readonly List<CollectibleTrash> _trashItems = new();

    public int TotalCount => totalCount;
    public int CleanedCount => cleanedCount;
    public int TrashTotal => _trashItems.Count;
    public int TrashCollected { get; private set; }
    public event Action Changed;

    private void Awake()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            foreach (var item in root.GetComponentsInChildren<CollectibleTrash>())
            {
                if (!item.isActiveAndEnabled)
                    continue;

                _trashItems.Add(item);
                item.Collected += CountCollectedTrash;
            }

            foreach (var item in root.GetComponentsInChildren<CollisionController>())
            {
                if (!item.isActiveAndEnabled)
                    continue;

                _cleanableItems.Add(item);
                item.Cleaned += CountCleanedItem;
            }
        }

        totalCount = _cleanableItems.Count;
        cleanedCount = 0;
    }

    private void OnDestroy()
    {
        foreach (var item in _trashItems)
        {
            if (item != null)
                item.Collected -= CountCollectedTrash;
        }

        foreach (var item in _cleanableItems)
        {
            if (item != null)
                item.Cleaned -= CountCleanedItem;
        }
    }

    private void CountCleanedItem()
    {
        cleanedCount++;
        Changed?.Invoke();
    }

    private void CountCollectedTrash()
    {
        TrashCollected++;
        Changed?.Invoke();
    }
}
