using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class FieldOperatorPatrol : MonoBehaviour
    {
        [SerializeField] private float walkSpeed = 1.15f;
        [SerializeField] private float turnRate = 260f;
        [SerializeField] private float pauseAtPoint = 1.4f;
        [SerializeField] private Animator animator;

        private CharacterController controller;
        private Vector3[] waypoints;
        private int nextWaypoint;
        private float waitTimer;
        private float verticalVelocity;
        private const float Gravity = -22f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (animator) animator.applyRootMotion = false;
        }

        public void Configure(Animator characterAnimator, Vector3[] patrolPoints)
        {
            animator = characterAnimator;
            waypoints = patrolPoints;
            nextWaypoint = 0;
            waitTimer = 0f;
            if (animator)
            {
                animator.applyRootMotion = false;
                animator.SetFloat("Speed", 0f);
                animator.SetBool("Crouch", false);
            }
        }

        private void Update()
        {
            if (waypoints == null || waypoints.Length == 0 || !animator || !controller)
                return;

            float dt = Time.deltaTime;
            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += Gravity * dt;

            if (waitTimer > 0f)
            {
                waitTimer -= dt;
                SetAnimationSpeed(0f, dt);
                controller.Move(Vector3.up * (verticalVelocity * dt));
                return;
            }

            Vector3 offset = waypoints[nextWaypoint] - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude < 0.18f * 0.18f)
            {
                waitTimer = pauseAtPoint;
                nextWaypoint = (nextWaypoint + 1) % waypoints.Length;
                SetAnimationSpeed(0f, dt);
                controller.Move(Vector3.up * (verticalVelocity * dt));
                return;
            }

            Vector3 direction = offset.normalized;
            Quaternion desiredRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desiredRotation, turnRate * dt);

            float facing = Mathf.Clamp01(Vector3.Dot(transform.forward, direction));
            Vector3 planar = transform.forward * (walkSpeed * facing);
            controller.Move((planar + Vector3.up * verticalVelocity) * dt);
            SetAnimationSpeed(facing * 0.45f, dt);
        }

        private void SetAnimationSpeed(float value, float dt)
        {
            animator.SetFloat("Speed", value, 0.14f, dt);
        }
    }
}
