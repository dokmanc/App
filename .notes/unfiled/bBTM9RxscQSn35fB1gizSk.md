# Explanation

This line is the body of `fnIsAmount`. It returns true only when the event target is an amount field, and it tells TypeScript that the target is then an `HTMLInputElement`.

`instanceof HTMLInputElement` rejects anything that is not an input, including `null`. A field opts by adding an HTML attribute `data-amount`. `hasAttribute("data-amount")` is true when that attribute is present, including when it has no value.

The `beforeinput` and `focusout` listeners call `fnIsAmount(event.target)` and return immediately when it is false, so the insert filter and the two-decimal padding apply only to those inputs.
