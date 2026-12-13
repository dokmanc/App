# Explanation

`ExceptionSite` stores this RegEx pattern in the static field `asyncStateMachineMethod`. `RegexOptions.Compiled` builds it once, because `MethodName` matches it for every stack frame whose method is `MoveNext` or whose name already contains `<` or `>`.

The pattern matches the name the C# compiler gives an async or iterator state machine. That name has the shape `<LoadAsync>d__2`: a `<`, the method the developer wrote, then `>d__` and a number. `^` requires the `<` at the start of `DeclaringType.Name`. The group `(.+)` is that method name. `>d__` is the state-machine marker, so a display class (`<>c`) or a local function (`g__`) does not match. The digits after `d__` stay outside the pattern; `Regex.Match` still succeeds.

`MethodName` calls `asyncStateMachineMethod.Match` on `declaringType.Name`. When the match succeeds, it returns group 1, so the log records `LoadAsync` instead of `MoveNext`.
