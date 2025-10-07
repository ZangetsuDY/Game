using System.Xml.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
public class ItemDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    Transform originalParent;
    CanvasGroup canvasGroup;
    public float minDropDistance = 0.2f;
    public float maxDropDistance = 1f;

    private InventoryController _inventoryController;
    private GameObject _previewObject;
    private SpriteRenderer _previewRenderer;
    private Vector3 _gridSize = new Vector3(1f, 1f, 0f); 

    void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        _inventoryController = InventoryController.Instance;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        originalParent = transform.parent;

        transform.SetParent(transform.root);
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.6f;

        Item item = GetComponent<Item>();
        if (item != null && item.placementItem && item.selfObject != null)
        {
            _previewObject = Instantiate(item.selfObject);
            _previewRenderer = _previewObject.GetComponent<SpriteRenderer>();
            if (_previewRenderer != null)
            {
                _previewRenderer.color = new Color(1f, 1f, 1f, 0.5f);
            }
        }
    }
    public void OnDrag(PointerEventData eventData)
    {
        transform.position = eventData.position;

        if (_previewObject != null)
        {
            Vector3 worldPosition = Camera.main.ScreenToWorldPoint(eventData.position);
            worldPosition.z = 0;

            float offsetX = _gridSize.x / 2f;
            float offsetY = _gridSize.y / 2f;

            worldPosition.x = Mathf.Floor(worldPosition.x / _gridSize.x) * _gridSize.x + offsetX;
            worldPosition.y = Mathf.Floor(worldPosition.y / _gridSize.y) * _gridSize.y + offsetY;

            _previewObject.transform.position = worldPosition;
            _previewObject.transform.GetComponent<BoxCollider2D>().enabled = false;

            Collider2D[] colliders = Physics2D.OverlapBoxAll(_previewObject.transform.position,
               new Vector2(1f, 1f), 0f);
            bool hasCollision = false;

            foreach (Collider2D collider in colliders)
            {
                if (collider.gameObject != _previewObject && !collider.isTrigger)
                {
                    hasCollision = true;
                    break;
                }
            }

            Transform playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
            float distanceToPlayer = Vector2.Distance(new Vector2(worldPosition.x, worldPosition.y),
            new Vector2(playerTransform.position.x, playerTransform.position.y));

            bool isValidPlacement = true;
            Item item = GetComponent<Item>();
            if (item.farmItem)
            {
                TileManager tileManager = FindFirstObjectByType<TileManager>();
                Vector3Int tilePosition = new Vector3Int(
                    Mathf.FloorToInt(worldPosition.x),
                    Mathf.FloorToInt(worldPosition.y),
                    0
                );
                isValidPlacement = tileManager.IsPlowedTile(tilePosition);
            }

            if (_previewRenderer != null)
            {
                _previewRenderer.color = hasCollision ?
                    new Color(1f, 0f, 0f, 0.5f) :
                    new Color(1f, 1f, 1f, 0.5f);
            }
            if (distanceToPlayer > maxDropDistance)
            {
                _previewRenderer.color = new Color(1f, 0f, 0f, 0.5f);
            }
        }
    }
    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        if (_previewObject != null)
        {
            Destroy(_previewObject);
            _previewObject = null;
        }

        Slot dropSlot = eventData.pointerEnter?.GetComponent<Slot>();
        if (dropSlot == null && eventData.pointerEnter != null)
        {
            dropSlot = eventData.pointerEnter.GetComponentInParent<Slot>();
        }
        Slot originalSlot = originalParent.GetComponent<Slot>();

        if (dropSlot != null && dropSlot == originalSlot)
        {
            transform.SetParent(originalParent);
            GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            return;
        }
        if (dropSlot != null)
        {
            if (dropSlot.currentItem != null)
            {
                Item draggedItem = GetComponent<Item>();
                Item targetItem = dropSlot.currentItem.GetComponent<Item>();
                if (draggedItem.ID == targetItem.ID && !draggedItem.notStackedItem && !targetItem.notStackedItem)
                {
                    targetItem.AddToStack(draggedItem.quantity);
                    originalSlot.currentItem = null;
                    Destroy(gameObject);
                }
                else
                {
                    dropSlot.currentItem.transform.SetParent(originalSlot.transform);
                    dropSlot.currentItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                    originalSlot.currentItem = dropSlot.currentItem;
                    transform.SetParent(dropSlot.transform);
                    dropSlot.currentItem = gameObject;
                    GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                }
            }
            else
            {
                originalSlot.currentItem = null;
                transform.SetParent(dropSlot.transform);
                dropSlot.currentItem = gameObject;
                GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            }
        }
        else
        {
            if (!IsWithInInventory(eventData.position))
            {
                Item item = GetComponent<Item>();
                if (item.placementItem && item.selfObject != null)
                {
                    PlacementObject(eventData, GetComponent<Item>(), originalSlot);
                }
                else
                {
                    DropItem(originalSlot);
                }
            }
            else
            {
                transform.SetParent(originalParent);
                GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            }
        }
    }

    private void PlacementObject(PointerEventData eventData, Item item, Slot originalSlot)
    {
        Vector3 worldPosition = Camera.main.ScreenToWorldPoint(eventData.position);
        worldPosition.z = 0;
        Transform playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (playerTransform == null)
        {
            Debug.LogError("Player not found!");
            return;
        }
        float distanceToPlayer = Vector2.Distance(new Vector2(worldPosition.x, worldPosition.y),
            new Vector2(playerTransform.position.x, playerTransform.position.y));
        if (distanceToPlayer > maxDropDistance)
        {
            transform.SetParent(originalParent);
            GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            return;
        }

           float offsetX = _gridSize.x / 2f;
           float offsetY = _gridSize.y / 2f;

           worldPosition.x = Mathf.Floor(worldPosition.x / _gridSize.x) * _gridSize.x + offsetX;
           worldPosition.y = Mathf.Floor(worldPosition.y / _gridSize.y) * _gridSize.y + offsetY;

        if (item.farmItem)
        {
            TileManager tileManager = FindFirstObjectByType<TileManager>();
            Vector3Int tilePosition = new Vector3Int(
                Mathf.FloorToInt(worldPosition.x),
                Mathf.FloorToInt(worldPosition.y),
                0
            );

            if (!tileManager.IsPlowedTile(tilePosition))
            {
                transform.SetParent(originalParent);
                GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                return;
            }
        }
        Collider2D[] colliders = Physics2D.OverlapBoxAll(worldPosition, new Vector2(1f, 1f), 0f);
        bool hasCollision = false;
        foreach (Collider2D collider in colliders)
        {
            if (collider.gameObject != _previewObject && !collider.isTrigger)
            {
                hasCollision = true;
                break;
            }
        }

        if (!hasCollision)
        {
            GameObject placedObject = Instantiate(item.selfObject, worldPosition, Quaternion.identity);
            placedObject.tag = "PlacedObject";
            if (placedObject.TryGetComponent<GrowingObject>(out var growingObject))
            {
                growingObject.OnPlaced();
            }
            if (item.quantity > 1)
            {
                item.RemoveFromStack(1);
                transform.SetParent(originalParent);
                GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            }
            else
            {
                DropItem(originalSlot);
            }
        }
        else
        {
            transform.SetParent(originalParent);
            GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        }
    }

    bool IsWithInInventory(Vector2 mousePosition)
    {
        RectTransform inventoryRect = originalParent.parent.GetComponent<RectTransform>();
        return RectTransformUtility.RectangleContainsScreenPoint(inventoryRect, mousePosition);
    }

    void DropItem(Slot originalSlot)
    {
        Item item = GetComponent<Item>();
        int quantityToDrop = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)
            ? item.quantity
            : 1;
        if (item.placementItem && item.selfObject != null)
        {
            originalSlot.currentItem = null;
            Destroy(gameObject);
            return;
        }
        if (quantityToDrop < item.quantity)
        {
            item.RemoveFromStack(quantityToDrop);
            transform.SetParent(originalParent);
            GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        }
        else
        {
            originalSlot.currentItem = null;
        }
        Transform playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (playerTransform == null)
        {
            Debug.LogError("Missing 'Player' tag");
            return;
        }
        Vector2 playerDirection = Camera.main.ScreenToWorldPoint(Input.mousePosition) - playerTransform.position;
        playerDirection = playerDirection.normalized;

        Quaternion originalRotation = transform.rotation;

        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
        {
            float randomDistance = Random.Range(minDropDistance, maxDropDistance);
            float randomAngle = Random.Range(-30f, 30f) * Mathf.Deg2Rad;
            Vector2 spreadDirection = Quaternion.Euler(0, 0, randomAngle * Mathf.Rad2Deg) * playerDirection;
            Vector2 dropPosition = (Vector2)playerTransform.position + spreadDirection * randomDistance;
            GameObject dropItem = Instantiate(gameObject, dropPosition, originalRotation);
            Item droppedItem = dropItem.GetComponent<Item>();
            droppedItem.quantity = quantityToDrop;
            dropItem.GetComponent<BounceEffect>().StartBounce();
        }
        else
        {
            for (int i = 0; i < quantityToDrop; i++)
            {
                float randomDistance = Random.Range(minDropDistance, maxDropDistance);
                float randomAngle = Random.Range(-30f, 30f) * Mathf.Deg2Rad;
                Vector2 spreadDirection = Quaternion.Euler(0, 0, randomAngle * Mathf.Rad2Deg) * playerDirection;
                Vector2 dropPosition = (Vector2)playerTransform.position + spreadDirection * randomDistance;

                GameObject dropItem = Instantiate(gameObject, dropPosition, originalRotation);
                Item droppedItem = dropItem.GetComponent<Item>();
                droppedItem.quantity = 1;
                dropItem.GetComponent<BounceEffect>().StartBounce();
            }
        }
        if (quantityToDrop >= item.quantity && originalSlot.currentItem == null)
        {
            Destroy(gameObject);
        }

        InventoryController.Instance.RebuildItemCounts();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            SplitStack();
        }
    }

    private void SplitStack()
    {
        Item item = GetComponent<Item>();
        if (item == null || item.quantity <= 1) return;

        int splitAmount = item.quantity / 2;
        if (splitAmount <= 0) return;

        item.RemoveFromStack(splitAmount);

        GameObject newItem = item.CloneItem(splitAmount);

        if (_inventoryController == null || newItem == null) return;

        foreach (Transform slotTransform in _inventoryController.inventoryPanel.transform)
        {
            Slot slot = slotTransform.GetComponent<Slot>();
            if (slot != null && slot.currentItem == null)
            {
                slot.currentItem = newItem;
                newItem.transform.SetParent(slot.transform);
                newItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                return;
            }
        }

        item.AddToStack(splitAmount);
        Destroy(newItem);
    }
}