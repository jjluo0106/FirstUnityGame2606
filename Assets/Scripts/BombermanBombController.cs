using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class BombermanBombController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] InputActionAsset inputActions;

    [Header("Bomb")]
    [SerializeField] BombermanBomb bombPrefab;
    [SerializeField] float gridSize = 1f;
    [SerializeField] int maxBombs = 1;
    [Tooltip("對齊 Tilemap 格子中心（0.5, 1.5...）")]
    [SerializeField] bool snapToTilemapCellCenter = true;

    [Header("Explosion")]
    [SerializeField] float fuseTime = 3f;
    [SerializeField] int maxBlastCells = 10;
    [SerializeField] LayerMask wallLayer;

    InputAction fireAction;
    readonly HashSet<Vector2Int> occupiedCells = new();

    void Awake()
    {
        if (inputActions == null)
        {
            return;
        }

        var playerMap = inputActions.FindActionMap("Player");
        fireAction = playerMap.FindAction("Fire") ?? playerMap.FindAction("Attack");
    }

    void OnEnable()
    {
        fireAction?.Enable();
    }

    void OnDisable()
    {
        fireAction?.Disable();
    }

    void Update()
    {
        if (fireAction != null && fireAction.WasPressedThisFrame())
        {
            TryPlaceBomb();
        }
    }

    void TryPlaceBomb()
    {
        if (bombPrefab == null || occupiedCells.Count >= maxBombs)
        {
            return;
        }

        Vector2 cellCenter = SnapToGrid(transform.position);
        Vector2Int cell = WorldToGrid(cellCenter);

        if (occupiedCells.Contains(cell))
        {
            return;
        }

        BombermanBomb bomb = Instantiate(bombPrefab, cellCenter, Quaternion.identity);
        bomb.Initialize(cellCenter, gridSize, fuseTime, maxBlastCells, wallLayer, OnBombFinished);
        occupiedCells.Add(cell);
    }

    void OnBombFinished(Vector2Int cell)
    {
        occupiedCells.Remove(cell);
    }

    Vector2 SnapToGrid(Vector2 position)
    {
        return new Vector2(
            SnapAxis(position.x),
            SnapAxis(position.y));
    }

    float SnapAxis(float value)
    {
        if (snapToTilemapCellCenter)
        {
            int cell = Mathf.FloorToInt(value / gridSize);
            return cell * gridSize + gridSize * 0.5f;
        }

        return Mathf.Round(value / gridSize) * gridSize;
    }

    Vector2Int WorldToGrid(Vector2 worldPosition)
    {
        return new Vector2Int(
            Mathf.FloorToInt(worldPosition.x / gridSize),
            Mathf.FloorToInt(worldPosition.y / gridSize));
    }

    void OnDrawGizmosSelected()
    {
        if (bombPrefab == null)
        {
            return;
        }

        Vector2 center = SnapToGrid(transform.position);
        BombermanBomb.DrawBlastPreview(center, gridSize, maxBlastCells, wallLayer);
    }
}
