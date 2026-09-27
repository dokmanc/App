# `bindScrollToTop` (`src/App.Web/Scripts/site.ts`)

Called on `DOMContentLoaded`. Wires the layout’s `#scroll-to-top` button to `#page-container`.

Returns immediately if either element is missing.

## Visibility

Show the button after the container scrolls past 80px (`is-visible`). Hide it again near the top. After the fade-out (`transitionend` on `opacity`), set `hidden` so it is not clickable.

At setup, the function evaluates `window.matchMedia("(prefers-reduced-motion: reduce)").matches`. `matchMedia` checks the browser's media-query support against the user's reduced-motion preference (usually configured in the operating system or browser); `.matches` is `true` when the preference requests reduced motion and `false` otherwise. The result is stored once in `prefersReducedMotion` and used for this button's behavior: when true, scrolling uses `behavior: "auto"` rather than smooth animation, and the button is hidden immediately when dismissed instead of waiting for its opacity transition. This avoids motion that the user has asked the interface to reduce.

## Click

Scroll `#page-container` to the top. Smooth unless the user prefers reduced motion.

List position restore/save is `bindPageScroll`, not this function.
