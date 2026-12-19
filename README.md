# SoftForexSessions

A free, open-source C# session-overlay indicator for cTrader Desktop that helps traders recognize major forex sessions without manually adjusting for daylight saving.

**Development status:** 0.1.0 preview source. The project maintainer reports the latest indicator version builds and works in cTrader. The standalone calendar checks passed on Windows and Linux. Full desktop validation of every feature is still pending. It is an informational chart overlay, not a trading bot. It does not open trades or make forecasts.

## Features

- Four independently colored regional sessions: Sydney, Tokyo, London and New York.
- Local-market time-zone rules automatically translated to UTC, independent of your computer's selected time zone.
- The next session opening ends the previous displayed color, so colors never overlap.
- Plane mode shades the visible price range; Box mode marks the range of candles in each non-overlapping session.
- Optional NONE marker for short between-session gaps.
- Rolling 24 elapsed hours measured from the latest loaded candle's scheduled close, not from the number of candles.
- Historical viewport mode (up to 90 days per visible view).
- M1 to H4 charts. Full labels on M1 at 35% zoom and higher by default; abbreviated names elsewhere.
- Configurable opacity, colors, label size and optional platform-local opening time.
- No network connection, credentials, file access or order execution required by the indicator.

## Session definitions

These are configurable-in-code reference conventions for the decentralized forex market, not exchange trading hours or a broker's market calendar.

| Session | Reference location | Local start | Local end |
| --- | --- | ---: | ---: |
| Sydney | Australia/Sydney | 08:00 | 17:00 |
| Tokyo | Asia/Tokyo | 09:00 | 18:00 |
| London | Europe/London | 08:00 | 17:00 |
| New York | America/New_York | 08:00 | 17:00 |

A later start permanently truncates the preceding displayed session. Sessions do not resume when a later session ends. Short gaps (up to six hours) can be shaded; longer gaps such as the weekend are not rendered. No special holiday calendar is applied. Windows with no intersecting chart candles are not drawn.

### Example opening times (India Standard Time)

| Session | January 2026 | July 2026 |
| --- | ---: | ---: |
| Sydney | 02:30 | 03:30 |
| Tokyo | 05:30 | 05:30 |
| London | 13:30 | 12:30 |
| New York | 18:30 | 17:30 |

Between the US and UK daylight-saving transition dates their offsets can differ from the examples. With these session conventions, a normal July weekday can have a NONE gap from 02:30 to 03:30 IST.

## Install from source

1. Open cTrader Desktop on Windows or Mac and open its **Algo** area.
2. Under **Indicators**, create a new C# indicator from scratch, named SoftForexSessions.
3. Open the new indicator's source editor. Replace the generated source with the entire contents of [src/SoftForexSessions.cs](src/SoftForexSessions.cs).
4. Build. If the build succeeds, attach it to an M1–H4 forex chart.
5. Start with the default settings and compare its session boundaries against known UTC timestamps; report any errors.

Source can also be used in a cTrader-supported external IDE. Official instructions: [Create a technical indicator](https://help.ctrader.com/ctrader-algo/creating-an-indicator/).

No compiled .algo installer is included in this preview.

## Configuration notes

- **Data 24 Hours**: shows the final 24 elapsed hours of loaded data only. If a weekend, data gap or insufficient loaded history is present, fewer actual trading candles will appear. Scroll/load data as needed.
- **Plane / Box**: boxes use the high/low of bars intersecting the session. On larger timeframes, boundary candles may contain price activity outside that session. Completed historical boxes show full observed ranges and are not entry signals.
- **Platform time label**: optionally displays opening time with cTrader's currently selected UTC offset. It uses that current offset even on historical bars; it does not reconstruct historical DST of the display time zone.
- **Historical view**: overlays are rendered for the visible chart, within the configured lookback limit. This is not a full historical-data export.
- **NONE**: short unassigned periods only, using the gap color.
- **Chart behavior**: a one-second timer and viewport/data-change detection update the drawings, with a unique namespace per indicator instance. The source uses UTC chart coordinates, not manually shifted timestamps.

## Validation

The calendar portion is standalone C# and has a zero-external-dependency .NET 8 console test project. To execute it:

```sh
dotnet run --project tests/SessionCalendar.Tests.csproj
```

The included CI workflow runs those checks on Windows and Linux after a push. The [initial run](https://github.com/Algosee/SoftForexSessions/actions/runs/50474892923) passed on both platforms. It does not validate actual cTrader rendering or compile against cTrader's API.

For the first release, follow [the manual validation checklist](TESTING.md) and confirm results on actual cTrader Desktop.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Please avoid sharing account details or proprietary data in issues.

## License

MIT, see [LICENSE](LICENSE). The indicator is an independent community project, not affiliated with or endorsed by cTrader or Spotware.
