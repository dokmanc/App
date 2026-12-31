# Explanation

This line is the body of `fnIsAmount`. It returns true only when the event target is an amount field, and it tells TypeScript that the target is then an `HTMLInputElement`.

`instanceof HTMLInputElement` rejects anything that is not an input, including `null`. `dataset.rateField` is the browser's `dataset` view of the attribute `data-rate-field`: the `data-` prefix is dropped and `rate-field` is camel-cased to `rateField`. The amount input in the rate form sets that attribute to `"amount"`.

The beforeinput and focusout listeners call `fnIsAmount(event.target)` and return immediately when it is false, so the insert filter and the two-decimal padding apply only to that input.
