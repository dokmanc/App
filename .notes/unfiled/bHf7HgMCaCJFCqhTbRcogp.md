# Explanation

This condition in `amount.ts` decides whether the `beforeinput` listener should cancel the edit. It runs only after `fnIsAmount` has already limited the listener to the amount input. When the next value fails the pattern, the next line calls `event.preventDefault()`.

`event.data` is the text the browser is about to insert. A keystroke supplies one character. A paste can supply several. Deletions and other edits that insert nothing leave `data` empty, and the listener returns before this check.

`next` is the field value after the insert, including any selected text that the insert replaces. `/^-?\d*(?:\.\d{0,2})?$/` is a regular-expression literal. It allows an optional leading minus, digits, and an optional decimal with at most two digits after it. Letters, commas, a second decimal point, `e`, and a third decimal digit all fail the match, so the insert is cancelled.
