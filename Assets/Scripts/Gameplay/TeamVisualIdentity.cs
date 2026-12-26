using UnityEngine;

namespace Shouter.Gameplay
{
    public enum CombatFaction
    {
        Friendly,
        Hostile
    }

    [DisallowMultipleComponent]
    public sealed class TeamVisualIdentity : MonoBehaviour
    {
        [SerializeField] private CombatFaction faction = CombatFaction.Hostile;
        [SerializeField] private Color friendlyColor = new Color(0.12f, 0.42f, 0.58f);
        [SerializeField] private Color hostileColor = new Color(0.62f, 0.19f, 0.12f);
        [SerializeField] private float headScale = 0.90f;

        public CombatFaction Faction => faction;

        public void Configure(Animator characterAnimator, CombatFaction team)
        {
            faction = team;
            if (!characterAnimator || !characterAnimator.isHuman)
                throw new System.ArgumentException("Team identity requires a valid Humanoid Animator.");

            var head = characterAnimator.GetBoneTransform(HumanBodyBones.Head);
            if (head)
                head.localScale = Vector3.Scale(head.localScale, new Vector3(headScale, 0.92f, headScale));

            Color markerColor = faction == CombatFaction.Friendly ? friendlyColor : hostileColor;
            CreateArmBand(characterAnimator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, markerColor, "Left");
            CreateArmBand(characterAnimator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, markerColor, "Right");
            Debug.Log("SHOUTER_TEAM_VISUAL faction=" + faction + " headScale=" + headScale.ToString("F2") + " markers=2");
        }

        private void CreateArmBand(Animator animator, HumanBodyBones upperId, HumanBodyBones lowerId, Color color, string side)
        {
            var upper = animator.GetBoneTransform(upperId);
            var lower = animator.GetBoneTransform(lowerId);
            if (!upper || !lower)
                throw new System.InvalidOperationException("Humanoid upper/lower arm bones are missing for " + side + " team marker.");

            Vector3 upperLocal = upper.InverseTransformPoint(upper.position);
            Vector3 lowerLocal = upper.InverseTransformPoint(lower.position);
            Vector3 armAxis = (lowerLocal - upperLocal).normalized;
            float armLength = Vector3.Distance(upper.position, lower.position);
            if (armLength < 0.12f)
                throw new System.InvalidOperationException("Humanoid " + side + " upper arm is too short for a team marker.");

            var marker = new GameObject("Team ID Armband " + side);
            marker.transform.SetParent(upper, false);
            marker.transform.localPosition = Vector3.Lerp(upperLocal, lowerLocal, 0.34f);
            marker.transform.localRotation = Quaternion.FromToRotation(Vector3.up, armAxis);

            float majorRadius = armLength * 0.19f;
            float tubeRadius = armLength * 0.045f;
            var meshFilter = marker.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = BuildRing(majorRadius, tubeRadius, 32, 8);
            var meshRenderer = marker.AddComponent<MeshRenderer>();
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            material.name = "Team ID " + faction + " - " + side;
            material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.18f);
            meshRenderer.sharedMaterial = material;
        }

        private static Mesh BuildRing(float majorRadius, float tubeRadius, int majorSegments, int tubeSegments)
        {
            var vertices = new Vector3[majorSegments * tubeSegments];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[majorSegments * tubeSegments * 6];
            for (int i = 0; i < majorSegments; i++)
            {
                float u = i * Mathf.PI * 2f / majorSegments;
                for (int j = 0; j < tubeSegments; j++)
                {
                    float v = j * Mathf.PI * 2f / tubeSegments;
                    int index = i * tubeSegments + j;
                    float ring = majorRadius + tubeRadius * Mathf.Cos(v);
                    vertices[index] = new Vector3(ring * Mathf.Cos(u), tubeRadius * Mathf.Sin(v), ring * Mathf.Sin(u));
                    normals[index] = new Vector3(Mathf.Cos(v) * Mathf.Cos(u), Mathf.Sin(v), Mathf.Cos(v) * Mathf.Sin(u)).normalized;
                    int nextI = (i + 1) % majorSegments;
                    int nextJ = (j + 1) % tubeSegments;
                    int a = index;
                    int b = nextI * tubeSegments + j;
                    int c = nextI * tubeSegments + nextJ;
                    int d = i * tubeSegments + nextJ;
                    int t = index * 6;
                    triangles[t] = a; triangles[t + 1] = b; triangles[t + 2] = c;
                    triangles[t + 3] = a; triangles[t + 4] = c; triangles[t + 5] = d;
                }
            }

            var mesh = new Mesh { name = "Low-poly tactical team armband" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
