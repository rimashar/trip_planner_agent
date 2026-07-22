from flask import Flask, request, jsonify
import requests
from event_schedule.calendar_service import create_event

app = Flask(__name__)

WEATHER_API_KEY = "9bbf3e78a9b549f4b66110643261407 "
NEWS_API_KEY = "8a595834c5ac4f6eaa122e461a127d29"

@app.get('/weather')
def weather():
    city = request.args.get('city', 'Unknown')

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

        return jsonify({
            "city": data["location"]["name"],
            "summary": data["current"]["condition"]["text"],
            "temp_c": data["current"]["temp_c"]
        })

    except Exception as ex:
        return jsonify({
            "city": city,
            "summary": str(ex),
            "temp_c": None
        }), 500


@app.get('/places')
def places():
    city = request.args.get('city', 'Unknown')

    return jsonify({
        "city": city,
        "places": [
            "Old Town",
            "River Walk",
            "Local Market"
        ]
    })


@app.get('/news')
def news():
    city = request.args.get('city', 'Unknown')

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

        articles = []

        for article in data.get("articles", [])[:5]:
            articles.append({
                "title": article.get("title"),
                "source": article.get("source", {}).get("name"),
                "url": article.get("url")
            })

        return jsonify({
            "city": city,
            "articles": articles
        })

    except Exception as ex:
        return jsonify({
            "city": city,
            "error": str(ex)
        }), 500


@app.get('/schedule')
def schedule():
    event =create_event(
        summary="Team huddle",
        start_time="2026-07-27T10:00:00Z",
        end_time="2026-07-27T11:00:00Z",
        description="Discuss individual progress and team goals."
    )

    if event is not None:
        check = "✅ Event created successfully."
    else:
        check = "❌ Failed to create event."
    return jsonify({
        "event_summary": event.get("summary") if event else None,
        "event_id": event.get("id") if event else None,
        "status": check
    })

if __name__ == '__main__':
    app.run(
        host='127.0.0.1',
        port=8001,
        debug=True
    )