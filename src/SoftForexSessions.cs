// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Globalization;
#if !SESSION_CORE_ONLY
using cAlgo.API;
#endif

namespace SoftForexSessions.Core
{
    public enum SessionKind { Sydney, Tokyo, London, NewYork, None }

    public sealed class SessionWindow
    {
        public SessionKind Kind { get; private set; }
        public DateTime StartUtc { get; private set; }
        public DateTime EndUtc { get; private set; }
        public SessionWindow(SessionKind kind, DateTime startUtc, DateTime endUtc)
        {
            Kind = kind; StartUtc = startUtc; EndUtc = endUtc;
        }
    }

    // This pure calendar component has no dependency on cTrader, market data or the system clock.
    public sealed class SessionCalendar
    {
        private sealed class Definition
        {
            public SessionKind Kind;
            public TimeZoneInfo Zone;
            public int StartHour, EndHour;
            public Definition(SessionKind kind, string iana, string windows, int start, int end)
            {
                Kind = kind; Zone = FindZone(iana, windows); StartHour = start; EndHour = end;
            }
        }

        private readonly Definition[] definitions = {
            new Definition(SessionKind.Sydney, "Australia/Sydney", "AUS Eastern Standard Time", 8, 17),
            new Definition(SessionKind.Tokyo, "Asia/Tokyo", "Tokyo Standard Time", 9, 18),
            new Definition(SessionKind.London, "Europe/London", "GMT Standard Time", 8, 17),
            new Definition(SessionKind.NewYork, "America/New_York", "Eastern Standard Time", 8, 17)
        };

        private static TimeZoneInfo FindZone(string iana, string windows)
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(iana); }
            catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById(windows); }
        }

        // Boundaries are half-open: [start, end). Later openings permanently end
        // the previous display segment. An earlier session never resumes.
        // The requested interval selects whole intersecting windows; callers can clip them.
        public List<SessionWindow> GetWindows(DateTime fromUtc, DateTime toUtc, bool includeGaps)
        {
            fromUtc = DateTime.SpecifyKind(fromUtc, DateTimeKind.Utc);
            toUtc = DateTime.SpecifyKind(toUtc, DateTimeKind.Utc);
            if (toUtc <= fromUtc) return new List<SessionWindow>();
            var candidates = new List<SessionWindow>();
            foreach (var d in definitions)
            {
                var first = TimeZoneInfo.ConvertTimeFromUtc(fromUtc, d.Zone).Date.AddDays(-1);
                var last = TimeZoneInfo.ConvertTimeFromUtc(toUtc, d.Zone).Date.AddDays(1);
                for (var day = first; day <= last; day = day.AddDays(1))
                {
                    if (day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday) continue;
                    var start = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(day.AddHours(d.StartHour), DateTimeKind.Unspecified), d.Zone);
                    var end = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(day.AddHours(d.EndHour), DateTimeKind.Unspecified), d.Zone);
                    candidates.Add(new SessionWindow(d.Kind, start, end));
                }
            }
            candidates.Sort((a, b) => a.StartUtc.CompareTo(b.StartUtc));
            var result = new List<SessionWindow>();
            for (int i = 0; i < candidates.Count; i++)
            {
                var item = candidates[i];
                var next = i + 1 < candidates.Count ? candidates[i + 1].StartUtc : item.EndUtc;
                var end = next < item.EndUtc ? next : item.EndUtc;
                AddIfIntersects(result, new SessionWindow(item.Kind, item.StartUtc, end), fromUtc, toUtc);
                // Only mark short between-session gaps, not the weekend.
                if (includeGaps && next > end && next - end <= TimeSpan.FromHours(6))
                    AddIfIntersects(result, new SessionWindow(SessionKind.None, end, next), fromUtc, toUtc);
            }
            return result;
        }

        private static void AddIfIntersects(List<SessionWindow> result, SessionWindow w, DateTime from, DateTime to)
        {
            if (w.EndUtc > w.StartUtc && w.StartUtc < to && w.EndUtc > from) result.Add(w);
        }
    }
}

#if !SESSION_CORE_ONLY
namespace cAlgo
{
    using global::SoftForexSessions.Core;

    public enum SessionDisplayMode { Plane, Box }

