#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace LastForge.SetupSmoke.Tests
{
    public class P1PlayTests
    {
        [UnityTest] public IEnumerator EmptyShopLoadsWithoutGameplayOrMissingReferences()
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/Merchant/Scenes/Shop/P1_EmptyShop.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;yield return null;
            Assert.IsNotNull(GameObject.Find("P1_EmptyShop"));
            Assert.IsNotNull(Camera.main);Assert.IsTrue(Camera.main.orthographic);
            Assert.Greater(Object.FindObjectsByType<SpriteRenderer>().Length,100);
            Assert.AreEqual(1,Object.FindObjectsByType<Canvas>().Length);
            Assert.IsNotNull(GameObject.Find("Ledger Book").GetComponent<SpriteRenderer>().sprite);
            Assert.IsNotNull(GameObject.Find("Folded Document").GetComponent<SpriteRenderer>().sprite);
            Assert.IsNotNull(GameObject.Find("Window Opening Mask").GetComponent<SpriteMask>().sprite);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
#endif
