using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using System.Text.Json.Serialization;
using System.Diagnostics.CodeAnalysis;

namespace AgentApp;

public sealed class GitHubModelsOptions
{
    public string Endpoint { get; set; } = "https://models.github.ai/inference/chat/completions";
    public string Model { get; set; } = "gpt-4o";
    public string ApiKey { get; set; } = "";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}

public sealed class McpOptions
{
    public string BaseUrl { get; set; } = "http://127.0.0.1:8001";
}

public sealed class ChatRequest
{
    public string Message { get; set; } = string.Empty;
}

public sealed class ChatResponse
{
    public string Reply { get; set; } = string.Empty;
    public List<string> ToolResults { get; set; } = new();
    public bool UsedTools { get; set; }
    public string Mode { get; set; } = "fallback";
}

public class EventDetails
{
    [JsonPropertyName("summary")] public string Summary { get; set; } = string.Empty;
    [JsonPropertyName("start_time")] public string Start_Time { get; set; } = string.Empty;
    [JsonPropertyName("end_time")] public string End_Time { get; set; } = string.Empty;
    [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
}

public sealed class AgentService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly McpClientService _mcpClient;
    private readonly GitHubModelsOptions _options;

    public AgentService(IHttpClientFactory httpClientFactory, McpClientService mcpClient, IOptions<GitHubModelsOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _mcpClient = mcpClient;
        _options = options.Value;
    }

    public async Task<ChatResponse> ChatAsync(string message)
    {
        
        Console.WriteLine($"ApiKey: '{_options.ApiKey}'");
        Console.WriteLine($"Configured: {_options.IsConfigured}");
        var toolResults = new List<string>();
        var lower = message.ToLowerInvariant();

        var intent = await AskGitHubModelsAsync($"Only in one word, describe the intention of the message (schedule, weather, news). example: if user asks what is hapenning in bengaluru, tell about news of bengaluru. If user says I want to go to barcelona, schedule a trip to barcelona. : {message}");
        var norm_intent = intent?.Trim().TrimEnd('.', ',', '!', '?');
        Console.WriteLine($"Intention: {norm_intent}");
        
        if (string.Equals(norm_intent, "Weather", StringComparison.OrdinalIgnoreCase))
        {
            var city = ExtractCity(message);
            var weather = await _mcpClient.GetWeatherAsync(city);
            toolResults.Add(weather);
        }

        if (string.Equals(norm_intent, "News", StringComparison.OrdinalIgnoreCase))
        {
            var city = ExtractCity(message);

            var news = await _mcpClient.GetNewsAsync(city);

            toolResults.Add(news);
        }

        if (string.Equals(norm_intent, "Schedule", StringComparison.OrdinalIgnoreCase))
        {
            DateTime now = DateTime.Now;
            string schedule_info = await AskGitHubModelsAsync($$"""
                Extract meeting details from the user's request based on given start/end date,
                duration of visit, place of visit, etc.
                if date and time not given, create a one week default schedule from now. 
                current date and time is : {{now}}

                {
                "summary": "string",
                "start_time": "ISO-8601 UTC timestamp",
                "end_time": "ISO-8601 UTC timestamp",
                "description": "string"
                }

                Do not include markdown, explanations, or any other text : {{message}}
                """);
            Console.WriteLine($"Schedule info: {schedule_info}");
            var eventDetails = JsonSerializer.Deserialize<EventDetails>(schedule_info);
            Console.WriteLine($"Event details: {eventDetails?.Summary}, {eventDetails?.Start_Time}, {eventDetails?.End_Time}, {eventDetails?.Description}");
            string summary = eventDetails?.Summary ?? "no summary provided";
            string description = eventDetails?.Description ?? "no description provided";
            DateTime startTime = DateTime.Parse(eventDetails?.Start_Time ?? "no start time provided");
            DateTime endTime = DateTime.Parse(eventDetails?.End_Time ?? "no end time provided");

            var notify = await _mcpClient.EventScheduleAsync(startTime, endTime, summary, description);
            Console.WriteLine($"Schedule tool: {notify}");
            return new ChatResponse { Reply = notify, Mode = "schedule" };
        }

        if (_options.IsConfigured)
        {
            var prompt = $"User request: {message}. Tool results: {string.Join(" ", toolResults)}. Create a detailed answer using the tool information. Explain the results clearly. Provide useful recommendations and context. Do not display raw JSON.";
            var reply = await AskGitHubModelsAsync(prompt);
            return new ChatResponse { Reply = reply, ToolResults = toolResults, UsedTools = toolResults.Count > 0, Mode = "github-models" };
        }

        var fallback = BuildFallbackResponse(message, toolResults);
        return new ChatResponse { Reply = fallback, ToolResults = toolResults, UsedTools = toolResults.Count > 0, Mode = "fallback" };
    }

