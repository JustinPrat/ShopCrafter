using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemShopUI : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI itemName;

    [SerializeField]
    private Image itemImage;

    [SerializeField]
    private TextMeshProUGUI itemNumber;

    [SerializeField]
    private TextMeshProUGUI itemPrice;

    [SerializeField]
    private AdvancedButton buttonBuy;

    [SerializeField]
    private ManagerRefs managerRefs;

    [SerializeField] 
    private GameObject validateArrow;

    [SerializeField]
    private GameObject arrowIcon;

    [SerializeField]
    private GameObject lockIcon;

    [SerializeField]
    private Sequencer.Sequencer normalSequence;

    [SerializeField]
    private Sequencer.Sequencer highlightSequence;

    [SerializeField]
    private Sequencer.Sequencer notClickableNormal;

    [SerializeField]
    private Sequencer.Sequencer notClickableHighlighted;

    public Action<SellingItem, ItemShopUI> OnItemBuy;
    public AdvancedButton BuyButton => buttonBuy;

    private SellingItem currentSellingItem;
    private Sequencer.Sequencer activeSequence;
    private bool clickable;
    private bool isFocused;

    private void Awake()
    {
        if (managerRefs.GameEventsManager != null)
        {
            managerRefs.GameEventsManager.OnMoneyUpdated += OnMoneyUpdated;
        }
    }

    private void OnEnable()
    {
        if (currentSellingItem.item != null)
        {
            UpdateItemState(true);
        }
    }

    public void Setup(SellingItem sellingItem)
    {
        currentSellingItem = sellingItem;
        isFocused = false;
        activeSequence = null;

        itemName.text = currentSellingItem.item.name;
        itemImage.sprite = currentSellingItem.item.ItemSprite;
        itemPrice.text = currentSellingItem.priceEach.ToString();
        itemNumber.text = "X" + currentSellingItem.amount.ToString();

        buttonBuy.OnLeftClick.RemoveListener(OnItemClick);
        buttonBuy.OnLeftClick.AddListener(OnItemClick);

        buttonBuy.OnSelected -= OnSelected;
        buttonBuy.OnSelected += OnSelected;
        buttonBuy.OnDeselected -= OnDeselected;
        buttonBuy.OnDeselected += OnDeselected;

        UpdateItemState(true);
    }

    public void OnTransitionNormal()
    {
        isFocused = false;
        RefreshSequence();
    }

    public void OnTransitionHighlighted()
    {
        isFocused = true;
        RefreshSequence();
    }

    private void OnSelected(AdvancedButton button)
    {
        validateArrow.gameObject.SetActive(true);
        isFocused = true;
        RefreshSequence();
    }

    private void OnDeselected(AdvancedButton button)
    {
        validateArrow.gameObject.SetActive(false);
        isFocused = false;
        RefreshSequence();
    }

    private void OnItemClick(AdvancedButton button)
    {
        if (clickable)
        {
            OnItemBuy?.Invoke(currentSellingItem, this);
        }
    }

    public void RemoveItemBought()
    {
        currentSellingItem.amount -= 1;
        itemNumber.text = "X" + currentSellingItem.amount.ToString();
        UpdateItemState();
    }

    public void UpdateCoinAmount()
    {
        UpdateItemState();
    }

    private void OnMoneyUpdated(int newAmount)
    {
        UpdateItemState();
    }

    private void UpdateItemState(bool force = false)
    {
        if (currentSellingItem.item == null)
        {
            return;
        }

        clickable = managerRefs.SellManager.CoinAmount >= currentSellingItem.priceEach && currentSellingItem.amount > 0;

        if (arrowIcon != null)
        {
            arrowIcon.SetActive(clickable);
        }

        if (lockIcon != null)
        {
            lockIcon.SetActive(!clickable);
        }

        RefreshSequence(force);
    }

    private void RefreshSequence(bool force = false)
    {
        Sequencer.Sequencer targetSequence = clickable
            ? (isFocused ? highlightSequence : normalSequence)
            : (isFocused ? notClickableHighlighted : notClickableNormal);

        if (!force && targetSequence == activeSequence)
        {
            return;
        }

        if (activeSequence != null)
        {
            activeSequence.StopSequence();
        }

        activeSequence = targetSequence;

        if (activeSequence != null)
        {
            activeSequence.StartSequence();
        }
    }

    private void OnDestroy()
    {
        buttonBuy.OnLeftClick.RemoveAllListeners();
        if (managerRefs.GameEventsManager != null)
        {
            managerRefs.GameEventsManager.OnMoneyUpdated -= OnMoneyUpdated;
        }

        buttonBuy.OnSelected -= OnSelected;
        buttonBuy.OnDeselected -= OnDeselected;
    }
}