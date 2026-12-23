using MVCGrid.Models;
using MVCGrid.Rendering;
using MVCGrid.Templating;

namespace MVCGrid.UnitTests;

public class MVCGridBuilderTests
{
    [Fact]
    public void A_new_definition_carries_the_documented_defaults()
    {
        var def = new MVCGridBuilder<Person>().GridDefinition;

        Assert.False(def.Paging);
        Assert.Equal(20, def.ItemsPerPage);
        Assert.False(def.Sorting);
        Assert.False(def.Filtering);
        Assert.True(def.PreloadData);
        Assert.True(def.QueryOnPageLoad);
        Assert.Equal("Showing {0} to {1} of {2} entries", def.SummaryMessage);
        Assert.Equal(typeof(SimpleTemplatingEngine), def.TemplatingEngine);
        Assert.Equal(AuthorizationType.AllowAnonymous, def.AuthorizationType);
        Assert.Equal(RenderingMode.RenderingEngine, def.RenderingMode);
        Assert.Equal("BootstrapRenderingEngine", def.DefaultRenderingEngineName);
        Assert.NotNull(def.RenderingEngines["BootstrapRenderingEngine"]);
        Assert.NotNull(def.RenderingEngines["export"]);
    }

    [Fact]
    public void The_fluent_calls_set_the_definition()
    {
        var def = new MVCGridBuilder<Person>()
            .WithQueryStringPrefix("p_")
            .WithPreloadData(false)
            .WithQueryOnPageLoad(false)
            .WithPaging(true, 15, true, 60)
            .WithSorting(true, "LastName", SortDirection.Dsc)
            .WithFiltering(true)
            .WithNoResultsMessage("Nothing")
            .WithNextButtonCaption("Fwd")
            .WithPreviousButtonCaption("Back")
            .WithSummaryMessage("{0}-{1}/{2}")
            .WithProcessingMessage("Wait")
            .WithClientSideLoadingMessageFunctionName("start")
            .WithClientSideLoadingCompleteFunctionName("done")
            .WithAuthorizationType(AuthorizationType.Authorized)
            .WithRenderingMode(RenderingMode.Controller)
            .WithViewPath("~/grid.cshtml")
            .WithContainerViewPath("~/container.cshtml")
            .WithErrorMessageHtml("<b>oops</b>")
            .WithAdditionalSetting("TableClass", "t")
            .WithAdditionalQueryOptionName("Status")
            .WithPageParameterNames("Owner", "Year")
            .GridDefinition;

        Assert.Equal("p_", def.QueryStringPrefix);
        Assert.False(def.PreloadData);
        Assert.False(def.QueryOnPageLoad);
        Assert.True(def.Paging);
        Assert.Equal(15, def.ItemsPerPage);
        Assert.True(def.AllowChangingPageSize);
        Assert.Equal(60, def.MaxItemsPerPage);
        Assert.True(def.Sorting);
        Assert.Equal("LastName", def.DefaultSortColumn);
        Assert.Equal(SortDirection.Dsc, def.DefaultSortDirection);
        Assert.True(def.Filtering);
        Assert.Equal("Nothing", def.NoResultsMessage);
        Assert.Equal("Fwd", def.NextButtonCaption);
        Assert.Equal("Back", def.PreviousButtonCaption);
        Assert.Equal("{0}-{1}/{2}", def.SummaryMessage);
        Assert.Equal("Wait", def.ProcessingMessage);
        Assert.Equal("start", def.ClientSideLoadingMessageFunctionName);
        Assert.Equal("done", def.ClientSideLoadingCompleteFunctionName);
        Assert.Equal(AuthorizationType.Authorized, def.AuthorizationType);
        Assert.Equal(RenderingMode.Controller, def.RenderingMode);
        Assert.Equal("~/grid.cshtml", def.ViewPath);
        Assert.Equal("~/container.cshtml", def.ContainerViewPath);
        Assert.Equal("<b>oops</b>", def.ErrorMessageHtml);
        Assert.Equal("t", def.GetAdditionalSetting("TableClass", "default"));
        Assert.Equal("default", def.GetAdditionalSetting("Other", "default"));
        Assert.Equal(new[] { "Status" }, def.AdditionalQueryOptionNames);
        Assert.Equal(new[] { "Owner", "Year" }, def.PageParameterNames);
    }

    [Fact]
    public void Rendering_engines_are_added_replaced_and_removed_by_name()
    {
        var def = new MVCGridBuilder<Person>()
            .AddRenderingEngine("Csv", typeof(CsvRenderingEngine))
            .AddRenderingEngine("csv", "Some.Other.Type, Other")
            .WithDefaultRenderingEngineName("Csv")
            .RemoveRenderingEngine("EXPORT")
            .GridDefinition;

        Assert.Equal("Some.Other.Type, Other", def.RenderingEngines["CSV"].Type);
        Assert.Single(def.RenderingEngines, e => e.Name.Equals("csv", StringComparison.OrdinalIgnoreCase));
        Assert.Null(def.RenderingEngines["Export"]);
        Assert.Equal("Csv", def.DefaultRenderingEngineName);
    }

