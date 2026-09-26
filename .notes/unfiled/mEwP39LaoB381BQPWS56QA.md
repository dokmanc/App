# `bindPageScroll` (`src/App.Web/Scripts/site.ts`)

Called on `DOMContentLoaded`. Restores and saves `#page-container` scroll position. Returns immediately if that element is missing.

Rates forms post a hidden `Scroll` field marked `data-scroll-input`. On submit, this function copies `page-container.scrollTop` into those inputs. After redirect back to the list, `?scroll=` is applied to `scrollTop` so the table does not jump to the top.

Used from `Rates/_RateFormBody.cshtml` and `Rates/_RateDeleteBody.cshtml`.

The scroll-to-top button is `bindScrollToTop`, not this function.
