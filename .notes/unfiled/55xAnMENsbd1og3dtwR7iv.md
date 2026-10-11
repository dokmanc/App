# Explanation

This converts a `DateOnly` value into a full `DateTime` by pairing it with midnight:

- **`legacyDate`** — a date-only value (e.g., `2024-01-15`)
- **`ToDateTime()`** — method that combines a `DateOnly` with a `TimeOnly` to produce a `DateTime`
- **`TimeOnly.MinValue`** — represents `00:00:00` (midnight)

**Result:** The legacy date is converted to the start of that day. For example, `2024-01-15` becomes `2024-01-15 00:00:00`.

This makes sense because the legacy format only specifies a date, so treating it as "midnight on that date" is a reasonable default—it establishes a consistent timestamp for the entire day's logs created in that legacy format.
