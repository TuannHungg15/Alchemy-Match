using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public GridManager grid;

    [Header("Game Rules")]
    public int moves = 30;
    public int score = 0;
    public int targetScore = 100;
    public int baseScorePerGem = 5;
    public int bonusScoreCombo = 10;

    [Header("Swipe Settings")]
    public float swipeThreshold = 0.4f;

    private Gem firstGem, secondGem;
    private bool isProcessing = false;
    private bool isGameOver = false;
    private bool isPaused = false;
    private Vector2 touchStartPos, touchEndPos;
    private bool isDragging = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    void Start()
    {
        UIManager.Instance.UpdateUI(moves, score);
    }

    void Update()
    {
        if (isProcessing || isGameOver || isPaused) return;

        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Collider2D hit = Physics2D.OverlapPoint(mousePos);
            if (hit != null && hit.GetComponent<Gem>())
            {
                firstGem = hit.GetComponent<Gem>();
                firstGem.SetSelected(true);
                touchStartPos = mousePos;
                isDragging = true;
            }
        }

        if (Input.GetMouseButton(0) && isDragging && firstGem != null)
        {
            Vector2 currentMousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            if (Vector2.Distance(touchStartPos, currentMousePos) > swipeThreshold)
            {
                touchEndPos = currentMousePos;
                isDragging = false;
                CalculateSwipe();
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            if (isDragging && firstGem != null)
            {
                firstGem.SetSelected(false);
                firstGem = null;
            }
            isDragging = false;
        }
    }

    void CalculateSwipe()
    {
        Vector2 direction = touchEndPos - touchStartPos;
        int targetX = firstGem.xIndex;
        int targetY = firstGem.yIndex;

        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y)) targetX += (direction.x > 0) ? 1 : -1;
        else targetY += (direction.y > 0) ? 1 : -1;

        if (targetX >= 0 && targetX < grid.width && targetY >= 0 && targetY < grid.height)
        {
            secondGem = grid.allGems[targetX, targetY];
            if (secondGem != null)
            {
                firstGem.SetSelected(false);
                StartCoroutine(SwapAndCheck());
                return;
            }
        }
        firstGem.SetSelected(false);
        firstGem = null;
    }

    IEnumerator SwapAndCheck()
    {
        isProcessing = true;

        grid.allGems[firstGem.xIndex, firstGem.yIndex] = secondGem;
        grid.allGems[secondGem.xIndex, secondGem.yIndex] = firstGem;
        int tempX = firstGem.xIndex; int tempY = firstGem.yIndex;
        firstGem.xIndex = secondGem.xIndex; firstGem.yIndex = secondGem.yIndex;
        secondGem.xIndex = tempX; secondGem.yIndex = tempY;

        Vector2 pos1 = grid.allGems[secondGem.xIndex, secondGem.yIndex].transform.position; 
        Vector2 pos2 = grid.allGems[firstGem.xIndex, firstGem.yIndex].transform.position;
        StartCoroutine(firstGem.MoveToPosition(pos1, 0.2f));
        yield return StartCoroutine(secondGem.MoveToPosition(pos2, 0.2f));
        yield return new WaitForSeconds(0.1f);

        if (grid.CheckMatches())
        {
            moves--;
            UIManager.Instance.UpdateUI(moves, score);

            while (grid.CheckMatches())
            {
                yield return StartCoroutine(grid.DestroyMatches());
                yield return StartCoroutine(grid.DropGems());
                yield return StartCoroutine(grid.RefillBoard());
            }

            CheckWinLoseCondition();
        }
        else 
        {
            grid.allGems[firstGem.xIndex, firstGem.yIndex] = secondGem;
            grid.allGems[secondGem.xIndex, secondGem.yIndex] = firstGem;
            tempX = firstGem.xIndex; tempY = firstGem.yIndex;
            firstGem.xIndex = secondGem.xIndex; firstGem.yIndex = secondGem.yIndex;
            secondGem.xIndex = tempX; secondGem.yIndex = tempY;

            StartCoroutine(firstGem.MoveToPosition(pos2, 0.2f));
            yield return StartCoroutine(secondGem.MoveToPosition(pos1, 0.2f));
        }

        firstGem = null;
        secondGem = null;
        isProcessing = false;
    }

    public void AddScore(int matchedCount)
    {
        int calculatedScore = (matchedCount * baseScorePerGem);
        if (matchedCount > 3) 
        {
            calculatedScore += (matchedCount - 3) * bonusScoreCombo;
        }

        score += calculatedScore;
        UIManager.Instance.UpdateUI(moves, score);
    }

    private void CheckWinLoseCondition()
{
    if (score >= targetScore && !isGameOver)
    {
        isGameOver = true;
        AudioManager.Instance.PlayWin();
        UIManager.Instance.ShowWin();
    }
    else if (moves <= 0 && !isGameOver)
    {
        isGameOver = true;
        AudioManager.Instance.PlayLose();
        UIManager.Instance.ShowLose();
    }
}

    public void TogglePause(bool pauseState)
    {
        isPaused = pauseState;
        Time.timeScale = pauseState ? 0f : 1f;
    }
}
