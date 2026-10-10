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
    public int baseScorePerGem = 5;  // 1 viên = 5 điểm
    public int bonusScoreCombo = 10; // Cứ dư ra 1 viên trên 3 viên thì + 10 điểm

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
        // Cập nhật giao diện lúc mới vào game
        UIManager.Instance.UpdateUI(moves, score);
    }

    void Update()
    {
        if (isProcessing || isGameOver || isPaused) return;

        // Logic Kéo / Vuốt (giữ nguyên từ bản trước)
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

    // Các hàm tính toán hướng vuốt (giữ nguyên)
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

        // Hoán đổi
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

        // KIỂM TRA ĐIỀU KIỆN
        if (grid.CheckMatches())
        {
            moves--; // Chỉ trừ lượt khi swap thành công (có ăn điểm)
            UIManager.Instance.UpdateUI(moves, score);

            while (grid.CheckMatches())
            {
                yield return StartCoroutine(grid.DestroyMatches());
                yield return StartCoroutine(grid.DropGems());
                yield return StartCoroutine(grid.RefillBoard());
            }

            CheckWinLoseCondition(); // Kiểm tra kết quả sau khi combo kết thúc
        }
        else 
        {
            // Nếu không match, trả lại vị trí (Undo) và KHÔNG TRỪ LƯỢT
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

    // Tính và cộng điểm
    public void AddScore(int matchedCount)
    {
        // Điểm cơ bản + Điểm thưởng nếu ăn được > 3 viên
        int calculatedScore = (matchedCount * baseScorePerGem);
        if (matchedCount > 3) 
        {
            calculatedScore += (matchedCount - 3) * bonusScoreCombo;
        }

        score += calculatedScore;
        UIManager.Instance.UpdateUI(moves, score);
    }

    // Kiểm tra Thắng / Thua
    private void CheckWinLoseCondition()
{
    if (score >= targetScore && !isGameOver)
    {
        isGameOver = true;
        AudioManager.Instance.PlayWin(); // Tiếng Win
        UIManager.Instance.ShowWin();
    }
    else if (moves <= 0 && !isGameOver)
    {
        isGameOver = true;
        AudioManager.Instance.PlayLose(); // Tiếng Lose
        UIManager.Instance.ShowLose();
    }
}

    // Lệnh tạm dừng game (Đóng băng thời gian)
    public void TogglePause(bool pauseState)
    {
        isPaused = pauseState;
        Time.timeScale = pauseState ? 0f : 1f;
    }
}