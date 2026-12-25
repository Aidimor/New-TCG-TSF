using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class ItemScript : MonoBehaviour, IPointerClickHandler
{
    [Header("Item Identity")]
    [SerializeField] private string itemId = "keycard_red_01";
    [SerializeField] private string displayName = "Red Zone Keycard";

    [Header("Click Detection")]
    [SerializeField] private bool usePhysics2DRaycast = false;
    [SerializeField] private LayerMask clickableLayers = ~0;

    public event Action<string> OnItemClicked;

    public string ItemId => itemId;

    private Camera _mainCamera;

    private void Awake()
    {
        _mainCamera = Camera.main;
    }

    private void Update()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        // Skip world clicks if pointer is over UI
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (_mainCamera == null)
            _mainCamera = Camera.main;

        if (_mainCamera == null)
            return;

        Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);

        if (usePhysics2DRaycast)
        {
            RaycastHit2D hit2D = Physics2D.GetRayIntersection(ray, Mathf.Infinity, clickableLayers);
            if (hit2D.collider != null && hit2D.collider.gameObject == gameObject)
            {
                TriggerClick();
            }
        }
        else if (Physics.Raycast(ray, out RaycastHit hit3D, Mathf.Infinity, clickableLayers))
        {
            if (hit3D.collider.gameObject == gameObject)
            {
                TriggerClick();
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            TriggerClick();
        }
    }

    public void SetItemId(string newId)
    {
        itemId = newId;
    }

    private void TriggerClick()
    {
        Debug.Log($"[ItemScript] Clicked '{displayName}' | itemId: '{itemId}' | object: '{name}'", this);
        OnItemClicked?.Invoke(itemId);
    }
}