using MVCGrid.Engine;
using MVCGrid.Models;
using MVCGrid.Rendering;
using MVCGrid.Web;

namespace MVCGrid.UnitTests;

public class RenderingEngineTests
{
    private static string Render(MVCGrid.Interfaces.IMVCGridRenderingEngine engine, GridDefinition<Person> def, params (string, string)[] qs)
    {
        var context = TestGrids.Context(def, QueryStringParser.ParseOptions(def, new FakeQueryString(qs)), gridName: "People");
        var output = new StringWriter();
        new GridEngine().Run(engine, context, output);
        return output.ToString();
    }

    [Fact]
    public void Csv_sets_the_content_type_and_an_attachment_header()
    {
        var response = new FakeGridResponse();

        new CsvRenderingEngine().PrepareResponse(response);

        Assert.Equal("text/csv", response.ContentType);
        Assert.Equal(("content-disposition", "attachment; filename=\"export.csv\""), Assert.Single(response.Headers));
    }

    [Fact]
    public void Csv_writes_a_quoted_header_and_quotes_every_value_doubling_inner_quotes()
    {
        var people = new List<Person>
        {
            new Person { Id = 1, FirstName = "Ann \"Nan\"", LastName = "Lee, Jr" },
            new Person { Id = 2, FirstName = " ", LastName = "Line\nBreak" },
        };
        var def = TestGrids.PersonGrid(people).GridDefinition;
        foreach (var column in def.GetColumns())
        {
            ((GridColumn<Person>)column).HtmlEncode = false;
        }

        string csv = Render(new CsvRenderingEngine(), def);

        string nl = Environment.NewLine;
        Assert.Equal(
            "\"Id\",\"FirstName\",\"LastName\"" + nl +
            "\"1\",\"Ann \"\"Nan\"\"\",\"Lee, Jr\"" + nl +
            "\"2\",\"\",\"Line\nBreak\"" + nl,
            csv);
    }

    [Fact]
    public void Csv_writes_the_plain_text_of_every_row_not_just_one_page()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(12), itemsPerPage: 5).GridDefinition;

        string[] lines = Render(new CsvRenderingEngine(), def).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(13, lines.Length);
        Assert.Equal("\"12\",\"First12\",\"Last12\"", lines[12]);
    }

    [Fact]
    public void Bootstrap_shows_the_paging_summary_and_page_links()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(42)).GridDefinition;

        string html = Render(new BootstrapRenderingEngine(), def);

        Assert.Contains("<table id='MVCGridTable_People' class='table table-striped table-bordered'>", html);
        Assert.Contains("Showing 1 to 10 of 42 entries", html);
        Assert.Contains("<li class='active'><a href='#' onclick='MVCGrid.setPage(\"People\", 1); return false;'>1</a></li>", html);
        Assert.Contains("MVCGrid.setPage(\"People\", 5); return false;", html);
        Assert.Contains("<li class='disabled'><a href='#' aria-label='Previous' onclick='return false;'>", html);
        Assert.Contains("aria-label='Next' onclick='MVCGrid.setPage(\"People\", 2); return false;'", html);
        Assert.Contains("<td>First1</td>", html);
        Assert.DoesNotContain("<td>First11</td>", html);
    }

    [Fact]
    public void Bootstrap_on_a_middle_page_links_back_and_forward()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(42)).GridDefinition;

        string html = Render(new BootstrapRenderingEngine(), def, ("page", "3"));

        Assert.Contains("Showing 21 to 30 of 42 entries", html);
        Assert.Contains("aria-label='Previous' onclick='MVCGrid.setPage(\"People\", 2); return false;'", html);
        Assert.Contains("aria-label='Next' onclick='MVCGrid.setPage(\"People\", 4); return false;'", html);
    }

    [Fact]
    public void Bootstrap_headers_carry_sort_links_and_icons_from_the_handler_path()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(3)).GridDefinition;

        string html = Render(new BootstrapRenderingEngine(), def, ("sort", "LastName"), ("dir", "dsc"));

        Assert.Contains("<th style='cursor: pointer;' onclick='MVCGrid.setSort(\"People\", \"LastName\", \"Asc\"); return false;'>Last Name <img src='/mvcgrid/sortdown.png' class='pull-right' /></th>", html);
        Assert.Contains("<th style='cursor: pointer;' onclick='MVCGrid.setSort(\"People\", \"Id\", \"Asc\"); return false;'>Id <img src='/mvcgrid/sort.png' class='pull-right' /></th>", html);
        Assert.Contains("\"sortColumn\": \"LastName\"", html);
        Assert.Contains("\"sortDirection\": \"Dsc\"", html);
    }

    [Fact]
    public void Bootstrap_with_no_rows_spans_the_message_across_the_columns()
    {
        var def = TestGrids.PersonGrid(new List<Person>()).GridDefinition;

        string html = Render(new BootstrapRenderingEngine(), def);

        Assert.Contains("<td colspan='3'>No results.</td>", html);
    }

    [Fact]
    public void Bootstrap_takes_the_table_class_from_the_additional_setting()
    {
        var def = TestGrids.PersonGrid(TestGrids.People(1))
            .WithAdditionalSetting(BootstrapRenderingEngine.SettingNameTableClass, "table compact")
            .GridDefinition;

        Assert.Contains("<table id='MVCGridTable_People' class='table compact'>", Render(new BootstrapRenderingEngine(), def));
    }

    [Fact]
    public void Page_window_is_five_pages_centred_on_the_current_one_and_kept_inside_the_range()
    {
        Assert.Equal((1, 5), Window(current: 1, pages: 10));
        Assert.Equal((4, 8), Window(current: 6, pages: 10));
        Assert.Equal((6, 10), Window(current: 10, pages: 10));
        Assert.Equal((1, 2), Window(current: 2, pages: 2));

        static (int, int) Window(int current, int pages)
        {
            new PagingModel { CurrentPage = current, NumberOfPages = pages }.CalculatePageStartAndEnd(5, out int start, out int end);
            return (start, end);
        }
    }
}
