using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Board : MonoBehaviour
{
    public int width;
    public int height;
    public float cameraOffset = 1.0f;

    [Header("Game Rules")]
    public int conditionA = 5;
    public int conditionB = 7;
    public int conditionC = 9;

    [Header("Prefabs")]
    public GameObject[] piecePrefabs;
    public GameObject explosionPrefab;
    public GameObject rocketPrefab;
    public GameObject bombPrefab;
    public GameObject colorBombPrefab;

    [Header("Hint Sprites")]
    public Sprite[] rocketSprites;
    public Sprite[] bombSprites;
    public Sprite[] colorBombSprites;

    private Piece[,] allPieces;
    private bool isProcessing = false;

    private void Start()
    {
        allPieces = new Piece[width, height];
        GenerateBoard();
    }

    private void GenerateBoard()
    {
        for (int i = 0; i < width; i++)
        {
            for (int j = 0; j < height; j++)
            {
                CreatePiece(i, j);
            }
        }
        SetupCamera();
        UpdateHints();
    }

    private void SetupCamera()
    {
        Camera.main.transform.position = new Vector3((float)width / 2 - 0.5f, (float)height / 2 - 0.5f, -10f);
        float screenRatio = (float)Screen.width / (float)Screen.height;
        float targetRatio = (float)width / (float)height;
        if (screenRatio >= targetRatio)
            Camera.main.orthographicSize = height / 2f + cameraOffset;
        else
        {
            float diff = targetRatio / screenRatio;
            Camera.main.orthographicSize = (height / 2f + cameraOffset) * diff;
        }
    }

    private void CreatePiece(int x, int y)
    {
        int randomIndex = Random.Range(0, piecePrefabs.Length);
        SpawnPieceAt(x, y, randomIndex, height, PieceType.Normal);
    }

    private void SpawnPieceAt(int x, int y, int colorIndex, int yOffset, PieceType type)
    {
        GameObject prefabToUse = piecePrefabs[colorIndex];
        if (type == PieceType.Rocket) prefabToUse = rocketPrefab;
        else if (type == PieceType.Bomb) prefabToUse = bombPrefab;
        else if (type == PieceType.ColorBomb) prefabToUse = colorBombPrefab;

        Vector3 spawnPos = new Vector3(x, y + yOffset, 0);
        GameObject newObj = PoolManager.Instance.Spawn(prefabToUse, spawnPos, Quaternion.identity);

        newObj.transform.SetParent(transform);
        newObj.name = $"Piece {x},{y}";

        Piece piece = newObj.GetComponent<Piece>();
        if (piece == null) piece = newObj.AddComponent<Piece>();

        piece.Init(this, x, y, colorIndex, type);
        allPieces[x, y] = piece;
    }

    public void ClickPiece(Piece clickedPiece)
    {
        if (isProcessing) return;

        if (clickedPiece.type != PieceType.Normal)
        {
            Piece partner = GetPowerUpNeighbor(clickedPiece);
            if (partner != null && partner.type != PieceType.Normal)
            {
                StartCoroutine(ProcessCombo(clickedPiece, partner));
            }
            else
            {
                ActivatePowerUp(clickedPiece);
            }
            return;
        }

        List<Piece> matches = FindMatches(clickedPiece);

        if (matches.Count >= 2)
        {
            int scoreToAdd = matches.Count * 10;
            if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(scoreToAdd);

            PieceType typeToCreate = PieceType.Normal;

            if (matches.Count >= conditionA && matches.Count < conditionB) typeToCreate = PieceType.Rocket;
            else if (matches.Count >= conditionB && matches.Count < conditionC) typeToCreate = PieceType.Bomb;
            else if (matches.Count >= conditionC) typeToCreate = PieceType.ColorBomb;

            int createX = clickedPiece.x;
            int createY = clickedPiece.y;
            int createColor = clickedPiece.colorIndex;

            foreach (Piece p in matches)
            {
                DestroyPiece(p);
            }

            if (typeToCreate != PieceType.Normal)
            {
                SpawnPieceAt(createX, createY, createColor, 0, typeToCreate);
            }

            StartCoroutine(ApplyGravity());
        }
    }

    private Piece GetPowerUpNeighbor(Piece p)
    {
        List<Piece> neighbors = GetNeighbors(p);
        foreach (Piece n in neighbors)
        {
            if (n.type != PieceType.Normal) return n;
        }
        return null;
    }

    private IEnumerator ProcessCombo(Piece p1, Piece p2)
    {
        isProcessing = true;

        PieceType t1 = p1.type;
        PieceType t2 = p2.type;

        allPieces[p1.x, p1.y] = null;
        allPieces[p2.x, p2.y] = null;

        if (t1 == PieceType.ColorBomb && t2 == PieceType.ColorBomb)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (allPieces[x, y] != null) DamagePiece(allPieces[x, y]);
                }
            }
        }
        else if (t1 == PieceType.Rocket && t2 == PieceType.Rocket)
        {
            ExplodeCross(p1.x, p1.y);
        }
        else if (t1 == PieceType.Bomb && t2 == PieceType.Bomb)
        {
            ExplodeMegaArea(p1.x, p1.y);
        }
        else if ((t1 == PieceType.Rocket && t2 == PieceType.Bomb) || (t1 == PieceType.Bomb && t2 == PieceType.Rocket))
        {
            ExplodeTripleCross(p1.x, p1.y);
        }
        else if (t1 == PieceType.ColorBomb || t2 == PieceType.ColorBomb)
        {
            Piece colorBomb = (t1 == PieceType.ColorBomb) ? p1 : p2;
            Piece other = (t1 == PieceType.ColorBomb) ? p2 : p1;

            PieceType targetType = other.type;
            if (targetType == PieceType.Normal) targetType = PieceType.Rocket;

            int targetColor = (colorBomb.colorIndex >= 0 && colorBomb.colorIndex < piecePrefabs.Length)
                                ? colorBomb.colorIndex
                                : other.colorIndex;

            DespawnPieceVisual(p1);
            DespawnPieceVisual(p2);

            yield return StartCoroutine(TransformAndExplode(targetColor, targetType));
            isProcessing = false;
            yield break;
        }

        DespawnPieceVisual(p1);
        DespawnPieceVisual(p2);

        yield return new WaitForSeconds(0.2f);
        isProcessing = false;
        StartCoroutine(ApplyGravity());
    }

    
    private void ActivatePowerUp(Piece p)
    {
        if (p == null) return;

        
        if (allPieces[p.x, p.y] == p)
        {
            allPieces[p.x, p.y] = null;
        }

        if (p.type == PieceType.Rocket) ExplodeRowColumn(p.x, p.y);
        else if (p.type == PieceType.Bomb) ExplodeArea(p.x, p.y);
        else if (p.type == PieceType.ColorBomb)
        {
            
            int randomColor = Random.Range(0, piecePrefabs.Length);
            ExplodeColor(p.colorIndex != -1 ? p.colorIndex : randomColor); 
        }

        DespawnPieceVisual(p);
        StartCoroutine(ApplyGravity());
    }

   
    private void DamagePiece(Piece p)
    {
        if (p == null) return;

        if (p.type == PieceType.Normal)
        {
            DestroyPiece(p);
        }
        else
        {
            
            ActivatePowerUp(p);
        }
    }

    
    

    private void ExplodeRowColumn(int row, int col)
    {
        int direction = Random.Range(0, 2);
        if (direction == 0)
        {
            for (int x = 0; x < width; x++)
                if (allPieces[x, col] != null) DamagePiece(allPieces[x, col]);
        }
        else
        {
            for (int y = 0; y < height; y++)
                if (allPieces[row, y] != null) DamagePiece(allPieces[row, y]);
        }
    }

    private void ExplodeCross(int row, int col)
    {
        for (int x = 0; x < width; x++)
            if (allPieces[x, col] != null) DamagePiece(allPieces[x, col]);

        for (int y = 0; y < height; y++)
            if (allPieces[row, y] != null) DamagePiece(allPieces[row, y]);
    }

    private void ExplodeTripleCross(int row, int col)
    {
        for (int x = row - 1; x <= row + 1; x++)
        {
            if (x >= 0 && x < width)
            {
                for (int y = 0; y < height; y++)
                    if (allPieces[x, y] != null) DamagePiece(allPieces[x, y]);
            }
        }

        for (int y = col - 1; y <= col + 1; y++)
        {
            if (y >= 0 && y < height)
            {
                for (int x = 0; x < width; x++)
                    if (allPieces[x, y] != null) DamagePiece(allPieces[x, y]);
            }
        }
    }

    private void ExplodeArea(int centerX, int centerY)
    {
        for (int x = centerX - 1; x <= centerX + 1; x++)
        {
            for (int y = centerY - 1; y <= centerY + 1; y++)
            {
                if (x >= 0 && x < width && y >= 0 && y < height && allPieces[x, y] != null)
                    DamagePiece(allPieces[x, y]);
            }
        }
    }

    private void ExplodeMegaArea(int centerX, int centerY)
    {
        for (int x = centerX - 2; x <= centerX + 2; x++)
        {
            for (int y = centerY - 2; y <= centerY + 2; y++)
            {
                if (x >= 0 && x < width && y >= 0 && y < height && allPieces[x, y] != null)
                    DamagePiece(allPieces[x, y]);
            }
        }
    }

    private void ExplodeColor(int targetColorIndex)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allPieces[x, y] != null && allPieces[x, y].colorIndex == targetColorIndex)
                    DamagePiece(allPieces[x, y]);
            }
        }
    }

    private IEnumerator TransformAndExplode(int colorIndex, PieceType targetType)
    {
        List<Piece> targets = new List<Piece>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allPieces[x, y] != null && allPieces[x, y].colorIndex == colorIndex && allPieces[x, y].type == PieceType.Normal)
                {
                    targets.Add(allPieces[x, y]);
                }
            }
        }

        foreach (Piece p in targets)
        {
            if (p != null)
            {
                p.type = targetType;
                Sprite[] targetSprites = (targetType == PieceType.Rocket) ? rocketSprites : bombSprites;
                if (targetSprites != null && colorIndex < targetSprites.Length)
                {
                    p.SetHint(true, targetSprites[colorIndex]);
                }
            }
        }

        yield return new WaitForSeconds(0.5f);

        foreach (Piece p in targets)
        {
            if (p != null)
            {
                ActivatePowerUp(p);
                yield return new WaitForSeconds(0.1f);
            }
        }
    }

    private void DestroyPiece(Piece p)
    {
        if (p != null)
        {
            
            if (allPieces[p.x, p.y] == p) allPieces[p.x, p.y] = null;

            
            DespawnPieceVisual(p);
        }
    }

   
    private void DespawnPieceVisual(Piece p)
    {
        if (p != null)
        {
            if (explosionPrefab != null)
            {
                PoolManager.Instance.Spawn(explosionPrefab, p.transform.position, Quaternion.identity);
            }
            PoolManager.Instance.Despawn(p.gameObject);
        }
    }

    private List<Piece> FindMatches(Piece startPiece)
    {
        List<Piece> matches = new List<Piece>();
        if (startPiece == null) return matches;

        Queue<Piece> checkQueue = new Queue<Piece>();
        bool[,] visited = new bool[width, height];

        checkQueue.Enqueue(startPiece);
        visited[startPiece.x, startPiece.y] = true;
        matches.Add(startPiece);
        int targetColor = startPiece.colorIndex;

        while (checkQueue.Count > 0)
        {
            Piece current = checkQueue.Dequeue();
            List<Piece> neighbors = GetNeighbors(current);
            foreach (Piece neighbor in neighbors)
            {
                if (!visited[neighbor.x, neighbor.y] && neighbor.colorIndex == targetColor && neighbor.type == PieceType.Normal)
                {
                    visited[neighbor.x, neighbor.y] = true;
                    matches.Add(neighbor);
                    checkQueue.Enqueue(neighbor);
                }
            }
        }
        return matches;
    }

    private IEnumerator ApplyGravity()
    {
        yield return new WaitForSeconds(0.05f);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allPieces[x, y] == null)
                {
                    for (int k = y + 1; k < height; k++)
                    {
                        if (allPieces[x, k] != null)
                        {
                            allPieces[x, k].x = x;
                            allPieces[x, k].y = y;
                            allPieces[x, y] = allPieces[x, k];
                            allPieces[x, k] = null;
                            break;
                        }
                    }
                }
            }
        }

        yield return new WaitForSeconds(0.1f);
        RefillBoard();
    }

    private void RefillBoard()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allPieces[x, y] == null)
                {
                    CreatePieceAtTop(x, y);
                }
            }
        }
        StartCoroutine(WaitForSettleAndCheckDeadlock());
    }

    private void CreatePieceAtTop(int x, int y)
    {
        int randomIndex = Random.Range(0, piecePrefabs.Length);
        SpawnPieceAt(x, y, randomIndex, height, PieceType.Normal);
    }

    private IEnumerator WaitForSettleAndCheckDeadlock()
    {
        yield return new WaitForSeconds(0.3f);
        UpdateHints();

        bool isMoving = true;
        while (isMoving)
        {
            isMoving = false;
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (allPieces[x, y] != null && Vector3.Distance(allPieces[x, y].transform.position, new Vector3(x, y, 0)) > 0.1f)
                    {
                        isMoving = true;
                        break;
                    }
                }
                if (isMoving) break;
            }
            yield return null;
        }

        if (IsDeadlocked())
        {
            Debug.Log("Deadlock! Smart shuffling...");
            yield return new WaitForSeconds(0.5f);
            SmartShuffleBoard();
        }
    }

    private bool IsDeadlocked()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (allPieces[x, y] != null && allPieces[x, y].type != PieceType.Normal) return false;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allPieces[x, y] != null)
                {
                    if (x < width - 1 && allPieces[x + 1, y] != null && allPieces[x, y].colorIndex == allPieces[x + 1, y].colorIndex) return false;
                    if (y < height - 1 && allPieces[x, y + 1] != null && allPieces[x, y].colorIndex == allPieces[x, y + 1].colorIndex) return false;
                }
            }
        }
        return true;
    }

    private void SmartShuffleBoard()
    {
        List<int> colors = new List<int>();
        List<GameObject> objsToDespawn = new List<GameObject>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allPieces[x, y] != null)
                {
                    colors.Add(allPieces[x, y].colorIndex);
                    objsToDespawn.Add(allPieces[x, y].gameObject);
                    allPieces[x, y] = null;
                }
            }
        }

        foreach (var obj in objsToDespawn)
        {
            PoolManager.Instance.Despawn(obj);
        }

        if (colors.Count == 0) return;

        int guaranteedColor = colors[0];
        colors.RemoveAt(0);

        int rX = Random.Range(0, width - 1);
        int rY = Random.Range(0, height);

        SpawnPieceAt(rX, rY, guaranteedColor, 0, PieceType.Normal);
        SpawnPieceAt(rX + 1, rY, guaranteedColor, 0, PieceType.Normal);

        if (colors.Count > 0) colors.RemoveAt(0);

        for (int i = 0; i < colors.Count; i++)
        {
            int temp = colors[i];
            int rnd = Random.Range(i, colors.Count);
            colors[i] = colors[rnd];
            colors[rnd] = temp;
        }

        int idx = 0;
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allPieces[x, y] == null)
                {
                    if (idx < colors.Count)
                    {
                        SpawnPieceAt(x, y, colors[idx], 0, PieceType.Normal);
                        idx++;
                    }
                    else
                    {
                        CreatePieceAtTop(x, y);
                    }
                }
            }
        }
        StartCoroutine(WaitForSettleAndCheckDeadlock());
    }

    private void UpdateHints()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (allPieces[x, y] != null) allPieces[x, y].SetHint(false);

        bool[,] globalVisited = new bool[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allPieces[x, y] == null || allPieces[x, y].type != PieceType.Normal || globalVisited[x, y]) continue;
                List<Piece> group = FindMatches(allPieces[x, y]);
                foreach (Piece p in group) globalVisited[p.x, p.y] = true;

                int c = group[0].colorIndex;
                Sprite icon = null;
                if (group.Count >= conditionA && group.Count < conditionB) icon = (rocketSprites.Length > c) ? rocketSprites[c] : null;
                else if (group.Count >= conditionB && group.Count < conditionC) icon = (bombSprites.Length > c) ? bombSprites[c] : null;
                else if (group.Count >= conditionC) icon = (colorBombSprites.Length > c) ? colorBombSprites[c] : null;

                if (icon != null) foreach (Piece p in group) p.SetHint(true, icon);
            }
        }
    }

    private List<Piece> GetNeighbors(Piece p)
    {
        List<Piece> n = new List<Piece>();
        if (p.x > 0 && allPieces[p.x - 1, p.y] != null) n.Add(allPieces[p.x - 1, p.y]);
        if (p.x < width - 1 && allPieces[p.x + 1, p.y] != null) n.Add(allPieces[p.x + 1, p.y]);
        if (p.y > 0 && allPieces[p.x, p.y - 1] != null) n.Add(allPieces[p.x, p.y - 1]);
        if (p.y < height - 1 && allPieces[p.x, p.y + 1] != null) n.Add(allPieces[p.x, p.y + 1]);
        return n;
    }
}