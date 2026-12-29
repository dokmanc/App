# Explanation

`UnobtrusiveValidation` describes the public client-validation API of this module. The file exports three functions that match these members: `addMethod`, `parse`, and `valid`.

`addMethod` registers a named check. `name` matches a `data-val-*` rule such as `"required"` or `"datecompare"`. `method` is the `RuleMethod` that returns whether the field passes. The optional `message` is a `MessageMethod` that can build the error text from the rule parameters and the input. The implementation stores the pair in the `methods` map.

`parse` finds forms under `root`, or under `document` when `root` is omitted. It binds submit handling and attaches validation to inputs marked `data-val=true`. The module calls `parse()` on `DOMContentLoaded`. `rates.ts` calls `parse(form)` after swapped dialog markup is in place so the new inputs are bound.

`valid` checks every `data-val=true` input on the given form and returns `true` only when all of those fields pass. `parse` uses it on submit: a failed result calls `preventDefault` and focuses the first invalid field. `rates.ts` also calls `valid(form)` before posting a rate dialog.
