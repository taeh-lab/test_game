using System;
using NUnit.Framework;
using UnityEngine;
namespace LastForge.SetupSmoke.Tests
{
    public class PackContractTests
    {
        static Type Find(string name) {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) {
                var t = a.GetType(name); if (t != null) return t;
            }
            throw new Exception("Missing pack type: " + name);
        }
        [Test]
        public void RewardAndDuplicateSettlementFollowManual() {
            var rules = Find("MerchantFramework.MerchantRules");
            var stateType = Find("MerchantFramework.MerchantState");
            var state = Activator.CreateInstance(stateType);
            Assert.AreEqual(33, rules.GetMethod("Reward").Invoke(null, new object[]{12,8400,5,3,0,0}));
            Assert.AreEqual(42, rules.GetMethod("Reward").Invoke(null, new object[]{12,8400,5,3,0,30}));
            var args = new object[]{state,"p0-unique-run",12,8400,5,3};
            Assert.AreEqual(true, rules.GetMethod("Claim").Invoke(null, args));
            Assert.AreEqual(false, rules.GetMethod("Claim").Invoke(null, args));
            Assert.AreEqual(33, stateType.GetField("points").GetValue(state));
        }
        [Test]
        public void InvalidRecipeLeavesBothQuantitiesUnchanged() {
            var stateType = Find("Merchant.Rules.ItemState");
            var recipeType = Find("Merchant.Rules.Recipe");
            var a = Activator.CreateInstance(stateType); var b = Activator.CreateInstance(stateType);
            stateType.GetField("definitionId").SetValue(a,"wrong");
            stateType.GetField("definitionId").SetValue(b,"ruby");
            var recipe = ScriptableObject.CreateInstance(recipeType);
            try {
                recipeType.GetField("inputA").SetValue(recipe,"sword");
                recipeType.GetField("inputB").SetValue(recipe,"ruby");
                recipeType.GetField("output").SetValue(recipe,"ruby_sword");
                var args = new object[]{a,b,null};
                Assert.AreEqual(false,recipeType.GetMethod("TryApply").Invoke(recipe,args));
                Assert.AreEqual(1,stateType.GetField("quantity").GetValue(a));
                Assert.AreEqual(1,stateType.GetField("quantity").GetValue(b));
                Assert.IsNull(args[2]);
            } finally { UnityEngine.Object.DestroyImmediate(recipe); }
        }
    }
}
