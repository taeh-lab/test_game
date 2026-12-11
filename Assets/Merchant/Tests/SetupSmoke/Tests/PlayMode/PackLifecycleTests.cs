using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace LastForge.SetupSmoke.Tests
{
    public class PackLifecycleTests
    {
        [UnityTest]
        public IEnumerator Imported2DComponentsRunWithCurrentInputSystem() {
            var names = new[]{"Shop2D.M06_LayerEnvironment.LayerMotion","Shop2D.M07_WeatherAtmosphere.WeatherRig","Shop2D.M08_CharacterMotion.WalkerMotion","Shop2D.M09_ObjectInteraction.DragItem2D","Shop2D.M10_SceneTemplate.SceneProfile"};
            var objects = new GameObject[names.Length];
            for(int i=0;i<names.Length;i++) {
                Type type=null;
                foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies()) { type=assembly.GetType(names[i]); if(type!=null) break; }
                Assert.IsNotNull(type,names[i]);
                objects[i]=new GameObject("PackPlay_"+i);
                Assert.IsNotNull(objects[i].AddComponent(type));
            }
            yield return null; yield return null;
            foreach(var go in objects) UnityEngine.Object.Destroy(go);
            yield return null;
        }
    }
}
