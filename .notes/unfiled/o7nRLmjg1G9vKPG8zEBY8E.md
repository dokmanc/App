# Explanation

`valid` validates every marked field on the given `HTMLFormElement` and returns whether the form passed.

It starts with `ok` set to `true`. Then `form.querySelectorAll("[data-val=true]")` finds every `<input>` on that form whose `data-val` attribute is `true`. Those are the fields that opted into client validation.

For each of those inputs, `valid` calls `validateElement`. That function runs the field’s rules, shows or clears the error message, and returns `true` when the field passes. If any field fails, `ok` is set to `false`. The loop still continues, so every marked field is checked and its error state is updated.

`valid` then returns `ok`. `parse` calls `valid` on submit: a `false` result cancels the submit and focuses the first invalid field. `rates.ts` also calls `valid` before posting a rate dialog.
