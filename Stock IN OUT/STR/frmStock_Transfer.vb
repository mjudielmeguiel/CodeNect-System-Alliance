Imports Npgsql
Imports System.Text.RegularExpressions
Public Class frmStock_Transfer

    Inherits Form
    Dim totalAmount As Decimal = 0

    Private Sub frmStock_Transfer_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        dgvOrderList.Columns.Clear()

        dgvOrderList.Columns.Add("colBarcode", "Barcode")
        dgvOrderList.Columns.Add("colSKU", "SKU")
        dgvOrderList.Columns.Add("colBrand", "Brand")
        dgvOrderList.Columns.Add("colDesc", "Description")
        dgvOrderList.Columns.Add("colSize", "Size")

        dgvOrderList.Columns.Add("colQty", "Qty")
        With dgvOrderList.Columns("colQty")
            .ReadOnly = False
            .DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            .DefaultCellStyle.BackColor = Color.White
            .HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter
            .Width = 60
        End With

        dgvOrderList.Columns.Add("colPrice", "Price")
        dgvOrderList.Columns.Add("colTotal", "Total")

        dgvOrderList.Columns.Add(New DataGridViewButtonColumn() With {
            .Name = "colRemove",
            .Text = "Remove",
            .UseColumnTextForButtonValue = True,
            .Width = 70
        })

        dgvOrderList.ReadOnly = False
        dgvOrderList.AllowUserToAddRows = False
        dgvOrderList.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        dgvOrderList.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2

        For Each col As DataGridViewColumn In dgvOrderList.Columns
            If col.Name <> "colQty" AndAlso col.Name <> "colRemove" Then
                col.ReadOnly = True
            End If
        Next

        AddHandler dgvOrderList.CellPainting, AddressOf dgvOrderList_CellPainting

        rdoScan.Checked = True
        rdoManual.Checked = False
        txtScan.Clear()
        txtScan.Focus()

        ' ✅ MAGLOAD NG LAHAT NG BRANCHES SA DALAWANG COMBOBOX
        LoadBranchList()
        lblSTRNumber.Text = "Assigned on submit"
    End Sub

    Private Sub LoadBranchList()
        cboFromBranch.Items.Clear()
        cboToBranch.Items.Clear()

        Dim userAccountId As String = DBConnection.CurrentUserAccountID.Trim()

        If String.IsNullOrWhiteSpace(userAccountId) Then
            MessageBox.Show("Account ID is empty! Make sure it is set at Login.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()
                Dim sql As String = "SELECT DISTINCT branch AS BRANCH_NAME, BRANCH_ID FROM branches WHERE ACCOUNT_ID = @ACCOUNT_ID ORDER BY branch"
                Using cmd As New NpgsqlCommand(sql, conn)
                    cmd.Parameters.AddValue("@ACCOUNT_ID", userAccountId)

                    Using dr As NpgsqlDataReader = cmd.ExecuteReader()
                        While dr.Read()
                            Dim branchName = dr("BRANCH_NAME").ToString().Trim()
                            Dim branchId = dr("BRANCH_ID").ToString().Trim()
                            Dim item = New KeyValuePair(Of String, String)(branchName, branchId)
                            cboFromBranch.Items.Add(item)
                            cboToBranch.Items.Add(item)
                        End While
                    End Using
                End Using
            End Using

            cboFromBranch.DisplayMember = "Key"
            cboFromBranch.ValueMember = "Value"
            cboToBranch.DisplayMember = "Key"
            cboToBranch.ValueMember = "Value"

            ' ✅ DEFAULT — CURRENT BRANCH ANG FROM BRANCH
            Dim myBranchId = DBConnection.CurrentUserBranchID.Trim()
            For i = 0 To cboFromBranch.Items.Count - 1
                Dim item = CType(cboFromBranch.Items(i), KeyValuePair(Of String, String))
                If item.Value.Equals(myBranchId, StringComparison.OrdinalIgnoreCase) Then
                    cboFromBranch.SelectedIndex = i
                    Exit For
                End If
            Next

            If cboToBranch.Items.Count > 0 Then
                If cboToBranch.SelectedIndex = -1 OrElse cboToBranch.SelectedIndex = cboFromBranch.SelectedIndex Then
                    If cboToBranch.Items.Count > 1 Then
                        cboToBranch.SelectedIndex = 0
                        If cboToBranch.SelectedIndex = cboFromBranch.SelectedIndex Then
                            cboToBranch.SelectedIndex = 1
                        End If
                    End If
                End If
            End If

        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub dgvOrderList_CellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs)
        If e.ColumnIndex = dgvOrderList.Columns("colQty").Index AndAlso e.RowIndex >= 0 Then
            e.PaintBackground(e.CellBounds, True)
            e.PaintContent(e.CellBounds)
            e.Graphics.DrawRectangle(Pens.Black, e.CellBounds.X, e.CellBounds.Y, e.CellBounds.Width - 1, e.CellBounds.Height - 1)
            e.Handled = True
        End If
    End Sub

    Private Sub BranchSelectionChanged(sender As Object, e As EventArgs) Handles cboFromBranch.SelectedIndexChanged, cboToBranch.SelectedIndexChanged
        dgvOrderList.Rows.Clear()
        totalAmount = 0
        Dim origin = cboFromBranch.SelectedItem
        If origin Is Nothing Then Return
        btnSubmit.Text = If(DirectCast(origin, KeyValuePair(Of String, String)).Value = DBConnection.CurrentUserBranchID.Trim(), "Send Stock", "Request Stock")
    End Sub

    Private Sub rdoScan_CheckedChanged(sender As Object, e As EventArgs) Handles rdoScan.CheckedChanged, rdoManual.CheckedChanged
        txtScan.Clear()
        txtScan.Focus()
    End Sub

    Private Sub txtScan_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtScan.KeyPress
        If e.KeyChar <> ChrW(Keys.Enter) Then Return
        e.Handled = True
        Try
            AddProductToOrder(txtScan.Text.Trim())
            txtScan.Clear()
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, "Unable to look up product", MessageBoxButtons.OK, MessageBoxIcon.Error)
            txtScan.SelectAll()
        Finally
            txtScan.Focus()
        End Try
    End Sub

    Private Sub dgvOrderList_EditingControlShowing(sender As Object, e As DataGridViewEditingControlShowingEventArgs) Handles dgvOrderList.EditingControlShowing
        If dgvOrderList.CurrentCell.ColumnIndex = dgvOrderList.Columns("colQty").Index Then
            RemoveHandler DirectCast(e.Control, TextBox).KeyPress, AddressOf QtyTextBox_KeyPress
            AddHandler DirectCast(e.Control, TextBox).KeyPress, AddressOf QtyTextBox_KeyPress
        End If
    End Sub

    Private Sub QtyTextBox_KeyPress(sender As Object, e As KeyPressEventArgs)
        If Not Char.IsDigit(e.KeyChar) AndAlso Not Char.IsControl(e.KeyChar) Then
            e.Handled = True
        End If
    End Sub

    Private Sub dgvOrderList_CellEndEdit(sender As Object, e As DataGridViewCellEventArgs) Handles dgvOrderList.CellEndEdit
        If e.ColumnIndex = dgvOrderList.Columns("colQty").Index AndAlso e.RowIndex >= 0 Then
            Try
                Dim qty = Convert.ToInt32(dgvOrderList.Rows(e.RowIndex).Cells("colQty").Value)
                Dim price = Convert.ToDecimal(dgvOrderList.Rows(e.RowIndex).Cells("colPrice").Value)

                If qty < 1 Then
                    MessageBox.Show("Quantity cannot be less than 1!", "Invalid", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    dgvOrderList.Rows(e.RowIndex).Cells("colQty").Value = 1
                    qty = 1
                End If

                dgvOrderList.Rows(e.RowIndex).Cells("colTotal").Value = qty * price
                CalculateTotal()

            Catch ex As Exception
                MessageBox.Show("Please enter a valid number only.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Error)
                dgvOrderList.CancelEdit()
            End Try
        End If
    End Sub

    Private Sub dgvOrderList_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvOrderList.CellContentClick
        If e.ColumnIndex = dgvOrderList.Columns("colRemove").Index AndAlso e.RowIndex >= 0 Then
            dgvOrderList.Rows.RemoveAt(e.RowIndex)
            CalculateTotal()
        End If
    End Sub

    Private Sub AddProductToOrder(searchCode As String)
        If String.IsNullOrWhiteSpace(searchCode) Then Exit Sub

        ' ✅ SIGURADUHIN NA NAKAPILI MUNA NG DALAWANG BRANCH
        If cboFromBranch.SelectedIndex = -1 Then
            MessageBox.Show("Please select Source Branch first!", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtScan.Focus()
            Return
        End If
        If cboToBranch.SelectedIndex = -1 Then
            MessageBox.Show("Please select Destination Branch first!", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtScan.Focus()
            Return
        End If

        Dim fromBranch = CType(cboFromBranch.SelectedItem, KeyValuePair(Of String, String))
        Dim fromBranchName = fromBranch.Key
        Dim fromBranchId = fromBranch.Value

        Dim toBranch = CType(cboToBranch.SelectedItem, KeyValuePair(Of String, String))
        Dim toBranchName = toBranch.Key
        Dim toBranchId = toBranch.Value

        If fromBranchId.Equals(toBranchId, StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Cannot transfer to the same branch!", "Invalid", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Using conn As NpgsqlConnection = DBConnection.CreateConnection()
            conn.Open()

            ' ✅ KUNIN ANG PRODUKTO MULA SA PINILING FROM BRANCH
            Dim cmdCheckSource As New NpgsqlCommand("
                SELECT BARCODE, SKU, BRAND, DESCRIPTIONS, SIZE, PRICE 
                FROM inventory_information 
                WHERE (BARCODE = @CODE OR SKU = @CODE) AND BRANCH_ID = @FROM_BRANCH AND ACCOUNT_ID = @ACCOUNT
                ORDER BY CASE WHEN BARCODE = @CODE THEN 0 ELSE 1 END, id
                LIMIT 1", conn)

            cmdCheckSource.Parameters.AddValue("@ACCOUNT", DBConnection.CurrentUserAccountID.Trim())
            cmdCheckSource.Parameters.AddValue("@CODE", searchCode)
            cmdCheckSource.Parameters.AddValue("@FROM_BRANCH", fromBranchId)

            Using drSource As NpgsqlDataReader = cmdCheckSource.ExecuteReader()
                If Not drSource.Read() Then
                    MessageBox.Show($"Item does not exist in {fromBranchName}.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return
                End If

                Dim barcode = drSource("BARCODE").ToString()
                Dim sku = drSource("SKU").ToString()
                Dim brand = drSource("BRAND").ToString()
                Dim desc = drSource("DESCRIPTIONS").ToString()
                Dim size = drSource("SIZE").ToString()
                Dim price = If(drSource.IsDBNull(drSource.GetOrdinal("PRICE")), 0D, Convert.ToDecimal(drSource("PRICE")))

                For Each row As DataGridViewRow In dgvOrderList.Rows
                    If row.Cells("colBarcode").Value.ToString().Equals(barcode, StringComparison.OrdinalIgnoreCase) Then
                        Dim currentQty = Convert.ToInt32(row.Cells("colQty").Value)
                        row.Cells("colQty").Value = currentQty + 1
                        row.Cells("colTotal").Value = (currentQty + 1) * price
                        CalculateTotal()
                        Return
                    End If
                Next

                ' ✅ KUNG BAGO — ILAGAY SA LISTAHAN
                Dim qty As Integer = 1
                Dim lineTotal = price * qty
                dgvOrderList.Rows.Add(barcode, sku, brand, desc, size, qty, price, lineTotal, Nothing)
                CalculateTotal()
            End Using
        End Using
    End Sub

    Private Sub CalculateTotal()
        totalAmount = 0
        For Each row As DataGridViewRow In dgvOrderList.Rows
            totalAmount += Convert.ToDecimal(row.Cells("colTotal").Value)
        Next
    End Sub

    Private Sub btnSubmit_Click(sender As Object, e As EventArgs) Handles btnSubmit.Click
        If Not dgvOrderList.EndEdit() OrElse Not Validate() Then Return

        If dgvOrderList.Rows.Count = 0 Then
            MessageBox.Show("No items added to transfer!", "Empty", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        If cboFromBranch.SelectedIndex = -1 Then
            MessageBox.Show("Please select Source Branch!", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        If cboToBranch.SelectedIndex = -1 Then
            MessageBox.Show("Please select Destination Branch!", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim fromBranch = CType(cboFromBranch.SelectedItem, KeyValuePair(Of String, String))
        Dim fromBranchName = fromBranch.Key
        Dim fromBranchId = fromBranch.Value

        Dim toBranch = CType(cboToBranch.SelectedItem, KeyValuePair(Of String, String))
        Dim toBranchName = toBranch.Key
        Dim toBranchId = toBranch.Value

        If fromBranchId.Equals(toBranchId, StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Cannot transfer to the same branch!", "Invalid", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim branch = DBConnection.CurrentUserBranchID.Trim()
        Dim account = DBConnection.CurrentUserAccountID.Trim()
        If account = "" OrElse branch = "" OrElse (branch <> fromBranchId AndAlso branch <> toBranchId) Then
            MessageBox.Show(Me, "Select your branch as the origin to send stock, or as the destination to request it.")
            Return
        End If
        Dim isRequest = branch = toBranchId
        Dim action = If(isRequest, "Request stock", "Send stock")
        If MessageBox.Show(Me, $"{action} from {fromBranchName} to {toBranchName}?", action,
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        CalculateTotal()

        Try
            Using conn = DBConnection.CreateConnection()
                conn.Open()
                Using tran = conn.BeginTransaction()
                    ' Serialize number allocation and inventory changes for this workflow.
                    LockTransfers(conn, tran)
                    ValidateBranches(conn, tran, account, fromBranchId, toBranchId)
                    Dim strNumber As String
                    Using number As New NpgsqlCommand("
                        SELECT prefix || lpad((coalesce(max(right(str_number, 5)::integer), 0) + 1)::text, 5, '0')
                        FROM (SELECT 'STR-' || to_char(current_date, 'YYMMDD') AS prefix) n
                        LEFT JOIN transfer_data ON str_number ~ ('^' || prefix || '[0-9]{5}$')
                        GROUP BY prefix
                        HAVING coalesce(max(right(str_number, 5)::integer), 0) < 99999", conn, tran)
                        strNumber = Convert.ToString(number.ExecuteScalar())
                    End Using
                    If strNumber = "" Then Throw New InvalidOperationException("The daily transfer number limit has been reached.")

                    Using cmd As New NpgsqlCommand("
                        INSERT INTO transfer_data
                        (account_id, from_branch, from_branch_id, to_branch, to_branch_id, prepared_by,
                         status, str_number, total_amount, total_items, transfer_date)
                        VALUES (@account, @from_name, @origin, @to_name, @destination, @user,
                                'REQUESTED', @number, @amount, @items, now())", conn, tran)
                        cmd.Parameters.AddValue("account", account)
                        cmd.Parameters.AddValue("from_name", fromBranchName)
                        cmd.Parameters.AddValue("origin", fromBranchId)
                        cmd.Parameters.AddValue("to_name", toBranchName)
                        cmd.Parameters.AddValue("destination", toBranchId)
                        cmd.Parameters.AddValue("user", DBConnection.CurrentLoggedInUser.Trim())
                        cmd.Parameters.AddValue("number", strNumber)
                        cmd.Parameters.AddValue("amount", totalAmount)
                        cmd.Parameters.AddValue("items", dgvOrderList.Rows.Count)
                        cmd.ExecuteNonQuery()
                    End Using

                    For Each row As DataGridViewRow In dgvOrderList.Rows
                        Dim quantity As Integer
                        If Not Integer.TryParse(Convert.ToString(row.Cells("colQty").Value), quantity) OrElse quantity <= 0 Then
                            Throw New InvalidOperationException("Enter a positive quantity for each product.")
                        End If
                        Using cmd As New NpgsqlCommand("
                            INSERT INTO stock_transfer
                            (str_number, barcode, sku, brand, descriptions, size, price, order_qty, total, stock_in, stock_out)
                            SELECT @number, barcode, sku, brand, descriptions, size, coalesce(price, 0),
                                   @qty, coalesce(price, 0) * @qty, 0, 0
                            FROM inventory_information
                            WHERE account_id = @account AND branch_id = @origin AND barcode = @barcode", conn, tran)
                            cmd.Parameters.AddValue("number", strNumber)
                            cmd.Parameters.AddValue("account", account)
                            cmd.Parameters.AddValue("origin", fromBranchId)
                            cmd.Parameters.AddValue("barcode", Convert.ToString(row.Cells("colBarcode").Value).Trim())
                            cmd.Parameters.AddValue("qty", quantity)
                            If cmd.ExecuteNonQuery() <> 1 Then Throw New InvalidOperationException("Each product must match exactly one origin inventory record.")
                        End Using
                    Next
                    Using cmd As New NpgsqlCommand("
                        UPDATE transfer_data SET total_amount =
                            (SELECT sum(total) FROM stock_transfer WHERE str_number = @number)
                        WHERE str_number = @number", conn, tran)
                        cmd.Parameters.AddValue("number", strNumber)
                        cmd.ExecuteNonQuery()
                    End Using
                    If Not isRequest Then CompleteTransfer(conn, tran, account, branch, strNumber)
                    tran.Commit()
                    lblSTRNumber.Text = strNumber
                End Using
            End Using
            dgvOrderList.Rows.Clear()
            totalAmount = 0
            MessageBox.Show(Me, If(isRequest, "Request saved. The origin branch can fulfill it in Stock Transfer Reports.", "Transfer complete. Both inventories have been updated."))
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, "Save Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Friend Shared Sub LockTransfers(conn As NpgsqlConnection, tran As NpgsqlTransaction)
        Using cmd As New NpgsqlCommand("SELECT pg_advisory_xact_lock(731405, 1)", conn, tran)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Sub ValidateBranches(conn As NpgsqlConnection, tran As NpgsqlTransaction, account As String, origin As String, destination As String)
        Using cmd As New NpgsqlCommand("
            SELECT count(DISTINCT trim(branch_id)) FROM branches
            WHERE account_id = @account AND trim(branch_id) IN (@origin, @destination)", conn, tran)
            cmd.Parameters.AddValue("account", account)
            cmd.Parameters.AddValue("origin", origin)
            cmd.Parameters.AddValue("destination", destination)
            If Convert.ToInt32(cmd.ExecuteScalar()) <> 2 Then Throw New InvalidOperationException("Select two branches in your account.")
        End Using
    End Sub

    Friend Shared Sub CompleteTransfer(conn As NpgsqlConnection, tran As NpgsqlTransaction, account As String, origin As String, number As String)
        Dim destination As String
        Using cmd As New NpgsqlCommand("
            UPDATE transfer_data SET status = 'COMPLETED', approved_by = @user
            WHERE str_number = @number AND account_id = @account AND from_branch_id = @origin AND status = 'REQUESTED'
            RETURNING to_branch_id", conn, tran)
            cmd.Parameters.AddValue("number", number)
            cmd.Parameters.AddValue("account", account)
            cmd.Parameters.AddValue("origin", origin)
            cmd.Parameters.AddValue("user", DBConnection.CurrentLoggedInUser.Trim())
            destination = Convert.ToString(cmd.ExecuteScalar()).Trim()
        End Using
        If destination = "" Then Throw New InvalidOperationException("This request is no longer awaiting fulfillment by your branch.")
        ValidateBranches(conn, tran, account, origin, destination)

        Dim lines As New DataTable()
        Using cmd As New NpgsqlCommand("
            SELECT trim(barcode) AS barcode, order_qty FROM stock_transfer WHERE str_number = @number ORDER BY barcode", conn, tran)
            cmd.Parameters.AddValue("number", number)
            Using reader = cmd.ExecuteReader()
                lines.Load(reader)
            End Using
        End Using
        If lines.Rows.Count = 0 Then Throw New InvalidOperationException("The transfer has no products.")

        For Each line As DataRow In lines.Rows
            Dim barcode = Convert.ToString(line("barcode"))
            Dim qty = Convert.ToInt32(line("order_qty"))
            If qty <= 0 OrElse barcode = "" Then Throw New InvalidOperationException("The request contains an invalid product or quantity.")
            Using cmd As New NpgsqlCommand("
                UPDATE inventory_information
                SET available = available - @qty,
                    total = (available - @qty) * coalesce(price, 0),
                    availability = CASE WHEN available > @qty THEN 'Available' ELSE 'Out of Stock' END
                WHERE account_id = @account AND branch_id = @origin AND barcode = @barcode
                  AND available >= @qty
                  AND (SELECT count(*) FROM inventory_information
                       WHERE account_id = @account AND branch_id = @origin AND barcode = @barcode) = 1", conn, tran)
                AddInventoryParameters(cmd, account, origin, destination, barcode, qty)
                If cmd.ExecuteNonQuery() <> 1 Then Throw New InvalidOperationException($"Insufficient stock or an invalid origin inventory record for {barcode}.")
            End Using
            Using cmd As New NpgsqlCommand("
                UPDATE inventory_information
                SET available = coalesce(available, 0) + @qty,
                    total = (coalesce(available, 0) + @qty) * coalesce(price, 0), availability = 'Available'
                WHERE account_id = @account AND branch_id = @destination AND barcode = @barcode", conn, tran)
                AddInventoryParameters(cmd, account, origin, destination, barcode, qty)
                Dim affected = cmd.ExecuteNonQuery()
                If affected > 1 Then Throw New InvalidOperationException($"Duplicate destination inventory records for {barcode}.")
                If affected = 1 Then Continue For
            End Using
            Using cmd As New NpgsqlCommand("
                INSERT INTO inventory_information
                    (account_id, branch_id, barcode, sku, brand, descriptions, category, size, price,
                     unit, available, availability, vendor_code, vendor, total)
                SELECT account_id, @destination, barcode, sku, brand, descriptions, category, size, price,
                       unit, @qty, 'Available', vendor_code, vendor, @qty * coalesce(price, 0)
                FROM inventory_information
                WHERE account_id = @account AND branch_id = @origin AND barcode = @barcode", conn, tran)
                AddInventoryParameters(cmd, account, origin, destination, barcode, qty)
                If cmd.ExecuteNonQuery() <> 1 Then Throw New InvalidOperationException($"Could not add {barcode} to destination inventory.")
            End Using
        Next
        Using cmd As New NpgsqlCommand("
            UPDATE stock_transfer SET stock_in = order_qty, stock_out = order_qty WHERE str_number = @number", conn, tran)
            cmd.Parameters.AddValue("number", number)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Sub AddInventoryParameters(cmd As NpgsqlCommand, account As String, origin As String,
                                              destination As String, barcode As String, qty As Integer)
        cmd.Parameters.AddValue("account", account)
        cmd.Parameters.AddValue("origin", origin)
        cmd.Parameters.AddValue("destination", destination)
        cmd.Parameters.AddValue("barcode", barcode)
        cmd.Parameters.AddValue("qty", qty)
    End Sub
End Class
