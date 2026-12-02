ALTER TABLE codenect.stock_ordering ADD COLUMN IF NOT EXISTS received_pieces integer CHECK (received_pieces > 0);
