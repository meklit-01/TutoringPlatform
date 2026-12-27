# Tutoring Platform

React (Vite) frontend + ASP.NET Core 10 Web API (controllers).

## Run it
Needs the .NET 10 SDK and Node.js 22.12 or newer. Use two terminals.

    cd backend
    dotnet run --project TutoringApi        # http://localhost:5080

    cd frontend
    npm install
    npm run dev                             # open http://localhost:5173

Tests (timezone rules):

    cd backend
    dotnet run --project TutoringApi.Tests

## Try it
1. Book: pick a student, subject and tutor, then click a time.
2. Sessions: the seeded past session for Kenji can be marked completed, then rated.
3. Manage: add subjects, tutors, students and weekly availability.

## Backend folders
- `Controllers` - API endpoints
- `Dtos` - request and response shapes, one per file
- `Models` - stored data, one per file
- `Services` - timezone and booking rules
- `Data` - JSON file storage and demo data

## How the integration works
React calls `/api/...`. The Vite dev server forwards those calls to port 5080
(see `frontend/vite.config.js`), so no CORS setup is needed in development.
For production, serve the built `dist/` folder and `/api` from the same origin.

## Timezone rules (the hard part)
| Rule | Where |
|---|---|
| Availability is stored as weekly LOCAL time plus the tutor's IANA zone | `Models/AvailabilityWindow.cs`, `Models/Tutor.cs` |
| Booked sessions are stored in UTC | `Models/Session.cs` |
| Slots are converted to UTC date by date, so daylight saving is applied | `Services/SlotGenerator.cs` |
| A time skipped by a clock change is not offered | `Services/TimeZones.cs` |
| A time that happens twice means the first occurrence only | `Services/TimeZones.cs` |
| The API rejects times without `Z` or an offset | `Controllers/SessionsController.cs` |
| The browser converts UTC to the viewer's zone for display only | `frontend/src/time.js` |

Why not store availability in UTC? "Mondays 09:00 in London" is 09:00 UTC in winter
and 08:00 UTC in summer. A stored UTC value would be wrong for half the year.

## API
| Method | Path |
|---|---|
| GET, POST | `/api/subjects`, `/api/tutors`, `/api/students` |
| POST | `/api/tutors/{id}/availability` |
| DELETE | `/api/tutors/{id}/availability/{windowId}` |
| GET | `/api/tutors/{id}/slots?week=0&duration=60&studentId=` |
| GET, POST | `/api/sessions` |
| POST | `/api/sessions/{id}/cancel`, `/complete`, `/rating` |

## Limits (kept simple on purpose)
- No login: anyone can act as any student or manage any tutor. Add authentication before real use.
- Data is saved to `backend/TutoringApi/data.json`. Delete it to reset the demo data.
  It suits one server process; use EF Core with a real database after that.
- Availability windows cannot cross midnight, and there are no holidays or one-off days off.
- Slots start every 30, 60 or 90 minutes (the chosen length) from the window start.
