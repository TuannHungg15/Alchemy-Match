using UnityEngine;
using System.Collections;

public class Gem : MonoBehaviour
{
    public int xIndex, yIndex, gemType;
    public bool isMatched = false;
    public Sprite[] gemSprites; 

    private SpriteRenderer spriteRenderer;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Setup(int x, int y, int type)
    {
        xIndex = x;
        yIndex = y;
        gemType = type;
        if (gemSprites != null && type < gemSprites.Length)
            spriteRenderer.sprite = gemSprites[type];
    }

    public void SetSelected(bool isSelected)
    {
        if (isSelected) {
            transform.localScale = Vector3.one * 0.8f;
            spriteRenderer.color = new Color(0.8f, 0.8f, 0.8f);
        } else {
            transform.localScale = Vector3.one;
            spriteRenderer.color = Color.white;
        }
    }

    public IEnumerator MoveToPosition(Vector2 targetPos, float duration = 0.2f)
    {
        Vector2 startPos = transform.position;
        float elapsedTime = 0;
        while (elapsedTime < duration)
        {
            transform.position = Vector2.Lerp(startPos, targetPos, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        transform.position = targetPos;
    }
}
