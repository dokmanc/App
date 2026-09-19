DELETE FROM FDS_APPS.RATE
WHERE RATE_NAME = :name
  AND EFF_DT = :effectiveDate
  AND UPD_TS = :expectedUpdatedAt
