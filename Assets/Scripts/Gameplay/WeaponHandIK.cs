using UnityEngine;

namespace Shouter.Gameplay
{
    /// <summary>
    /// Keeps the player's animated hands physically registered to the M4 grip sockets.
    /// The same targets are used while walking, sprinting, aiming and recovering from recoil.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeaponHandIK : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float handWeight = 1f;
        [SerializeField, Range(0f, 1f)] private float elbowHintWeight = 0.28f;

        private Animator animator;
        private WeaponController weapon;
        private bool warnedMissingTargets;
        private bool reportedActive;
        private float rightHandError = -1f;
        private float leftHandError = -1f;

        public bool IsBound => animator && weapon;
        public bool HasBothTargets => weapon && weapon.HasBothHandTargets;
        public float AppliedWeight => handWeight;
        public float RightHandPositionError => rightHandError;
        public float LeftHandPositionError => leftHandError;

        public void Bind(Animator targetAnimator, WeaponController targetWeapon)
        {
            animator = targetAnimator;
            weapon = targetWeapon;
            if (!animator || !animator.isHuman)
                throw new System.InvalidOperationException("WeaponHandIK requires the player's Humanoid Animator.");
            if (!weapon)
                throw new System.InvalidOperationException("WeaponHandIK could not find the first-person M4 WeaponController.");
            Debug.Log("SHOUTER_WEAPON_HAND_IK_BOUND right=" + (weapon.RightHandTarget ? weapon.RightHandTarget.name : "MISSING") +
                " left=" + (weapon.LeftHandTarget ? weapon.LeftHandTarget.name : "MISSING"));
        }

        private void Awake()
        {
            if (!animator) animator = GetComponent<Animator>();
            if (!weapon) weapon = UnityEngine.Object.FindFirstObjectByType<WeaponController>();
        }

        private void LateUpdate()
        {
            if (!animator || !weapon) return;
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightHandError = rightHand && weapon.RightHandTarget
                ? Vector3.Distance(rightHand.position, weapon.RightHandTarget.position) : -1f;
            leftHandError = leftHand && weapon.LeftHandTarget
                ? Vector3.Distance(leftHand.position, weapon.LeftHandTarget.position) : -1f;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (!animator || !weapon) return;

            Transform rightTarget = weapon.RightHandTarget;
            Transform leftTarget = weapon.LeftHandTarget;
            if (!rightTarget || !leftTarget)
            {
                if (!warnedMissingTargets)
                {
                    warnedMissingTargets = true;
                    Debug.LogWarning("SHOUTER_WEAPON_HAND_IK_TARGETS_MISSING right=" + (rightTarget != null) +
                        " left=" + (leftTarget != null));
                }
                SetHandWeight(AvatarIKGoal.RightHand, null, 0f);
                SetHandWeight(AvatarIKGoal.LeftHand, null, 0f);
                return;
            }

            SetHandWeight(AvatarIKGoal.RightHand, rightTarget, handWeight);
            SetHandWeight(AvatarIKGoal.LeftHand, leftTarget, handWeight);
            if (!reportedActive)
            {
                reportedActive = true;
                Debug.Log("SHOUTER_WEAPON_HAND_IK_ACTIVE right=" + rightTarget.name + " left=" + leftTarget.name);
            }
            ApplyElbowHint(AvatarIKHint.RightElbow, HumanBodyBones.RightUpperArm,
                HumanBodyBones.RightLowerArm, 1f);
            ApplyElbowHint(AvatarIKHint.LeftElbow, HumanBodyBones.LeftUpperArm,
                HumanBodyBones.LeftLowerArm, -1f);
        }

        private void SetHandWeight(AvatarIKGoal goal, Transform target, float weight)
        {
            animator.SetIKPositionWeight(goal, weight);
            animator.SetIKRotationWeight(goal, weight);
            if (!target || weight <= 0f) return;
            animator.SetIKPosition(goal, target.position);
            animator.SetIKRotation(goal, target.rotation);
        }

        private void ApplyElbowHint(AvatarIKHint hint, HumanBodyBones upperId,
            HumanBodyBones lowerId, float side)
        {
            Transform upper = animator.GetBoneTransform(upperId);
            Transform lower = animator.GetBoneTransform(lowerId);
            if (!upper || !lower) return;
            Vector3 position = lower.position + animator.transform.right * (side * 0.12f);
            animator.SetIKHintPositionWeight(hint, elbowHintWeight);
            animator.SetIKHintPosition(hint, position);
        }
    }
}
