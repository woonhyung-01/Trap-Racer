using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlacementValidator))]
public class BuildController : MonoBehaviour
{
    [Header("그리드 및 부모 설정")]
    [SerializeField] private float gridSize = 1f;
    [SerializeField] private Transform placedRoot;

    [Header("고스트 색상")]
    [SerializeField] private Color validColor = new Color(0.2f, 1f, 0.3f, 0.55f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.25f, 0.25f, 0.55f);

    [Header("빌드 그리드 가이드")]
    [SerializeField] private bool showBuildGrid = true;
    [SerializeField] private Vector2Int gridHalfExtent = new Vector2Int(14, 8);
    [SerializeField] private Color gridLineColor = new Color(1f, 1f, 1f, 0.12f);

    public IReadOnlyList<PlacedItem> PlacedItems => placedItems;

    private PlacementValidator validator;
    private Camera mainCam;

    private readonly List<PlacedItem> placedItems = new List<PlacedItem>();
    private BuildItemData currentItem;
    private int currentBuilderId;
    private float currentRotationZ;
    private bool isPlacing;
    private int placementStartFrame;

    private GameObject ghostObject;
    private SpriteRenderer[] ghostRenderers;
    private GameObject gridVisualRoot;

    private void Awake()
    {
        validator = GetComponent<PlacementValidator>();
        mainCam = Camera.main;
        CreateGridVisual();
        SetGridVisualActive(false);
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
            HandlePhaseChanged(GameManager.Instance.CurrentPhase);
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    private void Update()
    {
        if (!isPlacing || currentItem == null || Mouse.current == null) return;
        if (Time.frameCount <= placementStartFrame) return;

        HandleRotationInput();
        Vector2 snappedPos = GetSnappedMouseWorldPos();
        UpdateGhostTransform(snappedPos);

        bool canConfirm = EvaluateCurrentPosition(snappedPos, out PlacedItem removableTarget);
        ApplyGhostColor(canConfirm);

        if (Mouse.current.leftButton.wasPressedThisFrame && !IsPointerOverUI() && canConfirm)
        {
            ExecutePlacement(snappedPos, removableTarget);
        }
    }

    public void BeginPlacement(BuildItemData item, int builderPlayerId)
    {
        if (item == null) return;

        CancelPlacement();

        currentItem = item;
        currentBuilderId = builderPlayerId;
        currentRotationZ = 0f;
        isPlacing = true;
        placementStartFrame = Time.frameCount;

        CreateGhost(item);
        SetGridVisualActive(showBuildGrid);
    }

    public void CancelPlacement()
    {
        isPlacing = false;
        currentItem = null;
        SetGridVisualActive(false);

        if (ghostObject != null)
        {
            Destroy(ghostObject);
            ghostObject = null;
            ghostRenderers = null;
        }
    }

    public void ClearAllPlacedItems()
    {
        for (int i = placedItems.Count - 1; i >= 0; i--)
        {
            if (placedItems[i] != null)
            {
                Destroy(placedItems[i].gameObject);
            }
        }
        placedItems.Clear();
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        if (phase != GamePhase.Build)
        {
            CancelPlacement();
        }
    }

    private Vector2 GetSnappedMouseWorldPos()
    {
        if (mainCam == null) mainCam = Camera.main;

        Vector2 screenPos = Mouse.current.position.ReadValue();
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCam.transform.position.z));

        Vector2 rotatedSize = GetRotatedFootprint();
        float offsetX = IsEvenUnits(rotatedSize.x) ? gridSize * 0.5f : 0f;
        float offsetY = IsEvenUnits(rotatedSize.y) ? gridSize * 0.5f : 0f;

