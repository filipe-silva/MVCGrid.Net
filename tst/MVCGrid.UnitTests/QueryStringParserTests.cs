using MVCGrid.Models;
using MVCGrid.Web;

namespace MVCGrid.UnitTests;

public class QueryStringParserTests
{
    private static GridDefinition<Person> Grid(Action<MVCGridBuilder<Person>>? configure = null)
    {
        var builder = TestGrids.PersonGrid(TestGrids.People(3));
        configure?.Invoke(builder);
        return builder.GridDefinition;
    }

    [Fact]
    public void No_query_string_gives_the_defaults()
    {
        var options = QueryStringParser.ParseOptions(Grid(), new FakeQueryString());

        Assert.Equal(0, options.PageIndex);
        Assert.Equal(10, options.ItemsPerPage);
        Assert.Equal("Id", options.SortColumnName);
        Assert.Equal(SortDirection.Asc, options.SortDirection);
        Assert.Null(options.RenderingEngineName);
        Assert.Empty(options.Filters);
        Assert.Equal(new[] { "Id", "FirstName", "LastName" }, options.ColumnVisibility.Select(c => c.ColumnName));
        Assert.All(options.ColumnVisibility, c => Assert.True(c.Visible));
    }

    [Theory]
    [InlineData("3", 2)]
    [InlineData("1", 0)]
    [InlineData("0", 0)]
    [InlineData("-4", 0)]
    [InlineData("abc", 0)]
    public void Page_is_one_based_and_bad_values_fall_back_to_the_first_page(string page, int expectedIndex)
    {
        var options = QueryStringParser.ParseOptions(Grid(), new FakeQueryString(("page", page)));

        Assert.Equal(expectedIndex, options.PageIndex);
    }

    [Fact]
    public void Paging_off_leaves_page_and_page_size_null()
    {
        var grid = Grid(b => b.WithPaging(false));

        var options = QueryStringParser.ParseOptions(grid, new FakeQueryString(("page", "3"), ("pagesize", "5")));

        Assert.Null(options.PageIndex);
        Assert.Null(options.ItemsPerPage);
    }

    [Fact]
    public void Page_size_from_the_query_string_is_ignored_unless_changing_it_is_allowed()
    {
        var options = QueryStringParser.ParseOptions(Grid(), new FakeQueryString(("pagesize", "50")));

        Assert.Equal(10, options.ItemsPerPage);
    }

    [Theory]
    [InlineData("25", 25)]
    [InlineData("500", 100)]
    [InlineData("x", 10)]
    [InlineData("0", 20)]
    public void Page_size_is_read_clamped_to_the_maximum_and_reset_when_not_positive(string pageSize, int expected)
    {
        var grid = Grid(b => b.WithPaging(true, 10, true, 100));

        var options = QueryStringParser.ParseOptions(grid, new FakeQueryString(("pagesize", pageSize)));

        Assert.Equal(expected, options.ItemsPerPage);
    }

    [Fact]
    public void Every_key_carries_the_grid_prefix()
    {
        var grid = Grid(b => b.WithQueryStringPrefix("g1"));
        var qs = new FakeQueryString(
            ("page", "9"), ("sort", "LastName"), ("engine", "Other"), ("FirstName", "Nope"),
            ("g1page", "2"), ("g1sort", "FirstName"), ("g1dir", "dsc"), ("g1engine", "Export"), ("g1FirstName", "Ann"));

        var options = QueryStringParser.ParseOptions(grid, qs);

        Assert.Equal(1, options.PageIndex);
        Assert.Equal("FirstName", options.SortColumnName);
        Assert.Equal(SortDirection.Dsc, options.SortDirection);
        Assert.Equal("Export", options.RenderingEngineName);
        Assert.Equal("Ann", options.Filters["FirstName"]);
    }

    [Theory]
    [InlineData("lastname", "asc", "LastName", SortDirection.Asc)]
    [InlineData("  FIRSTNAME ", "DSC", "FirstName", SortDirection.Dsc)]
    [InlineData("LastName", "sideways", "LastName", SortDirection.Asc)]
    public void Sort_column_matches_case_insensitively_and_direction_falls_back_to_the_default(
        string sort, string dir, string expectedColumn, SortDirection expectedDirection)
    {
        var options = QueryStringParser.ParseOptions(Grid(), new FakeQueryString(("sort", sort), ("dir", dir)));

        Assert.Equal(expectedColumn, options.SortColumnName);
        Assert.Equal(expectedDirection, options.SortDirection);
    }

