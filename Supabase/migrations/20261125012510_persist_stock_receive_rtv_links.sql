CREATE TABLE codenect.stock_receive_rtv_links (
    account_id text NOT NULL CHECK (btrim(account_id) <> ''),
    branch_id text NOT NULL CHECK (btrim(branch_id) <> ''),
    rtv_number text NOT NULL CHECK (btrim(rtv_number) <> ''),
    barcode text NOT NULL CHECK (btrim(barcode) <> ''),
    po_number text NOT NULL CHECK (btrim(po_number) <> ''),
    stock_out integer NOT NULL CHECK (stock_out > 0),
    vendor_code text NOT NULL DEFAULT '',
    vendor_name text NOT NULL DEFAULT '',
    sku text,
    brand text,
    descriptions text,
    size text,
    price numeric(10,2) NOT NULL CHECK (price >= 0),
    source_status text NOT NULL CHECK (lower(source_status) IN ('pending', 'draft', 'completed')),
    saved_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (account_id, branch_id, rtv_number, barcode)
);
CREATE INDEX stock_receive_rtv_links_po_idx
    ON codenect.stock_receive_rtv_links (account_id, branch_id, po_number);
COMMENT ON TABLE codenect.stock_receive_rtv_links IS
    'Saved RTV product quantities linked to a PO for Stock Receive display. Linking never changes inventory.';
REVOKE ALL ON codenect.stock_receive_rtv_links FROM PUBLIC, anon, authenticated;
ALTER TABLE codenect.stock_receive_rtv_links ENABLE ROW LEVEL SECURITY;
GRANT SELECT, INSERT, UPDATE ON codenect.stock_receive_rtv_links TO codenect_winforms;
CREATE POLICY trusted_desktop_return_links ON codenect.stock_receive_rtv_links
    FOR ALL TO codenect_winforms USING (true) WITH CHECK (true);