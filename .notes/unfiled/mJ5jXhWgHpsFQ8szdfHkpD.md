# `bindAutoSubmit` (`src/App.Web/Scripts/site.ts`)

Called on `DOMContentLoaded`. Binds GET forms that have `data-auto-submit` (Logs filters).

## Main job

On `change` of any `input` or `select` in those forms, call `form.submit()`. That is how changing Log file or Level reloads the page with the new filter. The Search button still submits the same form without this listener.

## Secondary: restore focus

A GET reload drops focus. `form.submit()` only puts **named** controls on the query string (`LogFile`, `Level`, `q`, …). A control’s **id** is not submitted, so the next page would not know which field changed.

**On change:** if the control has an `id`, add a hidden `<input name="focus" value="{id}">` (created once, reused) so the GET includes `focus=Level`.

**On load:** if the URL has `?focus=Level` (or `LogFile` / `Q`), focus that element — but only if it is still inside a `form[data-auto-submit]`. Then `history.replaceState` removes `focus` from the address bar so it does not stay in bookmarks.

Example after choosing Warning:

`/Logs?LogFile=2026-09-26.log.csv&Level=Warning&q=&…&focus=Level`

After restore, the visible URL no longer has `focus`.
