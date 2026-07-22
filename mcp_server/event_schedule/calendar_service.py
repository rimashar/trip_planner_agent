from event_schedule.auth import get_credentials
from googleapiclient.discovery import build
from googleapiclient.errors import HttpError

def get_calendar_service():
    """Get the Google Calendar API service instance."""
    creds = get_credentials()
    service = build("calendar", "v3", credentials=creds)
    return service

def create_event(summary, start_time, end_time, description=None):
    service = get_calendar_service()
    event_body = {
        "summary":summary,
        "start": {"dateTime": start_time, "timeZone": "UTC"},
        "end": {"dateTime": end_time, "timeZone": "UTC"},
        "description": description or "",
    }
    try:
        event = service.events().insert(calendarId="primary", body=event_body).execute()
        print(f"Event created: {event.get('summary')} (ID: {event.get('id')})")
        return event
    except HttpError as error:
        print(f"An error occurred: {error}")
        return None


