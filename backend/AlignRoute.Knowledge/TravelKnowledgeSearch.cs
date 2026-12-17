namespace AlignRoute.Knowledge;

public sealed record TravelKnowledgeEntry(
    string Name,
    string[] Aliases,
    string SubCategory,
    string Description,
    string SourceUrl,
    int? MaxVisitMinutes);

public sealed class TravelKnowledgeSearch(IReadOnlyList<TravelKnowledgeEntry> entries)
{
    public TravelKnowledgeEntry? FindExactByName(string query)
    {
        string name = query.Trim();
        return entries.FirstOrDefault(entry =>
            entry.Name.Equals(name, StringComparison.OrdinalIgnoreCase) ||
            entry.Aliases.Contains(name, StringComparer.OrdinalIgnoreCase));
    }

    public IReadOnlyList<TravelKnowledgeEntry> SearchByName(string query)
    {
        string name = query.Trim();
        if (name.Length == 0)
        {
            return [];
        }

        return entries.Where(entry =>
            entry.Name.Contains(name, StringComparison.OrdinalIgnoreCase) ||
            entry.Aliases.Any(alias => alias.Contains(name, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
    }
}