        float snappedX = Mathf.Round((worldPos.x - offsetX) / gridSize) * gridSize + offsetX;
        float snappedY = Mathf.Round((worldPos.y - offsetY) / gridSize) * gridSize + offsetY;
        return new Vector2(snappedX, snappedY);
    }

    private Vector2 GetRotatedFootprint()
    {
        if (currentItem == null) return Vector2.one;

        bool isQuarterTurn = Mathf.Abs(Mathf.RoundToInt(currentRotationZ / 90f)) % 2 == 1;
        return isQuarterTurn
            ? new Vector2(currentItem.footprintSize.y, currentItem.footprintSize.x)
            : currentItem.footprintSize;
    }

    private bool IsEvenUnits(float dimension)
    {
        int cells = Mathf.RoundToInt(dimension / gridSize);
        return cells > 0 && (cells % 2 == 0);
    }

    private void HandleRotationInput()
    {
        if (!currentItem.canRotate || currentItem.isRemover) return;

        bool rotatePressed = (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                             || Mouse.current.rightButton.wasPressedThisFrame;

        if (rotatePressed)
        {
            currentRotationZ = (currentRotationZ - 90f) % 360f;
        }
    }

    private void UpdateGhostTransform(Vector2 snappedPos)
    {
        if (ghostObject == null) return;

        ghostObject.transform.position = new Vector3(snappedPos.x, snappedPos.y, 0f);
        ghostObject.transform.rotation = Quaternion.Euler(0f, 0f, currentRotationZ);
    }

    private bool EvaluateCurrentPosition(Vector2 snappedPos, out PlacedItem removableTarget)
    {
        removableTarget = null;

        if (currentItem.isRemover)
        {
            removableTarget = validator.FindRemovableItem(snappedPos);
            return removableTarget != null;
        }

        return validator.CanPlace(snappedPos, currentItem.footprintSize, currentRotationZ);
    }

    private void ExecutePlacement(Vector2 snappedPos, PlacedItem removableTarget)
    {
        if (currentItem.isRemover)
        {
            if (removableTarget != null)
            {
                placedItems.Remove(removableTarget);
                Destroy(removableTarget.gameObject);
            }
        }
        else if (currentItem.prefab != null)
        {
            Quaternion rot = Quaternion.Euler(0f, 0f, currentRotationZ);
            GameObject spawned = Instantiate(currentItem.prefab, snappedPos, rot, placedRoot);

            PlacedItem placed = spawned.GetComponent<PlacedItem>();
            if (placed == null) placed = spawned.AddComponent<PlacedItem>();

            placed.Initialize(currentItem.itemId, currentBuilderId);
            placedItems.Add(placed);
            StartCoroutine(PlayPlacePopEffect(spawned.transform));
        }

        CancelPlacement();
        GameManager.Instance?.CompleteBuildPhase();
    }

    private IEnumerator PlayPlacePopEffect(Transform target)
    {
        if (target == null) yield break;

        Vector3 baseScale = target.localScale;
        Vector3 peakScale = baseScale * 1.15f;
        float duration = 0.12f;
        float elapsed = 0f;

        while (elapsed < duration && target != null)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            target.localScale = Vector3.Lerp(peakScale, baseScale, t);
            yield return null;
        }

        if (target != null)
        {
            target.localScale = baseScale;
        }
    }

    private void CreateGhost(BuildItemData item)
    {
        if (item.prefab != null)
        {
            ghostObject = Instantiate(item.prefab);
            ghostObject.name = "PlacementGhost";

            foreach (Collider2D col in ghostObject.GetComponentsInChildren<Collider2D>(true))
            {
                col.enabled = false;
            }
            foreach (Rigidbody2D rb in ghostObject.GetComponentsInChildren<Rigidbody2D>(true))
            {
                rb.simulated = false;
            }
            foreach (MonoBehaviour mb in ghostObject.GetComponentsInChildren<MonoBehaviour>(true))
            {
                mb.enabled = false;
            }
        }
        else
        {
            ghostObject = new GameObject("PlacementGhost");
            SpriteRenderer sr = ghostObject.AddComponent<SpriteRenderer>();
            sr.sprite = item.icon;
        }

        ghostRenderers = ghostObject.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < ghostRenderers.Length; i++)
        {
            ghostRenderers[i].sortingOrder += 50;
        }
    }

    private void ApplyGhostColor(bool isValid)
    {
        if (ghostRenderers == null) return;

        Color targetColor = isValid ? validColor : invalidColor;
        for (int i = 0; i < ghostRenderers.Length; i++)
        {
            ghostRenderers[i].color = targetColor;
        }
    }

    private void CreateGridVisual()
    {
        gridVisualRoot = new GameObject("BuildGridOverlay");
        gridVisualRoot.transform.SetParent(transform, false);

        Material lineMat = new Material(Shader.Find("Sprites/Default"));
        float halfCell = gridSize * 0.5f;
        float minX = -gridHalfExtent.x * gridSize - halfCell;
        float maxX = gridHalfExtent.x * gridSize + halfCell;
        float minY = -gridHalfExtent.y * gridSize - halfCell;
        float maxY = gridHalfExtent.y * gridSize + halfCell;

        for (int x = -gridHalfExtent.x; x <= gridHalfExtent.x + 1; x++)
        {
            float posX = x * gridSize - halfCell;
            CreateGridLine(lineMat, new Vector3(posX, minY, 0f), new Vector3(posX, maxY, 0f));
        }

        for (int y = -gridHalfExtent.y; y <= gridHalfExtent.y + 1; y++)
        {
            float posY = y * gridSize - halfCell;
            CreateGridLine(lineMat, new Vector3(minX, posY, 0f), new Vector3(maxX, posY, 0f));
        }
    }

    private void CreateGridLine(Material mat, Vector3 start, Vector3 end)
    {
        GameObject lineObj = new GameObject("GridLine");
        lineObj.transform.SetParent(gridVisualRoot.transform, false);

        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.material = mat;
        lr.startColor = gridLineColor;
        lr.endColor = gridLineColor;
        lr.startWidth = 0.03f;
        lr.endWidth = 0.03f;
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.sortingOrder = -10;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
    }

    private void SetGridVisualActive(bool active)
    {
        if (gridVisualRoot != null)
        {
            gridVisualRoot.SetActive(active);
        }
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}