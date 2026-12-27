using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ItemScript : MonoBehaviour, IPointerClickHandler
{
    public ItemPanelScript _scriptItem;

    [Header("Click Detection")]
    [SerializeField] private bool usePhysics2DRaycast = false;
    [SerializeField] private LayerMask clickableLayers = ~0;
    [SerializeField] private bool blockByUiRaycast = false;
    [SerializeField] private bool allowClickThroughNonInteractableUi = true;

    [Header("Optional Inspector Callback")]
    [SerializeField] private UnityEvent<string> onItemClickedEvent;

    public event Action<string> OnItemClicked;
    public event Action<ItemsData> OnItemDataClicked;

    private Camera _mainCamera;
    private static readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

    public ItemsData _itemChoosed;

    public string ItemId => _itemChoosed != null ? _itemChoosed.name : name;

    public int _eventID;

    private void Awake()
    {
        if (_scriptItem == null)
        {
            GameObject controllerObj = GameObject.Find("ItemsController");
            if (controllerObj != null)
                _scriptItem = controllerObj.GetComponent<ItemPanelScript>();
        }

        _mainCamera = Camera.main;
    }

    private void Update()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        if (IsPointerBlockedByUi(Input.mousePosition))
            return;

        if (_mainCamera == null)
            _mainCamera = Camera.main;

        if (_mainCamera == null)
            return;

        Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);

        if (usePhysics2DRaycast)
        {
            RaycastHit2D[] hits2D = Physics2D.GetRayIntersectionAll(ray, Mathf.Infinity, clickableLayers);
            for (int i = 0; i < hits2D.Length; i++)
            {
                if (hits2D[i].collider != null && hits2D[i].collider.gameObject == gameObject)
                {
                    TriggerClick();
                    break;
                }
            }
        }
        else
        {
            RaycastHit[] hits3D = Physics.RaycastAll(ray, Mathf.Infinity, clickableLayers);
            for (int i = 0; i < hits3D.Length; i++)
            {
                if (hits3D[i].collider != null && hits3D[i].collider.gameObject == gameObject)
                {
                    TriggerClick();
                    break;
                }
            }
        }
    }

    private bool IsPointerBlockedByUi(Vector2 pointerPos)
    {
        if (!blockByUiRaycast || EventSystem.current == null)
            return false;

        if (!allowClickThroughNonInteractableUi)
            return EventSystem.current.IsPointerOverGameObject();

        PointerEventData data = new PointerEventData(EventSystem.current) { position = pointerPos };
        _uiHits.Clear();
        EventSystem.current.RaycastAll(data, _uiHits);

        for (int i = 0; i < _uiHits.Count; i++)
        {
            GameObject hitGo = _uiHits[i].gameObject;
            if (hitGo == null) continue;

            if (hitGo.GetComponentInParent<Selectable>() != null)
                return true;
        }

        return false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            TriggerClick();
        }
    }

    public void SetItemData(ItemsData data)
    {
        _itemChoosed = data;
    }

    public void SetItemId(string newId)
    {
        if (_itemChoosed != null)
            _itemChoosed.name = newId;
    }

 
    private void TriggerClick()
    {

        switch (_eventID)
        {
            case 0:
                if (_scriptItem != null)
                    _scriptItem.StartItemGet(_itemChoosed);
                gameObject.SetActive(false);
                Destroy(gameObject);
                break;
            case 1:
                if (_scriptItem != null)
                    _scriptItem.DialogeShow(_itemChoosed);        
                break;
        }   
    }
}