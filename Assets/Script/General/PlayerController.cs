using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed;
    public bool isMoving;
    public Vector2 input;
    private Animator animator;
    private PhysicsCheck physics;
    public LayerMask intractableLayer;

    // 控制移动
    public bool movementEnabled;

    private Vector2 lastFacingDirection = Vector2.right;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        physics = GetComponent<PhysicsCheck>();

        DisableMovement();          // 开始时禁止移动
    }

    public void HandleUpdate()
    {
        if (!movementEnabled)          // 移动被禁用直接返回
        {
            if (isMoving)
            {
                isMoving = false;
                animator.SetBool("isMoving", false);
            }
            return;
        }

        if (physics.touchWall)
        {
            isMoving = false;
        }

        // 更新朝向
        int faceDir = (int)transform.localScale.x;
        if (input.x > 0) faceDir = 1;
        if (input.x < 0) faceDir = -1;
        transform.localScale = new Vector3(faceDir, 1, 1);

        if (!isMoving)
        {
            input.x = Input.GetAxis("Horizontal");
            input.y = Input.GetAxis("Vertical");

            if (input.x != 0) input.y = 0;

            if (input != Vector2.zero)
            {
                animator.SetFloat("moveX", input.x);
                animator.SetFloat("moveY", input.y);

                UpdateFacingDirection(input);

                var targetPos = transform.position;
                targetPos.x += Mathf.Clamp(input.x, -0.5f, 0.5f);
                targetPos.y += Mathf.Clamp(input.y, -0.5f, 0.5f);

                StartCoroutine(Move(targetPos));
            }
        }
        animator.SetBool("isMoving", isMoving);

        if (Input.GetKeyDown(KeyCode.F))
        {
            Interact();
        }
    }

    public void EnableMovement()
    {
        movementEnabled = true;
        isMoving = false;
        input = Vector2.zero;
    }

    public void DisableMovement()
    {
        movementEnabled = false;
        isMoving = false;
        input = Vector2.zero;
        animator.SetBool("isMoving", false);
        StopAllCoroutines();          // 停止所有移动协程
    }

    private void UpdateFacingDirection(Vector2 direction)
    {
        if (direction != Vector2.zero)
            lastFacingDirection = direction.normalized;
    }

    void Interact()
    {
        var facingDir = lastFacingDirection;
        var interactPos = transform.position + (Vector3)facingDir * 0.6f;
        var collider = Physics2D.OverlapCircle(interactPos, 0.2f, intractableLayer);

        if (collider != null)
        {
            collider.GetComponent<Interactable>()?.Interact();
        }
    }

    IEnumerator Move(Vector3 targetPos)
    {
        isMoving = true;

        while ((targetPos - transform.position).sqrMagnitude > Mathf.Epsilon)
        {
            if (!movementEnabled || physics.touchWall)
            {
                isMoving = false;
                yield break;
            }

            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = targetPos;
        isMoving = false;
    }
}
