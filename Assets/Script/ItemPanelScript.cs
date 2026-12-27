using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class ItemPanelScript : MonoBehaviour
{
    public ExplorationController _scriptExploration;
    public MapController _mapController;

    [System.Serializable]
    public class PanelAssets
    {
        public Animator _parentAnimator;
        public Image _sprite;
        public TextMeshProUGUI _nameText;
        public TextMeshProUGUI _descriptionText;
    }
    public PanelAssets _panelAssets;

    [System.Serializable]
    public class ItemsBar
    {
        public GameObject _movingBar;
        public Image[] _allIcons;
    }
    public ItemsBar _itemsBar;

    public Image _cursor;
    public Image[] _lines;

    [Header("Cursor Settings")]
    [SerializeField] private bool hideSystemCursor = true;
    [SerializeField, Min(0f)] private float outsideCursorScale = 0.2f;
    [SerializeField, Min(0f)] private float hoverCursorScale = 0.3f;
    [SerializeField, Min(0f)] private float cursorScaleLerpSpeed = 5f;
    [SerializeField, Min(0f)] private float centerRadius = 200f;
    [SerializeField, Min(0f)] private float outerRadius = 600f;

    [Header("Item Layer Detection")]
    [SerializeField] private string itemLayerName = "Item";
    [SerializeField] private bool usePhysics2D = false;
    [SerializeField] private float maxRayDistance = Mathf.Infinity;
    [SerializeField] private bool logOnlyOnChange = true;

    private RectTransform _cursorRect;
    private RectTransform _cursorParentRect;
    private Canvas _cursorCanvas;
    private Camera _rayCamera;
    private int _itemLayerMask;
    private GameObject _lastHoveredItem;

    public bool _overItem;

    public Sprite[] _cursorSprites;
    public int _cursorID;

    [System.Serializable]
    public class DialogeAssets
    {
        public Animator _dialogeAnimator;
        public TextMeshProUGUI _dialogeText;
    }
    public DialogeAssets _dialogeAssets;

    private void Awake()
    {
        _itemLayerMask = LayerMask.GetMask(itemLayerName);
        if (_itemLayerMask == 0)
            Debug.LogWarning($"[ItemPanelScript] El layer '{itemLayerName}' no existe o está vacío en LayerMask.", this);

        ResolveMapController();
        SetupCursor();
    }

    private void OnEnable()
    {
        ResolveMapController();
        SetupCursor();
    }

    private void OnDisable()
    {
        if (hideSystemCursor)
            Cursor.visible = true;

        _lastHoveredItem = null;
        _overItem = false;
    }

    void Start()
    {
    }

    void Update()
    {
        Vector2 mousePos = Input.mousePosition;

        if (_cursor != null)
        {
            if (_cursorRect == null)
                SetupCursor();

            Camera cam = null;
            if (_cursorCanvas != null && _cursorCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                cam = _cursorCanvas.worldCamera != null ? _cursorCanvas.worldCamera : Camera.main;

            if (_cursorParentRect != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_cursorParentRect, mousePos, cam, out Vector2 localPos))
            {
                _cursorRect.anchoredPosition = localPos;
            }
            else
            {
                _cursorRect.position = mousePos;
            }
        }

        GameObject hitObject = null;
        if (_itemLayerMask != 0)
        {
            if (_rayCamera == null || !_rayCamera.isActiveAndEnabled)
                _rayCamera = (_cursorCanvas != null && _cursorCanvas.worldCamera != null)
                    ? _cursorCanvas.worldCamera
                    : Camera.main;

            if (_rayCamera != null)
            {
                Ray ray = _rayCamera.ScreenPointToRay(mousePos);

                if (usePhysics2D)
                {
                    RaycastHit2D hit2D = Physics2D.GetRayIntersection(ray, maxRayDistance, _itemLayerMask);
                    if (hit2D.collider != null)
                        hitObject = hit2D.collider.gameObject;
                }
                else
                {
                    if (Physics.Raycast(ray, out RaycastHit hit3D, maxRayDistance, _itemLayerMask))
                        hitObject = hit3D.collider.gameObject;
                }
            }
        }

        _overItem = hitObject != null;

        if (hitObject != null && (!logOnlyOnChange || hitObject != _lastHoveredItem))
        {
            Debug.Log($"[ItemPanelScript] Cursor sobre objeto en layer '{itemLayerName}': {hitObject.name}", hitObject);
        }

        _lastHoveredItem = hitObject;

        float targetScale = _overItem ? hoverCursorScale : outsideCursorScale;
        if (_cursorRect != null)
        {
            float currentScale = Mathf.Lerp(_cursorRect.localScale.x, targetScale, cursorScaleLerpSpeed * Time.deltaTime);
            _cursorRect.localScale = new Vector3(currentScale, currentScale, 1f);
        }

        float targetFill = _overItem ? 1f : 0f;
        if (_lines != null)
        {
            for (int i = 0; i < _lines.Length; i++)
            {
                if (_lines[i] != null)
                    _lines[i].fillAmount = Mathf.MoveTowards(_lines[i].fillAmount, targetFill, 5f * Time.deltaTime);
            }
        }

        bool canMoveForward = CanMoveForward();

        if (_cursorSprites != null && _cursorSprites.Length >= 4 && _cursor != null && _cursorRect != null)
        {
            Vector2 pos = _cursorRect.anchoredPosition;
            float dist = pos.magnitude;

            if (dist <= centerRadius)
            {
                if (canMoveForward)
                {
                    _cursor.sprite = _cursorSprites[3];
                    _cursorID = 3;
                }
                else
                {
                    _cursor.sprite = _cursorSprites[0];
                    _cursorID = 0;
                }
            }
            else if (dist <= outerRadius)
            {
                _cursor.sprite = _cursorSprites[0];
                _cursorID = 0;
            }
            else if (pos.x > 0f)
            {
                _cursor.sprite = _cursorSprites[2];
                _cursorID = 2;
            }
            else
            {
                _cursor.sprite = _cursorSprites[1];
                _cursorID = 1;
            }
        }

        if (Input.GetMouseButtonDown(0))
        {
            string targetName = _lastHoveredItem != null ? _lastHoveredItem.name : "Ninguno";
            switch (_cursorID)
            {
                case 0:
                    Debug.Log($"[ItemPanelScript] Click con _cursorID = 0 (Anillo intermedio / bloqueado) | Item: {targetName}", this);
                    break;
                case 1:
                    if (_scriptExploration != null)
                        _scriptExploration.PreviousView();
                    Debug.Log($"[ItemPanelScript] Click con _cursorID = 1 (Izquierda) | Item: {targetName}", this);
                    break;
                case 2:
                    if (_scriptExploration != null)
                        _scriptExploration.NextView();
                    Debug.Log($"[ItemPanelScript] Click con _cursorID = 2 (Derecha) | Item: {targetName}", this);
                    break;
                case 3:
                    if (canMoveForward && _scriptExploration != null)
                    {
                        Debug.Log($"[ItemPanelScript] Click con _cursorID = 3 (Centro) | Item: {targetName}", this);
                        _scriptExploration.NextStage();
                    }
                    else
                    {
                        Debug.Log($"[ItemPanelScript] Avance bloqueado por mapa en vista actual | Item: {targetName}", this);
                    }
                    break;
                default:
                    Debug.Log($"[ItemPanelScript] Click con _cursorID = {_cursorID} | Item: {targetName}", this);
                    break;
            }
        }
    }

    private void ResolveMapController()
    {
        if (_mapController != null)
            return;

        _mapController = FindFirstObjectByType<MapController>();
    }

    private bool CanMoveForward()
    {
        if (_mapController == null)
            ResolveMapController();

        if (_mapController == null)
            return false;

        AquariumMapData map = _mapController.CurrentMap;
        if (map == null)
            return false;

        if (map._specialMoves != null && map._specialMoves.Length > 0)
        {
            int viewIndex = _scriptExploration != null ? _scriptExploration.currentIndex : 2;
            AquariumMapData.SpecialMoves.Pose currentPose = IndexToMovePose(viewIndex);
            int mapCount = _mapController.Maps != null ? _mapController.Maps.Count : 0;

            for (int i = 0; i < map._specialMoves.Length; i++)
            {
                AquariumMapData.SpecialMoves move = map._specialMoves[i];
                if (move == null)
                    continue;

                if (move._pose == currentPose && move._toPos >= 0 && move._toPos < mapCount)
                    return true;
            }

            return false;
        }

        return _mapController.CanMoveToNextStage();
    }

    private static AquariumMapData.SpecialMoves.Pose IndexToMovePose(int index)
    {
        return index switch
        {
            0 => AquariumMapData.SpecialMoves.Pose.Back,
            1 => AquariumMapData.SpecialMoves.Pose.Left,
            2 => AquariumMapData.SpecialMoves.Pose.Front,
            3 => AquariumMapData.SpecialMoves.Pose.Right,
            _ => AquariumMapData.SpecialMoves.Pose.Front
        };
    }

    private void SetupCursor()
    {
        if (_cursor == null)
            return;

        _cursor.raycastTarget = false;
        _cursorRect = _cursor.rectTransform;
        _cursorParentRect = _cursorRect.parent as RectTransform;
        _cursorCanvas = _cursor.canvas != null ? _cursor.canvas : _cursor.GetComponentInParent<Canvas>();

        _cursorRect.localScale = new Vector3(outsideCursorScale, outsideCursorScale, 1f);

        if (hideSystemCursor)
            Cursor.visible = false;
    }

    public void StartItemGet(ItemsData item)
    {
        StartCoroutine(ItemGetNumerator(item));
    }

    public IEnumerator ItemGetNumerator(ItemsData item)
    {
        _panelAssets._sprite.sprite = item._sprite;
        _panelAssets._nameText.text = item.name;
        _panelAssets._descriptionText.text = item._description;

        _panelAssets._parentAnimator.SetBool("ItemIn", true);
        yield return new WaitForSeconds(3);
        _panelAssets._parentAnimator.SetBool("ItemIn", false);
    }

    public void DialogeShow(ItemsData item)
    {
        StartCoroutine(DialogeNumerator(item));
    }

    public IEnumerator DialogeNumerator(ItemsData item)
    {
        _dialogeAssets._dialogeAnimator.SetBool("DialogeIn", true);

        _dialogeAssets._dialogeText.text = item._description;
        yield return new WaitForSeconds(3);
        _dialogeAssets._dialogeAnimator.SetBool("DialogeIn", false);
    }
}