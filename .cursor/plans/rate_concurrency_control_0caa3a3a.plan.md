---
name: Rate concurrency control
overview: Load rate edits and deletes fresh from the database, carry the row's UPD_TS as a version token, and reject saves or deletes whose token no longer matches with a "changed by someone else" prompt that offers to reload.
todos:
  - id: ddl-version
    content: Introduce RateVersion + RateSnapshot in the Domain layer for the UPD_TS token
    status: completed
  - id: repo-token
    content: Read/write UPD_TS in RateRepository, require the token in the UPDATE predicate, and drop TRUNC with DbType.Date bindings
    status: completed
  - id: service-conflict
    content: Add Conflict/Missing outcomes to RateSaveResult and map zero-row updates in RateService, dropping the pre-check race
    status: completed
  - id: index-form-handler
    content: Add OnGetFormAsync + _RateFormBody partial to the Rates list page and strip stale value attributes from the Edit button
    status: completed
  - id: rates-ts-fetch
    content: Rewrite the modal open path in rates.ts to fetch fresh data, show not-found, and wire the reload control
    status: completed
  - id: edit-page
    content: Round-trip the version and render the conflict/missing alerts on the full-page Edit form
    status: completed
  - id: verify-conflict
    content: Build and run the two-tab conflict and deleted-row verification cases
    status: completed
isProject: false
---

## Schema (already in place, no DDL needed)

```sql
RATE_NAME VARCHAR2(100 BYTE),
RATE_AMT  NUMBER(19, 2) NOT NULL,
EFF_DT    DATE,
CANCEL_DT DATE,
UPD_TS    TIMESTAMP(6) NOT NULL,
CONSTRAINT PK_RATE_RATE_NAME PRIMARY KEY (RATE_NAME, EFF_DT)
```

The key now matches `RateKey(Name, EffectiveDate)`, so an update by name and effective date targets exactly one row - the precondition optimistic concurrency depends on.

`UPD_TS NOT NULL` means every stored row has a token, so there is no "loaded row without a version" state to handle and the update predicate needs no null branch. The app stamps it from the already-registered `TimeProvider` (UTC) on every insert and update. Because it is app-maintained rather than trigger-maintained, a manual `UPDATE` in SQL Developer will not bump it and will be invisible to the check; a manual `INSERT` must supply a value or the constraint rejects it.

Also note that `RATE_NAME`, `EFF_DT` (via the key) and `RATE_AMT` are all NOT NULL now, which makes the app's unkeyed-row handling unreachable: `RateRow.ToRate()` can no longer return null, and the `UnkeyedRows` count and its message on the list page can never fire. Cleaning that up is optional and outside this plan.

## Midnight constraint (you run this)

`EFF_DT` is a `DATE`, so the primary key covers the time component while every app lookup compares `TRUNC(EFF_DT)`. The app always writes midnight, but a row inserted elsewhere with a time would be a distinct key that the `TRUNC` predicate still matches. These constraints guarantee the stored values, which is what makes it safe for the queries to drop `TRUNC`:

```sql
ALTER TABLE FDS_APPS.RATE ADD CONSTRAINT CK_RATE_EFF_DT_MIDNIGHT
  CHECK (EFF_DT = TRUNC(EFF_DT));

ALTER TABLE FDS_APPS.RATE ADD CONSTRAINT CK_RATE_CANCEL_DT_MIDNIGHT
  CHECK (CANCEL_DT = TRUNC(CANCEL_DT));
```

`TRUNC` is deterministic so Oracle permits it here, the `CANCEL_DT` check still allows `NULL`, and the empty table means there is nothing to validate. This does not apply to `UPD_TS`, which needs its full precision to work as a version token.

## Why a token instead of a retrieval timestamp

The token is the row's own `UPD_TS` as loaded, round-tripped through a hidden field as an invariant ISO 8601 string (`DateTime` round-trip format `"o"`, e.g. `2026-09-17T12:08:09.1234560Z`). That is exact like ticks, but you can read it in the form, the POST body, and SQL Developer without converting. Do not use a culture-sensitive or display format. The check lives in the `UPDATE ... WHERE` clause, so the compare and the write are one atomic statement. This also lets the existing pre-check race in `RateService.UpdateAsync` go away:

```mermaid
sequenceDiagram
    participant Browser
    participant Page as IndexModel
    participant Svc as RateService
    participant DB as Oracle
    Browser->>Page: GET ?handler=Form&name&effectiveDate
    Page->>Svc: GetRateAsync(key)
    Svc->>DB: SELECT ... UPD_TS
    DB-->>Browser: fields + hidden Version
    Browser->>Page: POST Save (Version)
    Page->>Svc: UpdateAsync(key, rate, expected)
    Svc->>DB: UPDATE ... WHERE key AND UPD_TS matches
    DB-->>Svc: 0 rows
    Svc->>DB: SELECT by key
    DB-->>Svc: row exists
    Svc-->>Browser: Conflict - offer reload
```

Zero rows affected is ambiguous on its own, so a follow-up read by key distinguishes deleted (`Missing`) from changed (`Conflict`).

## Domain and Application

- New `RateVersion` readonly record struct in [src/RazorApp.Domain](src/RazorApp.Domain) wrapping the `DateTime` (UTC) loaded from `UPD_TS`, with `None`, `ToToken()` (`"o"`), and `TryParse` (`DateTimeStyles.RoundtripKind`). Keeps `Rate` free of storage concerns.
- New `RateSnapshot(Rate Rate, RateVersion Version)` returned by reads that feed the form.
- [src/RazorApp.Application/Abstractions/IRateRepository.cs](src/RazorApp.Application/Abstractions/IRateRepository.cs): `FindAsync` returns `RateSnapshot?`; `UpdateAsync(RateKey originalKey, Rate rate, RateVersion expected, RateVersion next, ...)`; `InsertAsync(Rate rate, RateVersion next, ...)`; `DeleteAsync(RateKey key, RateVersion expected, ...)`.
- [src/RazorApp.Application/Rates/RateSaveResult.cs](src/RazorApp.Application/Rates/RateSaveResult.cs): add a `RateSaveStatus` enum (`Success`, `Invalid`, `Conflict`, `Missing`, `Failed`) with `Succeeded => Status == Success`, plus `Conflict()` and `Missing()` factories. Existing callers keep working through `Succeeded`, `Violations`, and `Error`.
- [src/RazorApp.Application/Rates/RateService.cs](src/RazorApp.Application/Rates/RateService.cs): `GetRateAsync` returns `RateSnapshot?`; `UpdateAsync` and `DeleteAsync` take the expected version, stamp the next one from `TimeProvider` on insert/update, drop `CheckSingleRowAsync` from the update path, and map a zero-row update or delete to `Conflict` or `Missing` via one follow-up read. Messages: "This rate was changed by someone else since you opened it." and "This rate no longer exists. Refresh the page to see the current list."
- `ListAsync` is unchanged and still returns plain `Rate` - the list no longer needs to supply form values.

## Infrastructure

[src/RazorApp.Infrastructure/Data/RateRepository.cs](src/RazorApp.Infrastructure/Data/RateRepository.cs): add `UPD_TS` to `SelectColumns`, set it in insert and update, and require the token on both update and delete. With the midnight constraint in place, `TRUNC` comes off both `KeyPredicate` (used by find, count and the key half of delete) and the inline update predicate:

```sql
WHERE RATE_NAME = :originalName AND EFF_DT = :originalEffectiveDate
  AND UPD_TS = :expectedUpdTs
```

Delete uses the same predicate:

```sql
DELETE FROM FDS_APPS.RATE
 WHERE RATE_NAME = :name AND EFF_DT = :effectiveDate
   AND UPD_TS = :expectedUpdTs
```

For the index to actually be used, the date parameters must bind as `DATE` rather than `TIMESTAMP`, otherwise Oracle converts the column and the comparison behaves like a function again. So the date parameters move to `DynamicParameters` with an explicit `DbType.Date`, replacing the anonymous objects in `KeyParameters` and `RateParameters`. `ToDateTime(TimeOnly.MinValue)` still supplies midnight.

Existing `ORA-00001` to `DuplicateRateException` handling stays, since changing the effective date can still collide with another row.

## Web - fresh load on open

