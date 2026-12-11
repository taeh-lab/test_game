using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
namespace LastForge.SetupSmoke.Tests
{
    public class ScenePersistenceTests
    {
        [Test]
        public void SavedSmokeSceneRestoresThreeMovedObjectsAndScripts()
        {
            const string path = "Assets/Merchant/Tests/SetupSmoke/TestPersistence.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            for (int i = 0; i < 3; i++) {
                var go = new GameObject("Persistence_" + i);
                go.transform.position = new Vector3(i, 2, 3);
                go.AddComponent<SmokeMarker>().Frames = 17;
            }
            Assert.IsTrue(EditorSceneManager.SaveScene(scene, path));
            scene = EditorSceneManager.OpenScene(path);
            Assert.AreEqual(3, scene.GetRootGameObjects().Length);
            for (int i = 0; i < 3; i++) {
                var go = GameObject.Find("Persistence_" + i);
                Assert.AreEqual(new Vector3(i, 2, 3), go.transform.position);
                Assert.AreEqual(17, go.GetComponent<SmokeMarker>().Frames);
            }
        }
    }
}
