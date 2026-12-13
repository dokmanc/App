# Explanation

This string is the message template for the start entry that the `OperationTimer` constructor writes through `LoggerExtensions.LogHere`. The `StackFrame` argument beside it is the caller that constructed the timer, so the log's source link points at that `new` expression.

`{timerId}` is filled by `this.timerId`. Serilog quotes string values, so the id appears in one pair of quotes. `{message:l}` is filled by `this.message`, the text that names the work being timed. The `:l` format tells Serilog to print that string as plain words. Without it, the same value would be wrapped in quotes.
