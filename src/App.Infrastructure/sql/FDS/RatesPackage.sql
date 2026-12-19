-- Deploy this package in Oracle before ListAsync calls GetCallRates.
-- The app does not execute this script as command text.

CREATE OR REPLACE PACKAGE C39293.Rates AS
    PROCEDURE GetCallRates(
        RateFilter  IN  VARCHAR2,
        RatesCursor OUT SYS_REFCURSOR);
END Rates;
/

CREATE OR REPLACE PACKAGE BODY C39293.Rates AS
    PROCEDURE GetCallRates(
        RateFilter  IN  VARCHAR2,
        RatesCursor OUT SYS_REFCURSOR)
    IS
    BEGIN
        OPEN RatesCursor FOR
            SELECT RATE_NAME AS Name,
                   RATE_AMT  AS Amount,
                   EFF_DT    AS EffectiveDate,
                   CANCEL_DT AS CancelDate,
                   UPD_TS    AS UpdatedAt
            FROM FDS_APPS.RATE
            WHERE (RateFilter IS NULL
                   OR UPPER(RATE_NAME) LIKE '%' || UPPER(RateFilter) || '%')
            ORDER BY RATE_NAME, EFF_DT DESC;
    END GetCallRates;
END Rates;
/
