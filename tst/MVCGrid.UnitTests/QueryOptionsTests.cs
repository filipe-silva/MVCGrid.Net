using MVCGrid.Models;

namespace MVCGrid.UnitTests;

public class QueryOptionsTests
{
    [Theory]
    [InlineData(0, 10, 0)]
    [InlineData(2, 10, 20)]
    [InlineData(4, 25, 100)]
    public void GetLimitOffset_is_the_page_index_times_the_page_size(int pageIndex, int itemsPerPage, int expected)
    {
        var options = new QueryOptions { PageIndex = pageIndex, ItemsPerPage = itemsPerPage };

        Assert.Equal(expected, options.GetLimitOffset());
        Assert.Equal(itemsPerPage, options.GetLimitRowcount());
    }

    [Fact]
    public void GetLimitOffset_treats_a_missing_page_as_the_first()
    {
        var options = new QueryOptions { ItemsPerPage = 10 };

        Assert.Equal(0, options.GetLimitOffset());
        Assert.Equal(0, options.PageIndex);
    }

    [Fact]
    public void Without_a_page_size_there_is_no_limit()
    {
        var options = new QueryOptions { PageIndex = 3 };

        Assert.Null(options.GetLimitOffset());
        Assert.Null(options.GetLimitRowcount());
    }

    [Fact]
    public void Sort_column_data_falls_back_to_the_column_name()
    {
        var options = new QueryOptions { SortColumnName = "LastName" };
        Assert.Equal("LastName", options.GetSortColumnData<string>());

        options.SortColumnData = 42;
        Assert.Equal(42, options.GetSortColumnData<int>());
    }

    [Theory]
    [InlineData("Ann", "Ann")]
    [InlineData("  Ann ", "Ann")]
    [InlineData("   ", null)]
    [InlineData("", null)]
    public void GetFilterString_trims_and_treats_blank_as_no_filter(string stored, string? expected)
    {
        var options = new QueryOptions();
        options.Filters["FirstName"] = stored;

        Assert.Equal(expected, options.GetFilterString("firstname"));
        Assert.Null(options.GetFilterString("LastName"));
    }

    [Theory]
    [InlineData(" open ", "open")]
    [InlineData("  ", null)]
    [InlineData(null, null)]
    public void Additional_options_and_page_parameters_are_trimmed_and_blank_is_null(string? stored, string? expected)
    {
        var options = new QueryOptions();
        options.AdditionalQueryOptions["Status"] = stored!;
        options.PageParameters["Owner"] = stored!;

        Assert.Equal(expected, options.GetAdditionalQueryOptionString("STATUS"));
        Assert.Equal(expected, options.GetPageParameterString("owner"));
        Assert.Null(options.GetAdditionalQueryOptionString("Other"));
        Assert.Null(options.GetPageParameterString("Other"));
    }
}
