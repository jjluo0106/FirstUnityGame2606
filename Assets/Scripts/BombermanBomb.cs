using System;
using System.Collections.Generic;
using UnityEngine;

public class BombermanBomb : MonoBehaviour
{
    static readonly Vector2[] BlastDirections =
    {
        Vector2.up,
        Vector2.down,
        Vector2.left,
        Vector2.right
    };

    [Header("Grid")]
    [SerializeField] float gridSize = 1f;
    [SerializeField] int maxBlastCells = 10;

    [Header("Fuse")]
    [SerializeField] float fuseTime = 3f;

    [Header("Collision")]
    [SerializeField] LayerMask wallLayer;
    [SerializeField] LayerMask damageLayer;
    [SerializeField] float blastCheckRadius = 0.4f;

    [Header("Effects")]
    [SerializeField] GameObject explosionEffectPrefab;
    [SerializeField] float effectLifetime = 0.5f;
    [SerializeField] AudioClip explosionSound;

    Vector2 gridCenter;
    Vector2Int gridCell;
    bool isInitialized;
    Action<Vector2Int> onFinished;

    float explodeTime;
    List<Vector2> blastCells = new();

    public void Initialize(
        Vector2 cellCenter,
        float gridSize,
        float fuseTime,
        int maxBlastCells,
        LayerMask wallLayer,
        Action<Vector2Int> onFinished)
    {
        this.gridSize = gridSize;
        this.fuseTime = fuseTime;
        this.maxBlastCells = maxBlastCells;
        this.wallLayer = wallLayer;
        this.onFinished = onFinished;

        gridCenter = cellCenter;
        gridCell = new Vector2Int(
            Mathf.FloorToInt(cellCenter.x / gridSize),
            Mathf.FloorToInt(cellCenter.y / gridSize));
        isInitialized = true;

        transform.position = cellCenter;
        explodeTime = Time.time + fuseTime;
        blastCells = CalculateBlastCells(gridCenter, gridSize, maxBlastCells, wallLayer);
    }

    void Update()
    {
        if (Time.time < explodeTime)
        {
            return;
        }

        Explode();
    }

    void Explode()
    {
        blastCells = CalculateBlastCells(gridCenter, gridSize, maxBlastCells, wallLayer);

        foreach (Vector2 cell in blastCells)
        {
            ApplyBlastDamage(cell);
            SpawnExplosionEffect(cell);
        }

        if (explosionSound != null)
        {
            AudioSource.PlayClipAtPoint(explosionSound, gridCenter);
        }

        onFinished?.Invoke(gridCell);
        Destroy(gameObject);
    }

    void ApplyBlastDamage(Vector2 cellCenter)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(cellCenter, blastCheckRadius, damageLayer);

        foreach (Collider2D hit in hits)
        {
            if (hit.TryGetComponent(out IDamageable damageable))
            {
                damageable.TakeDamage(1);
            }
        }
    }

    void SpawnExplosionEffect(Vector2 cellCenter)
    {
        if (explosionEffectPrefab == null)
        {
            return;
        }

        GameObject effect = Instantiate(explosionEffectPrefab, cellCenter, Quaternion.identity);
        Destroy(effect, effectLifetime);
    }

    public static List<Vector2> CalculateBlastCells(
        Vector2 origin,
        float gridSize,
        int maxBlastCells,
        LayerMask wallLayer)
    {
        var cells = new List<Vector2> { origin };

        foreach (Vector2 direction in BlastDirections)
        {
            for (int step = 1; step <= maxBlastCells; step++)
            {
                Vector2 from = origin + direction * gridSize * (step - 1);
                RaycastHit2D hit = Physics2D.Raycast(from, direction, gridSize, wallLayer);

                if (hit.collider != null)
                {
                    break;
                }

                cells.Add(origin + direction * gridSize * step);
            }
        }

        return cells;
    }

    public static void DrawBlastPreview(
        Vector2 origin,
        float gridSize,
        int maxBlastCells,
        LayerMask wallLayer)
    {
        List<Vector2> cells = CalculateBlastCells(origin, gridSize, maxBlastCells, wallLayer);

        Gizmos.color = new Color(1f, 0.35f, 0f, 0.85f);
        foreach (Vector2 cell in cells)
        {
            Gizmos.DrawWireCube(cell, Vector3.one * gridSize * 0.9f);
        }

        Gizmos.color = new Color(1f, 0.1f, 0f, 1f);
        foreach (Vector2 direction in BlastDirections)
        {
            int steps = 0;
            for (int step = 1; step <= maxBlastCells; step++)
            {
                Vector2 from = origin + direction * gridSize * (step - 1);
                RaycastHit2D hit = Physics2D.Raycast(from, direction, gridSize, wallLayer);
                if (hit.collider != null)
                {
                    break;
                }

                steps = step;
            }

            Gizmos.DrawLine(origin, origin + direction * gridSize * steps);
        }
    }

    void OnDrawGizmos()
    {
        Vector2 center = Application.isPlaying && isInitialized
            ? gridCenter
            : SnapToCellCenter(transform.position);

        DrawBlastPreview(center, gridSize, maxBlastCells, wallLayer);
    }

    Vector2 SnapToCellCenter(Vector2 position)
    {
        return new Vector2(
            Mathf.FloorToInt(position.x / gridSize) * gridSize + gridSize * 0.5f,
            Mathf.FloorToInt(position.y / gridSize) * gridSize + gridSize * 0.5f);
    }
}

public interface IDamageable
{
    void TakeDamage(int amount);
}