- [src/RazorApp.Web/Pages/Rates/RateFormModel.cs](src/RazorApp.Web/Pages/Rates/RateFormModel.cs): add `Version` (string token), `Conflict` / `Missing` flags, and a `ReloadUrl`.
- New `_RateFormBody.cshtml` partial wrapping everything the dialog swaps in a single `<div data-rate-form-body>`: the conflict alert, the hidden `Search` / `Scroll` / `Version` inputs, and the existing `<partial name="_RateForm">`. Needs a tiny host model carrying `Form`, `Search`, and `Scroll`.
- [src/RazorApp.Web/Pages/Rates/Index.cshtml.cs](src/RazorApp.Web/Pages/Rates/Index.cshtml.cs): new `OnGetFormAsync(string? name, DateOnly? effectiveDate, ...)` returning `Partial("_RateFormBody", ...)`, or `NotFound()` when the row is gone. `OnPostSaveAsync` sets `Form.Conflict` / `Form.Missing` from the result status so the reopened body renders the alert.
- [src/RazorApp.Web/Pages/Rates/Index.cshtml](src/RazorApp.Web/Pages/Rates/Index.cshtml): the Edit button keeps only `data-rate-name` and `data-rate-effective`; `data-rate-amount` and `data-rate-cancel` are deleted, since stale table values are the thing we are removing.
- The conflict alert renders an anchor with `data-rate-reload` pointing at the full-page Edit URL for that key, so it degrades to a working link without JavaScript and the modal can intercept it.

## Web - rates.ts

[src/RazorApp.Web/Scripts/rates.ts](src/RazorApp.Web/Scripts/rates.ts) loses its field-filling code (`fnSet` calls in `show.bs.modal`) in favour of one fetch path:

- On `show.bs.modal`, show a spinner in the body and fetch `?handler=Form` with the key (or without it for New rate, which returns a blank form), then swap `[data-rate-form-body]` and re-run `jq.validator.unobtrusive.parse`. This reuses the swap and re-parse logic already proven in `fnShowErrors`.
- A `404` renders the "no longer exists, refresh the page" message in the body and disables Save.
- Delegated click handler on `[data-rate-reload]` inside the modal re-runs the same fetch, discarding the user's edits only when they ask for it.
- The submit handler is unchanged; a conflict comes back as HTML like any validation failure, so the dialog stays open.

## Web - full page

[src/RazorApp.Web/Pages/Rates/Edit.cshtml.cs](src/RazorApp.Web/Pages/Rates/Edit.cshtml.cs) already reads fresh in `OnGetAsync`; it needs the version captured into the form, `NotFound()` replaced by a friendly "no longer exists" render, and the same `Conflict` / `Missing` mapping in `OnPostAsync`. The alert's reload anchor is a plain link back to the same Edit URL.

## Web - delete

Delete is in scope. Today the confirm modal posts only `name` and `effectiveDate`, so it can remove a row someone else just edited. It uses the same token as save.

- Opening the delete modal fetches the current snapshot (reuse `?handler=Form` or the same `GetRateAsync` path) so the version is as of confirm-open, not as of the last list render. A 404 means the row is already gone.
- The delete form gets a hidden `Version` plus the existing key fields. `OnPostDeleteAsync` passes that expected version into `DeleteAsync`.
- Zero rows from `DELETE` uses the same follow-up read as update: row still there → `Conflict` ("changed by someone else", do not delete, offer reload); row gone → `Missing`.
- The delete modal shows those alerts in-place (keep the dialog open) the same way save does.

## Verification

Build, then create a couple of rates, since the table is now empty. Two-tab tests: open the same rate in both tabs, save in tab A, save in tab B and expect the conflict alert plus a working reload; delete in tab A and expect the missing-row message in tab B. Same for delete: open delete in both tabs, delete in A, confirm in B and expect Missing; edit and save in A, confirm delete in B and expect Conflict. Confirm an insert populates `UPD_TS` and that a successful update advances it.

Because the `TRUNC` removal touches every read and write, also confirm list, edit, save and delete all still find their rows - a date binding that silently became a `TIMESTAMP` would match nothing. The Logs page shows the generated SQL, and `EXPLAIN PLAN` should report an index scan on `PK_RATE_RATE_NAME` rather than a full table scan.