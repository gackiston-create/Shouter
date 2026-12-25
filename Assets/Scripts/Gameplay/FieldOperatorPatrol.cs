using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class FieldOperatorPatrol : MonoBehaviour
    {
        [Header("Patrol")]
        [SerializeField] private float walkSpeed = 1.15f;
        [SerializeField] private float turnRate = 260f;
        [SerializeField] private float pauseAtPoint = 1.4f;

        [Header("Combat")]
        [SerializeField] private float detectionRange = 24f;
        [SerializeField] private float preferredRange = 8.5f;
        [SerializeField] private float combatMoveSpeed = 2.15f;
        [SerializeField] private float attackRange = 18f;
        [SerializeField] private float attackInterval = 1.05f;
        [SerializeField] private float attackDamage = 12f;
        [SerializeField] private Animator animator;

        private CharacterController controller;
        private Vector3[] waypoints;
        private int nextWaypoint;
        private float waitTimer;
        private float verticalVelocity;
        private float nextAttackTime;
        private float tracerEndTime;
        private const float Gravity = -22f;
        private FirstPersonExplorer player;
        private PlayerVitals playerVitals;
        private CombatTarget combatTarget;
        private AudioSource audioSource;
        private AudioClip shotClip;
        private LineRenderer tracer;
        private bool combatEngaged;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            combatTarget = GetComponent<CombatTarget>();
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (animator) animator.applyRootMotion = false;
        }

        private void Start()
        {
            player = FindFirstObjectByType<FirstPersonExplorer>();
            if (player) playerVitals = player.GetComponent<PlayerVitals>();

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 3f;
            audioSource.maxDistance = 26f;
            audioSource.volume = 0.48f;
            shotClip = CreateShotClip();

            var tracerObject = new GameObject("Operator shot tracer");
            tracerObject.transform.SetParent(transform, false);
            tracer = tracerObject.AddComponent<LineRenderer>();
            tracer.useWorldSpace = true;
            tracer.positionCount = 2;
            tracer.startWidth = 0.018f;
            tracer.endWidth = 0.002f;
            tracer.startColor = new Color(1f, 0.35f, 0.12f, 0.88f);
            tracer.endColor = new Color(1f, 0.12f, 0.04f, 0.05f);
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader) tracer.material = new Material(shader);
            tracer.enabled = false;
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
            if (tracer && Time.time >= tracerEndTime)
                tracer.enabled = false;
            if (!animator || !controller || (combatTarget && combatTarget.IsDefeated))
                return;

            float dt = Time.deltaTime;
            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += Gravity * dt;

            if (player && (!playerVitals || !playerVitals.IsDown) &&
                Vector3.Distance(transform.position, player.transform.position) <= detectionRange)
            {
                if (!combatEngaged)
                {
                    combatEngaged = true;
                    Debug.Log("SHOUTER_HOSTILE_ENGAGED");
                }
                UpdateCombat(dt);
                return;
            }

            UpdatePatrol(dt);
        }

        private void UpdateCombat(float dt)
        {
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            if (distance > 0.05f)
            {
                Quaternion desired = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, turnRate * dt);
            }

            if (distance > preferredRange)
            {
                float facing = Mathf.Clamp01(Vector3.Dot(transform.forward, toPlayer.normalized));
                Vector3 planar = transform.forward * (combatMoveSpeed * facing);
                controller.Move((planar + Vector3.up * verticalVelocity) * dt);
                SetAnimationSpeed(facing * 0.82f, dt);
            }
            else
            {
                controller.Move(Vector3.up * (verticalVelocity * dt));
                SetAnimationSpeed(0f, dt);
                if (distance <= attackRange && Time.time >= nextAttackTime)
                    FireAtPlayer();
            }
        }

        private void FireAtPlayer()
        {
            nextAttackTime = Time.time + attackInterval;
            Debug.Log("SHOUTER_HOSTILE_FIRE");
            Vector3 origin = transform.position + Vector3.up * 1.42f + transform.forward * 0.34f;
            Vector3 target = player.transform.position + Vector3.up * 1.2f;
            Vector3 delta = target - origin;
            float distance = Mathf.Min(delta.magnitude, attackRange);
            Vector3 direction = delta.normalized;
            Vector3 end = origin + direction * distance;

            if (Physics.Raycast(origin, direction, out RaycastHit hit, distance + 0.15f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                end = hit.point;
                var hitPlayer = hit.collider.GetComponentInParent<FirstPersonExplorer>();
                if (hitPlayer == player && playerVitals)
                    playerVitals.ApplyDamage(attackDamage);
            }

            if (tracer)
            {
                tracer.SetPosition(0, origin);
                tracer.SetPosition(1, end);
                tracer.enabled = true;
                tracerEndTime = Time.time + 0.065f;
            }
            if (audioSource && shotClip)
                audioSource.PlayOneShot(shotClip, 0.7f);
        }

        private void UpdatePatrol(float dt)
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                controller.Move(Vector3.up * (verticalVelocity * dt));
                SetAnimationSpeed(0f, dt);
                return;
            }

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

        private static AudioClip CreateShotClip()
        {
            const int sampleRate = 22050;
            const int count = 3969;
            var samples = new float[count];
            uint noise = 0xC2B2AE35u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                noise ^= noise << 13;
                noise ^= noise >> 17;
                noise ^= noise << 5;
                float white = ((noise & 0xFFFFu) / 32767.5f) - 1f;
                float envelope = Mathf.Exp(-t * 42f);
                samples[i] = Mathf.Clamp(white * envelope * 0.46f +
                    Mathf.Sin(2f * Mathf.PI * 94f * t) * envelope * 0.3f, -1f, 1f);
            }
            var clip = AudioClip.Create("Operator_Rifle_Report", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
