SELECT RATE_NAME     AS Name,
       RATE_AMT      AS Amount,
       EFF_DT        AS EffectiveDate,
       CANCEL_DT     AS CancelDate,
       UPD_TS        AS UpdatedAt
FROM FDS_APPS.RATE
WHERE RATE_NAME = :name
  AND EFF_DT = :effectiveDate
