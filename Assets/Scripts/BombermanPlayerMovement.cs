using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class BombermanPlayerMovement : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] InputActionAsset inputActions;

    [Header("Movement")]
    [SerializeField] float moveSpeed = 4f;
    [SerializeField] float gridSize = 1f;
    [SerializeField] float alignThreshold = 0.05f;
    [Tooltip("Tilemap 格子中心通常為 0.5，與整數座標對齊時請關閉")]
    [SerializeField] bool snapToTilemapCellCenter = true;

    [Header("Collision")]
    [SerializeField] LayerMask wallLayer;
    [SerializeField] float collisionRadius = 0.4f;

    Rigidbody2D rb;
    Collider2D bodyCollider;
    InputAction moveAction;

    Vector2 moveDirection;
    Vector2 moveTarget;
    Vector2 cachedInput;
    bool isMoving;

    public Vector2 FacingDirection { get; private set; } = Vector2.down;
    public bool IsMoving => isMoving;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (bodyCollider is CircleCollider2D circle)
        {
            circle.radius = collisionRadius;
        }

        if (inputActions != null)
        {
            moveAction = inputActions.FindActionMap("Player").FindAction("Move");
        }
    }

    void OnEnable()
    {
        moveAction?.Enable();
    }

    void OnDisable()
    {
        moveAction?.Disable();
        rb.linearVelocity = Vector2.zero;
    }

    void Start()
    {
        rb.MovePosition(SnapToGrid(rb.position));
    }

    void Update()
    {
        cachedInput = GetCardinalInput(ReadMoveInput());

        if (!isMoving)
        {
            return;
        }

        if (cachedInput == Vector2.zero || !CanTurn(cachedInput))
        {
            return;
        }

        FacingDirection = cachedInput;

        if (CanMoveTo(cachedInput))
        {
            BeginMove(cachedInput);
        }
    }

    void FixedUpdate()
    {
        rb.linearVelocity = Vector2.zero;

        if (!isMoving)
        {
            if (cachedInput != Vector2.zero && IsAlignedOnGrid() && CanMoveTo(cachedInput))
            {
                BeginMove(cachedInput);
            }

            return;
        }

        Vector2 newPosition = Vector2.MoveTowards(
            rb.position,
            moveTarget,
            moveSpeed * Time.fixedDeltaTime);

        rb.MovePosition(newPosition);

        if (Vector2.Distance(rb.position, moveTarget) > alignThreshold)
        {
            return;
        }

        rb.MovePosition(moveTarget);

        if (cachedInput == moveDirection && CanMoveTo(moveDirection))
        {
            moveTarget += moveDirection * gridSize;
            return;
        }

        isMoving = false;
        moveDirection = Vector2.zero;
    }

    void BeginMove(Vector2 direction)
    {
        moveDirection = direction;
        FacingDirection = direction;
        moveTarget = GetOccupiedCellCenter() + direction * gridSize;
        isMoving = true;
    }

    bool IsAlignedOnGrid()
    {
        Vector2 cellCenter = SnapToGrid(rb.position);
        return Vector2.Distance(rb.position, cellCenter) <= alignThreshold;
    }

    bool CanTurn(Vector2 newDirection)
    {
        if (newDirection == moveDirection)
        {
            return false;
        }

        Vector2 position = rb.position;

        if (Mathf.Abs(moveDirection.x) > 0.5f)
        {
            return Mathf.Abs(position.y - SnapAxis(position.y)) <= alignThreshold;
        }

        return Mathf.Abs(position.x - SnapAxis(position.x)) <= alignThreshold;
    }

    bool CanMoveTo(Vector2 direction)
    {
        Vector2 targetPosition = GetOccupiedCellCenter() + direction * gridSize;

        Collider2D hit = Physics2D.OverlapCircle(targetPosition, collisionRadius, wallLayer);
        return hit == null || IsOwnCollider(hit);
    }

    bool IsOwnCollider(Collider2D hit)
    {
        return hit.attachedRigidbody == rb || hit.transform.IsChildOf(transform);
    }

    Vector2 GetOccupiedCellCenter()
    {
        if (isMoving && Vector2.Distance(rb.position, moveTarget) > alignThreshold)
        {
            return moveTarget - moveDirection * gridSize;
        }

        return SnapToGrid(rb.position);
    }

    Vector2 ReadMoveInput()
    {
        if (moveAction == null)
        {
            return Vector2.zero;
        }

        return moveAction.ReadValue<Vector2>();
    }

    static Vector2 GetCardinalInput(Vector2 rawInput)
    {
        if (rawInput.sqrMagnitude < 0.1f)
        {
            return Vector2.zero;
        }

        if (Mathf.Abs(rawInput.x) > Mathf.Abs(rawInput.y))
        {
            return rawInput.x > 0f ? Vector2.right : Vector2.left;
        }

        return rawInput.y > 0f ? Vector2.up : Vector2.down;
    }

    Vector2 SnapToGrid(Vector2 position)
    {
        return new Vector2(SnapAxis(position.x), SnapAxis(position.y));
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

    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        Vector2 cellCenter = GetOccupiedCellCenter();

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(rb.position, collisionRadius);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(cellCenter, collisionRadius * 0.5f);

        foreach (Vector2 direction in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
        {
            Vector2 targetPosition = cellCenter + direction * gridSize;

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(targetPosition, collisionRadius);
        }

        if (isMoving)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(rb.position, moveTarget);
        }
    }
}
