using System.Security.Principal;
using MVCGrid.Abstractions;
using MVCGrid.Interfaces;
using MVCGrid.Models;

namespace MVCGrid.UnitTests;

/// <summary>A query string held in a dictionary; absent keys read as null, like HttpRequest.QueryString.</summary>
internal sealed class FakeQueryString : IQueryStringReader
{
    private readonly Dictionary<string, string> _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public FakeQueryString(params (string Key, string Value)[] values)
    {
        foreach (var (key, value) in values)
        {
            _values[key] = value;
        }
    }

    public string this[string key] => _values.TryGetValue(key, out var value) ? value : null!;
}

/// <summary>Records what a rendering engine sets on the response.</summary>
internal sealed class FakeGridResponse : IGridResponse
{
    public string ContentType { get; set; } = "";

    public List<(string Name, string Value)> Headers { get; } = new List<(string Name, string Value)>();

    public void AddHeader(string name, string value) => Headers.Add((name, value));
}

internal sealed class Person
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public Address? Home { get; set; }
}

internal sealed class Address
{
    public string City { get; set; } = "";
}

internal static class TestGrids
{
    /// <summary>A unique grid name, since MVCGridDefinitionTable is one static table for the whole run.</summary>
    public static string UniqueName(string stem) => stem + "_" + Guid.NewGuid().ToString("N");

    public static List<Person> People(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new Person { Id = i, FirstName = "First" + i, LastName = "Last" + i })
            .ToList();

    /// <summary>
    /// A grid over <paramref name="people"/> whose RetrieveData honours paging the way a consumer must.
    /// </summary>
    public static MVCGridBuilder<Person> PersonGrid(List<Person> people, bool paging = true, int itemsPerPage = 10)
    {
        return new MVCGridBuilder<Person>()
            .AddColumns(cols =>
            {
                cols.Add("Id").WithValueExpression(p => p.Id.ToString()).WithSorting(true).WithAllowChangeVisibility(true);
                cols.Add("FirstName").WithHeaderText("First Name").WithValueExpression(p => p.FirstName)
                    .WithSorting(true).WithFiltering(true).WithAllowChangeVisibility(true);
                cols.Add("LastName").WithHeaderText("Last Name").WithValueExpression(p => p.LastName)
                    .WithSorting(true).WithAllowChangeVisibility(true);
            })
            .WithSorting(true, "Id", SortDirection.Asc)
            .WithFiltering(true)
            .WithPaging(paging, itemsPerPage)
            .WithRetrieveDataMethod(ctx =>
            {
                var options = ctx.QueryOptions;
                IEnumerable<Person> query = people;
                int? offset = options.GetLimitOffset();
                int? rowcount = options.GetLimitRowcount();
                if (offset.HasValue && rowcount.HasValue)
                {
                    query = query.Skip(offset.Value).Take(rowcount.Value);
                }

                return new QueryResult<Person> { Items = query.ToList(), TotalRecords = people.Count };
            });
    }

    public static GridContext Context(IMVCGridDefinition definition, QueryOptions options, string gridName = "Grid", IPrincipal? user = null)
    {
        return new GridContext
        {
            GridName = gridName,
            GridDefinition = definition,
            QueryOptions = options,
            HandlerPath = "/mvcgrid",
            User = user!,
        };
    }
}
