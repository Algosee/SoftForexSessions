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
Console.WriteLine($"{count} checks passed.");
