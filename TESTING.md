# Manual release validation

No cTrader build or live chart verification has been performed in the creation environment. Before releasing version 0.1.0, check:

- [ ] Build succeeds in cTrader Desktop.
- [ ] Attach to EURUSD M1; labels are full at 35% chart zoom and short below it.
- [ ] M5 and H4 use short labels, and D1 cleanly declines to render.
- [ ] January/July 2026 opening times agree with the README in an IST chart.
- [ ] Sydney shows 02:30 IST in Australian DST and 03:30 IST outside it.
- [ ] July weekday NONE gap at 02:30–03:30 IST is correct; disabling it removes the gray zone.
- [ ] Every new opening ends the preceding colored rectangle, with no overlap.
- [ ] Plane blocks extend to visible chart bounds when zooming and dragging.
- [ ] Box blocks follow candle high and low (account for partial candles at boundaries).
- [ ] Data 24 Hours includes the final 24 elapsed hours of available data, excluding days with no candles.
- [ ] Change cTrader's displayed UTC offset: geometry stays in place, optional clock label changes.
- [ ] Scroll back across DST transitions and load older bars.
- [ ] Attach twice; deleting one indicator does not delete the other one's drawings.
- [ ] Remove the indicator; its drawings disappear.
- [ ] Run all standalone calendar tests and inspect the CI workflow results.

Record the cTrader version, OS, chart symbol, settings, timezone, date tested and screenshots in a public issue before tagging a release. Do not share account information.
