using OdinSerializer;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Inventory : MonoBehaviour
{
    [SerializeField]
    private Transform objectHoldAnchor;

    [SerializeField]
    private int inventorySpace = 5;

    [SerializeField]
    private ManagerRefs managerRefs;

    [SerializeField]
    private GameObject itemPrefab;

    private Dictionary<int, CraftedObjectData> craftedInventory = new Dictionary<int, CraftedObjectData>();
    private int selectedInventoryIndex;
    private bool hasSaved;

    public CraftedObject HeldObject { get; set; }
    public bool HasItem => HeldObject != null;
    public Transform ObjectHoldAnchor => objectHoldAnchor;

    private class InventorySave
    {
        [OdinSerialize]
        public List<CraftedObjectData> Inventory = new List<CraftedObjectData>();
    }

    private void Awake()
    {
        for (int i = 0; i < inventorySpace; i++)
        {
            craftedInventory.Add(i, null);
        }

        LoadInventory();
        managerRefs.GameEventsManager.OnRequestSceneLoad += OnRequestSceneLoad;
    }

    private void Start()
    {
        managerRefs.InputManager.Actions.Player.Inventory.performed += OnSelectInventoryPerformed;
        managerRefs.GameEventsManager.playerEvents.OnSelectedInventoryIndexClick += OnSelectedInventoryIndexClick;

        managerRefs.UIManager.ToggleInventoryUI(true);
        StartCoroutine(InitUI());
    }

    IEnumerator InitUI()
    {
        yield return null;
        managerRefs.GameEventsManager.playerEvents.UpdateInventory(craftedInventory);
        managerRefs.GameEventsManager.playerEvents.SelectedInventoryIndexChange(selectedInventoryIndex);
    }

    private void OnDestroy()
    {
        managerRefs.InputManager.Actions.Player.Inventory.performed -= OnSelectInventoryPerformed;
        managerRefs.GameEventsManager.playerEvents.OnSelectedInventoryIndexClick -= OnSelectedInventoryIndexClick;
        managerRefs.GameEventsManager.OnRequestSceneLoad -= OnRequestSceneLoad;
    }

    #region SAVE

    private void OnApplicationQuit()
    {
        SaveInventory();
    }

    private void OnRequestSceneLoad()
    {
        SaveInventory();
    }

    private void SaveInventory()
    {
        if (hasSaved)
            return;

        hasSaved = true;
        InventorySave save = new InventorySave();
        foreach (KeyValuePair<int, CraftedObjectData> inventorySlot in craftedInventory)
        {
            save.Inventory.Add(inventorySlot.Value);
        }

        managerRefs.SaveManager.Save<InventorySave>("inventory", save);
    }

    private void LoadInventory()
    {
        InventorySave inventorySave = managerRefs.SaveManager.Load<InventorySave>("inventory");
        if (inventorySave != null && inventorySave.Inventory.Count > 0)
        {
            for (int i = 0; i < craftedInventory.Count; i++)
            {
                if (i >= inventorySave.Inventory.Count)
                    return;

                craftedInventory[i] = inventorySave.Inventory[i];
            }
        }

        TrySelectInventorySlot(selectedInventoryIndex);
    }

    #endregion

    private void OnSelectedInventoryIndexClick(int index)
    {
        TrySelectInventorySlot(index);
    }

    private void OnSelectInventoryPerformed(InputAction.CallbackContext context)
    {
        int direction = (int)context.ReadValue<float>();
        TrySelectInventorySlot(direction + selectedInventoryIndex);
    }

    private bool TrySelectInventorySlot(int newIndex)
    {
        if (newIndex < inventorySpace && newIndex >= 0)
        {
            selectedInventoryIndex = newIndex;
            OnChangeIndex();
            managerRefs.GameEventsManager.playerEvents.SelectedInventoryIndexChange(selectedInventoryIndex);
            return true;
        }

        return false;
    }

    private void OnChangeIndex()
    {
        if (HeldObject != null)
        {
            Destroy(HeldObject.gameObject);
            HeldObject = null;
        }

        if (craftedInventory[selectedInventoryIndex] != null)
        {
            GameObject newItem = Instantiate(itemPrefab, objectHoldAnchor.position, Quaternion.identity, objectHoldAnchor);
            HeldObject = newItem.GetComponent<CraftedObject>(); 
            HeldObject.Init(craftedInventory[selectedInventoryIndex]);
        }
    }

    public bool HasItemInSelectedSlot(CraftedObjectRecipe recipe)
    {
        return craftedInventory[selectedInventoryIndex] != null && craftedInventory[selectedInventoryIndex].CraftedObjectRecipe == recipe;
    }

    public void ConsumeHeldItem()
    {
        if (HeldObject != null)
        {
            RemoveItemData(HeldObject.CraftedData);
        }

        Destroy(HeldObject.gameObject);
        managerRefs.GameEventsManager.playerEvents.UpdateInventory(craftedInventory);
    }

    public void DropItem()
    {
        if (HeldObject != null)
        {
            RemoveItemData(HeldObject.CraftedData);
        }
        HeldObject = null;
        managerRefs.GameEventsManager.playerEvents.UpdateInventory(craftedInventory);
    }

    public bool TryTakeItem(CraftedObject craftedObject)
    {
        int index = selectedInventoryIndex;
        if (craftedInventory[selectedInventoryIndex] == null || HasEmptySpace(out index))
        {
            craftedInventory[index] = craftedObject.CraftedData;

            if (selectedInventoryIndex == index)
            {
                HeldObject = craftedObject;
            }

            managerRefs.GameEventsManager.playerEvents.UpdateInventory(craftedInventory);
            return true;
        }

        return false;
    }

    public bool HasEmptySpace(out int index)
    {
        for (int i = 0; i < inventorySpace; i++)
        {
            if (craftedInventory[i] == null)
            {
                index = i;
                return true;
            }
        }

        index = 0;
        return false;
    }

    public bool HasEmptySpace()
    {
        for (int i = 0; i < inventorySpace; i++)
        {
            if (craftedInventory[i] == null)
            {
                return true;
            }
        }

        return false;
    }

    private void RemoveItemData (CraftedObjectData craftedObjectData)
    {
        foreach (KeyValuePair<int, CraftedObjectData> craftedIndexObject in craftedInventory)
        {
            if (craftedIndexObject.Value == craftedObjectData)
            {
                craftedInventory[craftedIndexObject.Key] = null; 
                return;
            }
        }
    }
}
