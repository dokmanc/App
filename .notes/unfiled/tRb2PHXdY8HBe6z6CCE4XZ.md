# Explanation

`addMethod("length", ...)` registers the client check for the `length` rule. ASP.NET emits that rule from attributes such as `[StringLength(100)]` on `RateFormModel.Name`. The matching HTML attributes are `data-val-length`, `data-val-length-min`, and `data-val-length-max`.

The validator receives the field text as `value` and the rule settings as `params`. `_element` is unused. An empty or whitespace-only value passes, because `isEmpty` treats a blank field as valid for this rule. A required check is what rejects a blank field.

For a non-empty value, the check uses `value.length`. If `params.min` is present and the length is below `Number(params.min)`, the field fails. If `params.max` is present and the length is above `Number(params.max)`, the field fails. Otherwise it passes. `params.min` and `params.max` are strings from the HTML attributes, so the comparison converts them with `Number`.
