using UnityEngine;

public class CowboyAnimations : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private static readonly int IsRunningForward = Animator.StringToHash("IsRunningForward");
    private static readonly int IsMovingBackward = Animator.StringToHash("IsMovingBackward");
    private static readonly int IsStrafingLeft = Animator.StringToHash("IsStrafingLeft");
    private static readonly int IsStrafingRight = Animator.StringToHash("IsStrafingRight");

    private const float MinimumMoveSpeed = 0.1f;
    private const float IdleDelay = 0.08f;

    private float lastMovementTime;
    private bool isMoving;

    public void SetMovement(Vector3 velocity)
    {
        velocity.y = 0f;
        if (!isActiveAndEnabled || animator == null ||
            velocity.sqrMagnitude < MinimumMoveSpeed * MinimumMoveSpeed)
        {
            return;
        }

        isMoving = true;
        lastMovementTime = Time.time;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        float forwardMovement = Vector3.Dot(velocity, forward);
        float sidewaysMovement = Vector3.Dot(velocity, right);
        if (Mathf.Abs(sidewaysMovement) > Mathf.Abs(forwardMovement))
        {
            SetDirection(false, false, sidewaysMovement < 0f, sidewaysMovement > 0f);
        }
        else
        {
            SetDirection(forwardMovement > 0f, forwardMovement < 0f, false, false);
        }
    }

    private void LateUpdate()
    {
        if (isMoving && Time.time - lastMovementTime >= IdleDelay)
        {
            ClearMovement();
        }
    }

    private void OnDisable()
    {
        ClearMovement();
    }

    private void ClearMovement()
    {
        isMoving = false;
        if (animator != null)
        {
            SetDirection(false, false, false, false);
        }
    }

    private void SetDirection(bool forward, bool backward, bool left, bool right)
    {
        animator.SetBool(IsRunningForward, forward);
        animator.SetBool(IsMovingBackward, backward);
        animator.SetBool(IsStrafingLeft, left);
        animator.SetBool(IsStrafingRight, right);
    }
}
