using AgenticUI.Web.Formatting;
using Microsoft.AspNetCore.Components.AI;

namespace AgenticUI.Web.Tests.Formatting;

public class MarkdownRichTextParserTests
{
    [Theory]
    [InlineData("**bold")]
    [InlineData("*italic")]
    [InlineData("~~strike")]
    [InlineData("`code")]
    [InlineData("[label")]
    [InlineData("[label](https")]
    [InlineData("![alt](/image.png")]
    public void UnclosedInlineMarker_StaysLiteralText(string markdown)
    {
        var paragraph = Assert.IsType<ParagraphNode>(Assert.Single(MarkdownRichTextParser.Parse(markdown)));

        Assert.All(paragraph.Children, child => Assert.IsType<TextNode>(child));
        Assert.Equal(markdown, TextOf(paragraph));
    }

    [Fact]
    public void ClosedInlineMarkers_ProduceMatchingNodes()
    {
        var paragraph = ParseParagraph("**b** *i* ~~s~~ `c`");

        Assert.Equal("b", TextOf(Assert.Single(paragraph.Children.OfType<StrongNode>())));
        Assert.Equal("i", TextOf(Assert.Single(paragraph.Children.OfType<EmphasisNode>())));
        Assert.Equal("s", TextOf(Assert.Single(paragraph.Children.OfType<StrikethroughNode>())));
        Assert.Equal("c", Assert.Single(paragraph.Children.OfType<InlineCodeNode>()).Code);
    }

    [Fact]
    public void UnclosedCodeFence_KeepsRemainingLinesAsCode()
    {
        var block = Assert.IsType<CodeBlockNode>(Assert.Single(
            MarkdownRichTextParser.Parse("```csharp\nvar x = 1;\n\n- not a list")));

        Assert.Equal("csharp", block.Language);
        Assert.Equal("var x = 1;\n\n- not a list", block.Code);
    }

    [Fact]
    public void EveryStreamingPrefix_ParsesWithoutThrowing()
    {
        const string markdown =
            "# Title\n\n> **quote**\n\n1. [a](https://example.com)\n2. `b`\n\n- [x] done\n\n```cs\ncode\n```\n---\n![i](/i.png)";

        for (var length = 0; length <= markdown.Length; length++)
        {
            Assert.NotNull(MarkdownRichTextParser.Parse(markdown[..length]));
        }
    }

    [Theory]
    [InlineData("- one\n- two")]
    [InlineData("* one\n* two")]
    public void UnorderedList_ContainsEachItem(string markdown)
    {
        var list = ParseList(markdown);

        Assert.False(list.Ordered);
        Assert.Equal(["one", "two"], list.Children.Select(TextOf));
    }

    [Fact]
    public void OrderedList_PreservesStartNumber()
    {
        var list = ParseList("3. three\n4. four");

        Assert.True(list.Ordered);
        Assert.Equal(3, list.Start);
        Assert.Equal(["three", "four"], list.Children.Select(TextOf));
    }

    [Fact]
    public void TaskList_SetsCheckedState()
    {
        var list = ParseList("- [ ] todo\n- [X] done\n- plain");

        Assert.Equal([false, true, null], list.Children.Cast<ListItemNode>().Select(item => item.Checked));
        Assert.Equal(["todo", "done", "plain"], list.Children.Select(TextOf));
    }

    [Fact]
    public void ChangingListKind_StartsNewList()
    {
        var nodes = MarkdownRichTextParser.Parse("- bullet\n1. number");

        Assert.Equal([false, true], nodes.Cast<ListNode>().Select(list => list.Ordered));
    }

    [Fact]
    public void Link_ParsesFormattedLabelAndDestination()
    {
        var link = ParseLink("[**docs**](https://example.com/a?b=c)");

        Assert.Equal("https://example.com/a?b=c", link.Url);
        Assert.IsType<StrongNode>(Assert.Single(link.Children));
        Assert.Equal("docs", TextOf(link));
    }

    [Fact]
    public void Image_ParsesAltAndDestination()
    {
        var image = Assert.IsType<ImageNode>(Assert.Single(ParseParagraph("![a cat](/cat.png)").Children));

        Assert.Equal("/cat.png", image.Url);
        Assert.Equal("a cat", image.Alt);
    }

    [Theory]
    [InlineData(".")]
    [InlineData(",")]
    [InlineData(";")]
    [InlineData(":")]
    [InlineData("!")]
    [InlineData("?")]
    [InlineData("?!.")]
    public void AutomaticLink_ExcludesTrailingPunctuation(string punctuation)
    {
        var paragraph = ParseParagraph($"See https://example.com/a.b{punctuation}");

        Assert.Equal("https://example.com/a.b", Assert.Single(paragraph.Children.OfType<LinkNode>()).Url);
        Assert.Equal($"See https://example.com/a.b{punctuation}", TextOf(paragraph));
    }

    [Theory]
    [InlineData("java\tscript:alert`1`", "javascript:alert`1`")]
    [InlineData("\u0001javascript:alert`1`", "javascript:alert`1`")]
    [InlineData(" https://example.com ", "https://example.com")]
    public void Destination_IsNormalizedTheWayBrowsersReadIt(string destination, string expected)
    {
        Assert.Equal(expected, ParseLink($"[x]({destination})").Url);
        Assert.Equal(
            expected,
            Assert.IsType<ImageNode>(Assert.Single(ParseParagraph($"![x]({destination})").Children)).Url);
    }

    private static ParagraphNode ParseParagraph(string markdown) =>
        Assert.IsType<ParagraphNode>(Assert.Single(MarkdownRichTextParser.Parse(markdown)));

    private static ListNode ParseList(string markdown) =>
        Assert.IsType<ListNode>(Assert.Single(MarkdownRichTextParser.Parse(markdown)));

    private static LinkNode ParseLink(string markdown) =>
        Assert.IsType<LinkNode>(Assert.Single(ParseParagraph(markdown).Children));

    private static string TextOf(RichTextNode node) =>
        node is TextNode text ? text.Text : string.Concat(node.Children.Select(TextOf));
}
