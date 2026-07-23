# Simple Agent System

This starter project contains:

- a .NET web interface,
- a small agent service that can call GitHub Models,
- a lightweight MCP tool server with tools like news api, weather api and calendar event-setter api

## Features provided
- Ask about the weather of any city - "what is the weather in bengaluru?"
- ask about events or news of a city - "what is hapenning in mumbai?"
- set an event on your google calendar - "schedule an event" 
(ps : this feature is currently under development and will be developed to allow the user to set any date, timing and description of event to their calendar or let the agent decide according to requirements and set the calendar itself.
currently contains only default values)

## Run the MCP server

```bash
python mcp_server/server.py
```

## Run the .NET app

```bash
cd AgentApp
dotnet run
```

Then open http://localhost:5000 or the URL shown in the terminal.
