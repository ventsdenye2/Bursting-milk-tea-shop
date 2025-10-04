using UnityEngine;
using UnityEngine.UI;

public class ShowButtonOnHover : MonoBehaviour
{
    public CanvasGroup buttonCanvasGroup;

    void OnMouseEnter()
    {
        buttonCanvasGroup.alpha = 1f;
        buttonCanvasGroup.interactable = true;
        buttonCanvasGroup.blocksRaycasts = true;
    }

    void OnMouseExit()
    {
        buttonCanvasGroup.alpha = 0f;
        buttonCanvasGroup.interactable = false;
        buttonCanvasGroup.blocksRaycasts = false;
    }
}
