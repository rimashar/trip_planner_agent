using AgentApp;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<GitHubModelsOptions>(builder.Configuration.GetSection("GitHubModels"));
builder.Services.Configure<McpOptions>(builder.Configuration.GetSection("Mcp"));
builder.Services.AddSingleton<AgentService>();
builder.Services.AddHttpClient<McpClientService>();
builder.Services.AddHttpClient();

var app = builder.Build();

app.MapGet("/", () => Results.Content(GetHomePage(), "text/html; charset=utf-8"));
app.MapPost("/api/chat", async (ChatRequest request, AgentService agent) =>
{
    if (string.IsNullOrWhiteSpace(request.Message))
    {
        return Results.BadRequest(new { error = "Please enter a message." });
    }

    var response = await agent.ChatAsync(request.Message);
    return Results.Ok(response);
});

app.Run();

static string GetHomePage()
{
    return """
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>Simple Agent App</title>
  <style>
    body { font-family: Arial, sans-serif; margin: 2rem; background: #f6f8fb; color: #111827; }
    .card { max-width: 780px; margin: 0 auto; background: white; padding: 1.5rem; border-radius: 12px; box-shadow: 0 8px 24px rgba(0,0,0,0.08); }
    .messages { min-height: 280px; border: 1px solid #e5e7eb; border-radius: 10px; padding: 1rem; margin-bottom: 1rem; background: #fcfdff; }
    .msg { margin-bottom: 0.7rem; }
    .user { font-weight: 600; color: #2563eb; }
    .assistant { color: #111827; }
    form { display: flex; gap: 0.75rem; }
    input { flex: 1; padding: 0.75rem; border-radius: 8px; border: 1px solid #d1d5db; }
    button { padding: 0.75rem 1rem; border: none; border-radius: 8px; background: #2563eb; color: white; cursor: pointer; }
    button:hover { background: #1d4ed8; }
    .hint { color: #6b7280; font-size: 0.95rem; margin-top: 0.5rem; }
  </style>
</head>
<body>
  <div class="card">
    <h2>Simple Agent App</h2>
    <p>Ask about the weather, places, or events.</p>
    <div id="messages" class="messages"></div>
    <form id="chat-form">
      <input id="message" placeholder="Try: What's the weather in Lisbon?" />
      <button type="submit">Send</button>
    </form>
    <div class="hint">This starter app uses a .NET interface, a GitHub Models connection, and a local MCP-style tool server.</div>
  </div>

  <script>
    const form = document.getElementById('chat-form');
    const input = document.getElementById('message');
    const messages = document.getElementById('messages');

    function addMessage(text, who) {
      const row = document.createElement('div');
      row.className = 'msg';
      row.innerHTML = `<div class="${who}">${who === 'user' ? 'You' : 'Assistant'}</div><div>${text}</div>`;
      messages.appendChild(row);
    }

    form.addEventListener('submit', async (event) => {
      event.preventDefault();
      const value = input.value.trim();
      if (!value) return;

      addMessage(value, 'user');
      input.value = '';

      const response = await fetch('/api/chat', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ message: value })
      });

      const data = await response.json();
      addMessage(data.reply, 'assistant');
    });
  </script>
</body>
</html>
""";
}
