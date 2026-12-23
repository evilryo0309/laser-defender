using NUnit.Framework;
using UnityEditor;

public class WebBuilderTests
{
    [Test]
    public void StaticHostSettingsRunWithoutServerHeadersOrSplashScreen()
    {
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.SplashScreen.show = true;

        WebBuilder.ApplyStaticHostSettings();

        Assert.That(PlayerSettings.WebGL.decompressionFallback, Is.True);
        Assert.That(PlayerSettings.SplashScreen.show, Is.False, "The licence kept the splash screen on.");
    }
}
