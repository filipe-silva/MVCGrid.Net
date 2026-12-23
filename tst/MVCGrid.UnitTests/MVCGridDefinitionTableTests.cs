using MVCGrid.Models;
using MVCGrid.Web;

namespace MVCGrid.UnitTests;

/// <summary>
/// MVCGridDefinitionTable is one static table for the whole test run, so every test registers
/// under a name of its own (TestGrids.UniqueName) and never depends on what others added.
/// </summary>
public class MVCGridDefinitionTableTests
{
    private static MVCGridBuilder<Person> ValidGrid() => TestGrids.PersonGrid(TestGrids.People(1));

    [Fact]
    public void A_registered_grid_is_found_by_name()
    {
        string name = TestGrids.UniqueName("Found");
        var builder = ValidGrid();

        MVCGridDefinitionTable.Add(name, builder);

        Assert.Same(builder.GridDefinition, MVCGridDefinitionTable.GetDefinition<Person>(name));
        Assert.Same(builder.GridDefinition, MVCGridDefinitionTable.GetDefinitionInterface(name));
    }

    [Fact]
    public void A_name_can_be_registered_only_once()
    {
        string name = TestGrids.UniqueName("Twice");
        MVCGridDefinitionTable.Add(name, ValidGrid());

        var ex = Assert.Throws<ArgumentException>(() => MVCGridDefinitionTable.Add(name, ValidGrid()));
        Assert.Contains("already a grid definition", ex.Message);
    }

    [Fact]
    public void An_unknown_or_blank_name_throws()
    {
        Assert.Throws<Exception>(() => MVCGridDefinitionTable.GetDefinitionInterface(TestGrids.UniqueName("Missing")));
        Assert.Throws<ArgumentNullException>(() => MVCGridDefinitionTable.GetDefinitionInterface(" "));
    }

    [Fact]
    public void A_grid_without_RetrieveData_is_refused()
    {
        var builder = ValidGrid().WithRetrieveDataMethod(null!);

        var ex = Assert.Throws<ArgumentException>(() => MVCGridDefinitionTable.Add(TestGrids.UniqueName("NoData"), builder));
        Assert.Contains("RetrieveData", ex.Message);
    }

    [Fact]
    public void Grid_level_sorting_needs_a_default_sort_column()
    {
        string name = TestGrids.UniqueName("NoDefaultSort");
        var builder = ValidGrid().WithSorting(true).WithDefaultSortColumn("  ");

        var ex = Assert.Throws<Exception>(() => MVCGridDefinitionTable.Add(name, builder));
        Assert.Contains("default sort column", ex.Message);
        Assert.Throws<Exception>(() => MVCGridDefinitionTable.GetDefinitionInterface(name));
    }

    [Fact]
    public void Sorting_off_needs_no_default_sort_column()
    {
        string name = TestGrids.UniqueName("Unsorted");

        MVCGridDefinitionTable.Add(name, ValidGrid().WithSorting(false).WithDefaultSortColumn(null!));

        Assert.NotNull(MVCGridDefinitionTable.GetDefinitionInterface(name));
    }

    [Theory]
    [InlineData("page")]
    [InlineData("sort")]
    [InlineData("dir")]
    [InlineData("engine")]
    [InlineData("pagesize")]
    [InlineData("cols")]
    [InlineData("PAGE")]
    [InlineData("FirstName")]
    [InlineData("lastname")]
    public void Additional_query_option_names_may_not_be_reserved_or_column_names(string optionName)
    {
        var builder = ValidGrid().WithAdditionalQueryOptionNames("Status", optionName);

        var ex = Assert.Throws<Exception>(() => MVCGridDefinitionTable.Add(TestGrids.UniqueName("Reserved"), builder));
        Assert.Contains("Invalid additional query option name", ex.Message);
    }

    [Fact]
    public void Additional_query_option_names_that_collide_with_nothing_are_accepted()
    {
        string name = TestGrids.UniqueName("Options");

        MVCGridDefinitionTable.Add(name, ValidGrid().WithAdditionalQueryOptionNames("Status", "pages", "Region"));

        Assert.NotNull(MVCGridDefinitionTable.GetDefinitionInterface(name));
    }
}
