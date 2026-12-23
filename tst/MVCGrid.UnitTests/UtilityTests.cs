using MVCGrid.Models;
using MVCGrid.Utility;

namespace MVCGrid.UnitTests;

public class UtilityTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("plain text", "plain text")]
    [InlineData("a\\b", "a\\\\b")]
    [InlineData("say \"hi\"", "say \\\"hi\\\"")]
    [InlineData("it's", "it\\u0027s")]
    [InlineData("</script><b>&", "\\u003c/script\\u003e\\u003cb\\u003e\\u0026")]
    [InlineData("tab\tnl\ncr\rbs\bff\f", "tab\\tnl\\ncr\\rbs\\bff\\f")]
    [InlineData("bell\u0007", "bell\\u0007")]
    [InlineData("caf\u00e9", "caf\u00e9")]
    public void JavaScriptStringEncode_escapes_what_could_end_a_string_or_a_script(string? input, string expected)
    {
        Assert.Equal(expected, HtmlUtility.JavaScriptStringEncode(input!));
    }

    [Fact]
    public void Link_helpers_build_the_client_calls()
    {
        Assert.Equal("MVCGrid.setPage(\"G\", 3); return false;", HtmlUtility.MakeGotoPageLink("G", 3));
        Assert.Equal("MVCGrid.setSort(\"G\", \"Name\", \"Dsc\"); return false;", HtmlUtility.MakeSortLink("G", "Name", SortDirection.Dsc));
        Assert.Equal("MVCGridTable_G", HtmlUtility.GetTableHtmlId("G"));
        Assert.Equal("MVCGridContainer_G", HtmlUtility.GetContainerHtmlId("G"));
        Assert.Equal(" class='a b'", HtmlUtility.MakeCssClassAttributeStirng(new HashSet<string> { "a", "b" }));
        Assert.Equal("", HtmlUtility.MakeCssClassAttributeStirng(" "));
    }

    [Fact]
    public void The_client_script_is_embedded_with_its_placeholders()
    {
        string script = EmbeddedResources.GetText("MVCGrid.js");

        Assert.Contains("%%HANDLERPATH%%", script);
        Assert.Contains("setPage", script);
        Assert.Contains("setSort", script);
    }

    [Theory]
    [InlineData("sort.png")]
    [InlineData("sortup.png")]
    [InlineData("sortdown.png")]
    public void The_sort_icons_are_embedded_as_png(string fileName)
    {
        byte[] bytes = EmbeddedResources.GetBinary(fileName);

        Assert.True(bytes.Length > 8);
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, bytes.Take(4).ToArray());
    }

    [Fact]
    public void The_loader_is_embedded_as_gif()
    {
        byte[] bytes = EmbeddedResources.GetBinary("ajaxloader.gif");

        Assert.Equal("GIF8", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
    }

    [Fact]
    public void A_missing_resource_is_reported_by_name()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => EmbeddedResources.GetText("nothing.js"));
        Assert.Contains("nothing.js", ex.Message);
    }
}
