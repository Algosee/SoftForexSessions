# Validation record

Initial draft prepared 2026-12-19.

- Confirmed cTrader API signatures for DrawRectangle, DrawText, chart coordinates, time-frame short names, timer callbacks, display time offset, color parameters and Z-index against official cTrader Algo documentation.
- Independently verified eight January/July UTC session-open examples using Python's IANA zoneinfo database.
- Checked source delimiter/preprocessor balance and archive integrity.
- The C# calendar test project has not been executed: .NET SDK is not installed in the creation environment.
- The indicator has not been built or tested inside cTrader Desktop. The GitHub CI workflow is provided but has not been run. Do not treat this preview as a confirmed working binary.

The first maintainer should run the checks in TESTING.md, resolve any issues and publish accurate release notes.

## Follow-up checks — 2026-12-19

- The [initial GitHub Actions run](https://github.com/Algosee/SoftForexSessions/actions/runs/50474892923) completed successfully on both Windows and Linux. This verifies the standalone calendar test project, not cTrader rendering.
- The project maintainer reports that the latest version works in their cTrader installation and is in use. This is a maintainer report rather than an independently observed desktop test.
- Complete the remaining manual checklist in TESTING.md before labeling the release fully validated.
