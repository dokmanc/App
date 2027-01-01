## Explanation

The RegEx matches the whole string against a pattern, and each pair of parentheses ( ) saves a copy of the part it matched.

```regex
/^(-?)(\d+)(?:\.(\d{0,2}))?$/
  └─1┘└─2─┘     └───3───┘
  ```

Groups are numbered by the order of their opening `(`. Groups starting with (?: only group things together and get no number.

Walking through "-12.5"

The engine reads the pattern and the string from left to right

| Pattern   | What it consumes                                 | Saved in  |
| :-------- | :----------------------------------------------- | :-------- |
| ^         | nothing, just checks we're at the start          |           |
| (-?)      | Groups starting with `(?:` get no number.        | match[1]  |
| (\d+)     | 12, stopping at the dot because it isn't a digit | match[2]  |
| \.        | .                                                | not saved |
| (\d{0,2}) | 5                                                | match[3]  |
| $         | nothing, just checks we're at the end            |           |

The result is:

["-12.5", "-", "12", "5"]
//  [0]    [1]  [2]   [3]