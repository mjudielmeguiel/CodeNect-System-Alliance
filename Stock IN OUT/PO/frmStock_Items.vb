Option Strict On

Imports Npgsql
Imports System.Collections.Generic
Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms

Public Class frmStock_Items
    Public Property SelectedPONumber As String = Nothing

    Private userAccountID As String = Nothing
    Private userBranchID As String = Nothing
    Private isTransactionComplete As Boolean = False
    Private canReturnStock As Boolean = False
    Private returnVendorCode As String = ""
    Private returnVendorName As String = ""
    Private returnReportNumber As String = Nothing
    Private ReadOnly selectedReturnReferences As New Dictionary(Of DataGridViewRow, StockReceiveReturnSelection)()
    Private ReadOnly savedReturnKeys As New HashSet(Of Tuple(Of String, String))()

    Private Sub frmStock_Items_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        userAccountID = If(DBConnection.CurrentUserAccountID, "").Trim()
        userBranchID = If(DBConnection.CurrentUserBranchID, "").Trim()
        ConfigureItemsGrid()
        btnReceive.Text = "Save Quantities"
        lblMessage.Text = "Enter or scan a barcode, then press Enter to add Stock Out. Save Quantities to save the return report."
        lblMessage.ForeColor = Color.Maroon
        txtSearch.Clear()
        rdoManual.Checked = True
        LoadAllProductsFromPO()
    End Sub

    Private updatingReceiptQuantity As Boolean

    Private Const PackSizeSql As String = "
        COALESCE(
            (SELECT NULLIF(trim(i.unit), '') FROM inventory_information i
             WHERE i.account_id = o.account_id AND i.branch_id = o.branch_id AND i.barcode = trim(o.barcode)
             ORDER BY i.id LIMIT 1),
            (SELECT NULLIF(trim(p.unit), '') FROM admin_inventory_file p
             WHERE p.account_id = o.account_id AND p.barcode = trim(o.barcode))
        )"

    Private Shared Function ParsePackSize(value As Object) As Integer
        Dim pack As Integer
        If Integer.TryParse(Convert.ToString(value).Trim(), pack) AndAlso pack > 0 Then Return pack
        Return 0
    End Function

    Private Shared Function CalculateReceiptTotal(pieces As Long, orderedCases As Integer, pack As Integer,
                                                   casePrice As Decimal, orderedTotal As Decimal) As Decimal
        If pack <= 0 OrElse pieces = CLng(orderedCases) * pack Then Return orderedTotal
        Return Decimal.Round(CDec(pieces) * casePrice / pack, 2, MidpointRounding.AwayFromZero)
    End Function

    Private Sub ConfigureItemsGrid()
        dgvItems.AutoGenerateColumns = False
        dgvItems.ReadOnly = False
        dgvItems.AllowUserToAddRows = False
        dgvItems.EditMode = DataGridViewEditMode.EditOnEnter
        dgvItems.Columns.Clear()

        dgvItems.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        AddItemColumn("BARCODE", "Barcode", 100, 10)
        AddItemColumn("SKU", "SKU", 75, 7)
        AddItemColumn("BRAND", "Brand", 95, 10)
        AddItemColumn("DESCRIPTIONS", "Product Name", 220, 24)
        AddItemColumn("SIZE", "Size", 80, 8)
        AddItemColumn("CURRENT_STOCK", "Current Stock (pcs)", 115, 10, DataGridViewContentAlignment.MiddleRight)
        AddItemColumn("QUANTITY", "Full Cases", 110, 9, DataGridViewContentAlignment.MiddleCenter)
        AddItemColumn("STOCK_OUT", "Stock Out (pcs)", 105, 9, DataGridViewContentAlignment.MiddleCenter)
        AddItemColumn("PRICE", "Price / Case or Box", 145, 13, DataGridViewContentAlignment.MiddleRight)
        AddItemColumn("TOTAL", "Total", 125, 12, DataGridViewContentAlignment.MiddleRight)
        AddItemColumn("STATUS", "Status", 95, 9)
        AddItemColumn("EXPIRY_DATE", "Expiry (YYYY-MM-DD)", 155, 15)
        AddItemColumn("ORDERED_CASES", "Ordered Cases", 104, 9)
        AddItemColumn("PACK_SIZE", "Pcs / Case", 88, 8)
        AddItemColumn("RECEIVED_PIECES", "Received Pieces", 112, 10)
        AddItemColumn("ORDERED_TOTAL", "Ordered Total", 100, 9)
        dgvItems.Columns("ORDERED_TOTAL").Visible = False
        dgvItems.Columns("ORDERED_CASES").DisplayIndex = dgvItems.Columns("QUANTITY").Index
        dgvItems.Columns("PACK_SIZE").DisplayIndex = dgvItems.Columns("QUANTITY").DisplayIndex + 1
        dgvItems.Columns("RECEIVED_PIECES").DisplayIndex = dgvItems.Columns("PACK_SIZE").DisplayIndex + 1
        With dgvItems.Columns("EXPIRY_DATE")
            .ReadOnly = False
            .DisplayIndex = dgvItems.Columns("STATUS").Index
            .DefaultCellStyle.BackColor = Color.FromArgb(255, 248, 235)
            .ToolTipText = "Enter the date printed on the received batch, using YYYY-MM-DD."
        End With

        With dgvItems.Columns("QUANTITY")
            .ReadOnly = False
            .ValueType = GetType(Integer)
            .DefaultCellStyle.BackColor = Color.FromArgb(255, 248, 235)
            .DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 239, 209)
            .DefaultCellStyle.SelectionForeColor = Color.FromArgb(63, 25, 25)
            .ToolTipText = "Enter cases or boxes received. The pieces are calculated using the product pack size."
        End With
        With dgvItems.Columns("RECEIVED_PIECES")
            .ReadOnly = False
            .ValueType = GetType(Integer)
            .DefaultCellStyle.BackColor = Color.FromArgb(255, 248, 235)
            .ToolTipText = "Enter the exact number of pieces delivered, including loose pieces."
        End With
        With dgvItems.Columns("STOCK_OUT")
            .ReadOnly = False
            .ValueType = GetType(Integer)
            .DefaultCellStyle.BackColor = Color.FromArgb(255, 248, 235)
            .DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 239, 209)
            .ToolTipText = "Enter the quantity to return from current branch stock, then save quantities."
        End With
        dgvItems.Columns("DESCRIPTIONS").DefaultCellStyle.WrapMode = DataGridViewTriState.True
        dgvItems.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
        dgvItems.RowTemplate.MinimumHeight = 42
        dgvItems.Columns("CURRENT_STOCK").DefaultCellStyle.Format = "N0"
        dgvItems.Columns("PRICE").DefaultCellStyle.Format = "N2"
        dgvItems.Columns("TOTAL").DefaultCellStyle.Format = "N2"
        UpdateReceiveButtonState()
    End Sub

    Private Sub AddItemColumn(name As String, heading As String, minWidth As Integer, weight As Single,
                              Optional alignment As DataGridViewContentAlignment = DataGridViewContentAlignment.MiddleLeft)
        Dim column As New DataGridViewTextBoxColumn With {
            .Name = name,
            .HeaderText = heading,
            .MinimumWidth = minWidth,
            .FillWeight = weight,
            .ReadOnly = True
        }
        column.DefaultCellStyle.Alignment = alignment
        column.HeaderCell.Style.Alignment = alignment
        dgvItems.Columns.Add(column)
    End Sub

    Private Sub dgvItems_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs) Handles dgvItems.CellValueChanged
        If updatingReceiptQuantity OrElse e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        Dim row = dgvItems.Rows(e.RowIndex)
        Dim columnName = dgvItems.Columns(e.ColumnIndex).Name
        If row.Tag Is Nothing Then
            If columnName = "STOCK_OUT" Then
                row.Cells("TOTAL").Value = Convert.ToInt32(row.Cells("STOCK_OUT").Value) * Convert.ToDecimal(row.Cells("PRICE").Value)
            End If
            Return
        End If
        If isTransactionComplete OrElse (columnName <> "QUANTITY" AndAlso columnName <> "RECEIVED_PIECES") Then Return
        Dim pack = ParsePackSize(row.Cells("PACK_SIZE").Value)
        If pack <= 0 Then Return
        updatingReceiptQuantity = True
        Try
            If columnName = "QUANTITY" Then
                row.Cells("RECEIVED_PIECES").Value = Convert.ToInt32(row.Cells("QUANTITY").Value) * pack
            Else
                row.Cells("QUANTITY").Value = Convert.ToInt32(row.Cells("RECEIVED_PIECES").Value) \ pack
            End If
            row.Cells("TOTAL").Value = CalculateReceiptTotal(Convert.ToInt64(row.Cells("RECEIVED_PIECES").Value),
                CInt(row.Cells("ORDERED_CASES").Value), pack, CDec(row.Cells("PRICE").Value), CDec(row.Cells("ORDERED_TOTAL").Value))
        Finally
            updatingReceiptQuantity = False
        End Try
    End Sub

    Private Sub LoadAllProductsFromPO()
        If String.IsNullOrWhiteSpace(SelectedPONumber) OrElse
            String.IsNullOrWhiteSpace(userAccountID) OrElse String.IsNullOrWhiteSpace(userBranchID) Then
            lblMessage.Text = "Missing PO, account, or branch information. Please sign in again."
            lblMessage.ForeColor = Color.Red
            btnReceive.Enabled = False
            Return
        End If

        Try
            Using connection As NpgsqlConnection = DBConnection.CreateConnection()
                connection.Open()
                Dim status As String
                Using header As New NpgsqlCommand("
                    SELECT status, vendor_code, vendor_name FROM sto_data
                    WHERE po_number = @PO AND account_id = @ACCOUNT AND branch_id = @BRANCH", connection)
                    header.Parameters.AddValue("PO", SelectedPONumber)
                    header.Parameters.AddValue("ACCOUNT", userAccountID)
                    header.Parameters.AddValue("BRANCH", userBranchID)
                    Using reader = header.ExecuteReader()
                        If Not reader.Read() Then Throw New InvalidOperationException("This purchase order could not be found.")
                        status = Convert.ToString(reader("status")).Trim()
                        returnVendorCode = Convert.ToString(reader("vendor_code")).Trim()
                        returnVendorName = Convert.ToString(reader("vendor_name")).Trim()
                    End Using
                End Using

                isTransactionComplete = Not (status.Equals("Pending", StringComparison.OrdinalIgnoreCase) OrElse
                                             status.Equals("Order Placed", StringComparison.OrdinalIgnoreCase))
                canReturnStock = status.Equals("Pending", StringComparison.OrdinalIgnoreCase) OrElse
                                 status.Equals("Order Placed", StringComparison.OrdinalIgnoreCase) OrElse
                                 status.Equals("Received", StringComparison.OrdinalIgnoreCase)
                selectedReturnReferences.Clear()
                savedReturnKeys.Clear()
                dgvItems.Rows.Clear()
                Using command As New NpgsqlCommand("
                    SELECT o.id, o.barcode, o.brand, o.descriptions, o.order_qty, o.stock_in,
                           o.size, o.sku, o.price, o.status, o.expiry_date, o.received_pieces, o.total, " & PackSizeSql & " AS pack_size,
                           COALESCE((SELECT SUM(COALESCE(i.available, 0))
                                     FROM inventory_information i
                                     WHERE i.account_id = o.account_id AND i.branch_id = o.branch_id
                                       AND i.barcode = trim(o.barcode)), 0) AS current_stock
                    FROM stock_ordering o
                    WHERE o.po_number = @PO AND o.account_id = @ACCOUNT AND o.branch_id = @BRANCH
                    ORDER BY o.descriptions, o.id", connection)
                    command.Parameters.AddValue("PO", SelectedPONumber)
                    command.Parameters.AddValue("ACCOUNT", userAccountID)
                    command.Parameters.AddValue("BRANCH", userBranchID)

                    Using reader = command.ExecuteReader()
                        While reader.Read()
                            Dim quantity = If(reader.IsDBNull(reader.GetOrdinal("stock_in")),
                                              If(reader.IsDBNull(reader.GetOrdinal("order_qty")), 0, CInt(reader("order_qty"))),
                                              CInt(reader("stock_in")))
                            Dim price = If(reader.IsDBNull(reader.GetOrdinal("price")), 0D, CDec(reader("price")))
                            Dim ordered = If(IsDBNull(reader("order_qty")), 0, CInt(reader("order_qty")))
                            Dim orderedTotal = If(IsDBNull(reader("total")), ordered * price, CDec(reader("total")))
                            Dim pack = ParsePackSize(reader("pack_size"))
                            Dim savedPieces = If(IsDBNull(reader("received_pieces")), CType(Nothing, Integer?), CInt(reader("received_pieces")))
                            Dim pieces = If(savedPieces.HasValue, CObj(savedPieces.Value),
                                            If(pack > 0 AndAlso Not isTransactionComplete AndAlso CLng(quantity) * pack <= Integer.MaxValue,
                                               CObj(CLng(quantity) * pack), Nothing))
                            Dim cases = If(savedPieces.HasValue AndAlso pack > 0, savedPieces.GetValueOrDefault() \ pack, quantity)
                            Dim receivedTotal = If(isTransactionComplete, orderedTotal,
                                                   CalculateReceiptTotal(Convert.ToInt64(pieces), ordered, pack, price, orderedTotal))
                            Dim rowIndex = dgvItems.Rows.Add(
                                Convert.ToString(reader("barcode")).Trim(),
                                Convert.ToString(reader("sku")).Trim(),
                                Convert.ToString(reader("brand")),
                                Convert.ToString(reader("descriptions")),
                                reader("size"),
                                reader("current_stock"),
                                cases,
                                0,
                                price,
                                receivedTotal,
                                reader("status"),
                                If(reader.IsDBNull(reader.GetOrdinal("expiry_date")), "",
                                   Convert.ToDateTime(reader("expiry_date")).ToString("yyyy-MM-dd", Globalization.CultureInfo.InvariantCulture)),
                                ordered, If(pack > 0, CObj(pack), Nothing),
                                pieces,
                                orderedTotal)
                            dgvItems.Rows(rowIndex).Tag = reader.GetInt32(reader.GetOrdinal("id"))
                        End While
                    End Using
                End Using
                dgvItems.Columns("QUANTITY").ReadOnly = isTransactionComplete
                dgvItems.Columns("RECEIVED_PIECES").ReadOnly = isTransactionComplete
                dgvItems.Columns("EXPIRY_DATE").ReadOnly = isTransactionComplete
                dgvItems.Columns("STOCK_OUT").ReadOnly = Not canReturnStock
                If canReturnStock Then RestorePendingReturn(connection)
                RestoreSavedReturnLinks(connection)
            End Using

            lblReturnVendor.Text = $"Supplier: {returnVendorName} ({returnVendorCode})"
            If isTransactionComplete Then
                lblMessage.Text = If(canReturnStock, "Received quantities are read-only. Use Stock Out to return current branch stock.", "This order is closed.")
                lblMessage.ForeColor = Color.Maroon
            End If
            UpdateReceiveButtonState()
        Catch ex As Exception
            btnReceive.Enabled = False
            lblMessage.Text = "Unable to load this order."
            lblMessage.ForeColor = Color.Red
            MessageBox.Show(Me, ex.Message, "Load Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Function ReadQuantities() As Dictionary(Of Integer, Integer)
        Dim quantities As New Dictionary(Of Integer, Integer)()
        For Each row As DataGridViewRow In dgvItems.Rows
            If row.Tag Is Nothing Then Continue For
            Dim quantity As Integer
            If Not Integer.TryParse(Convert.ToString(row.Cells("RECEIVED_PIECES").Value), quantity) OrElse quantity <= 0 Then
                Throw New InvalidOperationException("Enter a positive whole-number piece count for " &
                                                    Convert.ToString(row.Cells("BARCODE").Value) & ".")
            End If
            ValidateReceivedPieces(quantity, CInt(row.Cells("ORDERED_CASES").Value),
                                  ParsePackSize(row.Cells("PACK_SIZE").Value), Convert.ToString(row.Cells("BARCODE").Value))
            quantities.Add(CInt(row.Tag), quantity)
        Next
        Return quantities
    End Function

    Private Shared Sub ValidateReceivedPieces(pieces As Integer, ordered As Integer, pack As Integer, barcode As String)
        If pack <= 0 Then Throw New InvalidOperationException($"Set the pieces per case for {barcode} before receiving.")
        If pieces <= 0 OrElse pieces > CLng(ordered) * pack Then
            Throw New InvalidOperationException($"Enter a piece count between 1 and {CLng(ordered) * pack} for {barcode}.")
        End If
    End Sub

    Private Sub UpdateReceiveButtonState()
        btnReceive.Enabled = dgvItems.Rows.Count > 0 AndAlso (Not isTransactionComplete OrElse canReturnStock)
    End Sub

    Private Sub dgvItems_CellValidating(sender As Object, e As DataGridViewCellValidatingEventArgs) Handles dgvItems.CellValidating
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        Dim columnName = dgvItems.Columns(e.ColumnIndex).Name
        If columnName = "STOCK_OUT" Then
            If selectedReturnReferences.ContainsKey(dgvItems.Rows(e.RowIndex)) Then Return
            Dim stockOut As Integer
            Dim cell = dgvItems.Rows(e.RowIndex).Cells(e.ColumnIndex)
            If Not Integer.TryParse(Convert.ToString(e.FormattedValue), stockOut) OrElse stockOut < 0 Then
                e.Cancel = True
                cell.ErrorText = "Enter a whole number of zero or more."
            ElseIf stockOut > Convert.ToInt64(dgvItems.Rows(e.RowIndex).Cells("CURRENT_STOCK").Value) AndAlso stockOut > 0 Then
                e.Cancel = True
                cell.ErrorText = "Stock Out cannot exceed current branch stock."
            Else
                cell.ErrorText = ""
            End If
            Return
        End If
        If (columnName <> "QUANTITY" AndAlso columnName <> "RECEIVED_PIECES") OrElse
            isTransactionComplete OrElse dgvItems.Rows(e.RowIndex).Tag Is Nothing OrElse Not dgvItems.IsCurrentCellDirty Then Return

        Dim row = dgvItems.Rows(e.RowIndex)
        Dim entered As Decimal
        Dim pack = ParsePackSize(row.Cells("PACK_SIZE").Value)
        Dim multiplier = If(columnName = "QUANTITY", pack, 1)
        Dim valid = Decimal.TryParse(Convert.ToString(e.FormattedValue), entered) AndAlso entered >= 1D AndAlso
            entered <= Integer.MaxValue AndAlso entered = Decimal.Truncate(entered) AndAlso pack > 0 AndAlso
            entered * multiplier <= Math.Min(CLng(Integer.MaxValue), CLng(CInt(row.Cells("ORDERED_CASES").Value)) * pack)
        e.Cancel = Not valid
        row.Cells(e.ColumnIndex).ErrorText = If(valid, "", "Enter a whole number within the ordered quantity.")
    End Sub

    Private Sub dgvItems_CellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs) Handles dgvItems.CellPainting
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 OrElse
            (dgvItems.Columns(e.ColumnIndex).Name <> "QUANTITY" AndAlso dgvItems.Columns(e.ColumnIndex).Name <> "STOCK_OUT") Then Return

        e.Paint(e.ClipBounds, e.PaintParts)
        If Not dgvItems.Rows(e.RowIndex).Cells(e.ColumnIndex).ReadOnly Then
            Dim bounds = Rectangle.Inflate(e.CellBounds, -3, -3)
            Using border As New Pen(Color.FromArgb(179, 57, 57), 1)
                e.Graphics.DrawRectangle(border, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1)
            End Using
        End If
        e.Handled = True
    End Sub

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        Dim keyword = If(rdoScan.Checked, "", txtSearch.Text.Trim())
        For Each row As DataGridViewRow In dgvItems.Rows
            row.Visible = Convert.ToString(row.Cells("BARCODE").Value).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                          Convert.ToString(row.Cells("DESCRIPTIONS").Value).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                          Convert.ToString(row.Cells("SKU").Value).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
        Next
    End Sub

    Private Function AddReturnOnlyRow(product As DataRow, quantity As Integer, price As Decimal) As DataGridViewRow
        Dim rowIndex = dgvItems.Rows.Add(
            Convert.ToString(product("barcode")).Trim(), Convert.ToString(product("sku")).Trim(),
            product("brand"), product("descriptions"), product("size"), product("available"),
            0, quantity, price, quantity * price, "Stock Out Only")
        Dim row = dgvItems.Rows(rowIndex)
        row.Tag = Nothing
        row.Cells("QUANTITY").ReadOnly = True
        row.Cells("RECEIVED_PIECES").ReadOnly = True
        row.Cells("QUANTITY").Style.BackColor = Color.FromArgb(238, 238, 238)
        row.Cells("QUANTITY").Style.SelectionBackColor = Color.FromArgb(238, 238, 238)
        row.Cells("QUANTITY").ToolTipText = "This product is not on the purchase order and is for Stock Out only."
        UpdateReceiveButtonState()
        Return row
    End Function

    Private Sub AddProductForStockOut(connection As NpgsqlConnection, searchCode As String)
        If String.IsNullOrWhiteSpace(searchCode) Then Return
        If Not canReturnStock Then Throw New InvalidOperationException("This order is closed for Stock Out.")
        If Not dgvItems.EndEdit() OrElse Not Validate() Then Return

        Dim product = ReturnToVendorReports.FindInventoryProductForReturn(connection, userAccountID,
            userBranchID, returnVendorCode, returnVendorName, searchCode.Trim())
        Dim barcode = Convert.ToString(product("barcode")).Trim()
        Dim matches = dgvItems.Rows.Cast(Of DataGridViewRow)().Where(
            Function(row) Not selectedReturnReferences.ContainsKey(row) AndAlso
                Convert.ToString(row.Cells("BARCODE").Value).Trim() = barcode).ToList()
        Dim totalReturn = matches.Sum(Function(row) CLng(Convert.ToInt32(row.Cells("STOCK_OUT").Value)))
        Dim available = Convert.ToInt64(product("available"))
        If totalReturn + 1 > available Then
            Throw New InvalidOperationException("Stock Out would exceed available stock for " & barcode & ".")
        End If

        Dim target As DataGridViewRow
        If matches.Count > 0 Then
            target = matches(0)
            target.Cells("CURRENT_STOCK").Value = available
            target.Cells("STOCK_OUT").Value = Convert.ToInt32(target.Cells("STOCK_OUT").Value) + 1
        Else
            target = AddReturnOnlyRow(product, 1, Convert.ToDecimal(product("price")))
        End If
        txtSearch.Clear()
        For Each row As DataGridViewRow In dgvItems.Rows
            row.Visible = True
        Next
        dgvItems.CurrentCell = target.Cells("STOCK_OUT")
        lblMessage.Text = "Stock Out added for " & Convert.ToString(product("descriptions")) & ". Edit Stock Out, then Save Quantities."
        lblMessage.ForeColor = Color.Maroon
    End Sub

    Private Sub txtSearch_KeyDown(sender As Object, e As KeyEventArgs) Handles txtSearch.KeyDown
        If e.KeyCode <> Keys.Enter Then Return
        e.SuppressKeyPress = True
        e.Handled = True
        Try
            Using connection = DBConnection.CreateConnection()
                connection.Open()
                AddProductForStockOut(connection, txtSearch.Text)
            End Using
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, "Unable to Add Stock Out", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
        txtSearch.Focus()
        txtSearch.SelectAll()
    End Sub

    Private Sub BarcodeModeChanged(sender As Object, e As EventArgs) Handles rdoManual.CheckedChanged, rdoScan.CheckedChanged
        If Not DirectCast(sender, RadioButton).Checked Then Return
        txtSearch.Clear()
    End Sub

    Private Sub btnReceive_Click(sender As Object, e As EventArgs) Handles btnReceive.Click
        If dgvItems.Rows.Count = 0 Then Return
        If Not Validate() OrElse Not dgvItems.EndEdit() Then Return

        Dim quantities As Dictionary(Of Integer, Integer) = Nothing
        Dim expiryDates As Dictionary(Of Integer, DateTime) = Nothing
        Dim returns As New List(Of VendorReturnItem)()
        Dim selections = ReadSelectedReturnLinks()
        Try
            If Not isTransactionComplete AndAlso dgvItems.Rows.Cast(Of DataGridViewRow)().Any(Function(row) row.Tag IsNot Nothing) Then
                quantities = ReadQuantities()
                expiryDates = ReadExpiryDates()
            End If
            If HasDraftStockOut() Then
                If Not canReturnStock Then Throw New InvalidOperationException("This order is closed for returns.")
                returns = ReadReturnItems()
            ElseIf Not String.IsNullOrWhiteSpace(returnReportNumber) Then
                Throw New InvalidOperationException("Enter Stock Out for at least one product to update the saved return report.")
            End If
            If quantities Is Nothing AndAlso returns.Count = 0 AndAlso selections.Count = 0 Then
                MessageBox.Show(Me, "There are no receiving or new Stock Out quantities to save.", "No Changes",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, "Invalid Quantity", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End Try

        Dim message = "Save quantities and expiry dates for PO " & SelectedPONumber & "?"
        If quantities IsNot Nothing Then message &= Environment.NewLine & $"Receiving pieces: {quantities.Values.Sum(Function(quantity) CLng(quantity)):N0}"
        If returns.Count > 0 Then message &= Environment.NewLine & $"New Stock Out: {returns.Sum(Function(item) CLng(item.Quantity)):N0} — saved as a Pending RTV report."
        If selections.Count > 0 Then message &= Environment.NewLine & $"Selected RTV Stock Out: {selections.Sum(Function(item) CLng(item.Quantity)):N0} — save to this PO."
        If MessageBox.Show(Me, message, "Confirm Quantities", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                           MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return

        btnReceive.Enabled = False
        Dim savedReportNumber = returnReportNumber
        Try
            Using connection = DBConnection.CreateConnection()
                connection.Open()
                Using transaction = connection.BeginTransaction()
                    savedReportNumber = PersistFormQuantities(connection, transaction, quantities, expiryDates, returns, selections)
                    transaction.Commit()
                End Using
            End Using
        Catch ex As Exception
            UpdateReceiveButtonState()
            MessageBox.Show(Me, "Unable to save quantities. " & ex.Message, "Save Failed",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End Try
        returnReportNumber = savedReportNumber
        For Each selection In selections
            savedReturnKeys.Add(Tuple.Create(selection.ReportNumber, selection.Barcode))
        Next

        UpdateReceiveButtonState()
        If selectedReturnReferences.Count > 0 Then
            lblReturnReport.Text = "RTV Stock Out saved to this PO."
            MessageBox.Show(Me, "Quantities and RTV Stock Out saved. They will appear when you reopen this PO. Saved products are now hidden from the RTV selection list.",
                            "Quantities Saved", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        If returns.Count > 0 Then
            lblReturnReport.Text = "RTV Report: " & returnReportNumber & " (Pending)"
            MessageBox.Show(Me, "Quantities and Pending RTV report saved. Saved products are hidden from the selection list. Open Return to Vendor Reports from the menu to view the report.",
                            "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        MessageBox.Show(Me, "Quantities saved. Enter the DR Number and click Receive on Stock Ordering Reports to update inventory.",
                        "Quantities Saved", MessageBoxButtons.OK, MessageBoxIcon.Information)
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub RestorePendingReturn(connection As NpgsqlConnection)
        Using command As New NpgsqlCommand("
            SELECT trim(po_number) FROM rtv_information
            WHERE account_id = @ACCOUNT AND branch_id = @BRANCH
              AND remarks = @SOURCE AND lower(trim(status)) = 'pending'
              AND ((@VENDORCODE <> '' AND lower(trim(vendor_code)) = lower(@VENDORCODE))
                   OR (@VENDORCODE = '' AND COALESCE(trim(vendor_code), '') = ''
                       AND lower(trim(vendor_name)) = lower(@VENDORNAME)))
            ORDER BY trim(po_number) DESC LIMIT 1", connection)
            command.Parameters.AddValue("ACCOUNT", userAccountID)
            command.Parameters.AddValue("BRANCH", userBranchID)
            command.Parameters.AddValue("SOURCE", "Return from PO " & SelectedPONumber)
            command.Parameters.AddValue("VENDORCODE", returnVendorCode)
            command.Parameters.AddValue("VENDORNAME", returnVendorName)
            returnReportNumber = Convert.ToString(command.ExecuteScalar()).Trim()
        End Using
        If returnReportNumber.Length = 0 Then Return

        Dim items = ReturnToVendorReports.LoadReportItems(connection, returnReportNumber, userAccountID,
                                                         userBranchID, returnVendorCode, returnVendorName)
        For Each item As DataRow In items.Rows
            Dim barcode = Convert.ToString(item("barcode")).Trim()
            Dim target = dgvItems.Rows.Cast(Of DataGridViewRow)().FirstOrDefault(
                Function(row) Convert.ToString(row.Cells("BARCODE").Value).Trim() = barcode)
            If target Is Nothing Then
                Dim product = ReturnToVendorReports.FindInventoryProductForReturn(connection, userAccountID,
                    userBranchID, returnVendorCode, returnVendorName, barcode, requireAvailableStock:=False)
                target = AddReturnOnlyRow(product, CInt(item("stock_out")), CDec(item("price")))
            End If
            target.Cells("STOCK_OUT").Value = CInt(item("stock_out"))
        Next
        lblReturnReport.Text = "RTV Report: " & returnReportNumber & " (Pending)"
    End Sub

    Private Function ReadReturnItems() As List(Of VendorReturnItem)
        Dim items As New List(Of VendorReturnItem)()
        For Each row As DataGridViewRow In dgvItems.Rows
            If selectedReturnReferences.ContainsKey(row) Then Continue For
            Dim quantity As Integer
            If Not Integer.TryParse(Convert.ToString(row.Cells("STOCK_OUT").Value), quantity) OrElse quantity < 0 Then
                Throw New InvalidOperationException("Enter a valid Stock Out quantity for each item.")
            End If
            If quantity = 0 Then Continue For
            If quantity > Convert.ToInt64(row.Cells("CURRENT_STOCK").Value) Then
                Throw New InvalidOperationException("Stock Out exceeds current stock for " & Convert.ToString(row.Cells("BARCODE").Value) & ".")
            End If
            items.Add(New VendorReturnItem With {
                .Barcode = Convert.ToString(row.Cells("BARCODE").Value),
                .Quantity = quantity,
                .Price = Convert.ToDecimal(row.Cells("PRICE").Value),
                .Reason = "Return from PO " & SelectedPONumber
            })
        Next
        If items.Count = 0 Then Throw New InvalidOperationException("Enter Stock Out for at least one product before creating a return report.")
        Return items
    End Function

    Private Sub LockSourceOrderForReturn(connection As NpgsqlConnection, transaction As NpgsqlTransaction)
        Using command As New NpgsqlCommand("
            SELECT status, vendor_code, vendor_name FROM sto_data
            WHERE po_number = @PO AND account_id = @ACCOUNT AND branch_id = @BRANCH
            ORDER BY id FOR UPDATE", connection, transaction)
            command.Parameters.AddValue("PO", SelectedPONumber)
            command.Parameters.AddValue("ACCOUNT", userAccountID)
            command.Parameters.AddValue("BRANCH", userBranchID)
            Using reader = command.ExecuteReader()
                If Not reader.Read() Then Throw New InvalidOperationException("The source purchase order could not be found.")
                Dim status = Convert.ToString(reader("status")).Trim()
                If Not (status.Equals("Pending", StringComparison.OrdinalIgnoreCase) OrElse
                        status.Equals("Order Placed", StringComparison.OrdinalIgnoreCase) OrElse
                        status.Equals("Received", StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException("The source purchase order is closed for returns.")
                End If
                Dim code = Convert.ToString(reader("vendor_code")).Trim()
                Dim name = Convert.ToString(reader("vendor_name")).Trim()
                If Not code.Equals(returnVendorCode, StringComparison.OrdinalIgnoreCase) OrElse
                    (code.Length = 0 AndAlso Not name.Equals(returnVendorName, StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException("The purchase order supplier changed. Reopen the order before creating a return.")
                End If
                If reader.Read() Then Throw New InvalidOperationException("Duplicate purchase order records found.")
            End Using
        End Using
    End Sub
    Private Function HasDraftStockOut() As Boolean
        Return dgvItems.Rows.Cast(Of DataGridViewRow)().Any(
            Function(row) Not selectedReturnReferences.ContainsKey(row) AndAlso
                Convert.ToInt32(row.Cells("STOCK_OUT").Value) > 0)
    End Function

    Private Function ReadSelectedReturnLinks() As List(Of StockReceiveReturnSelection)
        Return selectedReturnReferences.Values.Where(
            Function(selection) Not savedReturnKeys.Contains(Tuple.Create(selection.ReportNumber, selection.Barcode))).ToList()
    End Function

    Private Function PersistFormQuantities(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                                            quantities As Dictionary(Of Integer, Integer),
                                            expiryDates As Dictionary(Of Integer, DateTime),
                                            returns As List(Of VendorReturnItem),
                                            selections As List(Of StockReceiveReturnSelection)) As String
        If quantities IsNot Nothing Then
            SaveQuantities(connection, transaction, SelectedPONumber, userAccountID, userBranchID, quantities, expiryDates)
        End If
        Dim number = returnReportNumber
        If returns.Count > 0 Then
            LockSourceOrderForReturn(connection, transaction)
            If String.IsNullOrWhiteSpace(number) Then
                number = "RTV-" & DateTime.Now.ToString("yyyyMMddHHmmss") & "-" & Guid.NewGuid().ToString("N").Substring(0, 12)
            End If
            ReturnToVendorReports.SaveDraft(connection, transaction, number, userAccountID, userBranchID,
                returnVendorCode, returnVendorName, returns)
            For Each group In returns.GroupBy(Function(item) item.Barcode.Trim(), StringComparer.Ordinal)
                selections.Add(New StockReceiveReturnSelection With {
                    .ReportNumber = number, .Barcode = group.Key,
                    .Quantity = CInt(group.Sum(Function(item) CLng(item.Quantity))), .Price = group.First().Price
                })
            Next
        End If
        If selections.Count > 0 Then
            StockReceiveReturnLinks.SaveLinks(connection, transaction, SelectedPONumber, userAccountID,
                userBranchID, returnVendorCode, returnVendorName, selections)
        End If
        Return number
    End Function

    Private Sub RestoreSavedReturnLinks(connection As NpgsqlConnection)
        Dim links = StockReceiveReturnLinks.LoadLinks(connection, SelectedPONumber, userAccountID, userBranchID)
        For Each item As DataRow In links.Rows
            Dim number = CStr(item("rtv_number"))
            Dim barcode = CStr(item("barcode"))
            savedReturnKeys.Add(Tuple.Create(number, barcode))
            ' The current Pending report was restored with its latest editable values above.
            If number.Equals(If(returnReportNumber, ""), StringComparison.Ordinal) Then Continue For
            ShowSelectedReturn(item, Convert.ToInt64(item("current_stock")), ownPending:=False)
        Next
        If links.Rows.Count > 0 Then lblReturnReport.Text = "RTV Stock Out saved to this PO."
    End Sub

    Private Sub ApplySelectedStockOut(connection As NpgsqlConnection, selection As DataRow)
        If selection Is Nothing Then Return
        If Not dgvItems.EndEdit() OrElse Not Validate() Then Return
        Dim number = Convert.ToString(selection("rtv_number")).Trim()
        Dim itemId = Convert.ToInt32(selection("id"))
        Dim items = ReturnToVendorReports.LoadReportItems(connection, number, userAccountID,
            userBranchID, returnVendorCode, returnVendorName)
        Dim item = items.Rows.Cast(Of DataRow)().SingleOrDefault(Function(value) CInt(value("id")) = itemId)
        If item Is Nothing Then Throw New InvalidOperationException("This RTV product is no longer available in your branch for this supplier. Refresh the report list.")
        Dim quantity = If(item.IsNull("stock_out"), 0, Convert.ToInt32(item("stock_out")))
        If quantity <= 0 Then Throw New InvalidOperationException("This RTV product has no Stock Out quantity to copy.")
        Dim status = Convert.ToString(item("status")).Trim()
        Dim ownPending = canReturnStock AndAlso number.Equals(If(returnReportNumber, ""), StringComparison.Ordinal) AndAlso
            (status.Equals("Pending", StringComparison.OrdinalIgnoreCase) OrElse status.Equals("Draft", StringComparison.OrdinalIgnoreCase))
        Dim currentStock As Long
        Using command As New NpgsqlCommand("
            SELECT COALESCE(SUM(COALESCE(available, 0)), 0)
            FROM inventory_information
            WHERE account_id = @ACCOUNT AND branch_id = @BRANCH AND barcode = @BARCODE", connection)
            command.Parameters.AddValue("ACCOUNT", userAccountID)
            command.Parameters.AddValue("BRANCH", userBranchID)
            command.Parameters.AddValue("BARCODE", Convert.ToString(item("barcode")).Trim())
            currentStock = Convert.ToInt64(command.ExecuteScalar())
        End Using
        ShowSelectedReturn(item, currentStock, ownPending)
        txtSearch.Clear()
        For Each row As DataGridViewRow In dgvItems.Rows
            row.Visible = True
        Next
        lblMessage.Text = $"Stock Out: {quantity:N0} copied from {number}. Click Save Quantities to keep it on this PO."
        lblMessage.ForeColor = Color.Maroon
    End Sub

    Private Sub ShowSelectedReturn(item As DataRow, currentStock As Long, ownPending As Boolean)
        Dim number = Convert.ToString(item("rtv_number")).Trim()
        Dim barcode = Convert.ToString(item("barcode")).Trim()
        Dim quantity = Convert.ToInt32(item("stock_out"))
        Dim price = If(item.IsNull("price"), 0D, CDec(item("price")))
        Dim status = Convert.ToString(item(If(item.Table.Columns.Contains("source_status"), "source_status", "status"))).Trim()
        Dim target As DataGridViewRow = Nothing
        If Not ownPending Then
            target = selectedReturnReferences.Where(Function(pair) pair.Value.ReportNumber = number AndAlso pair.Value.Barcode = barcode).
                Select(Function(pair) pair.Key).FirstOrDefault()
        End If
        If target Is Nothing Then
            target = dgvItems.Rows.Cast(Of DataGridViewRow)().FirstOrDefault(
                Function(row) Not selectedReturnReferences.ContainsKey(row) AndAlso
                    Convert.ToString(row.Cells("BARCODE").Value).Trim() = barcode AndAlso
                    (ownPending OrElse Convert.ToInt32(row.Cells("STOCK_OUT").Value) = 0))
        End If
        If target Is Nothing Then
            Dim products = item.Table.Clone()
            products.Columns.Add("available", GetType(Long))
            products.ImportRow(item)
            products.Rows(0)("available") = currentStock
            target = AddReturnOnlyRow(products.Rows(0), quantity, price)
            If Not ownPending Then target.Cells("STATUS").Value = "RTV " & status
        End If
        If Not ownPending Then
            selectedReturnReferences(target) = New StockReceiveReturnSelection With {
                .ReportNumber = number, .Barcode = barcode, .Quantity = quantity, .Price = price
            }
            target.Cells("STOCK_OUT").ReadOnly = True
            target.Cells("STOCK_OUT").ToolTipText = "Saved RTV quantity from " & number & " (" & status & ")."
        End If
        target.Cells("CURRENT_STOCK").Value = currentStock
        target.Cells("STOCK_OUT").Value = quantity
        dgvItems.CurrentCell = target.Cells("STOCK_OUT")
        UpdateReceiveButtonState()
    End Sub

    Private Sub btnViewReturnReports_Click(sender As Object, e As EventArgs) Handles btnViewReturnReports.Click
        Dim reports As New frmRTVReports With {
            .AccountId = userAccountID, .BranchId = userBranchID,
            .VendorCode = returnVendorCode, .VendorName = returnVendorName,
            .SelectedRTVNumber = returnReportNumber,
            .SelectStockOutProduct = True
        }
        OpenDockedForm(Me, reports, "Back to PO Items",
            Sub()
                If reports.SelectedReturnProduct Is Nothing Then Return
                Try
                    Using connection = DBConnection.CreateConnection()
                        connection.Open()
                        ApplySelectedStockOut(connection, reports.SelectedReturnProduct)
                    End Using
                Catch ex As Exception
                    MessageBox.Show(Me, ex.Message, "Unable to Copy Stock Out", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End Try
            End Sub)
    End Sub

    Private Function ReadExpiryDates() As Dictionary(Of Integer, DateTime)
        Dim dates As New Dictionary(Of Integer, DateTime)()
        For Each row As DataGridViewRow In dgvItems.Rows
            If row.Tag Is Nothing Then Continue For
            Dim expiry As DateTime
            If Not DateTime.TryParseExact(Convert.ToString(row.Cells("EXPIRY_DATE").Value).Trim(), "yyyy-MM-dd",
                                          Globalization.CultureInfo.InvariantCulture, Globalization.DateTimeStyles.None, expiry) Then
                Throw New InvalidOperationException($"Enter a valid expiry date (YYYY-MM-DD) for {row.Cells("BARCODE").Value}.")
            End If
            dates.Add(CInt(row.Tag), expiry)
        Next
        Return dates
    End Function

    Friend Shared Sub SaveQuantities(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                                    poNumber As String, accountId As String, branchId As String,
                                    quantities As Dictionary(Of Integer, Integer), expiryDates As Dictionary(Of Integer, DateTime))
        If quantities.Count = 0 OrElse quantities.Values.Any(Function(quantity) quantity <= 0) Then
            Throw New InvalidOperationException("Enter a positive quantity for each order item.")
        End If
        LockPendingOrder(connection, transaction, poNumber, accountId, branchId)

        Dim ids As New List(Of Integer)()
        Using command As New NpgsqlCommand("
            SELECT id FROM stock_ordering
            WHERE po_number = @PO AND account_id = @ACCOUNT AND branch_id = @BRANCH
            ORDER BY id FOR UPDATE", connection, transaction)
            command.Parameters.AddValue("PO", poNumber)
            command.Parameters.AddValue("ACCOUNT", accountId)
            command.Parameters.AddValue("BRANCH", branchId)
            Using reader = command.ExecuteReader()
                While reader.Read()
                    ids.Add(reader.GetInt32(0))
                End While
            End Using
        End Using
        If ids.Count <> quantities.Count OrElse ids.Any(Function(id) Not quantities.ContainsKey(id)) Then
            Throw New InvalidOperationException("The order items have changed. Reopen this order before saving.")
        End If

        For Each id In ids
            Using command As New NpgsqlCommand("
                UPDATE stock_ordering SET received_pieces = @QTY, expiry_date = @EXPIRY
                WHERE id = @ID AND po_number = @PO AND account_id = @ACCOUNT AND branch_id = @BRANCH",
                connection, transaction)
                command.Parameters.AddValue("QTY", quantities(id))
                command.Parameters.Add("EXPIRY", NpgsqlTypes.NpgsqlDbType.Date).Value = expiryDates(id)
                command.Parameters.AddValue("ID", id)
                command.Parameters.AddValue("PO", poNumber)
                command.Parameters.AddValue("ACCOUNT", accountId)
                command.Parameters.AddValue("BRANCH", branchId)
                If command.ExecuteNonQuery() <> 1 Then Throw New InvalidOperationException("An item quantity could not be saved.")
            End Using
        Next
    End Sub

    Private Shared Function LockPendingOrder(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                                            poNumber As String, accountId As String, branchId As String) As Integer
        If String.IsNullOrWhiteSpace(poNumber) OrElse String.IsNullOrWhiteSpace(accountId) OrElse
            String.IsNullOrWhiteSpace(branchId) Then
            Throw New InvalidOperationException("Missing order or branch information.")
        End If

        Using header As New NpgsqlCommand("
            SELECT id, status FROM sto_data
            WHERE po_number = @PO AND account_id = @ACCOUNT AND branch_id = @BRANCH
            ORDER BY id FOR UPDATE", connection, transaction)
            header.Parameters.AddValue("PO", poNumber)
            header.Parameters.AddValue("ACCOUNT", accountId)
            header.Parameters.AddValue("BRANCH", branchId)
            Using reader = header.ExecuteReader()
                If Not reader.Read() Then Throw New InvalidOperationException("This order could not be found in your branch.")
                Dim id = reader.GetInt32(0)
                Dim status = Convert.ToString(reader("status")).Trim()
                If Not (status.Equals("Pending", StringComparison.OrdinalIgnoreCase) OrElse
                        status.Equals("Order Placed", StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException("This order has already been received or closed. Refresh the report.")
                End If
                If reader.Read() Then Throw New InvalidOperationException("Duplicate PO records found. Contact support.")
                Return id
            End Using
        End Using
    End Function

    Friend Shared Sub ApplyReceipt(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                                   poNumber As String, accountId As String, branchId As String,
                                   quantities As Dictionary(Of Integer, Integer), deliveryReceipt As String,
                                   receiver As String)
        If String.IsNullOrWhiteSpace(poNumber) OrElse String.IsNullOrWhiteSpace(accountId) OrElse
            String.IsNullOrWhiteSpace(branchId) OrElse String.IsNullOrWhiteSpace(receiver) OrElse
            String.IsNullOrWhiteSpace(deliveryReceipt) Then
            Throw New InvalidOperationException("Missing order or signed-in user information.")
        End If
        If quantities.Count = 0 OrElse quantities.Values.Any(Function(quantity) quantity <= 0) Then
            Throw New InvalidOperationException("Enter a positive quantity for each order item.")
        End If

        If deliveryReceipt.Trim().Length > 20 Then
            Throw New InvalidOperationException("The DR Number must be 20 characters or fewer.")
        End If

        Dim headerId = LockPendingOrder(connection, transaction, poNumber, accountId, branchId)

        Dim lines As New DataTable()
        Using command As New NpgsqlCommand("
            SELECT o.id, o.barcode, o.sku, o.brand, o.descriptions, o.size, o.price, o.vendor_code, o.vendor_name,
                   o.received_pieces, o.expiry_date, o.order_qty, o.total, " & PackSizeSql & " AS pack_size
            FROM stock_ordering o
            WHERE o.po_number = @PO AND o.account_id = @ACCOUNT AND o.branch_id = @BRANCH
            ORDER BY o.barcode, o.id FOR UPDATE OF o", connection, transaction)
            command.Parameters.AddValue("PO", poNumber)
            command.Parameters.AddValue("ACCOUNT", accountId)
            command.Parameters.AddValue("BRANCH", branchId)
            Using reader = command.ExecuteReader()
                lines.Load(reader)
            End Using
        End Using

        If lines.Rows.Count <> quantities.Count OrElse
            lines.Rows.Cast(Of DataRow)().Any(Function(line) Not quantities.ContainsKey(CInt(line("id")))) Then
            Throw New InvalidOperationException("The order items have changed. Reopen this order before receiving.")
        End If

        Dim receiptTotal As Decimal
        For Each line As DataRow In lines.Rows
            Dim lineId = CInt(line("id"))
            Dim pieces = quantities(lineId)
            If line.IsNull("received_pieces") OrElse CInt(line("received_pieces")) <> pieces Then
                Throw New InvalidOperationException("The saved quantities have changed. Reopen the report and confirm the latest quantities.")
            End If
            If line.IsNull("expiry_date") Then
                Throw New InvalidOperationException("Open the order items and save an expiry date for every product before receiving.")
            End If
            Dim barcode = Convert.ToString(line("barcode")).Trim()
            If barcode.Length = 0 Then Throw New InvalidOperationException("An order item is missing its barcode.")

            ' Serialize receipts for this product, including the first inventory row.
            Using productLock As New NpgsqlCommand("
                SELECT pg_advisory_xact_lock(hashtextextended(concat_ws(chr(31), @ACCOUNT::text, @BRANCH::text, @BARCODE::text), 0))",
                connection, transaction)
                productLock.Parameters.AddValue("ACCOUNT", accountId)
                productLock.Parameters.AddValue("BRANCH", branchId)
                productLock.Parameters.AddValue("BARCODE", barcode)
                productLock.ExecuteNonQuery()
            End Using

            Dim inventoryId As Integer? = Nothing
            Using inventory As New NpgsqlCommand("
                SELECT id FROM inventory_information
                WHERE account_id = @ACCOUNT AND branch_id = @BRANCH AND barcode = @BARCODE
                ORDER BY id FOR UPDATE", connection, transaction)
                inventory.Parameters.AddValue("ACCOUNT", accountId)
                inventory.Parameters.AddValue("BRANCH", branchId)
                inventory.Parameters.AddValue("BARCODE", barcode)
                Using reader = inventory.ExecuteReader()
                    If reader.Read() Then inventoryId = reader.GetInt32(0)
                    If reader.Read() Then Throw New InvalidOperationException("Duplicate inventory rows for barcode " & barcode & ". Contact support.")
                End Using
            End Using

            Dim casePrice = If(line.IsNull("price"), 0D, CDec(line("price")))
            Dim ordered = If(line.IsNull("order_qty"), 0, CInt(line("order_qty")))
            Dim pack = ParsePackSize(line("pack_size"))
            ValidateReceivedPieces(pieces, ordered, pack, barcode)
            Dim catalogPrice As Object
            Using pricing As New NpgsqlCommand("
                SELECT price FROM admin_inventory_file
                WHERE account_id = @ACCOUNT AND barcode = @BARCODE", connection, transaction)
                pricing.Parameters.AddValue("ACCOUNT", accountId)
                pricing.Parameters.AddValue("BARCODE", barcode)
                catalogPrice = If(pricing.ExecuteScalar(), DBNull.Value)
            End Using
            Dim lineTotal = CalculateReceiptTotal(pieces, ordered, pack, casePrice,
                If(line.IsNull("total"), ordered * casePrice, CDec(line("total"))))
            receiptTotal += lineTotal
            If inventoryId.HasValue Then
                Using update As New NpgsqlCommand("
                    UPDATE inventory_information
                    SET available = COALESCE(available, 0) + @QTY,
                        availability = CASE WHEN COALESCE(available, 0) + @QTY > 0 THEN 'Available' ELSE 'Out of Stock' END,
                        price = COALESCE(@PRICE, price),
                        total = (COALESCE(available, 0) + @QTY)::numeric * COALESCE(@PRICE, price, 0)
                    WHERE id = @ID AND account_id = @ACCOUNT AND branch_id = @BRANCH", connection, transaction)
                    update.Parameters.AddValue("QTY", pieces)
                    update.Parameters.Add("PRICE", NpgsqlTypes.NpgsqlDbType.Numeric).Value = catalogPrice
                    update.Parameters.AddValue("ID", inventoryId.Value)
                    update.Parameters.AddValue("ACCOUNT", accountId)
                    update.Parameters.AddValue("BRANCH", branchId)
                    If update.ExecuteNonQuery() <> 1 Then Throw New InvalidOperationException("The stock record could not be updated.")
                End Using
            Else
                Using insert As New NpgsqlCommand("
                    INSERT INTO inventory_information
                        (account_id, branch_id, barcode, sku, brand, descriptions, size, price,
                         vendor_code, vendor, unit, available, availability, total)
                    VALUES (@ACCOUNT, @BRANCH, @BARCODE, @SKU, @BRAND, @DESCRIPTION, @SIZE, @PRICE,
                            @VENDORCODE, @VENDOR, @UNIT, @QTY, 'Available', @QTY::numeric * COALESCE(@PRICE, 0))", connection, transaction)
                    insert.Parameters.AddValue("ACCOUNT", accountId)
                    insert.Parameters.AddValue("BRANCH", branchId)
                    insert.Parameters.AddValue("BARCODE", barcode)
                    insert.Parameters.AddValue("SKU", Convert.ToString(line("sku")).Trim())
                    insert.Parameters.AddValue("BRAND", line("brand"))
                    insert.Parameters.AddValue("DESCRIPTION", line("descriptions"))
                    insert.Parameters.AddValue("SIZE", line("size"))
                    insert.Parameters.Add("PRICE", NpgsqlTypes.NpgsqlDbType.Numeric).Value = catalogPrice
                    insert.Parameters.AddValue("UNIT", pack.ToString(Globalization.CultureInfo.InvariantCulture))
                    insert.Parameters.AddValue("VENDORCODE", Convert.ToString(line("vendor_code")).Trim())
                    insert.Parameters.AddValue("VENDOR", line("vendor_name"))
                    insert.Parameters.AddValue("QTY", pieces)
                    insert.ExecuteNonQuery()
                End Using
            End If

            Using updateLine As New NpgsqlCommand("
                UPDATE stock_ordering SET stock_in = @QTY, total = @TOTAL, status = 'Received'
                WHERE id = @ID AND po_number = @PO AND account_id = @ACCOUNT AND branch_id = @BRANCH",
                connection, transaction)
                updateLine.Parameters.AddValue("QTY", pieces \ pack)
                updateLine.Parameters.AddValue("TOTAL", lineTotal)
                updateLine.Parameters.AddValue("ID", lineId)
                updateLine.Parameters.AddValue("PO", poNumber)
                updateLine.Parameters.AddValue("ACCOUNT", accountId)
                updateLine.Parameters.AddValue("BRANCH", branchId)
                If updateLine.ExecuteNonQuery() <> 1 Then Throw New InvalidOperationException("An order item could not be received.")
            End Using
        Next

        Using updateHeader As New NpgsqlCommand("
            UPDATE sto_data SET status = 'Received', receiver = @RECEIVER, total = @TOTAL,
                receive_date = LOCALTIMESTAMP(0), dr = COALESCE(NULLIF(@DR, ''), dr)
            WHERE id = @ID AND account_id = @ACCOUNT AND branch_id = @BRANCH", connection, transaction)
            updateHeader.Parameters.AddValue("RECEIVER", receiver)
            updateHeader.Parameters.AddValue("TOTAL", receiptTotal)
            updateHeader.Parameters.AddValue("DR", If(deliveryReceipt, "").Trim())
            updateHeader.Parameters.AddValue("ID", headerId)
            updateHeader.Parameters.AddValue("ACCOUNT", accountId)
            updateHeader.Parameters.AddValue("BRANCH", branchId)
            If updateHeader.ExecuteNonQuery() <> 1 Then Throw New InvalidOperationException("The receipt report could not be updated.")
        End Using
    End Sub
End Class
