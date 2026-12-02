Option Strict On

Imports Npgsql
Imports System.Data
Imports System.Windows.Forms

Public Class frmTransaction_Items
    Public Property SelectedPONumber As String
    Public Property AccountId As String
    Public Property BranchId As String

    Private Sub frmTransaction_Items_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        AccountId = If(AccountId, DBConnection.CurrentUserAccountID)
        BranchId = If(BranchId, DBConnection.CurrentUserBranchID)
        ConfigureItemsGrid()
        LoadItemsByPO()
    End Sub

    Private Sub ConfigureItemsGrid()
        With dgvItems
            .AutoGenerateColumns = False
            .ReadOnly = True
            .AllowUserToAddRows = False
            .AllowUserToDeleteRows = False
            .Columns.Clear()
            .AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
            .RowTemplate.MinimumHeight = 42
        End With
        dgvItems.Columns.Add("BARCODE", "Barcode")
        dgvItems.Columns.Add("BRAND", "Brand")
        dgvItems.Columns.Add("DESCRIPTIONS", "Description")
        dgvItems.Columns.Add("ORDER_QTY", "Ordered Qty")
        dgvItems.Columns.Add("SIZE", "Size")
        dgvItems.Columns.Add("SKU", "SKU")
        dgvItems.Columns.Add("PRICE", "Unit Price")
        dgvItems.Columns.Add("TOTAL", "Total Amount")
        dgvItems.Columns.Add("STOCK_IN", "Full Cases")
        dgvItems.Columns.Add("RECEIVED_PIECES", "Received Pieces")
        dgvItems.Columns.Add("STOCK_OUT", "Stock Out")
        dgvItems.Columns.Add("STATUS", "Status")
        For Each column As DataGridViewColumn In dgvItems.Columns
            column.ReadOnly = True
        Next
        For Each columnName As String In {"ORDER_QTY", "STOCK_IN", "STOCK_OUT"}
            dgvItems.Columns(columnName).DefaultCellStyle.Format = "N0"
            dgvItems.Columns(columnName).DefaultCellStyle.NullValue = "-"
        Next
        dgvItems.Columns("PRICE").DefaultCellStyle.Format = "N2"
        dgvItems.Columns("TOTAL").DefaultCellStyle.Format = "N2"
        dgvItems.Columns("STATUS").DefaultCellStyle.WrapMode = DataGridViewTriState.True
    End Sub

    Private Sub LoadItemsByPO()
        dgvItems.Rows.Clear()
        Try
            Using connection = DBConnection.CreateConnection()
                connection.Open()
                DisplayItems(ReadItemsByPO(connection, SelectedPONumber, AccountId, BranchId))
            End Using
            If dgvItems.Rows.Count = 0 Then
                MessageBox.Show(Me, "No products found for this purchase order in your branch.", "No Data",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        Catch ex As Exception
            MessageBox.Show(Me, "Unable to load the purchase order items. " & ex.Message, "Transaction Items",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Friend Shared Function ReadItemsByPO(connection As NpgsqlConnection, poNumber As String,
                                        accountId As String, branchId As String) As DataTable
        If String.IsNullOrWhiteSpace(poNumber) OrElse String.IsNullOrWhiteSpace(accountId) OrElse
            String.IsNullOrWhiteSpace(branchId) Then
            Throw New InvalidOperationException("A purchase order, account, and branch are required. Please sign in again.")
        End If
        Using command As New NpgsqlCommand("
            WITH header AS (
                SELECT status FROM sto_data
                WHERE po_number = @PO AND account_id = @ACCOUNT AND branch_id = @BRANCH
                ORDER BY id DESC LIMIT 1
            ), order_lines AS (
                SELECT so.*, ROW_NUMBER() OVER (PARTITION BY trim(so.barcode) ORDER BY so.id) AS barcode_row
                FROM stock_ordering so
                WHERE so.po_number = @PO AND so.account_id = @ACCOUNT AND so.branch_id = @BRANCH
            ), saved_lines AS (
                SELECT saved.*,
                       SUM(saved.stock_out) OVER (PARTITION BY saved.barcode) AS saved_stock_out,
                       ROW_NUMBER() OVER (PARTITION BY saved.barcode
                                          ORDER BY saved.saved_at DESC, saved.rtv_number DESC) AS latest_row
                FROM stock_receive_rtv_links saved
                WHERE saved.po_number = @PO AND saved.account_id = @ACCOUNT AND saved.branch_id = @BRANCH
            ), saved_products AS (
                SELECT * FROM saved_lines WHERE latest_row = 1
            ), report_rows AS (
                SELECT 0 AS sort_group, o.id AS sort_id,
                       trim(o.barcode) AS barcode, o.brand, o.descriptions, o.order_qty,
                       o.size, trim(o.sku) AS sku, COALESCE(o.price, 0) AS price,
                       COALESCE(o.total, 0) AS total, o.stock_in, o.received_pieces,
                       CASE WHEN saved.barcode IS NOT NULL
                            THEN CASE WHEN o.barcode_row = 1 THEN saved.saved_stock_out ELSE 0 END
                            ELSE COALESCE(o.stock_out, 0)::bigint END AS stock_out,
                       COALESCE(NULLIF(trim((SELECT status FROM header)), ''), o.status, '-') AS status
                FROM order_lines o
                LEFT JOIN saved_products saved ON saved.barcode = trim(o.barcode)
                UNION ALL
                SELECT 1, 0, saved.barcode, saved.brand, saved.descriptions, 0,
                       saved.size, saved.sku, saved.price, 0::numeric, 0, NULL::integer, saved.saved_stock_out,
                       'RTV ' || upper(saved.source_status)
                FROM saved_products saved
                WHERE NOT EXISTS (SELECT 1 FROM order_lines o WHERE trim(o.barcode) = saved.barcode)
            )
            SELECT barcode, brand, descriptions, order_qty, size, sku, price, total,
                   stock_in, received_pieces, stock_out, status
            FROM report_rows ORDER BY sort_group, sort_id, barcode", connection)
            command.Parameters.AddValue("PO", poNumber.Trim())
            command.Parameters.AddValue("ACCOUNT", accountId.Trim())
            command.Parameters.AddValue("BRANCH", branchId.Trim())
            Dim table As New DataTable()
            Using reader = command.ExecuteReader()
                table.Load(reader)
            End Using
            Return table
        End Using
    End Function

    Private Sub DisplayItems(items As DataTable)
        dgvItems.Rows.Clear()
        For Each item As DataRow In items.Rows
            dgvItems.Rows.Add(item("barcode"), item("brand"), item("descriptions"), item("order_qty"),
                item("size"), item("sku"), item("price"), item("total"), item("stock_in"), item("received_pieces"),
                item("stock_out"), Convert.ToString(item("status")).Trim().ToUpperInvariant())
        Next
    End Sub
End Class