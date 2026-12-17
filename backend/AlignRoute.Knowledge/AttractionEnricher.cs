namespace AlignRoute.Knowledge;

public sealed record ExplorerAttraction(int Id, string Name, string Category);

public sealed record AttractionForPlanning(
    int Id,
    string Name,
    string Category,
    string? SubCategory,
    int? EstimatedVisitMinutes,
    string? DurationSource,
    int? MaxVisitMinutes,
    string? KnowledgeNote,
    string? SourceUrl);

public sealed class AttractionEnricher(TravelKnowledgeSearch search)
{
    public AttractionForPlanning Enrich(ExplorerAttraction attraction)
    {
        var entry = search.FindExactByName(attraction.Name);
        string category = attraction.Category.Trim().ToLowerInvariant() switch
        {
            "muzeum" => "Museum",
            "kultura" => "Culture",
            "natura" => "Nature",
            "zabytki" => "Monument",
            "jedzenie" => "Food",
            "ogólne" => "General",
            _ => attraction.Category
        };
        string durationCategory = entry?.SubCategory ?? category.Trim().ToLowerInvariant();
        int? estimate = durationCategory switch
        {
            "archaeological_complex" or "major_museum" or "museum" => 90,
            "culture" or "nature" => 60,
            "monument" or "monuments" => 45,
            "church" => 30,
            "fountain" => 15,
            _ => null
        };

        if (estimate is int minutes && entry?.MaxVisitMinutes is int limit)
        {
            estimate = Math.Min(minutes, limit);
        }

        return new AttractionForPlanning(
            attraction.Id,
            attraction.Name,
            category,
            entry?.SubCategory,
            estimate,
            estimate.HasValue ? "category_default" : null,
            entry?.MaxVisitMinutes,
            entry?.Description,
            entry?.SourceUrl);
    }
}