    [Indicator(TimeZone = TimeZones.UTC, AccessRights = AccessRights.None, IsOverlay = true)]
    public class SoftForexSessions : Indicator
    {
        [Parameter("Display Mode", DefaultValue = SessionDisplayMode.Plane)]
        public SessionDisplayMode DisplayMode { get; set; }
        [Parameter("Data 24 Hours", DefaultValue = false)]
        public bool Data24Hours { get; set; }
        [Parameter("Visible History Limit (days)", DefaultValue = 30, MinValue = 1, MaxValue = 90)]
        public int HistoryDays { get; set; }
        [Parameter("Session Opacity", DefaultValue = 28, MinValue = 0, MaxValue = 255)]
        public int SessionOpacity { get; set; }
        [Parameter("Show NONE Zone", DefaultValue = true)]
        public bool ShowNoneZone { get; set; }
        [Parameter("Show Labels", DefaultValue = true)]
        public bool ShowLabels { get; set; }
        [Parameter("Label Font Size", DefaultValue = 9, MinValue = 6, MaxValue = 16)]
        public int LabelFontSize { get; set; }
        [Parameter("Label Inset (Minutes)", DefaultValue = 5, MinValue = 0, MaxValue = 60)]
        public int LabelInsetMinutes { get; set; }
        [Parameter("Full Label Zoom (%)", DefaultValue = 35, MinValue = 5, MaxValue = 500)]
        public int FullLabelZoom { get; set; }
        [Parameter("Show Platform Time in Label", DefaultValue = false)]
        public bool ShowPlatformTime { get; set; }
        [Parameter("Sydney Color", DefaultValue = "#48B8C1")]
        public Color SydneyColor { get; set; }
        [Parameter("Tokyo Color", DefaultValue = "#A38AF3")]
        public Color TokyoColor { get; set; }
        [Parameter("London Color", DefaultValue = "#E4B169")]
        public Color LondonColor { get; set; }
        [Parameter("New York Color", DefaultValue = "#75B98A")]
        public Color NewYorkColor { get; set; }
        [Parameter("NONE Color", DefaultValue = "#9099A5")]
        public Color NoneColor { get; set; }

        private SessionCalendar _calendar;
        private readonly HashSet<string> _drawn = new HashSet<string>();
        private string _prefix, _lastSignature;
        private int _barMinutes;
        private bool _ready;

        protected override void Initialize()
        {
            _prefix = "SFS_" + Guid.NewGuid().ToString("N") + "_";
            // Use the chart's time frame, not the PC clock. Reject non-time charts and > 4h.
            _barMinutes = ParseMinutes(TimeFrame.ShortName);
            if (_barMinutes < 1 || _barMinutes > 240)
            {
                Print("SoftForexSessions supports time charts from M1 to H4.");
                return;
            }
            try { _calendar = new SessionCalendar(); }
            catch (Exception ex)
            {
                Print("SoftForexSessions: cannot resolve session time zones: {0}", ex.Message);
                return;
            }
            _ready = true;
            Timer.Start(1);
        }

        public override void Calculate(int index)
        {
            // Historical calculations do not redraw every candle.
            if (_ready && index == Bars.Count - 1) Render();
        }

        protected override void OnTimer()
        {
            if (_ready) Render();
        }

        protected override void OnDestroy()
        {
            Timer.Stop();
            foreach (var id in _drawn) Chart.RemoveObject(id);
            _drawn.Clear();
        }

        private static int ParseMinutes(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length < 2) return 0;
            int n;
            if (!int.TryParse(value.Substring(1), out n) || n < 1) return 0;
            if (value[0] == 'm') return n;
            if (value[0] == 'h' && n <= 4) return n * 60;
            return 0;
        }

