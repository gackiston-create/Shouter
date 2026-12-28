using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shouter.Gameplay
{
    /// <summary>
    /// Builds a lightweight, humanoid-bone ragdoll that stays kinematic until death.
    /// All body parts remain at their authored scale; only bone rigidbodies move.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HumanoidRagdoll : MonoBehaviour
    {
        private Animator animator;
        private readonly List<Rigidbody> bodies = new List<Rigidbody>(18);
        private readonly List<Collider> colliders = new List<Collider>(18);
        private bool built;
        private bool active;

        public bool IsBuilt => built;
        public bool IsActive => active;
        public int BodyCount => bodies.Count;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            Build();
        }

        private void Build()
        {
            if (built) return;
            if (!animator || !animator.isHuman || !animator.avatar || !animator.avatar.isHuman)
            {
                Debug.LogWarning("SHOUTER_RAGDOLL_UNAVAILABLE: a valid Humanoid Animator is required.");
                return;
            }

            AddSegment(HumanBodyBones.Hips, HumanBodyBones.Spine, 7.0f, 0.15f);
            AddSegment(HumanBodyBones.Spine, HumanBodyBones.Chest, 5.0f, 0.13f);
            AddSegment(HumanBodyBones.Chest, HumanBodyBones.Neck, 4.0f, 0.14f);
            AddSphere(HumanBodyBones.Head, 3.5f, 0.105f);

            AddSegment(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 2.0f, 0.065f);
            AddSegment(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 1.2f, 0.05f);
            AddSphere(HumanBodyBones.LeftHand, 0.45f, 0.045f);
            AddSegment(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 2.0f, 0.065f);
            AddSegment(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1.2f, 0.05f);
            AddSphere(HumanBodyBones.RightHand, 0.45f, 0.045f);

            AddSegment(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 7.0f, 0.09f);
            AddSegment(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 3.5f, 0.065f);
            AddSphere(HumanBodyBones.LeftFoot, 0.8f, 0.07f);
            AddSegment(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 7.0f, 0.09f);
            AddSegment(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 3.5f, 0.065f);
            AddSphere(HumanBodyBones.RightFoot, 0.8f, 0.07f);

            for (int i = 0; i < bodies.Count; i++)
            {
                Rigidbody body = bodies[i];
                Transform parent = body.transform.parent;
                while (parent && !parent.GetComponent<Rigidbody>()) parent = parent.parent;
                Rigidbody connected = parent ? parent.GetComponent<Rigidbody>() : null;
                if (!connected) continue;

                var joint = body.gameObject.AddComponent<CharacterJoint>();
                joint.connectedBody = connected;
                joint.autoConfigureConnectedAnchor = false;
                joint.anchor = Vector3.zero;
                joint.connectedAnchor = connected.transform.InverseTransformPoint(body.transform.position);
                joint.enableProjection = true;
                joint.projectionDistance = 0.08f;
                joint.projectionAngle = 12f;
                joint.enablePreprocessing = true;
                joint.swing1Limit = new SoftJointLimit { limit = 32f };
                joint.swing2Limit = new SoftJointLimit { limit = 24f };
                joint.lowTwistLimit = new SoftJointLimit { limit = -18f };
                joint.highTwistLimit = new SoftJointLimit { limit = 18f };
            }

            // Keep the entire rig dormant while the Animator owns the pose.
            foreach (Rigidbody body in bodies)
            {
                body.isKinematic = true;
                body.useGravity = false;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            }
            // Do not let dormant ragdoll shapes interfere with locomotion or AI navigation.
            foreach (Collider collider in colliders)
                if (collider) collider.enabled = false;
            built = bodies.Count >= 10;
            Debug.Log("SHOUTER_RAGDOLL_BUILT bodies=" + bodies.Count + " ready=" + built);
        }

        private Transform Bone(HumanBodyBones id)
        {
            return animator ? animator.GetBoneTransform(id) : null;
        }

        private Rigidbody EnsureBody(Transform bone, float mass)
        {
            if (!bone) return null;
            Rigidbody body = bone.GetComponent<Rigidbody>();
            if (!body) body = bone.gameObject.AddComponent<Rigidbody>();
            body.mass = mass;
            body.drag = 0.05f;
            body.angularDrag = 0.08f;
            body.useGravity = false;
            body.isKinematic = true;
            if (!bodies.Contains(body)) bodies.Add(body);
            return body;
        }

        private void AddSegment(HumanBodyBones fromId, HumanBodyBones toId, float mass, float radius)
        {
            Transform from = Bone(fromId);
            Transform to = Bone(toId);
            if (!from || !to || (to.position - from.position).sqrMagnitude < 0.0001f) return;
            Rigidbody body = EnsureBody(from, mass);
            if (!body) return;
            Vector3 localEnd = from.InverseTransformPoint(to.position);
            float length = localEnd.magnitude;
            Vector3 axis = localEnd.normalized;
            var capsule = from.GetComponent<CapsuleCollider>();
            if (!capsule) capsule = from.gameObject.AddComponent<CapsuleCollider>();
            capsule.direction = Mathf.Abs(axis.x) > Mathf.Abs(axis.y)
                ? (Mathf.Abs(axis.x) > Mathf.Abs(axis.z) ? 0 : 2)
                : (Mathf.Abs(axis.y) > Mathf.Abs(axis.z) ? 1 : 2);
            capsule.center = localEnd * 0.5f;
            capsule.radius = radius;
            capsule.height = Mathf.Max(length + radius * 2f, radius * 2.2f);
            capsule.isTrigger = false;
            if (!colliders.Contains(capsule)) colliders.Add(capsule);
        }

        private void AddSphere(HumanBodyBones id, float mass, float radius)
        {
            Transform bone = Bone(id);
            if (!bone) return;
            EnsureBody(bone, mass);
            var sphere = bone.GetComponent<SphereCollider>();
            if (!sphere) sphere = bone.gameObject.AddComponent<SphereCollider>();
            sphere.center = Vector3.zero;
            sphere.radius = radius;
            sphere.isTrigger = false;
            if (!colliders.Contains(sphere)) colliders.Add(sphere);
        }

        public void Activate(Vector3 impactPoint, Vector3 impactForce)
        {
            if (!built) Build();
            if (!built || active) return;
            active = true;
            if (animator) animator.enabled = false;
            foreach (Collider collider in colliders)
                if (collider) collider.enabled = true;
            foreach (Rigidbody body in bodies)
            {
                if (!body) continue;
                body.isKinematic = false;
                body.useGravity = true;
            }

            Rigidbody nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (Rigidbody body in bodies)
            {
                float distance = (body.worldCenterOfMass - impactPoint).sqrMagnitude;
                if (distance < nearestDistance) { nearestDistance = distance; nearest = body; }
            }
            if (nearest && impactForce.sqrMagnitude > 0.001f)
                nearest.AddForceAtPosition(impactForce, impactPoint, ForceMode.Impulse);
            Debug.Log("SHOUTER_RAGDOLL_ACTIVATED bodies=" + bodies.Count);
        }
    }
}