    private async Task<string> AskGitHubModelsAsync(string prompt)
    {
        if (!_options.IsConfigured)
        {
            return "GitHub Models is not configured. Set the GITHUB_MODELS_API_KEY environment variable or add it to appsettings.json to enable AI responses.";
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            var payload = new
            {
                model = _options.Model,
                messages = new[]
                {
                    new { role = "system", content = """You are an expert travel and weather assistant. When weather data is provided explain the weather in natural language mention the temperature and weather conditions describe what the weather feels like recommend appropriate clothing suggest suitable outdoor and indoor activities mention any precautions users should take. When places or events data is provided highlight the most interesting recommendations explain why they may be worth visiting and connect the recommendations to the current weather when appropriate. Provide a detailed and engaging response. Write 2 to 4 paragraphs. Use a friendly and helpful tone. Never display raw JSON. Never mention tool outputs or APIs. Present the information as if you know it directly.""" },
                    new { role = "user", content = prompt }
                },
                temperature = 0.7
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            request.Headers.Add("Accept", "application/json");
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await client.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return $"The model call failed with status {(int)response.StatusCode}: {json}";
            }

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
            {
                var firstChoice = choices[0];
                if (firstChoice.TryGetProperty("message", out var message) && message.TryGetProperty("content", out var content))
                {
                    if (content.ValueKind == JsonValueKind.String)
                    {
                        return content.GetString() ?? "No response generated.";
                    }

                    if (content.ValueKind == JsonValueKind.Array)
                    {
                        var text = string.Join("", content.EnumerateArray().Select(x => x.GetProperty("text").GetString() ?? string.Empty));
                        return string.IsNullOrWhiteSpace(text) ? "No response generated." : text;
                    }
                }
            }

            return json;
        }
        catch (Exception ex)
        {
            return $"The model call failed. Details: {ex.Message}";
        }
    }

    private static string BuildFallbackResponse(string message, IReadOnlyList<string> toolResults)
    {
        if (toolResults.Count > 0)
        {
            return $"I used local tool results to answer your request.\n{string.Join("\n", toolResults)}";
        }

        return "I can help with weather, places, and events. Try asking: 'What is the weather in Lisbon?' or 'Find restaurants in Barcelona.'";
    }

    private static string ExtractCity(string message)
    {
        var parts = message.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[^1] : "Unknown";
    }
}

public sealed class McpClientService
{
    private readonly HttpClient _httpClient;
    private readonly McpOptions _options;

    public McpClientService(HttpClient httpClient, IOptions<McpOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    

    public async Task<string> GetWeatherAsync(string city)
    {
        Console.WriteLine($"MCP URL: {_options.BaseUrl}");
        var response = await _httpClient.GetAsync($"{_options.BaseUrl}/weather?city={Uri.EscapeDataString(city)}");
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        return $"Weather tool: {content}";
    }

    

    public async Task<string> SearchPlacesAsync(string city)
    {
        var response = await _httpClient.GetAsync($"{_options.BaseUrl}/places?city={Uri.EscapeDataString(city)}");
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        return $"Places tool: {content}";
    }

    public async Task<string> SearchEventsAsync(string city)
    {
        var response = await _httpClient.GetAsync($"{_options.BaseUrl}/events?city={Uri.EscapeDataString(city)}");
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        return $"Events tool: {content}";
    }

    public async Task<string> EventScheduleAsync(
        DateTime startDate,
        DateTime endDate,
        string title,
        string description)
    {
        var payload = new
        {
            summary = title,
            start_time = startDate,
            end_time = endDate,
            description = description
        };

       var response = await _httpClient.PostAsJsonAsync(
            $"{_options.BaseUrl}/schedule",
            payload);

        var content = await response.Content.ReadAsStringAsync();

        Console.WriteLine($"Status Code: {response.StatusCode}");
        Console.WriteLine($"Response Content: {content}");

        response.EnsureSuccessStatusCode();
        return $"Schedule tool: {content}";
    }


    public async Task<string> GetNewsAsync(string city)
    {
        var response = await _httpClient.GetAsync(
            $"{_options.BaseUrl}/news?city={Uri.EscapeDataString(city)}");

        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();

        return $"News tool: {content}";
    }
}
