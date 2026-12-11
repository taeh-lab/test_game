using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace LastForge.SetupSmoke.Tests
{
    public class LifecycleTests
    {
        [UnityTest]
        public IEnumerator AttachedScriptRunsAndObjectCanBeDestroyed()
        {
            var go = new GameObject("PlaySmoke");
            var marker = go.AddComponent<SmokeMarker>();
            yield return null;
            yield return null;
            Assert.Greater(marker.Frames, 0);
            Object.Destroy(go);
            yield return null;
            Assert.IsTrue(go == null);
        }
    }
}
