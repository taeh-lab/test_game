#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace LastForge.SetupSmoke.Tests
{
    public class P2PlayTests
    {
        Component controller;
        void Call(string name,object arg){controller.GetType().GetMethod(name).Invoke(controller,new[]{arg});}
        [UnitySetUp] public IEnumerator Load()
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/Merchant/Scenes/Atmosphere/P2_Atmosphere.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;yield return null;
            controller=GameObject.Find("P2_Environment").GetComponent("P2Atmosphere");Assert.IsNotNull(controller);Call("SetSound",false);
        }
        [UnityTest] public IEnumerator WeatherTogglesIndependentlyAndOffClearsParticles()
        {
            Call("SetRain",true);Call("SetFog",true);Call("SetSnow",false);yield return null;
            var rain=GameObject.Find("Rain").GetComponent<ParticleSystem>();var fog=GameObject.Find("Fog").GetComponent<ParticleSystem>();var snow=GameObject.Find("Snow").GetComponent<ParticleSystem>();
            Assert.IsTrue(rain.isPlaying);Assert.IsTrue(fog.isPlaying);Assert.IsFalse(snow.isPlaying);
            Call("SetRain",false);yield return null;
            Assert.IsFalse(rain.isPlaying);Assert.AreEqual(0,rain.particleCount);Assert.IsTrue(fog.isPlaying);
            Call("SetSnow",true);Call("SetNight",true);yield return null;
            Assert.IsTrue(snow.isPlaying);Assert.IsTrue(fog.isPlaying);Assert.IsFalse(rain.isPlaying);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator PopulationUsesFixedPoolAndWindowMask()
        {
            var pool=GameObject.Find("Walker Pool").transform;
            Call("SetPopulation",20);Call("SetWalkers",true);yield return null;
            int active=0;foreach(Transform t in pool)if(t.gameObject.activeSelf)active++;Assert.AreEqual(20,active);
            Call("SetWalkers",false);yield return null;foreach(Transform t in pool)Assert.IsFalse(t.gameObject.activeSelf);
            Call("SetPopulation",200);Call("SetWalkers",true);yield return null;Assert.AreEqual(20,pool.childCount);
            foreach(var r in pool.GetComponentsInChildren<SpriteRenderer>(true))Assert.AreEqual(SpriteMaskInteraction.VisibleInsideMask,r.maskInteraction);
            foreach(var ps in GameObject.Find("P2_Environment").GetComponentsInChildren<ParticleSystem>())Assert.LessOrEqual(ps.particleCount,ps.main.maxParticles);
        }
        [UnityTest] public IEnumerator NightLightAndAmbienceAreIndependentOfWeather()
        {
            Call("SetRain",true);Call("SetNight",false);yield return new WaitForSecondsRealtime(1.4f);
            var global=GameObject.Find("Interior Day Night").GetComponent("Light2D");
            float day=(float)global.GetType().GetProperty("intensity").GetValue(global);
            Call("SetNight",true);yield return new WaitForSecondsRealtime(1.4f);
            float night=(float)global.GetType().GetProperty("intensity").GetValue(global);
            Assert.Greater(day,night+.3f);Assert.IsTrue(GameObject.Find("Rain").GetComponent<ParticleSystem>().isPlaying);
            Call("SetSound",false);foreach(var source in GameObject.Find("P2_Environment").GetComponentsInChildren<AudioSource>())Assert.IsTrue(source.mute);
            Call("SetSound",true);yield return null;Assert.IsTrue(GameObject.Find("Rain Ambience").GetComponent<AudioSource>().isPlaying);
            foreach(var source in GameObject.Find("P2_Environment").GetComponentsInChildren<AudioSource>())Assert.IsFalse(source.mute);
            Call("SetSound",false);LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator ReviewButtonsDriveTheirBoundControls()
        {
            bool before=(bool)controller.GetType().GetField("rain").GetValue(controller);
            Component button=null;foreach(var c in GameObject.Find("Toggle RAIN").GetComponents<Component>())if(c.GetType().FullName=="UnityEngine.UI.Button")button=c;
            Assert.IsNotNull(button);var click=(UnityEvent)button.GetType().GetProperty("onClick").GetValue(button);click.Invoke();yield return null;
            Assert.AreEqual(!before,(bool)controller.GetType().GetField("rain").GetValue(controller));
        }
    }
}
#endif
