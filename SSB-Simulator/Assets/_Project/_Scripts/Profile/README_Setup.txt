PROFILE STATS INTEGRATION

Files:
- ProfileStatsManager.cs: requests GET /api/v1/me/stats with the current Bearer token.
- ProfileStatsUI.cs: displays overall and PGT/HGT/CT/FGT statistics in TextMeshPro labels.

SETUP
1. Copy both .cs files into Assets/_Project/_Scripts/Profile/ (or your existing Scripts folder).
2. In the Profile scene, create an empty GameObject named ProfileStatsManager and attach ProfileStatsManager.cs.
3. Add ProfileStatsUI.cs to your stats panel/controller GameObject.
4. Assign the TMP_Text fields in the Inspector. Overall fields: totalLevelsClearedText, overallBestTimeText.
   For each PGT/HGT/CT/FGT category assign levels, best time, total time, rank and furthest progress labels.
5. Optionally assign statusText and refreshButton.
6. Log in first. The scripts use AuthManager.Instance.CurrentBearerToken, falling back to PlayerPrefs "auth_token".
7. Enter Play Mode and inspect Console for [ProfileStats] and [ProfileStatsUI].

API
GET https://gameapi.veerashrayaacademy.com/api/v1/me/stats
Headers:
Authorization: Bearer <login token>
Accept: application/json

Durations are milliseconds in the API and are formatted as mm:ss or hh:mm:ss. Empty categories display 0 / --.

IMPORTANT
This code fetches and displays stats. Your existing AuthManager.SubmitLevelRun(levelId, durationMs, uniqueRunId) submits completed levels to POST /levels/complete. Call it only after a real level completion. After it returns true, call ProfileStatsUI.RefreshStats() to refresh the profile stats. API server must be available and the login token must be valid.
