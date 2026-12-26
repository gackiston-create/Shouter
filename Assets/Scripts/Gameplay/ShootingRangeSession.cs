using System.Collections.Generic;
using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class ShootingRangeSession : MonoBehaviour
    {
        private readonly List<GameObject> targets = new List<GameObject>(12);
        private FirstPersonExplorer player;
        private GameObject hostile;
        private Vector3 savedPosition;
        private Quaternion savedRotation;
        private static Material sharedTargetMaterial;
        public bool IsActive { get; private set; }
        public int TargetCount => targets.Count;
        private void Awake() { player = GetComponent<FirstPersonExplorer>(); }

        public static void BeginForPlayer()
        {
            var player = FindFirstObjectByType<FirstPersonExplorer>();
            var session = player ? player.GetComponent<ShootingRangeSession>() : null;
            if (!session) { Debug.LogError("SHOUTER_RANGE_TEST_BLOCKED: session missing"); return; }
            session.Begin();
        }

        public void Begin()
        {
            if (IsActive || !player) return;
            savedPosition = player.transform.position;
            savedRotation = player.transform.rotation;
            var enemy = FindFirstObjectByType<CombatTarget>();
            if (enemy && !enemy.transform.IsChildOf(player.transform))
            {
                hostile = enemy.gameObject;
                hostile.SetActive(false);
            }
            Vector3 origin = player.transform.position;
            Vector3 forward = player.transform.forward;
            Vector3 right = player.transform.right;
            float[] distances = { 8f, 12f, 16f, 20f };
            float[] offsets = { -4.5f, -1.5f, 1.5f, 4.5f };
            for (int i = 0; i < 8; i++)
            {
                int row = i / 2;
                float x = offsets[(i + row) % offsets.Length];
                float z = distances[row] + (i % 2) * 1.2f;
                SpawnTarget(origin + forward * z + right * x + Vector3.up * 0.9f, false, i);
            }
            for (int i = 0; i < 4; i++)
                SpawnTarget(origin + forward * (10f + i * 7f) + right * offsets[i] + Vector3.up * 0.9f, true, i);
            IsActive = true;
            TouchHudLayout.CloseEditor();
            Debug.Log("SHOUTER_RANGE_TEST_ENTERED static=8 moving=4 layout=preserved");
        }

        private void SpawnTarget(Vector3 position, bool moving, int index)
        {
            var target = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            target.name = moving ? "Range Moving Target " + (index + 1) : "Range Static Target " + (index + 1);
            target.transform.position = position;
            target.transform.localScale = new Vector3(0.32f, 0.82f, 0.32f);
            if (!sharedTargetMaterial)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (!shader) throw new System.InvalidOperationException("No supported shooting-range shader.");
                sharedTargetMaterial = new Material(shader) { name = "Shouter Range Target - Matte Amber" };
                sharedTargetMaterial.color = new Color(0.82f, 0.56f, 0.22f, 1f);
                if (sharedTargetMaterial.HasProperty("_Metallic")) sharedTargetMaterial.SetFloat("_Metallic", 0f);
                if (sharedTargetMaterial.HasProperty("_Smoothness")) sharedTargetMaterial.SetFloat("_Smoothness", 0.24f);
            }
            target.GetComponent<Renderer>().sharedMaterial = sharedTargetMaterial;
            target.AddComponent<CombatTarget>();
            if (moving) target.AddComponent<ShootingRangeTargetMotion>().Configure(position, 1.35f, 0.8f + index * 0.12f, index * 1.1f);
            targets.Add(target);
        }

        public void ReturnToEditor()
        {
            if (!IsActive) return;
            foreach (GameObject target in targets) if (target) Destroy(target);
            targets.Clear();
            if (hostile) hostile.SetActive(true);
            hostile = null;
            if (player)
            {
                player.transform.SetPositionAndRotation(savedPosition, savedRotation);
                player.SetMoveInput(Vector2.zero);
            }
            IsActive = false;
            TouchHudLayout.ToggleEditor();
            Debug.Log("SHOUTER_RANGE_TEST_RETURNED editor=restored layout=preserved");
        }
    }
}