# Explanation

`ValidationParams` is the bag of extra settings for one unobtrusive validation rule. It is a `Record<string, string>`: every key and every value is a string.

Those settings come from HTML attributes. `rulesFor` reads names such as `data-val-range-min` and `data-val-datecompare-other`. The part after the rule name becomes the key, so `min` is stored as `params.min`. The attribute value is stored as text, even when the rule later treats it as a number or a field name.

`RuleMethod` and `MessageMethod` both receive a `ValidationParams` argument. A length or range check reads `params.min` and `params.max`. A date comparison reads `params.other` and `params.comparison`. `RuleDefinition` keeps the same object on `params` while a field is being validated.

Because the values are strings, a rule that needs a number converts them itself, for example `Number(params.min)`.
