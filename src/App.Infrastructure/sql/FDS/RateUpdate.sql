UPDATE FDS_APPS.RATE
SET RATE_NAME = :name,
    RATE_AMT = :amount,
    EFF_DT = :effectiveDate,
    CANCEL_DT = :cancelDate,
    UPD_TS = :updatedAt
WHERE RATE_NAME = :originalName
  AND EFF_DT = :originalEffectiveDate
  AND UPD_TS = :expectedUpdatedAt
