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

    // Hiệu ứng phản hồi khi chạm vào ngọc
    public void SetSelected(bool isSelected)
    {
        if (isSelected) {
            transform.localScale = Vector3.one * 0.8f; // Thu nhỏ lại
            spriteRenderer.color = new Color(0.8f, 0.8f, 0.8f); // Tối đi chút
        } else {
            transform.localScale = Vector3.one; // Bình thường
            spriteRenderer.color = Color.white;
        }
    }

    // Di chuyển mượt mà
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