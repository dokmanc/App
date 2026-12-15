# Explanation

`ExceptionSite.TryCapture` walks the exception chain with this `for` header. Each pass inspects one exception’s stack for a throw site that has a file and a line. The three clauses are the 

1. **initializer**  
`Exception? current = exception` runs once, before the first pass. It sets `current` to the `Exception` argument of `TryCapture`, so the outer exception is the first one examined.
2. **condition**  
`current is not null` is checked before every pass, including the first. The loop body runs only while `current` still refers to an exception. The walk stops when `InnerException` is null, which is the end of the chain.
3. **iterator**.  
`current = current.InnerException` runs after each pass. It moves `current` from the exception just examined to the one wrapped inside it. The next pass then builds a `StackTrace` for that inner exception.

The body can leave the loop earlier. After the frames of the original `exception` are scanned, a `break` stops the walk when that exception already produced a source frame. Further inner exceptions are visited only when the outer exception had no frame with a file and a line.
