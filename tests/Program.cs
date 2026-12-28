using System;
using System.Linq;
using SoftForexSessions.Core;

var calendar = new SessionCalendar();
int count = 0;
DateTime Utc(int y, int m, int d, int hour = 0) =>
    new DateTime(y, m, d, hour, 0, 0, DateTimeKind.Utc);
void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
    count++;
    Console.WriteLine("PASS: " + message);
}

var winter = calendar.GetWindows(Utc(2026, 1, 11, 20), Utc(2026, 1, 13), true);
var summer = calendar.GetWindows(Utc(2026, 7, 12, 20), Utc(2026, 7, 14), true);
Check(winter.Any(w => w.Kind == SessionKind.Sydney && w.StartUtc == Utc(2026, 1, 11, 21)), "Sydney January UTC 21:00");
Check(summer.Any(w => w.Kind == SessionKind.Sydney && w.StartUtc == Utc(2026, 7, 12, 22)), "Sydney July UTC 22:00");
Check(winter.Any(w => w.Kind == SessionKind.Tokyo && w.StartUtc == Utc(2026, 1, 12)), "Tokyo January UTC 00:00");
Check(summer.Any(w => w.Kind == SessionKind.Tokyo && w.StartUtc == Utc(2026, 7, 13)), "Tokyo July UTC 00:00");
Check(winter.Any(w => w.Kind == SessionKind.London && w.StartUtc == Utc(2026, 1, 12, 8)), "London January UTC 08:00");
Check(summer.Any(w => w.Kind == SessionKind.London && w.StartUtc == Utc(2026, 7, 13, 7)), "London July UTC 07:00");
Check(winter.Any(w => w.Kind == SessionKind.NewYork && w.StartUtc == Utc(2026, 1, 12, 13)), "New York January UTC 13:00");
Check(summer.Any(w => w.Kind == SessionKind.NewYork && w.StartUtc == Utc(2026, 7, 13, 12)), "New York July UTC 12:00");
Check(summer.Any(w => w.Kind == SessionKind.None && w.StartUtc == Utc(2026, 7, 13, 21) && w.EndUtc == Utc(2026, 7, 13, 22)), "July gap 21:00-22:00 UTC (02:30-03:30 IST)");
Check(!calendar.GetWindows(Utc(2026, 7, 13), Utc(2026, 7, 14), false).Any(w => w.Kind == SessionKind.None), "NONE can be disabled");
Check(!calendar.GetWindows(Utc(2026, 7, 18), Utc(2026, 7, 19), true).Any(), "No Saturday sessions");
Check(!calendar.GetWindows(Utc(2026, 7, 13), Utc(2026, 7, 13), true).Any(), "Empty interval");
var all = calendar.GetWindows(Utc(2026, 1, 1), Utc(2027, 1, 1), true);
Check(all.All(w => w.StartUtc < w.EndUtc), "All windows positive");
Check(all.Zip(all.Skip(1), (a, b) => a.EndUtc <= b.StartUtc).All(x => x), "No overlaps throughout 2026");
Check(all.Where(w => w.Kind == SessionKind.None).All(w => w.EndUtc - w.StartUtc <= TimeSpan.FromHours(6)), "No weekend gap marking");

// Exercise the staggered US, UK and Australian DST transitions in 2027.
var all2027 = calendar.GetWindows(Utc(2027, 1, 1), Utc(2028, 1, 1), true);
void ExpectOpen(SessionKind kind, DateTime expectedUtc)
{
    Check(all2027.Any(w => w.Kind == kind && w.StartUtc == expectedUtc),
        $"{kind} opens at {expectedUtc:yyyy-MM-dd HH:mm} UTC");
}

ExpectOpen(SessionKind.NewYork, Utc(2027, 3, 12, 13));
ExpectOpen(SessionKind.NewYork, Utc(2027, 3, 15, 12));
ExpectOpen(SessionKind.London, Utc(2027, 3, 15, 8));
ExpectOpen(SessionKind.London, Utc(2027, 3, 29, 7));
ExpectOpen(SessionKind.Sydney, Utc(2027, 3, 28, 21));
ExpectOpen(SessionKind.Sydney, Utc(2027, 4, 4, 22));
ExpectOpen(SessionKind.Sydney, Utc(2027, 9, 30, 22));
ExpectOpen(SessionKind.Sydney, Utc(2027, 10, 3, 21));
ExpectOpen(SessionKind.London, Utc(2027, 10, 29, 7));
ExpectOpen(SessionKind.London, Utc(2027, 11, 1, 8));
ExpectOpen(SessionKind.NewYork, Utc(2027, 11, 1, 12));
ExpectOpen(SessionKind.NewYork, Utc(2027, 11, 8, 13));
ExpectOpen(SessionKind.Tokyo, Utc(2027, 3, 15, 0));
ExpectOpen(SessionKind.Tokyo, Utc(2027, 11, 1, 0));

Check(all2027.All(w => w.StartUtc < w.EndUtc), "All 2027 windows positive");
Check(all2027.Zip(all2027.Skip(1), (a, b) => a.EndUtc <= b.StartUtc).All(x => x), "No overlaps throughout 2027");
Check(all2027.Where(w => w.Kind == SessionKind.None).All(w => w.EndUtc - w.StartUtc <= TimeSpan.FromHours(6)), "No long gap marking in 2027");

// Half-open intervals exclude neighbors touching the requested boundaries.
var exactLondon = calendar.GetWindows(Utc(2027, 3, 15, 8), Utc(2027, 3, 15, 12), true);
Check(exactLondon.Count == 1 && exactLondon[0].Kind == SessionKind.London,
    "Adjacent sessions do not intersect exact London boundaries");
var partialLondon = calendar.GetWindows(Utc(2027, 3, 15, 9), Utc(2027, 3, 15, 10), true);
Check(partialLondon.Count == 1 && partialLondon[0].Kind == SessionKind.London &&
    partialLondon[0].StartUtc == Utc(2027, 3, 15, 8) && partialLondon[0].EndUtc == Utc(2027, 3, 15, 12),
    "Partial query preserves the complete intersecting session window");

Console.WriteLine($"{count} checks passed.");
