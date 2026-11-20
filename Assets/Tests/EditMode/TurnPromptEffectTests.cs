using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class TurnPromptEffectTests
{
    [Test]
    public void LegacyPromptPrefab_AddingEffectProvidesCanvasGroup()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameRes/UI/TurnEndPrompt.prefab");
        Assert.IsNotNull(prefab);
        var instance = Object.Instantiate(prefab);
        try
        {
            instance.AddComponent<TurnPromptEffect>();
            Assert.IsNotNull(instance.GetComponent<CanvasGroup>());
        }
        finally { Object.DestroyImmediate(instance); }
    }

    [Test]
    public void ExistingCanvasGroup_IsReusedWhenEffectIsAdded()
    {
        var instance = new GameObject("ReusedPrompt", typeof(RectTransform), typeof(CanvasGroup));
        try
        {
            var group = instance.GetComponent<CanvasGroup>();
            instance.AddComponent<TurnPromptEffect>();
            Assert.AreSame(group, instance.GetComponent<CanvasGroup>());
            Assert.AreEqual(1, instance.GetComponents<CanvasGroup>().Length);
        }
        finally { Object.DestroyImmediate(instance); }
    }
}
