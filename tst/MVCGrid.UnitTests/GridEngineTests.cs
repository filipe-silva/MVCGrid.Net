using System.Security.Principal;
using MVCGrid.Engine;
using MVCGrid.Models;
using MVCGrid.Rendering;
using MVCGrid.Web;

namespace MVCGrid.UnitTests;

public class GridEngineTests
{
    private static QueryOptions Parse(GridDefinition<Person> def, params (string, string)[] qs) =>
        QueryStringParser.ParseOptions(def, new FakeQueryString(qs));

    [Fact]
    public void An_anonymous_grid_lets_anyone_in()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(1)).GridDefinition;

        Assert.True(new GridEngine().CheckAuthorization(TestGrids.Context(def, new QueryOptions())));
    }

    [Fact]
    public void An_authorized_grid_needs_an_authenticated_user()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(1)).WithAuthorizationType(AuthorizationType.Authorized).GridDefinition;
        var engine = new GridEngine();

        var signedIn = new GenericPrincipal(new GenericIdentity("ann", "test"), Array.Empty<string>());
        var anonymous = new GenericPrincipal(new GenericIdentity(""), Array.Empty<string>());

        Assert.True(engine.CheckAuthorization(TestGrids.Context(def, new QueryOptions(), user: signedIn)));
        Assert.False(engine.CheckAuthorization(TestGrids.Context(def, new QueryOptions(), user: anonymous)));
        Assert.False(engine.CheckAuthorization(TestGrids.Context(def, new QueryOptions(), user: null)));
    }

    [Fact]
    public void RetrieveData_gets_the_parsed_options_and_the_model_pages_its_result()
    {
        var people = TestGrids.People(25);
        QueryOptions? seen = null;
        var def = TestGrids.PersonGrid(people).GridDefinition;
        var inner = def.RetrieveData;
        def.RetrieveData = ctx => { seen = ctx.QueryOptions; return inner(ctx); };
        var options = Parse(def, ("page", "2"));

        var model = new GridEngine().GenerateModel(TestGrids.Context(def, options));

        Assert.Same(options, seen);
        Assert.Equal(10, seen!.GetLimitOffset());
        Assert.Equal(new[] { "11", "20" }, new[] { model.Rows.First().Cells["Id"].HtmlText, model.Rows.Last().Cells["Id"].HtmlText });
        Assert.Equal(11, model.PagingModel.FirstRecord);
        Assert.Equal(20, model.PagingModel.LastRecord);
        Assert.Equal(25, model.PagingModel.TotalRecords);
        Assert.Equal(2, model.PagingModel.CurrentPage);
        Assert.Equal(3, model.PagingModel.NumberOfPages);
        Assert.Equal(new[] { 1, 2, 3 }, model.PagingModel.PageLinks.Keys);
        Assert.Equal("MVCGridTable_Grid", model.TableHtmlId);
    }

    [Fact]
    public void A_page_past_the_end_is_queried_again_as_the_first_page()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(5)).GridDefinition;
        var options = Parse(def, ("page", "9"));

        var model = new GridEngine().GenerateModel(TestGrids.Context(def, options));

        Assert.Equal(0, options.PageIndex);
        Assert.Equal(5, model.Rows.Count);
        Assert.Equal(1, model.PagingModel.CurrentPage);
    }

    [Fact]
    public void The_last_page_ends_at_the_total()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(25)).GridDefinition;

        var model = new GridEngine().GenerateModel(TestGrids.Context(def, Parse(def, ("page", "3"))));

        Assert.Equal(21, model.PagingModel.FirstRecord);
        Assert.Equal(25, model.PagingModel.LastRecord);
        Assert.Equal(5, model.Rows.Count);
    }

    [Fact]
    public void No_rows_gives_the_no_results_message()
    {
        var def = TestGrids.PersonGrid(new List<Person>()).WithNoResultsMessage("None here").GridDefinition;

        var model = new GridEngine().GenerateModel(TestGrids.Context(def, Parse(def)));

        Assert.Empty(model.Rows);
        Assert.Equal("None here", model.NoResultsMessage);
        Assert.Equal(0, model.PagingModel.FirstRecord);
        Assert.Equal(0, model.PagingModel.LastRecord);
    }

    [Fact]
    public void Paging_without_TotalRecords_throws()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(3))
            .WithRetrieveDataMethod(_ => new QueryResult<Person> { Items = TestGrids.People(3) })
            .GridDefinition;

        var ex = Assert.Throws<Exception>(() => new GridEngine().GenerateModel(TestGrids.Context(def, Parse(def))));
        Assert.Contains("TotalRecords", ex.Message);
    }

    [Fact]
    public void Without_paging_TotalRecords_may_be_left_out()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(3), paging: false)
            .WithRetrieveDataMethod(_ => new QueryResult<Person> { Items = TestGrids.People(3) })
            .GridDefinition;

        var model = new GridEngine().GenerateModel(TestGrids.Context(def, Parse(def)));

        Assert.Equal(3, model.Rows.Count);
        Assert.Null(model.PagingModel);
    }

    [Fact]
    public void GetData_runs_the_value_plain_text_and_css_expressions_and_html_encodes()
    {
        var person = new Person { Id = 7, FirstName = "<Ann>", LastName = "O'Neil" };
        var def = new MVCGridBuilder<Person>()
            .AddColumns(cols =>
            {
                cols.Add("Name").WithValueExpression((p, ctx) => p.FirstName + "@" + ctx.GridName);
                cols.Add("Raw").WithValueExpression(p => "<b>" + p.LastName + "</b>").WithHtmlEncoding(false)
                    .WithPlainTextValueExpression(p => p.LastName)
                    .WithCellCssClassExpression(p => p.Id > 5 ? "big" : "");
            })
            .WithRowCssClassExpression(p => "row" + p.Id)
            .WithRetrieveDataMethod(_ => new QueryResult<Person> { Items = new[] { person } })
            .GridDefinition;
        var context = TestGrids.Context(def, new QueryOptions(), gridName: "G");

        var rows = ((GridDefinitionBase)def).GetData(context, out int? total);

        Assert.Null(total);
        var row = Assert.Single(rows);
        Assert.Equal("row7", row.CalculatedCssClass);
        Assert.Equal("&lt;Ann&gt;@G", row.Cells["Name"].HtmlText);
        Assert.Equal("&lt;Ann&gt;@G", row.Cells["Name"].PlainText);
        Assert.Null(row.Cells["Name"].CalculatedCssClass);
        Assert.Equal("<b>O'Neil</b>", row.Cells["Raw"].HtmlText);
        Assert.Equal("O'Neil", row.Cells["Raw"].PlainText);
        Assert.Equal("big", row.Cells["Raw"].CalculatedCssClass);
    }

    [Fact]
    public void A_value_template_is_filled_from_the_model_the_value_and_earlier_cells()
    {
        var person = new Person { Id = 3, FirstName = "Ann", LastName = "Lee", Home = new Address { City = "Porto" } };
        var def = new MVCGridBuilder<Person>()
            .AddColumns(cols =>
            {
                cols.Add("Id").WithValueExpression(p => p.Id.ToString());
                cols.Add("Link").WithValueExpression(p => p.LastName)
                    .WithValueTemplate("<a href='/p/{Model.Id}'>{Value}, {model.FirstName} ({Row.Id}) {Model.Home.City} {{x}}</a>", false);
            })
            .WithRetrieveDataMethod(_ => new QueryResult<Person> { Items = new[] { person } })
            .GridDefinition;

        var rows = ((GridDefinitionBase)def).GetData(TestGrids.Context(def, new QueryOptions()), out _);

        Assert.Equal("<a href='/p/3'>Lee, Ann (3) Porto {x}</a>", rows[0].Cells["Link"].HtmlText);
    }

    [Fact]
    public void A_template_cell_is_html_encoded_by_default()
    {
        var def = new MVCGridBuilder<Person>()
            .AddColumns(cols => cols.Add("T").WithValueTemplate("<i>{Model.FirstName}</i>"))
            .WithRetrieveDataMethod(_ => new QueryResult<Person> { Items = new[] { new Person { FirstName = "Ann" } } })
            .GridDefinition;

        var rows = ((GridDefinitionBase)def).GetData(TestGrids.Context(def, new QueryOptions()), out _);

        Assert.Equal("&lt;i&gt;Ann&lt;/i&gt;", rows[0].Cells["T"].HtmlText);
    }

    [Fact]
    public void Only_visible_columns_reach_the_model_and_sorting_sets_links_and_icons()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(3)).GridDefinition;
        var options = Parse(def, ("sort", "FirstName"), ("dir", "asc"), ("cols", "Id,FirstName"));

        var model = new GridEngine().GenerateModel(TestGrids.Context(def, options));

        Assert.Equal(new[] { "Id", "FirstName" }, model.Columns.Select(c => c.Name));
        Assert.Equal("First Name", model.Columns[1].HeaderText);
        Assert.Equal(SortDirection.Asc, model.Columns[1].SortIconDirection);
        Assert.Equal("MVCGrid.setSort(\"Grid\", \"FirstName\", \"Dsc\"); return false;", model.Columns[1].Onclick);
        Assert.Equal(SortDirection.Unspecified, model.Columns[0].SortIconDirection);
        Assert.Equal("MVCGrid.setSort(\"Grid\", \"Id\", \"Asc\"); return false;", model.Columns[0].Onclick);
    }

    [Fact]
    public void Run_turns_paging_off_for_an_engine_that_does_not_page()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(25)).GridDefinition;
        var options = Parse(def);
        var output = new StringWriter();

        new GridEngine().Run(new CsvRenderingEngine(), TestGrids.Context(def, options), output);

        Assert.Null(options.ItemsPerPage);
        Assert.Equal(26, output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Theory]
    [InlineData(null, typeof(BootstrapRenderingEngine))]
    [InlineData("export", typeof(CsvRenderingEngine))]
    [InlineData("NoSuchEngine", typeof(BootstrapRenderingEngine))]
    public void The_engine_is_picked_by_the_request_name_or_falls_back_to_the_default(string? name, Type expected)
    {
        var def = TestGrids.PersonGrid(TestGrids.People(1)).GridDefinition;
        var context = TestGrids.Context(def, new QueryOptions { RenderingEngineName = name });

        Assert.IsType(expected, GridEngine.GetRenderingEngine(context));
    }

    [Fact]
    public void A_missing_default_engine_is_reported()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(1)).WithDefaultRenderingEngineName("Gone").GridDefinition;

        Assert.Throws<InvalidOperationException>(() => GridEngine.GetRenderingEngine(TestGrids.Context(def, new QueryOptions())));
    }
}
