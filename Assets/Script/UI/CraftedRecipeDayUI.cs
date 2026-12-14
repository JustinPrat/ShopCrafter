using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftedRecipeDayUI : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI recipeName;

    [SerializeField]
    private TextMeshProUGUI recipeDescription;

    [SerializeField]
    private Image recipeImage;

    [SerializeField]
    private GameObject newIndicator;

    [SerializeField]
    private Transform recipeTagAnchor;

    [SerializeField]
    private TagIconUI recipeTagPrefab;

    public void Setup(CraftedObjectData craftedObjectData)
    {
        Setup(craftedObjectData.CraftedObjectRecipe, craftedObjectData.IsNew);
    }

    public void Setup(CraftedObjectRecipe craftedObjectRecipe, bool isNew)
    {
        recipeName.text = craftedObjectRecipe.CraftedName;
        recipeImage.sprite = craftedObjectRecipe.CraftedSprite;

        if (recipeDescription != null)
            recipeDescription.text = craftedObjectRecipe.CraftedDescription;

        if (isNew)
        {
            newIndicator.SetActive(true);
        }
        else
        {
            newIndicator.SetActive(false);
        }

        if (recipeTagAnchor != null && recipeTagPrefab != null)
        {
            foreach (Transform child in recipeTagAnchor)
            {
                Destroy(child.gameObject);
            }

            foreach (TagValue tagValue in craftedObjectRecipe.RequiredTags)
            {
                TagIconUI tagIconUI = Instantiate(recipeTagPrefab, recipeTagAnchor);
                tagIconUI.Setup(tagValue);
            }
        }
    }

    public void FadeItem()
    {
        recipeImage.color = Color.black;
    }

    public void ShowItem()
    {
        recipeImage.color = Color.white;
    }
}
