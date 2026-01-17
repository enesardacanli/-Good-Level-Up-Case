using UnityEngine;
using DG.Tweening;

public enum PieceType
{
    Normal,
    Rocket,
    Bomb,
    ColorBomb
}

public class Piece : MonoBehaviour
{
    public int x;
    public int y;
    public int colorIndex;
    public PieceType type;

    [Header("Görsel Ayarlar")]
    public GameObject hintIconObj;
    public SpriteRenderer hintRenderer;
    public GameObject defaultIconObj;

    private Board board;

    private int lastX = -999;
    private int lastY = -999;

    private Vector3 originalScale;

    private void Awake()
    {
        originalScale = transform.localScale;
    }

    public void Init(Board _board, int _x, int _y, int _colorIndex, PieceType _type)
    {
        board = _board;
        x = _x;
        y = _y;
        colorIndex = _colorIndex;
        type = _type;

        lastX = x;
        lastY = y;

        transform.DOKill();

        
        transform.localScale = originalScale;

        
        if (defaultIconObj != null) defaultIconObj.SetActive(true);
        if (hintIconObj != null) hintIconObj.SetActive(false);

        
        Vector3 targetPos = new Vector3(x, y, 0);

       
        transform.DOMove(targetPos, 0.7f).SetEase(Ease.OutQuad);
    }

    private void Update()
    {
        if (x != lastX || y != lastY)
        {
            lastX = x;
            lastY = y;

            
            transform.DOKill();
            transform.DOMove(new Vector3(x, y, 0), 0.5f).SetEase(Ease.OutQuad);
        }
    }

    public void SetHint(bool isPowerUp, Sprite powerUpSprite = null)
    {
        if (isPowerUp && powerUpSprite != null)
        {
            if (defaultIconObj != null) defaultIconObj.SetActive(false);

            if (hintIconObj != null)
            {
                hintIconObj.SetActive(true);
                if (hintRenderer != null)
                {
                    hintRenderer.sprite = powerUpSprite;
                }
            }
        }
        else
        {
            if (hintIconObj != null) hintIconObj.SetActive(false);
            if (defaultIconObj != null) defaultIconObj.SetActive(true);
        }
    }

    private void OnMouseDown()
    {
        if (board != null) board.ClickPiece(this);
    }
}