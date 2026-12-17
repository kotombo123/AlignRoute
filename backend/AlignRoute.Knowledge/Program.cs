using System.Text;
using System.Text.Json;
using AlignRoute.Knowledge;

Console.OutputEncoding = Encoding.UTF8;

string dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
var entries = JsonSerializer.Deserialize<TravelKnowledgeEntry[]>(
    File.ReadAllText(Path.Combine(dataDirectory, "rome.json")), jsonOptions) ?? [];
var search = new TravelKnowledgeSearch(entries);
var enricher = new AttractionEnricher(search);

if (args.Length == 0)
{
    var demoAttractions = JsonSerializer.Deserialize<ExplorerAttraction[]>(
        File.ReadAllText(Path.Combine(dataDirectory, "rome-explorer-demo.json")), jsonOptions) ?? [];

    Console.WriteLine("Rome explorer demo");
    foreach (var attraction in demoAttractions)
    {
        var result = enricher.Enrich(attraction);
        Console.WriteLine($"\n#{result.Id} {result.Name} ({result.Category})");
        Console.WriteLine(result.EstimatedVisitMinutes is int minutes
            ? $"Estimated visit: {minutes} min (category-based)"
            : "Estimated visit: unavailable");

        if (result.MaxVisitMinutes is int limit)
        {
            Console.WriteLine($"Visit limit for this ticket or slot: {limit} min");
        }

        Console.WriteLine(result.KnowledgeNote ?? "No match in the local knowledge base.");
        if (result.SourceUrl is string sourceUrl)
        {
            Console.WriteLine($"Source: {sourceUrl}");
        }
    }

    return 0;
}

if (args[0] == "--enrich")
{
    if (args.Length != 3 || !new[] { "Rome", "Roma", "Rzym" }.Contains(args[1], StringComparer.OrdinalIgnoreCase))
    {
        Console.Error.WriteLine("Usage: --enrich Rome <explorer-attractions.json>");
        return 1;
    }

    try
    {
        var attractions = JsonSerializer.Deserialize<ExplorerAttraction[]>(File.ReadAllText(args[2]), jsonOptions)
            ?? throw new JsonException("Expected an array of attraction cards.");
        if (attractions.Any(attraction => attraction is null || string.IsNullOrWhiteSpace(attraction.Name) || attraction.Category is null))
        {
            throw new JsonException("Each attraction card must have a name and a category.");
        }

        Console.WriteLine(JsonSerializer.Serialize(attractions.Select(enricher.Enrich), jsonOptions));
        return 0;
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
    {
        Console.Error.WriteLine($"Could not read the attraction cards: {ex.Message}");
        return 1;
    }
}

string query = string.Join(' ', args);
Console.WriteLine($"Searching Rome: {query}");
var matches = search.SearchByName(query);
if (matches.Count == 0)
{
    Console.WriteLine("No match in the local knowledge base.");
}

foreach (var entry in matches)
{
    Console.WriteLine(entry.Name);
    Console.WriteLine(entry.Description);
    Console.WriteLine(entry.MaxVisitMinutes is int minutes
        ? $"Visit limit for this ticket or slot: {minutes} min"
        : "This source gives no visit limit.");
    Console.WriteLine($"Source: {entry.SourceUrl}");
}

return 0;
