using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AnswerUIButton : MonoBehaviour
{
    [SerializeField] private RectTransform background;
    [SerializeField] private AdvancedButton button;
    [SerializeField] private TextMeshProUGUI textUI;
    [SerializeField] private RewardElementUI rewardUI;
    [SerializeField] private GameObject costUI;
    [SerializeField] private TextMeshProUGUI costAmountText;
    [SerializeField] private Image costSpriteImage;
    [SerializeField] private GameObject validateArrow;
    [SerializeField] private Transform outShortcutButton;
    [SerializeField] private ManagerRefs managerRefs;

    [SerializeField] private GameObject arrowIcon;
    [SerializeField] private GameObject lockIcon;

    [SerializeField] private Sequencer.Sequencer normalSequence;
    [SerializeField] private Sequencer.Sequencer highlightSequence;
    [SerializeField] private Sequencer.Sequencer notClickableNormal;
    [SerializeField] private Sequencer.Sequencer notClickableHighlighted;

    private Answer currentAnswer;
    private Sequencer.Sequencer activeSequence;
    private bool clickable;
    private bool hasCost;
    private bool isOutAnswer;
    private bool isFocused;

    public Action<Answer> OnAnswerClicked;
    public Selectable Selectable => button;
    public bool IsOutAnswer => isOutAnswer;

    private void Awake()
    {
        if (managerRefs.GameEventsManager != null)
        {
            managerRefs.GameEventsManager.OnMoneyUpdated += OnMoneyUpdated;
        }
    }

    private void OnEnable()
    {
        if (currentAnswer != null)
        {
            UpdateAnswerState(true);
        }
    }

    public void Click()
    {
        button.Click(UnityEngine.EventSystems.PointerEventData.InputButton.Left);
    }

    public void Setup(Answer answer, bool isOutAnswer)
    {
        textUI.text = answer.Line;
        currentAnswer = answer;
        clickable = true;
        isFocused = false;
        activeSequence = null;

        button.OnLeftClick.RemoveListener(OnClick);
        button.OnLeftClick.AddListener(OnClick);

        button.OnSelected -= OnSelected;
        button.OnSelected += OnSelected;
        button.OnDeselected -= OnDeselected;
        button.OnDeselected += OnDeselected;

        UpdateAnswerState(true);

        costUI.SetActive(hasCost);
        if (hasCost)
        {
            ICost.UIDisplayData data = answer.Cost.Value.GetCostDisplayData();
            costAmountText.text = "-" + data.Amount.ToString();
            costSpriteImage.sprite = data.Icon;
        }

        if (answer.Reward != null && answer.Reward.Value != null)
        {
            rewardUI.gameObject.SetActive(true);
            rewardUI.Setup(answer.Reward.Value);
        }

        if ((answer.Reward == null || answer.Reward.Value == null) && (answer.Cost != null || answer.Cost.Value != null))
        {
            Vector2 size = background.sizeDelta;
            size.x = 500f;
            background.sizeDelta = size;
        }

        this.isOutAnswer = isOutAnswer;

        if (isOutAnswer)
        {
            outShortcutButton.gameObject.SetActive(true);
        }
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

    private void OnMoneyUpdated(int newAmount)
    {
        UpdateAnswerState();
    }

    private void UpdateAnswerState(bool force = false)
    {
        if (currentAnswer == null)
            return;

        hasCost = currentAnswer.Cost != null && currentAnswer.Cost.Value != null;
        if (hasCost)
        {
            clickable = currentAnswer.Cost.Value.CanPay(managerRefs);
        }
        else
        {
            clickable = true;
        }

        if (clickable)
        {
            arrowIcon.SetActive(true);
            lockIcon.SetActive(false);
        }
        else
        {
            lockIcon.SetActive(true);
            arrowIcon.SetActive(false);
        }

        RefreshSequence(force);
    }

    private void RefreshSequence(bool force = false)
    {
        Sequencer.Sequencer targetSequence = clickable
            ? (isFocused ? highlightSequence : normalSequence)
            : (isFocused ? notClickableHighlighted : notClickableNormal);

        if (!force && targetSequence == activeSequence)
            return;

        if (activeSequence != null)
            activeSequence.StopSequence();

        activeSequence = targetSequence;

        if (activeSequence != null)
            activeSequence.StartSequence();
    }

    private void OnClick(AdvancedButton button)
    {
        if (clickable)
        {
            if (hasCost)
            {
                currentAnswer.Cost.Value.ResolveCost(managerRefs);
            }

            OnAnswerClicked?.Invoke(currentAnswer);
        }
    }

    private void OnDestroy()
    {
        button.OnLeftClick.RemoveAllListeners();
        button.OnSelected -= OnSelected;
        button.OnDeselected -= OnDeselected;

        if (managerRefs.GameEventsManager != null)
            managerRefs.GameEventsManager.OnMoneyUpdated -= OnMoneyUpdated;
    }
}