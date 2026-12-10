# Implementation review: REZ-101

Verdict: approve

## Findings
- [minor] `app/api/src/Rezerwo.Api/Rooms/AdminRoomsController.cs:15` – `List` repeats the office check from `AllowedOffice` (line 80) instead of reusing it, which the plan (step 5) asked for. The new code also handles `officeId == null` for managers, which `AllowedOffice(int)` cannot do. Suggested: `if (officeId is not null && !AllowedOffice(officeId.Value)) return Forbid();` and then default a manager's `officeId` to the claim, so there is one rule for "own office".
- [minor] `app/api/src/Rezerwo.Api/Rooms/RoomStatsService.cs:55` – the `equipment` parsing (JSON, empty array → `null`) duplicates `RoomsController.List` (`RoomsController.cs:27`), and `RoomWeeklyStats` repeats every field of `Room`. If the room shape changes, both places have to change. Suggested: a small shared helper for `equipment`, or a follow-up; not required for this ticket.
- [minor] `app/api/src/Rezerwo.Api/Rooms/AdminRoomsController.cs:20` – `Forbid()` returns a 403 without a ProblemDetails body and domain code, which `api/AGENTS.md` asks for. This matches the existing actions in the same controller (lines 32, 54, 63), so it is consistent with the file; changing it belongs to a separate task for the whole controller.
- [minor] `app/api/src/Rezerwo.Api/Rooms/RoomStatsService.cs:30` – an admin call with an `officeId` that does not exist returns `200 []` rather than 404. Acceptable for a list endpoint, but worth stating in the PR description for the frontend task.
- [minor] `app/api/tests/Rezerwo.Api.Tests/RoomWeeklyBookingsTests.cs` – there is no test for a request without `X-User-Id` (expected 401). The `[Authorize]` attribute already existed on the controller, so the risk is low.

## Summary
The implementation follows the approved plan and the three minor points from the plan review: test bookings are inserted as UTC `DateTime` parameters, there is a DST test (moved to the March 2027 change, because `FakeTimeProvider` cannot move the clock backwards from the seeded 2026-12-01), and the new endpoint is flagged for the PR description. Week bounds are computed per office time zone from `TimeProvider` with both Mondays converted separately, cancelled bookings are excluded, empty rooms get 0 through the `LEFT JOIN`, and access is limited to the office manager of the office and the admin, with HTTP tests for each case; `./check.ps1 api` passes 29/29. The findings are cleanups and none blocks the merge.
