using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEditor;
namespace LastForge.SetupSmoke.Tests
{
    public class P2SceneTests
    {
        const string Path="Assets/Merchant/Scenes/Atmosphere/P2_Atmosphere.unity";
        class Geometry {public Vector3 position,scale;public Quaternion rotation;public Vector2 size;}
        static string Key(Transform t,Transform root){return t==root?"":Key(t.parent,root)+"/"+t.name;}
        [Test] public void ApprovedP1SpriteLayoutIsUnchanged()
        {
            EditorSceneManager.OpenScene("Assets/Merchant/Scenes/Shop/P1_EmptyShop.unity");
            var first=GameObject.Find("P1_EmptyShop").transform;var saved=new Dictionary<string,Geometry>();
            foreach(var r in first.GetComponentsInChildren<SpriteRenderer>(true)) saved[Key(r.transform,first)]=new Geometry{position=r.transform.localPosition,rotation=r.transform.localRotation,scale=r.transform.localScale,size=r.size};
            EditorSceneManager.OpenScene(Path);var root=GameObject.Find("P1_EmptyShop").transform;
            var current=root.GetComponentsInChildren<SpriteRenderer>(true);Assert.AreEqual(saved.Count,current.Length);
            foreach(var r in current){var original=saved[Key(r.transform,root)];Assert.AreEqual(original.position,r.transform.localPosition,r.name);Assert.AreEqual(original.scale,r.transform.localScale,r.name);Assert.AreEqual(original.rotation,r.transform.localRotation,r.name);Assert.AreEqual(original.size,r.size,r.name);}
        }
        [Test] public void WeatherPoolLightsAndAudioHaveBoundedReferences()
        {
            EditorSceneManager.OpenScene(Path);
            foreach(var name in new[]{"Rain","Snow","Fog"}) {
                var ps=GameObject.Find(name).GetComponent<ParticleSystem>();Assert.IsNotNull(ps);Assert.LessOrEqual(ps.main.maxParticles,220);
                Assert.AreEqual(SpriteMaskInteraction.VisibleInsideMask,ps.GetComponent<ParticleSystemRenderer>().maskInteraction);
            }
            var pool=GameObject.Find("Walker Pool");Assert.AreEqual(20,pool.transform.childCount);
            foreach(var r in pool.GetComponentsInChildren<SpriteRenderer>(true))Assert.AreEqual(SpriteMaskInteraction.VisibleInsideMask,r.maskInteraction);
            var sources=GameObject.Find("P2_Environment").GetComponentsInChildren<AudioSource>(true);Assert.AreEqual(5,sources.Length);
            foreach(var source in sources){Assert.IsNotNull(source.clip);Assert.IsTrue(source.loop);Assert.AreEqual(0,source.spatialBlend);}
            Assert.That(GameObject.Find("Counter Front").GetComponent<SpriteRenderer>().sharedMaterial.shader.name,Does.Contain("Sprite-Lit"));
            Assert.IsNotNull(GameObject.Find("Interior Day Night"));Assert.IsNotNull(GameObject.Find("Lantern Light"));
            var serialized=new SerializedObject(GameObject.Find("Interior Day Night").GetComponent("Light2D"));
            var layers=serialized.FindProperty("m_ApplyToSortingLayers");var ids=new HashSet<int>();
            for(int i=0;i<layers.arraySize;i++)ids.Add(layers.GetArrayElementAtIndex(i).intValue);
            foreach(var name in new[]{"Far","Street","Walkers","Window","Counter","Items"})Assert.IsTrue(ids.Contains(SortingLayer.NameToID(name)),"Unlit scene layer: "+name);
        }
    }
}
