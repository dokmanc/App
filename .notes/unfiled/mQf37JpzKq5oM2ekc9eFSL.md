## Explanation

Adds a Rule to the `context.Attributes` on the `ClientModelValidationContext` for the current property.

The dictionary is the set of HTML attributes ASP.NET is building for the input. When `asp-for="CancelDate"` renders, the tag helper copies those entries onto the <input>, which is how `data-val-datecompare-*` show up in the page.