    [Fact]
    public void Unknown_or_unsortable_sort_column_is_dropped()
    {
        var grid = new MVCGridBuilder<Person>()
            .AddColumns(cols =>
            {
                cols.Add("Id").WithValueExpression(p => p.Id.ToString()).WithSorting(true);
                cols.Add("Secret").WithValueExpression(p => p.LastName).WithSorting(false);
            })
            .WithSorting(true, "Id")
            .WithRetrieveDataMethod(_ => new QueryResult<Person>())
            .GridDefinition;

        Assert.Null(QueryStringParser.ParseOptions(grid, new FakeQueryString(("sort", "Secret"))).SortColumnName);
        Assert.Null(QueryStringParser.ParseOptions(grid, new FakeQueryString(("sort", "Missing"))).SortColumnName);
    }

    [Fact]
    public void Sort_column_data_comes_from_the_column()
    {
        var grid = new MVCGridBuilder<Person>()
            .AddColumns(cols => cols.Add("Name").WithValueExpression(p => p.LastName).WithSorting(true).WithSortColumnData("last_name"))
            .WithSorting(true, "Name")
            .WithRetrieveDataMethod(_ => new QueryResult<Person>())
            .GridDefinition;

        var options = QueryStringParser.ParseOptions(grid, new FakeQueryString());

        Assert.Equal("last_name", options.GetSortColumnData<string>());
    }

    [Fact]
    public void Sorting_off_ignores_the_sort_keys()
    {
        var grid = Grid(b => b.WithSorting(false));

        var options = QueryStringParser.ParseOptions(grid, new FakeQueryString(("sort", "LastName"), ("dir", "dsc")));

        Assert.Null(options.SortColumnName);
        Assert.Equal(SortDirection.Unspecified, options.SortDirection);
    }

    [Fact]
    public void Filters_are_read_only_for_filterable_columns_and_blank_values_are_skipped()
    {
        var grid = Grid();

        var options = QueryStringParser.ParseOptions(grid, new FakeQueryString(("FirstName", "Ann"), ("LastName", "Smith")));
        var blank = QueryStringParser.ParseOptions(grid, new FakeQueryString(("FirstName", "   ")));

        Assert.Equal(new[] { "FirstName" }, options.Filters.Keys);
        Assert.Equal("Ann", options.GetFilterString("firstname"));
        Assert.Empty(blank.Filters);
    }

    [Fact]
    public void Filtering_off_reads_no_filters()
    {
        var grid = Grid(b => b.WithFiltering(false));

        var options = QueryStringParser.ParseOptions(grid, new FakeQueryString(("FirstName", "Ann")));

        Assert.Empty(options.Filters);
    }

    [Fact]
    public void Additional_query_options_are_prefixed_and_page_parameters_use_the_pp_prefix()
    {
        var grid = Grid(b => b.WithQueryStringPrefix("g_").WithAdditionalQueryOptionNames("Status", "Missing").WithPageParameterNames("Owner"));
        var qs = new FakeQueryString(("g_Status", " open "), ("Owner", "wrong"), ("g_Owner", "wrong"), ("_pp_g_Owner", "7"));

        var options = QueryStringParser.ParseOptions(grid, qs);

        Assert.Equal(" open ", options.AdditionalQueryOptions["Status"]);
        Assert.Equal("", options.AdditionalQueryOptions["Missing"]);
        Assert.Equal("7", options.PageParameters["Owner"]);
        Assert.Equal("open", options.GetAdditionalQueryOptionString("Status"));
        Assert.Null(options.GetAdditionalQueryOptionString("Missing"));
        Assert.Equal("7", options.GetPageParameterString("owner"));
    }

    [Fact]
    public void Cols_lists_the_visible_columns_in_order_without_duplicates()
    {
        var options = QueryStringParser.ParseOptions(Grid(), new FakeQueryString(("cols", "lastname;Id,,LASTNAME,unknown")));

        Assert.Equal(new[] { "LastName", "Id", "FirstName" }, options.ColumnVisibility.Select(c => c.ColumnName));
        Assert.Equal(new[] { true, true, false }, options.ColumnVisibility.Select(c => c.Visible));
    }

    [Fact]
    public void A_visible_column_that_may_not_be_hidden_stays_visible()
    {
        var grid = new MVCGridBuilder<Person>()
            .AddColumns(cols =>
            {
                cols.Add("Id").WithValueExpression(p => p.Id.ToString()).WithVisibility(true, false);
                cols.Add("FirstName").WithValueExpression(p => p.FirstName);
                cols.Add("Hidden").WithValueExpression(p => p.LastName).WithVisibility(false, true);
            })
            .WithRetrieveDataMethod(_ => new QueryResult<Person>())
            .GridDefinition;

        var options = QueryStringParser.ParseOptions(grid, new FakeQueryString(("cols", "FirstName")));
        var defaults = QueryStringParser.ParseOptions(grid, new FakeQueryString());

        Assert.True(options.ColumnVisibility.Single(c => c.ColumnName == "Id").Visible);
        Assert.False(options.ColumnVisibility.Single(c => c.ColumnName == "Hidden").Visible);
        Assert.False(defaults.ColumnVisibility.Single(c => c.ColumnName == "Hidden").Visible);
    }
}
