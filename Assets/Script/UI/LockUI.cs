using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LockUI : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI lockNameText;

    [SerializeField]
    private TextMeshProUGUI lockAmountText;

    [SerializeField]
    private Image lockImage;

    [SerializeField]
    private Sprite lockSprite;

    [SerializeField]
    private Sprite unlockSprite;

    [SerializeField]
    private Image lockIcon;

    public void Setup(ICost cost)
    {
        ICost.UIDisplayData displayData = cost.GetCostDisplayData();

        if (lockNameText != null)
            lockNameText.text = displayData.DisplayName;

        if (lockAmountText != null)
            lockAmountText.text = displayData.Amount.ToString();

        if (lockImage != null)
            lockImage.sprite = displayData.Icon;
    }

    public void UpdateLockState(bool isUnlockable)
    {
        if (lockIcon != null)
        {
            lockIcon.sprite = isUnlockable ? unlockSprite : lockSprite;
        }
    }
}
