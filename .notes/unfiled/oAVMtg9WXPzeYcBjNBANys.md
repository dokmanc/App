# `bindScrollToTop` (`src/App.Web/Scripts/site.ts`)

Called on `DOMContentLoaded`. Wires the layout’s `#scroll-to-top` button to `#page-container`.

Returns immediately if either element is missing.

## Visibility

Show the button after the container scrolls past 80px (`is-visible`). Hide it again near the top. If `prefers-reduced-motion` is on, hide immediately instead of waiting for the opacity transition. After the fade-out (`transitionend` on `opacity`), set `hidden` so it is not clickable.

## Click

Scroll `#page-container` to the top. Smooth unless the user prefers reduced motion.

List position restore/save is `bindPageScroll`, not this function.
