using UnityEngine;
using System.Collections;

public class GridManager : MonoBehaviour
{
    public int width = 9;
    public int height = 9;
    public float spacing = 1.2f; 
    public GameObject gemPrefab;
    public Gem[,] allGems; 

    void Start()
    {
        allGems = new Gem[width, height];
        GenerateGrid();
    }

    void GenerateGrid()
    {
        // Tính toán độ lệch để căn giữa toàn bộ bảng ngọc vào chính giữa màn hình
        float offsetX = (width - 1) * spacing / 2f;
        float offsetY = (height - 1) * spacing / 2f;
        transform.position = new Vector3(-offsetX, -offsetY, 0);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector2 pos = new Vector2(x * spacing, y * spacing) + (Vector2)transform.position;
                GameObject tempGem = Instantiate(gemPrefab, pos, Quaternion.identity, this.transform);
                tempGem.name = $"Gem_{x}_{y}";
                Gem gemScript = tempGem.GetComponent<Gem>();
                
                int randomType = Random.Range(0, 5); // 5 màu cơ bản
                gemScript.Setup(x, y, randomType);
                allGems[x, y] = gemScript;
            }
        }
    }

    // --- LOGIC MATCH-3 CƠ BẢN ---
    public bool CheckMatches()
    {
        bool hasMatch = false;
        // Quét ngang
        for (int x = 0; x < width - 2; x++) {
            for (int y = 0; y < height; y++) {
                if (allGems[x,y] != null && allGems[x+1,y] != null && allGems[x+2,y] != null) {
                    if (allGems[x,y].gemType == allGems[x+1,y].gemType && allGems[x+1,y].gemType == allGems[x+2,y].gemType) {
                        allGems[x,y].isMatched = allGems[x+1,y].isMatched = allGems[x+2,y].isMatched = true;
                        hasMatch = true;
                    }
                }
            }
        }
        // Quét dọc
        for (int x = 0; x < width; x++) {
            for (int y = 0; y < height - 2; y++) {
                if (allGems[x,y] != null && allGems[x,y+1] != null && allGems[x,y+2] != null) {
                    if (allGems[x,y].gemType == allGems[x,y+1].gemType && allGems[x,y+1].gemType == allGems[x,y+2].gemType) {
                        allGems[x,y].isMatched = allGems[x,y+1].isMatched = allGems[x,y+2].isMatched = true;
                        hasMatch = true;
                    }
                }
            }
        }
        return hasMatch;
    }

    public IEnumerator DestroyMatches()
    {
        int matchedGemsCount = 0; // Đếm số ngọc bị phá

        for (int x = 0; x < width; x++) {
            for (int y = 0; y < height; y++) {
                if (allGems[x, y] != null && allGems[x, y].isMatched) {
                    Destroy(allGems[x, y].gameObject);
                    allGems[x, y] = null;
                    matchedGemsCount++;
                    if (matchedGemsCount > 0)
                        {
                            AudioManager.Instance.PlayMatch(); // Phát tiếng nổ ngọc
                            GameManager.Instance.AddScore(matchedGemsCount);
                        }
                }
            }
        }

        // Báo cho GameManager cộng điểm nếu có ngọc bị phá
        if (matchedGemsCount > 0)
        {
            GameManager.Instance.AddScore(matchedGemsCount);
        }

        yield return new WaitForSeconds(0.2f);
    }

    public IEnumerator DropGems()
    {
        int nullCount = 0;
        for (int x = 0; x < width; x++) {
            for (int y = 0; y < height; y++) {
                if (allGems[x, y] == null) nullCount++;
                else if (nullCount > 0) {
                    allGems[x, y].yIndex -= nullCount;
                    allGems[x, y - nullCount] = allGems[x, y];
                    allGems[x, y] = null;
                    Vector2 targetPos = new Vector2(x * spacing, (y - nullCount) * spacing) + (Vector2)transform.position;
                    StartCoroutine(allGems[x, y - nullCount].MoveToPosition(targetPos, 0.2f));
                }
            }
            nullCount = 0;
        }
        yield return new WaitForSeconds(0.3f);
    }

    public IEnumerator RefillBoard()
    {
        for (int x = 0; x < width; x++) {
            for (int y = 0; y < height; y++) {
                if (allGems[x, y] == null) {
                    Vector2 startPos = new Vector2(x * spacing, (height + 2) * spacing) + (Vector2)transform.position;
                    Vector2 targetPos = new Vector2(x * spacing, y * spacing) + (Vector2)transform.position;
                    GameObject tempGem = Instantiate(gemPrefab, startPos, Quaternion.identity, transform);
                    Gem gemScript = tempGem.GetComponent<Gem>();
                    gemScript.Setup(x, y, Random.Range(0, 5));
                    allGems[x, y] = gemScript;
                    StartCoroutine(gemScript.MoveToPosition(targetPos, 0.3f));
                }
            }
        }
        yield return new WaitForSeconds(0.4f);
    }
}