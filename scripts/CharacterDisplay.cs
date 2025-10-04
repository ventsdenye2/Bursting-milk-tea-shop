using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class CharacterDisplay : MonoBehaviour
{
    public Image image;
    public void Setup(Sprite sprite, Vector2 anchor, Vector2 scale)
    {
        image.sprite = sprite;
        RectTransform rt = (RectTransform)transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = Vector2.zero;
        rt.localScale = scale;
        gameObject.SetActive(true);
    }

    public void MoveTo(Vector2 targetAnchor, float duration)
    {
        StartCoroutine(MoveCoroutine(targetAnchor, duration));
    }

    private IEnumerator MoveCoroutine(Vector2 targetAnchor, float duration)
    {
        RectTransform rt = (RectTransform)transform;
        Vector2 startAnchor = rt.anchorMin;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rt.anchorMin = rt.anchorMax = Vector2.Lerp(startAnchor, targetAnchor, t);
            yield return null;
        }
    }

    
}
