SELECT RATE_NAME     AS Name,
       RATE_AMT      AS Amount,
       EFF_DT        AS EffectiveDate,
       CANCEL_DT     AS CancelDate,
       UPD_TS        AS UpdatedAt
FROM FDS_APPS.RATE
WHERE (:nameFilter IS NULL OR UPPER(RATE_NAME) LIKE '%' || UPPER(:nameFilter) || '%')
ORDER BY RATE_NAME, EFF_DT DESC
