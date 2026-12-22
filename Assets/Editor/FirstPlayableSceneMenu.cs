#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Shouter.Editor
{
    public static class FirstPlayableSceneMenu
    {
        [MenuItem("Shouter/Create First Playable Scene")]
        public static void CreateScene()
        {
            ShouterBuild.CreateFirstPlayableScene();
            Debug.Log("Shouter scene is ready. Press Play to explore and scan all markers.");
        }
    }
}
#endif
