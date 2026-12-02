Imports Npgsql
Imports System.Text.RegularExpressions

Public Class frmPcount
    Private currentTransID As String = String.Empty
    Private totalItemCount As Integer = 0
    Private totalAmount As Decimal = 0
    Private userAccountID As String = Login.LoggedInAccountID
    Private userBranchID As String = Login.LoggedInBranchID

    Private Sub frmPcount_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        GenerateTransactionID()
        SetupGridView()
        txtBarcode.Focus()
        lblInventoryID.Text = $"Inventory ID: {currentTransID}"
    End Sub

    Private Sub GenerateTransactionID()
        currentTransID = DateTime.Now.ToString("INV-yyyyMMdd-") & New Random().Next(100000, 999999)
    End Sub

    Private Sub SetupGridView()
        dgvInventory.ReadOnly = False
        dgvInventory.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2
        dgvInventory.AutoGenerateColumns = False
        dgvInventory.Columns.Clear()

        ' ✅ BAGONG AYOS: May "Current Stock" Column na!
        dgvInventory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "Barcode", .HeaderText = "Barcode", .Width = 120})
        dgvInventory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "SKU", .HeaderText = "SKU", .Width = 100})
        dgvInventory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "Description", .HeaderText = "Description", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill})
        dgvInventory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "Unit", .HeaderText = "Unit", .Width = 70})
        dgvInventory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "CurrentStock", .HeaderText = "Current Stock", .Width = 90, .DefaultCellStyle = New DataGridViewCellStyle() With {.Alignment = DataGridViewContentAlignment.MiddleCenter}})
        dgvInventory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "Price", .HeaderText = "Unit Price", .Width = 90, .DefaultCellStyle = New DataGridViewCellStyle() With {.Format = "N2", .Alignment = DataGridViewContentAlignment.MiddleRight}})
        dgvInventory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "Count", .HeaderText = "Counted Qty", .Width = 80, .DefaultCellStyle = New DataGridViewCellStyle() With {.Alignment = DataGridViewContentAlignment.MiddleCenter}})
        dgvInventory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "SubTotal", .HeaderText = "Sub Total", .Width = 100, .DefaultCellStyle = New DataGridViewCellStyle() With {.Format = "N2", .Alignment = DataGridViewContentAlignment.MiddleRight}})
        For Each column As DataGridViewColumn In dgvInventory.Columns
            column.ReadOnly = column.Name <> "Count"
        Next
    End Sub

    Private Sub ValidateCount(sender As Object, e As DataGridViewCellValidatingEventArgs) Handles dgvInventory.CellValidating
        If e.RowIndex < 0 OrElse dgvInventory.Columns(e.ColumnIndex).Name <> "Count" OrElse Not dgvInventory.IsCurrentCellInEditMode Then Return
        Dim quantity As Integer
        e.Cancel = Not Integer.TryParse(Convert.ToString(e.FormattedValue), quantity) OrElse quantity < 0
        dgvInventory.Rows(e.RowIndex).Cells(e.ColumnIndex).ErrorText = If(e.Cancel, "Enter a whole number of zero or more.", "")
    End Sub

    Private Sub UpdateCountTotals(sender As Object, e As DataGridViewCellEventArgs) Handles dgvInventory.CellEndEdit
        If e.RowIndex < 0 OrElse dgvInventory.Columns(e.ColumnIndex).Name <> "Count" Then Return
        Dim row = dgvInventory.Rows(e.RowIndex)
        row.Cells("Count").ErrorText = ""
        row.Cells("SubTotal").Value = Convert.ToInt32(row.Cells("Count").Value) * Convert.ToDecimal(row.Cells("Price").Value)
        RecalculateTotals()
    End Sub

    Private Sub txtBarcode_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtBarcode.KeyPress
        If e.KeyChar = ChrW(Keys.Enter) Then
            e.Handled = True
            Dim inputCode As String = txtBarcode.Text.Trim()
            If String.IsNullOrWhiteSpace(inputCode) Then Return
            SearchAndAddProduct(inputCode)
            txtBarcode.Clear()
            txtBarcode.Focus()
        End If
    End Sub

    Private Sub SearchAndAddProduct(searchValue As String)
        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()
                Dim cmdText As String = "SELECT * FROM inventory_information
                                          WHERE (barcode = @searchVal OR sku = @searchVal)
                                          AND account_id = @accid
                                          AND branch_id = @brid
                                          LIMIT 1"
                Dim cmd As New NpgsqlCommand(cmdText, conn)
                cmd.Parameters.AddValue("@searchVal", searchValue.Trim())
                cmd.Parameters.AddValue("@accid", userAccountID)
                cmd.Parameters.AddValue("@brid", userBranchID)

                Using dr = cmd.ExecuteReader()
                    If dr.Read() Then
                        Dim barcode As String = dr("BARCODE").ToString().Trim()
                        Dim price As Decimal = If(IsDBNull(dr("PRICE")), 0D, Convert.ToDecimal(dr("PRICE")))
                        Dim desc As String = dr("DESCRIPTIONS").ToString()
                        Dim sku As String = dr("SKU").ToString().Trim()
                        Dim unit As String = dr("UNIT").ToString()
                        Dim currentStock As Integer = If(IsDBNull(dr("AVAILABLE")), 0, Convert.ToInt32(dr("AVAILABLE"))) ' ✅ KASAMA NA ANG KASALUKUYANG STOCK
                        Dim found As Boolean = False

                        For Each row As DataGridViewRow In dgvInventory.Rows
                            If row.Cells("Barcode").Value.ToString().Trim() = barcode Then
                                Dim qty As Integer = Convert.ToInt32(row.Cells("Count").Value) + 1
                                Dim subtotal As Decimal = qty * price
                                row.Cells("Count").Value = qty
                                row.Cells("SubTotal").Value = subtotal
                                found = True
                                Exit For
                            End If
                        Next

                        If Not found Then
                            ' ✅ Makikita mo na agad ang Current Stock bago i-update!
                            dgvInventory.Rows.Add(barcode, sku, desc, unit, currentStock, price, 1, price)
                        End If

                        RecalculateTotals()
                        AuditLogger.LogAction("SCAN", "Inventory Count", $"Added: {barcode} | {desc}")
                    Else
                        MessageBox.Show($"Product NOT found!{vbCrLf}{vbCrLf}Searched: [{searchValue}]{vbCrLf}ACCOUNT_ID: {userAccountID}{vbCrLf}BRANCH_ID: {userBranchID}",
                                        "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End If
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message, "System Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub RecalculateTotals()
        totalItemCount = 0
        totalAmount = 0
        For Each row As DataGridViewRow In dgvInventory.Rows
            totalItemCount += Convert.ToInt32(row.Cells("Count").Value)
            totalAmount += Convert.ToDecimal(row.Cells("SubTotal").Value)
        Next
        lblTotalProducts.Text = $"Total Products: {totalItemCount}"
        lblTotalAmount.Text = $"Total Value: {totalAmount:N2}"
    End Sub

    Private Sub btnSubmit_Click(sender As Object, e As EventArgs) Handles btnSubmit.Click
        If Not dgvInventory.EndEdit() OrElse Not Validate() Then Return

        If dgvInventory.Rows.Count = 0 Then
            MessageBox.Show("No products entered yet.", "Empty", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If MessageBox.Show(Me, "Submit this inventory report and update the branch stock quantities?",
                           "Confirm Inventory Report", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                           MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then
            Return
        End If

        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()
                Using trans = conn.BeginTransaction()
                    Try
                        Dim cmdHeader As New NpgsqlCommand("
                            INSERT INTO inv_data (
                                transaction_id, account_id, branch_id, prepared_by,
                                report_date, status, item_count, total,
                                transaction_type, created_by
                            ) VALUES (
                                @tid, @accid, @brid, @prep, NOW(), 'PENDING', @cnt, @tot, 'PHYSICAL_COUNT', @user
                            )", conn, trans)

                        cmdHeader.Parameters.AddValue("@tid", currentTransID)
                        cmdHeader.Parameters.AddValue("@accid", userAccountID)
                        cmdHeader.Parameters.AddValue("@brid", userBranchID)
                        cmdHeader.Parameters.AddValue("@prep", Login.LoggedInUsername)
                        cmdHeader.Parameters.AddValue("@cnt", totalItemCount)
                        cmdHeader.Parameters.AddValue("@tot", totalAmount)
                        cmdHeader.Parameters.AddValue("@user", Login.LoggedInUsername)
                        cmdHeader.ExecuteNonQuery()

                        For Each row As DataGridViewRow In dgvInventory.Rows
                            ' ✅ ✅ NAITAMA NA: GINAGAMIT NA ANG TAMANG COLUMN NA "AVAILABLE"
                            ' ITO ANG AWTOMATIKONG MAGBABAGO NG QUANTITY SA DATABASE
                            Dim cmdUpdStock As New NpgsqlCommand("
                                UPDATE inventory_information
                                SET available = @newqty, total = @newqty * coalesce(price, 0),
                                    availability = CASE WHEN @newqty > 0 THEN 'Available' ELSE 'Out of Stock' END
                                WHERE barcode = @barcode
                                AND account_id = @accid
                                AND branch_id = @brid AND coalesce(available, 0) = @previous", conn, trans)

                            Dim quantity = Convert.ToInt32(row.Cells("Count").Value)
                            Dim previous = Convert.ToInt32(row.Cells("CurrentStock").Value)
                            cmdUpdStock.Parameters.AddValue("@newqty", quantity)
                            cmdUpdStock.Parameters.AddValue("@previous", previous)
                            cmdUpdStock.Parameters.AddValue("@barcode", row.Cells("Barcode").Value)
                            cmdUpdStock.Parameters.AddValue("@accid", userAccountID)
                            cmdUpdStock.Parameters.AddValue("@brid", userBranchID)
                            If cmdUpdStock.ExecuteNonQuery() <> 1 Then
                                Throw New InvalidOperationException($"Stock for {row.Cells("Barcode").Value} changed or is ambiguous. Reload the count before submitting.")
                            End If

                            ' ✅ May UPDATED_DATE na, WALANG UPDATED_BY
                            Dim cmdLog As New NpgsqlCommand("
                                INSERT INTO inv_information (
                                    transaction_id, account_id, branch_id,
                                    barcode, quantity, previous_qty, variance, sku, descriptions, unit, price, total,
                                    updated_date
                                ) VALUES (
                                    @tid, @accid, @brid, @barcode, @qty, @prevqty, @variance, @sku, @description, @unit, @price, @total, NOW()
                                )", conn, trans)

                            cmdLog.Parameters.AddValue("@tid", currentTransID)
                            cmdLog.Parameters.AddValue("@accid", userAccountID)
                            cmdLog.Parameters.AddValue("@brid", userBranchID)
                            cmdLog.Parameters.AddValue("@barcode", row.Cells("Barcode").Value)
                            cmdLog.Parameters.AddValue("@qty", quantity)
                            cmdLog.Parameters.AddValue("@prevqty", previous)
                            cmdLog.Parameters.AddValue("@variance", quantity - previous)
                            cmdLog.Parameters.AddValue("@sku", row.Cells("SKU").Value)
                            cmdLog.Parameters.AddValue("@description", row.Cells("Description").Value)
                            cmdLog.Parameters.AddValue("@unit", row.Cells("Unit").Value)
                            cmdLog.Parameters.AddValue("@price", row.Cells("Price").Value)
                            cmdLog.Parameters.AddValue("@total", row.Cells("SubTotal").Value)
                            cmdLog.ExecuteNonQuery()
                        Next

                        trans.Commit()
                        MessageBox.Show($"Saved!{vbCrLf}Transaction ID: {currentTransID}{vbCrLf}{vbCrLf}✅ Stock Quantity automatically updated!", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information)
                        AuditLogger.LogAction("SAVE", "Inventory Count", $"Saved batch {currentTransID} | Items: {totalItemCount} | Total: {totalAmount:N2}")

                        dgvInventory.Rows.Clear()
                        totalItemCount = 0
                        totalAmount = 0
                        RecalculateTotals()
                        GenerateTransactionID()
                        lblInventoryID.Text = $"Inventory ID: {currentTransID}"
                    Catch ex As Exception
                        trans.Rollback()
                        Throw
                    End Try
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error saving inventory: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("ERROR", "Inventory Count", $"Save failed: {ex.Message}")
        End Try
    End Sub

    Private Sub btnReports_Click(sender As Object, e As EventArgs) Handles btnReports.Click
        Dim report As New frmPcount_Report With {.TopLevel = False, .FormBorderStyle = FormBorderStyle.None, .Dock = DockStyle.Fill}
        Dim back As New Button With {
            .Text = "Back to Count", .Size = New Size(134, 36),
            .BackColor = Color.DarkRed, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat,
            .UseVisualStyleBackColor = False
        }
        With report.Panel2
            back.Location = New Point(.ClientSize.Width - back.Width - 12, (.ClientSize.Height - back.Height) \ 2)
            back.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            .Controls.Add(back)
        End With
        AddHandler back.Click,
            Sub()
                report.Dispose()
                dgvInventory.Focus()
            End Sub
        Controls.Add(report)
        report.BringToFront()
        report.Show()
    End Sub

End Class