    [Fact]
    public void Grid_defaults_feed_the_definition()
    {
        var defaults = new GridDefaults
        {
            Paging = true,
            ItemsPerPage = 7,
            Sorting = true,
            DefaultSortColumn = "Id",
            DefaultSortDirection = SortDirection.Dsc,
            NoResultsMessage = "Empty",
            QueryStringPrefix = "d_",
        };

        var def = new MVCGridBuilder<Person>(defaults).GridDefinition;

        Assert.True(def.Paging);
        Assert.Equal(7, def.ItemsPerPage);
        Assert.True(def.Sorting);
        Assert.Equal("Id", def.DefaultSortColumn);
        Assert.Equal(SortDirection.Dsc, def.DefaultSortDirection);
        Assert.Equal("Empty", def.NoResultsMessage);
        Assert.Equal("d_", def.QueryStringPrefix);
    }

    [Fact]
    public void Grids_built_from_one_defaults_instance_do_not_share_their_collections()
    {
        var defaults = new GridDefaults();
        defaults.AdditionalQueryOptionNames.Add("Shared");

        var first = new MVCGridBuilder<Person>(defaults)
            .WithAdditionalQueryOptionName("FirstOnly")
            .WithPageParameterNames("firstParam")
            .WithAdditionalSetting("firstSetting", 1)
            .AddRenderingEngine("Tab", "Some.Type, Some")
            .RemoveRenderingEngine("Export")
            .GridDefinition;
        var second = new MVCGridBuilder<Person>(defaults).GridDefinition;

        Assert.Contains("Shared", first.AdditionalQueryOptionNames);
        Assert.Contains("Shared", second.AdditionalQueryOptionNames);
        Assert.DoesNotContain("FirstOnly", second.AdditionalQueryOptionNames);
        Assert.DoesNotContain("FirstOnly", defaults.AdditionalQueryOptionNames);
        Assert.Empty(second.PageParameterNames);
        Assert.False(second.AdditionalSettings.ContainsKey("firstSetting"));
        Assert.Null(second.RenderingEngines["Tab"]);
        Assert.NotNull(second.RenderingEngines["Export"]);
        Assert.NotNull(defaults.RenderingEngines["Export"]);
    }

    [Fact]
    public void Column_defaults_feed_each_fluent_column_and_the_column_can_override_them()
    {
        var columnDefaults = new ColumnDefaults { EnableSorting = true, EnableFiltering = true, HtmlEncode = false, AllowChangeVisibility = true };

        var def = new MVCGridBuilder<Person>(columnDefaults)
            .AddColumns(cols =>
            {
                cols.Add("Id", "Number", p => p.Id.ToString());
                cols.Add("Name").WithValueExpression(p => p.FirstName).WithSorting(false).WithHtmlEncoding(true).WithVisibility(false);
            })
            .GridDefinition;

        var columns = def.GetColumns().ToList();
        Assert.Equal(new[] { "Id", "Name" }, columns.Select(c => c.ColumnName));
        Assert.Equal("Number", columns[0].HeaderText);
        Assert.Equal("Name", columns[1].HeaderText);
        Assert.True(columns[0].EnableSorting);
        Assert.True(columns[0].EnableFiltering);
        Assert.False(columns[0].HtmlEncode);
        Assert.True(columns[0].AllowChangeVisibility);
        Assert.False(columns[1].EnableSorting);
        Assert.True(columns[1].HtmlEncode);
        Assert.False(columns[1].Visible);
    }

    [Fact]
    public void The_non_fluent_AddColumn_sets_every_argument()
    {
        var def = new MVCGridBuilder<Person>()
            .AddColumn("Id", "Ident", (p, c) => p.Id.ToString(), enableSort: false, htmlEncode: false)
            .GridDefinition;

        var column = Assert.Single(def.GetColumns());
        Assert.Equal("Ident", column.HeaderText);
        Assert.False(column.EnableSorting);
        Assert.False(column.HtmlEncode);
    }

    [Theory]
    [InlineData("id")]
    [InlineData(" ID ")]
    public void Column_names_are_trimmed_and_must_be_unique_ignoring_case(string secondName)
    {
        var builder = new MVCGridBuilder<Person>().AddColumn(new GridColumn<Person>("Id", null!, (p, c) => ""));

        var ex = Assert.Throws<ArgumentException>(() => builder.AddColumn(new GridColumn<Person>(secondName, null!, (p, c) => "")));
        Assert.Contains("already a column", ex.Message);
    }

    [Fact]
    public void A_column_needs_a_name_and_a_value_expression_or_template()
    {
        var builder = new MVCGridBuilder<Person>();

        Assert.Throws<ArgumentException>(() => builder.AddColumn(new GridColumn<Person>(" ", null!, (p, c) => "")));
        Assert.Throws<ArgumentException>(() => builder.AddColumn(new GridColumn<Person>("NoValue", null!, null!)));

        builder.AddColumns(cols => cols.Add("Templated").WithValueTemplate("{Model.FirstName}"));
        Assert.Equal("Templated", Assert.Single(builder.GridDefinition.GetColumns()).ColumnName);
    }
}
