using System.Collections.Generic;
using System.Linq;
using LaserDefender;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Nothing in the scene, or in any look, waits for an asset that was never assigned.</summary>
public class SceneTests
{
    private static readonly string[] Looks = AssetDatabase.FindAssets("t:Look").Select(AssetDatabase.GUIDToAssetPath).ToArray();

    [Test]
    public void TheSceneInTheBuildHasALookAndAShader()
    {
        var path = EditorBuildSettings.scenes.Single(scene => scene.enabled).path;
        var scene = EditorSceneManager.OpenScene(path);
        var game = scene.GetRootGameObjects().Select(root => root.GetComponent<Game>()).Single();

        Assert.That(MissingIn(game), Is.Empty);
    }

    [TestCaseSource(nameof(Looks))]
    public void ALookHasAllItsAssets(string path) => Assert.That(MissingIn(AssetDatabase.LoadAssetAtPath<Look>(path)), Is.Empty);

    private static string[] MissingIn(Object asset)
    {
        var missing = new List<string>();
        var property = new SerializedObject(asset).GetIterator();
        while (property.NextVisible(true))
            if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null) missing.Add(property.name);
        return missing.ToArray();
    }
}
