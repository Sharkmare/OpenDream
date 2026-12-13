using NUnit.Framework;
using OpenDreamClient.Interface.Html;
using Robust.Shared.Utility;

namespace Content.Tests;

[TestFixture]
public sealed class HtmlParserTests : ContentUnitTest {
    private static string ParseToMarkup(string html) {
        var message = new FormattedMessage();
        HtmlParser.Parse(html, message);
        return message.ToMarkup();
    }

    [Test]
    public void ClosingTagWithNoOpenTagIsIgnored() {
        Assert.That(ParseToMarkup("plain </span> after"), Is.EqualTo("plain  after"));
        Assert.That(ParseToMarkup("<b>before</a>after</b> tail"), Is.EqualTo("[b]beforeafter[/b] tail"));
    }

    [Test]
    public void ClosingAnOuterTagClosesTheInnerTags() {
        Assert.That(ParseToMarkup("<b>bold <i>both</b> after"), Is.EqualTo("[b]bold [i]both[/i][/b] after"));
    }
}
