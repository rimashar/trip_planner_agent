from datetime import datetime
import requests

from fastapi import FastAPI
from fastmcp import FastMCP

from event_schedule.calendar_service import create_event
from pydantic import BaseModel

WEATHER_API_KEY = "9bbf3e78a9b549f4b66110643261407 "
NEWS_API_KEY = "8a595834c5ac4f6eaa122e461a127d29"

class scheduleRequest(BaseModel):
    summary: str
    start_time: datetime
    end_time: datetime
    description: str

# MCP Server
mcp = FastMCP("TravelAssistant")

# FastAPI App
app = FastAPI()


# =====================================================
# MCP TOOLS
# =====================================================

@mcp.tool()
def weather(city: str):
    try:
        response = requests.get(
            "https://api.weatherapi.com/v1/current.json",
            params={
                "key": WEATHER_API_KEY,
                "q": city
            },
            timeout=10
        )

        response.raise_for_status()

        data = response.json()

        return {
            "city": data["location"]["name"],
            "summary": data["current"]["condition"]["text"],
            "temp_c": data["current"]["temp_c"]
        }

    except Exception as ex:
        return {
            "city": city,
            "summary": str(ex),
            "temp_c": None
        }


@mcp.tool()
def places(city: str):
    return {
        "city": city,
        "places": [
            "Old Town",
            "River Walk",
            "Local Market"
        ]
    }


@mcp.tool()
def news(city: str):
    try:
        response = requests.get(
            "https://newsapi.org/v2/everything",
            params={
                "q": city,
                "pageSize": 5,
                "sortBy": "publishedAt",
                "language": "en",
                "apiKey": NEWS_API_KEY
            },
            timeout=10
        )

        response.raise_for_status()

        data = response.json()

        return {
            "city": city,
            "articles": [
                {
                    "title": article.get("title"),
                    "source": article.get("source", {}).get("name"),
                    "url": article.get("url")
                }
                for article in data.get("articles", [])[:5]
            ]
        }

    except Exception as ex:
        return {
            "city": city,
            "error": str(ex)
        }


@mcp.tool()
def schedule(
    summary: str,
    start_time: datetime,
    end_time: datetime,
    description: str = None
):
    event = create_event(
        summary=summary,
        start_time=start_time.isoformat(),
        end_time=end_time.isoformat(),
        description=description
    )
    
    success = event and event.get("id")
    return {
        "event_summary": event.get("summary") if event else None,
        "event_id": event.get("id") if event else None,
        "status": (
            "✅ Event created successfully." if success
            else "❌ Failed to create event."
        )
    }


# =====================================================
# HTTP COMPATIBILITY LAYER
# =====================================================

@app.get("/weather")
def weather_route(city: str):
    return weather(city)


@app.get("/places")
def places_route(city: str):
    return places(city)


@app.get("/news")
def news_route(city: str):
    return news(city)


@app.post("/schedule")
def schedule_route(request: scheduleRequest):
    return schedule(
        request.summary,
        request.start_time,
        request.end_time,
        request.description
    )


# =====================================================
# MCP ENDPOINTS
# =====================================================

app.mount("/mcp", mcp.http_app())


if __name__ == "__main__":
    import uvicorn

    uvicorn.run(
        app,
        host="127.0.0.1",
        port=8001
    )