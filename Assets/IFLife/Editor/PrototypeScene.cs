#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace IFLife.Editor
{
    public static class PrototypeScene
    {
        [MenuItem("IF LIFE/Create Multiplayer Prototype Scene")]
        public static void Create()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("IF LIFE Session",typeof(LifeSession),typeof(PrototypeUI));
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/IFLifePrototype.unity");
        }
    }
}
#endif
