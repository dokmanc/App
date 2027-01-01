# Explanation

These three statements in the `beforeinput` listener build the amount text that the insert would produce.

`start` is `selectionStart`, the index where the selection begins. `end` is `selectionEnd`, the index where it ends. If either value is `null`, that edge falls back to the current length of `value`, so the insert is treated as happening at the end of the field.

`next` is the field text after the insert. It keeps the characters before `start`, inserts `event.data`, then keeps the characters from `end` onward. Any selected text between `start` and `end` is replaced. The following condition tests `next` and cancels the edit when that result is not a two-decimal amount.
