# Explanation

`RuleMethod` is the function type for one client validation check. A function of this type receives the field text, the input element, and that rule's `ValidationParams`, then returns a boolean.

- `value` is the current `input.value` string.
- `element` is the `HTMLInputElement` being checked. A rule that compares two fields, such as date comparison, uses this to find the other input on the same form.
- `params` is the `ValidationParams` object built from `data-val-*` attributes, such as `min`, `max`, or `other`.

The return value is `true` when the field passes and `false` when it fails. `validateElement` calls `definition.method(input.value, input, rule.params)` and shows the rule message when the result is `false`.

`addMethod` stores each registered checker as a `RuleMethod` in the `methods` map. A checker may omit unused parameters. `required` uses only `value`. `length` and `range` use `value` and `params`. Date comparison uses all three.
