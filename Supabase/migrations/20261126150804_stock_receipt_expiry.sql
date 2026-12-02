ALTER TABLE codenect.stock_ordering ADD COLUMN IF NOT EXISTS expiry_date date;

CREATE INDEX IF NOT EXISTS stock_ordering_receipt_expiry_idx
ON codenect.stock_ordering (account_id, branch_id, expiry_date)
WHERE status = 'Received' AND expiry_date IS NOT NULL;
