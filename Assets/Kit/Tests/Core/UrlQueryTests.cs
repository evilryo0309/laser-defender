using Kit;
using NUnit.Framework;

public class UrlQueryTests
{
    [TestCase("https://example.com/play/?lang=en", "en")]
    [TestCase("https://example.com/play/?probe&lang=en#top", "en")]
    [TestCase("https://example.com/play/?slang=en", null)]
    [TestCase("https://example.com/play/", null)]
    [TestCase("", null)]
    public void ItReadsOneValue(string url, string expected) => Assert.That(UrlQuery.Value(url, "lang"), Is.EqualTo(expected));

    [Test]
    public void ANameWithoutAValueIsThereButEmpty() => Assert.That(UrlQuery.Value("https://example.com/?probe", "probe"), Is.EqualTo(""));
}
