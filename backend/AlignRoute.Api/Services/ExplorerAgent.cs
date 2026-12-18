using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AlignRoute.Api.Models;

namespace AlignRoute.Api.Services;

public class ExplorerAgent
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly ILogger<ExplorerAgent> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ExplorerAgent(HttpClient httpClient, IConfiguration config, ILogger<ExplorerAgent> logger)
    {
        _httpClient = httpClient;
        _config = config;
        _logger = logger;
    }

    public async Task<List<Attraction>> GenerateAttractionsAsync(int sessionId, string destination)
    {
        var baseUrl = _config["LlmSettings:BaseUrl"]?.TrimEnd('/')
            ?? "https://llm.hpc.psnc.pl/v1";
        var apiKey = _config["LlmSettings:ApiKey"]
            ?? Environment.GetEnvironmentVariable("LLM_API_KEY")
            ?? throw new InvalidOperationException("Missing PSNC API key (LlmSettings:ApiKey or LLM_API_KEY).");
        var model = _config["LlmSettings:Model"] ?? "gpt-oss_120b";
        var minCount = _config.GetValue<int>("LlmSettings:MinAttractions", 5);
        var maxCount = _config.GetValue<int>("LlmSettings:MaxAttractions", 15);
        var targetCount = (minCount + maxCount) / 2;

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var messages = new JsonArray
        {
            new JsonObject
            {
                ["role"] = "system",
                ["content"] = $$"""
                    You are the travel explorer for AlignRoute.
                    Generate unique attractions for the requested destination. Write the names, descriptions,
                    and categories in English. Use established local names for attractions without an English name.
                    Return between {{minCount}} and {{maxCount}} attractions.
                    Return only a JSON array, without Markdown or surrounding text, in this format:
                    [
                      { "name": "Attraction name", "description": "A short description in two sentences", "category": "Category (e.g. Monument, Food, Nature, Culture)" }
                    ]
                    """
            },
            new JsonObject
            {
                ["role"] = "user",
                ["content"] = $"List attractions for this destination: {destination}"
            }
        };

        var firstReply = await SendChatCompletionAsync($"{baseUrl}/chat/completions", model, messages);
        var attractions = ParseAttractionsFromContent(firstReply, sessionId);

        if (attractions.Count < minCount || attractions.Count > maxCount)
        {
            var reason = attractions.Count < minCount ? "too few" : "too many";
            _logger.LogInformation("Adjusting attractions ({Reason}): received {Count}, expected {Min}-{Max}.",
                reason, attractions.Count, minCount, maxCount);

            messages.Add(new JsonObject
            {
                ["role"] = "assistant",
                ["content"] = firstReply
            });

            messages.Add(new JsonObject
            {
                ["role"] = "user",
                ["content"] = $"[TOOL_RESULT: adjust_attractions_list] Returned {attractions.Count} attractions ({reason}). " +
                              $"Revise the list to include exactly {targetCount} unique attractions for {destination} in English. " +
                              "Return only a JSON array."
            });

            var secondReply = await SendChatCompletionAsync($"{baseUrl}/chat/completions", model, messages);
            attractions = ParseAttractionsFromContent(secondReply, sessionId);
        }

        return attractions;
    }

    private async Task<string> SendChatCompletionAsync(string endpointUrl, string model, JsonArray messages)
    {
        var payload = new JsonObject
        {
            ["model"] = model,
            ["messages"] = messages.DeepClone(),
            ["temperature"] = 0.7
        };

        using var content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync(endpointUrl, content);
        var responseBody = await response.Content.ReadAsStringAsync();
        
        _logger.LogInformation("================ SUROWY JSON ===========\n{Body}", responseBody);
        
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("PSNC API error ({StatusCode}): {Body}", response.StatusCode, responseBody);
            throw new HttpRequestException($"The PSNC API returned error {(int)response.StatusCode}: {responseBody}");
        }

        var root = JsonNode.Parse(responseBody)
            ?? throw new InvalidOperationException("The PSNC API returned an empty response.");

        return root["choices"]?[0]?["message"]?["content"]?.GetValue<string>() ?? "[]";
    }

    private static List<Attraction> ParseAttractionsFromContent(string rawContent, int sessionId)
    {
        var cleaned = rawContent.Trim();
        var startIdx = cleaned.IndexOf('[');
        var endIdx = cleaned.LastIndexOf(']');
        if (startIdx >= 0 && endIdx > startIdx)
        {
            cleaned = cleaned[startIdx..(endIdx + 1)];
        }

        var dtos = JsonSerializer.Deserialize<List<AttractionDto>>(cleaned, JsonOptions) ?? new();

        return dtos.Select(d => new Attraction
        {
            SessionId = sessionId,
            Name = d.Name ?? "Unknown attraction",
            Description = d.Description ?? string.Empty,
            Category = d.Category ?? "General"
        }).ToList();
    }

    private sealed class AttractionDto
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Category { get; set; }
    }
}
