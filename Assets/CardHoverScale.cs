using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class CardDragAndDrop : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{

    public int _cardID;
    [Header("Drop Target")]
    public Image dropTargetImage;

    [Header("Card Scale Settings")]
    public Vector3 normalScale = Vector3.one;
    public Vector3 hoverScale = new Vector3(1.15f, 1.15f, 1f);
    public Vector3 dragScale = new Vector3(1.08f, 1.08f, 1f);
    [Tooltip("Tamaño de la carta mientras está encima de dropTargetImage al arrastrar.")]
    public Vector3 overTargetCardScale = new Vector3(1.22f, 1.22f, 1f);
    public float scaleSpeed = 12f;

    private RectTransform _rectTransform;
    private Canvas _canvas;
    private Transform _originalParent;
    private int _originalSiblingIndex;
    private Vector2 _originalAnchoredPos;

    private bool _isHovered;
    private bool _isDragging;
    private bool _isOverDropTargetWhileDragging;
    private bool _droppedOnTarget;

    public FightMainController _scriptFight;
    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _canvas = GetComponentInParent<Canvas>();
        _rectTransform.localScale = normalScale;
    }

    private void Update()
    {
        bool highlightCard = _isDragging && !_droppedOnTarget && _isOverDropTargetWhileDragging;

        Vector3 targetScale = _droppedOnTarget
            ? normalScale
            : (highlightCard ? overTargetCardScale : (_isDragging ? dragScale : (_isHovered ? hoverScale : normalScale)));

        _rectTransform.localScale = Vector3.Lerp(
            _rectTransform.localScale,
            targetScale,
            scaleSpeed * Time.deltaTime
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_droppedOnTarget) return;
        _isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_droppedOnTarget) return;

        _isDragging = true;
        _isOverDropTargetWhileDragging = IsOverDropTarget(eventData);
        _originalParent = _rectTransform.parent;
        _originalSiblingIndex = _rectTransform.GetSiblingIndex();
        _originalAnchoredPos = _rectTransform.anchoredPosition;

        _rectTransform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging || _droppedOnTarget) return;

        Camera cam = (_canvas != null && _canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            ? null
            : (_canvas != null ? _canvas.worldCamera : null);

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _rectTransform.parent as RectTransform,
            eventData.position,
            cam,
            out Vector2 localPoint))
        {
            _rectTransform.anchoredPosition = localPoint;
        }

        _isOverDropTargetWhileDragging = IsOverDropTarget(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_isDragging) return;
        _isDragging = false;
        _isOverDropTargetWhileDragging = false;

        bool overTarget = IsOverDropTarget(eventData);

        if (overTarget)
            //if (overTarget && _scriptFight._playerAssets._pointsAmmount >= )
        {
            _droppedOnTarget = true;
            _isHovered = false;
            _rectTransform.SetParent(dropTargetImage.rectTransform, worldPositionStays: true);
            _rectTransform.localScale = normalScale;

            Animator anim = GetComponent<Animator>();
            if (anim != null)
            {
                anim.enabled = true;
                anim.SetTrigger("CardDissapear");
                _scriptFight.UseCardVoid(_cardID);
               
            }
        }
        else
        {
            _rectTransform.SetParent(_originalParent, worldPositionStays: false);
            _rectTransform.SetSiblingIndex(_originalSiblingIndex);
            _rectTransform.anchoredPosition = _originalAnchoredPos;
        }
    }

    private bool IsOverDropTarget(PointerEventData eventData)
    {
        if (dropTargetImage == null) return false;

        Camera cam = (_canvas != null && _canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            ? null
            : (_canvas != null ? _canvas.worldCamera : null);

        return RectTransformUtility.RectangleContainsScreenPoint(
            dropTargetImage.rectTransform,
            eventData.position,
            cam
        );
    }

    public void ResetCardState()
    {
        _droppedOnTarget = false;
        _isHovered = false;
        _isDragging = false;
        _isOverDropTargetWhileDragging = false;
        if (_rectTransform != null)
        {
            _rectTransform.localScale = normalScale;
        }
    }
}