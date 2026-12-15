# Explanation

This is the timestamp cell for one log row. The `<time>` element carries the instant twice.

`datetime` is `entry.Timestamp.ToString("o")`. That round-trip form keeps the offset stored in the log file, such as `-05:00`. `site.ts` finds every `time.local-time` in `bindLocalTimes`, parses that attribute with `new Date`, and replaces the visible text with the browser's local time. This cell has no `data-time-format`, so it uses `formatLocalMilliseconds` (`yyyy-MM-dd hh:mm:ss.fff AM/PM`).

The text inside the tag is the fallback. `LocalTimestamp.Format` calls `ToLocalTime()` on the server and formats with `Milliseconds12H`. That server-local string stays if the script does not run.
