# Plan review: REZ-101

Verdict: ready

## Findings
- [minor] Tests insert extra bookings "through `Db`", but the plan does not say in what format. `bookings.starts_at_utc` is TEXT, and the seed and `RoomsController.Availability` pass `DateTime` (UTC) parameters, so Microsoft.Data.Sqlite stores `yyyy-MM-dd HH:mm:ss`. A literal ISO string such as `'2026-11-29T22:30:00Z'` compares greater than `'2026-11-29 23:00:00'` (`T` > space), so the Sunday 23:30 booking would be counted and the boundary test would fail for the wrong reason. Fix: in the tests, insert with `DateTime` parameters of kind `Utc` (or reuse the column list from `SqliteExtensions.InsertBooking`).
- [minor] The DST risk is left to code review, but `ApiFactory.Clock` is a `FakeTimeProvider` and can be moved after startup with `Clock.SetUtcNow(...)`. Add a test: clock `2026-10-21T09:00:00Z` (DST ends Sunday 2026-10-25 in Warsaw), insert a booking in room 1 at `2026-10-25T22:30:00Z` (Sun 23:30 CET, still in the week) and expect it to be counted. With a "start + 7 days" bug the week would end at `2026-10-25T22:00:00Z` and the test would catch it. The seed bookings are in November and December, so the baseline for room 1 that week is 0 plus the inserted bookings.
- [minor] The ticket says that the API consumer "fetches the list of rooms from the API" and gets the count. The plan adds `GET /admin/rooms` instead of extending `GET /rooms`. The reason (REZ-100 rule 9, counts not visible to employees) is sound and is listed under Risks, but it is a contract decision. Note it in the PR description so the follow-up frontend task uses the right endpoint.

## What is good
- All sections are present; 6 steps in a buildable order, each checkable.
- Files and symbols exist: `RoomModels.cs`, `AdminRoomsController` with `Authorize(Roles = "office_manager,admin")` and `AllowedOffice`, `Program.cs` registrations, `ApiFactory` with a `FakeTimeProvider` at `2026-12-01T09:00:00Z`, `RoomsController.Availability` as the pattern for UTC parameters. `RoomStatsService.cs` and `RoomWeeklyBookingsTests.cs` are correctly marked as new.
- Every ticket requirement maps to a step and a test: count per room (steps 3, 5; admin test), room with no bookings gets 0 (Lisbon rooms 7–9), cancelled bookings excluded (cancelled test), change has tests (step 6).
- The plan applies the epic rules that the ticket depends on but does not repeat: week from Monday 00:00 in the office time zone (rule 6) and access limited to the office manager and admin (rule 9), with tests for both, including 403 for an employee and for another office.
- The seed baseline (4 bookings in each of rooms 1–5, none in Lisbon this week) matches `SqliteExtensions.SeedAsync` for the test clock.
- The public `GET /rooms` contract is protected by a test.
- Risks name the real open points: alignment with the weekly report definitions, counting by `status <> 'cancelled'` once a pending status exists, and DST.