        private void Render()
        {
            if (Bars.Count == 0) return;
            int first = Math.Max(0, Math.Min(Bars.Count - 1, Chart.FirstVisibleBarIndex));
            int last = Math.Max(first, Math.Min(Bars.Count - 1, Chart.LastVisibleBarIndex));
            DateTime latest = Bars.OpenTimes[Bars.Count - 1].AddMinutes(_barMinutes);
            DateTime visibleEnd = Bars.OpenTimes[last].AddMinutes(_barMinutes);
            DateTime from = Data24Hours ? latest.AddHours(-24) : visibleEnd.AddDays(-HistoryDays);
            if (!Data24Hours && Bars.OpenTimes[first] > from) from = Bars.OpenTimes[first];
            if (Bars.OpenTimes[0] > from) from = Bars.OpenTimes[0];
            DateTime to = Data24Hours ? latest : visibleEnd;

            double bottom = Chart.BottomY, top = Chart.TopY;
            if (double.IsNaN(bottom) || double.IsNaN(top) || double.IsInfinity(bottom) || double.IsInfinity(top) || top <= bottom) return;
            // Refresh viewport or data changes only, rather than drawing on every tick.
            var signature = string.Join("|", from.Ticks, to.Ticks, Bars.Count, first, last,
                bottom.ToString("R", CultureInfo.InvariantCulture), top.ToString("R", CultureInfo.InvariantCulture),
                Chart.ZoomLevel, Bars.HighPrices.LastValue.ToString("R", CultureInfo.InvariantCulture),
                Bars.LowPrices.LastValue.ToString("R", CultureInfo.InvariantCulture), Application.UserTimeOffset.Ticks);
            if (signature == _lastSignature) return;
            _lastSignature = signature;
            var keep = new HashSet<string>();
            if (to > from)
            {
                foreach (var w in _calendar.GetWindows(from, to, ShowNoneZone))
                {
                    DateTime left = w.StartUtc > from ? w.StartUtc : from;
                    DateTime right = w.EndUtc < to ? w.EndUtc : to;
                    if (right <= left) continue;
                    // Only display windows with data. Coarser charts may have candles
                    // straddling session boundaries, so their price ranges are approximate.
                    int dataFirst = LowerBound(left.AddMinutes(-_barMinutes).AddTicks(1));
                    int dataEnd = LowerBound(right);
                    if (dataFirst >= dataEnd) continue;
                    double lo = bottom, hi = top;
                    if (DisplayMode == SessionDisplayMode.Box && w.Kind != SessionKind.None)
                    {
                        int start = LowerBound(w.StartUtc.AddMinutes(-_barMinutes).AddTicks(1));
                        int end = LowerBound(w.EndUtc < latest ? w.EndUtc : latest);
                        if (start >= end) continue;
                        lo = double.PositiveInfinity; hi = double.NegativeInfinity;
                        for (int j = start; j < end; j++)
                        {
                            lo = Math.Min(lo, Bars.LowPrices[j]);
                            hi = Math.Max(hi, Bars.HighPrices[j]);
                        }
                        if (hi <= lo) { hi += Symbol.TickSize; lo -= Symbol.TickSize; }
                    }
                    string id = _prefix + w.Kind + "_" + w.StartUtc.Ticks;
                    var hue = SessionColor(w.Kind);
                    var rectangle = Chart.DrawRectangle(id, left, lo, right, hi, Color.FromArgb(SessionOpacity, hue));
                    rectangle.IsFilled = true;
                    rectangle.IsInteractive = false;
                    rectangle.ZIndex = -1;
                    keep.Add(id);

                    if (ShowLabels)
                    {
                        // Keep the text within the displayed portion of the session.
                        var labelStart = left.AddMinutes(LabelInsetMinutes);
                        if (labelStart >= right) labelStart = left;
                        bool full = _barMinutes == 1 && Chart.ZoomLevel >= FullLabelZoom;
                        string label = NameOf(w.Kind, full);
                        if (ShowPlatformTime && full)
                            label += " " + w.StartUtc.Add(Application.UserTimeOffset).ToString("HH:mm", CultureInfo.InvariantCulture);
                        double y = DisplayMode == SessionDisplayMode.Box && w.Kind != SessionKind.None ? hi : top - (top - bottom) * 0.015;
                        var text = Chart.DrawText(id + "_label", label, labelStart, y, hue);
                        text.FontSize = LabelFontSize;
                        text.HorizontalAlignment = HorizontalAlignment.Left;
                        text.VerticalAlignment = VerticalAlignment.Top;
                        text.IsInteractive = false;
                        keep.Add(id + "_label");
                    }
                }
            }
            foreach (var id in _drawn)
                if (!keep.Contains(id)) Chart.RemoveObject(id);
            _drawn.Clear();
            foreach (var id in keep) _drawn.Add(id);
        }

        // Binary search: first loaded bar opening on or after the given UTC timestamp.
        private int LowerBound(DateTime time)
        {
            int lo = 0, hi = Bars.Count;
            while (lo < hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (Bars.OpenTimes[mid] < time) lo = mid + 1;
                else hi = mid;
            }
            return lo;
        }

        private Color SessionColor(SessionKind kind)
        {
            switch (kind)
            {
                case SessionKind.Sydney: return SydneyColor;
                case SessionKind.Tokyo: return TokyoColor;
                case SessionKind.London: return LondonColor;
                case SessionKind.NewYork: return NewYorkColor;
                default: return NoneColor;
            }
        }

        private static string NameOf(SessionKind kind, bool full)
        {
            switch (kind)
            {
                case SessionKind.Sydney: return full ? "Sydney" : "SYD";
                case SessionKind.Tokyo: return full ? "Tokyo" : "TKY";
                case SessionKind.London: return full ? "London" : "LDN";
                case SessionKind.NewYork: return full ? "New York" : "NY";
                default: return "NONE";
            }
        }
    }
}
#endif
