using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace LastForge.SetupSmoke.Tests
{
    public class P1SceneTests
    {
        const string ScenePath="Assets/Merchant/Scenes/Shop/P1_EmptyShop.unity";
        [SetUp] public void Load() { EditorSceneManager.OpenScene(ScenePath); }
        [Test] public void LayersCameraAndReservedAnchorsArePresent()
        {
            var root=GameObject.Find("P1_EmptyShop"); Assert.IsNotNull(root);
            string[] layers={"Sky","Far","Street","Walkers","WeatherOutside","Window","Customer","Counter","Items","Effects","UI"};
            int previous=int.MinValue;
            foreach(var name in layers) {
                Assert.IsNotNull(root.transform.Find(name));
                int order=SortingLayer.GetLayerValueFromName(name); Assert.Greater(order,previous,name); previous=order;
            }
            Assert.IsTrue(Camera.main.orthographic);
            Assert.IsNotNull(GameObject.Find("CustomerAnchor")); Assert.IsNotNull(GameObject.Find("TradeAnchor"));
            Assert.IsNotNull(GameObject.Find("DocumentAnchor"));
            var canvas=GameObject.Find("Shop Canvas").GetComponent<Canvas>();
            Assert.AreEqual("UI",canvas.sortingLayerName); Assert.AreSame(Camera.main,canvas.worldCamera);
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
                Assert.AreEqual(0,GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject),t.name);
        }
        [Test] public void ReplacingArtworkPreservesPlacementAndDimensions()
        {
            var book=GameObject.Find("Ledger Book").GetComponent<SpriteRenderer>();
            var old=book.sprite; var position=book.transform.position; var size=book.size;
            var replacement=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/MerchantUI/book_open.png");
            Assert.IsNotNull(replacement); Assert.AreNotSame(old,replacement);
            try {
                book.sprite=replacement;
                Assert.AreSame(replacement,book.sprite); Assert.AreEqual(position,book.transform.position);
                Assert.AreEqual(size,book.size); Assert.AreEqual(SpriteDrawMode.Sliced,book.drawMode);
                Assert.IsNotNull(GameObject.Find("TradeAnchor"));
            } finally {book.sprite=old;}
        }
        [TestCase(1280,720)] [TestCase(1920,1080)] [TestCase(2560,1440)] [TestCase(1024,768)]
        public void CameraFramingRetainsDesignAspect(int width,int height)
        {
            var camera=Camera.main;var previous=camera.targetTexture; var originalRect=camera.rect;
            var target=new RenderTexture(width,height,24);
            try {
                camera.targetTexture=target;
                foreach(var component in camera.GetComponents<MonoBehaviour>())
                    if(component.GetType().FullName=="LastForge.P1.P1CameraFraming") component.GetType().GetMethod("Apply").Invoke(component,null);
                var rect=camera.rect;
                Assert.That(width*rect.width/(height*rect.height),Is.EqualTo(16f/9f).Within(.001f));
                Assert.That(rect.xMin,Is.GreaterThanOrEqualTo(0));Assert.That(rect.yMin,Is.GreaterThanOrEqualTo(0));
                Assert.That(rect.xMax,Is.LessThanOrEqualTo(1));Assert.That(rect.yMax,Is.LessThanOrEqualTo(1));
            } finally {camera.targetTexture=previous;camera.rect=originalRect;Object.DestroyImmediate(target);}
        }
    }
}
