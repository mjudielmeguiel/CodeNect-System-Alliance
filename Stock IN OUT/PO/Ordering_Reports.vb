Imports Npgsql
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Windows.Forms

Public Class Ordering_Reports
    Inherits Form
    Private selectedPONumber As String = Nothing
    Private userAccountID As String = Nothing
    Private userBranchID As String = Nothing

    Private Sub Ordering_Reports_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' ✅ Get session from Login
        userAccountID = If(Login.LoggedInAccountID IsNot Nothing, Login.LoggedInAccountID.Trim(), "")
        userBranchID = If(Login.LoggedInBranchID IsNot Nothing, Login.LoggedInBranchID.Trim(), "")

        dtpFrom.Value = New DateTime(2020, 1, 1)
        dtpTo.Value = DateTime.Now.Date

        lblStatus.Text = "Status: -"
        lblStatus.ForeColor = Color.Black
        lblPONumber.Text = "PO Number: -"
        lblVendorCode.Text = "Vendor Code: -"
        lblVendor.Text = "Vendor: -"

        dgvReports.ReadOnly = False
        dgvReports.AutoGenerateColumns = False
        dgvReports.Columns.Clear()

        dgvReports.Columns.Add("PO_NUMBER", "PO Number")
        dgvReports.Columns.Add("REQUEST_DATE", "Order Date")
        dgvReports.Columns.Add("STATUS", "Status")
        dgvReports.Columns.Add("BRANCH", "Branch")
        dgvReports.Columns.Add("DR", "DR Number")
        dgvReports.Columns.Add("PREPARED_BY", "Created By")
        dgvReports.Columns.Add("RECEIVER", "Received By")
        dgvReports.Columns.Add("RECEIVE_DATE", "Received Date")
        dgvReports.Columns.Add("TRANSACTION_TYPE", "Type")
        dgvReports.Columns.Add("TOTAL", "Total")

        For Each col As DataGridViewColumn In dgvReports.Columns
            col.ReadOnly = True
        Next
        dgvReports.Columns("DR").ReadOnly = False
        DirectCast(dgvReports.Columns("DR"), DataGridViewTextBoxColumn).MaxInputLength = 20

        Dim btnReceive As New DataGridViewButtonColumn()
        btnReceive.Name = "colReceive"
        btnReceive.Text = "Receive"
        btnReceive.UseColumnTextForButtonValue = True
        dgvReports.Columns.Add(btnReceive)

        Dim btnCancel As New DataGridViewButtonColumn()
        btnCancel.Name = "colCancel"
        btnCancel.Text = "Cancel"
        btnCancel.UseColumnTextForButtonValue = True
        dgvReports.Columns.Add(btnCancel)

        Dim btnView As New DataGridViewButtonColumn()
        btnView.Name = "colView"
        btnView.Text = "View"
        btnView.UseColumnTextForButtonValue = True
        dgvReports.Columns.Add(btnView)

        LoadReportData()
    End Sub

    Private Sub LoadReportData()
        dgvReports.Rows.Clear()

        If String.IsNullOrWhiteSpace(userAccountID) Then
            MessageBox.Show("Account information not found. Please log in again.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Using conn As NpgsqlConnection = DBConnection.CreateConnection()
            conn.Open()
            Dim sql As String = ""
            Dim cmd As New NpgsqlCommand()
            cmd.Connection = conn

            sql = "SELECT PO_NUMBER, REQUEST_DATE, STATUS, BRANCH, DR, coalesce((SELECT nullif(trim(u.full_name), '') FROM user_accounts u WHERE u.account_id = trim(h.account_id) AND u.username = trim(h.prepared_by) ORDER BY (u.branch_id = trim(h.branch_id)) DESC NULLS LAST, u.id LIMIT 1), nullif(trim(h.prepared_by), ''), 'Unknown') AS PREPARED_BY, " &
                  "RECEIVER, RECEIVE_DATE, TRANSACTION_TYPE, TOTAL " &
                  "FROM sto_data h " &
                  "WHERE STATUS IN ('Pending', 'Order Placed') " &
                  "  AND ACCOUNT_ID = @ACCID " &
                  "  AND BRANCH_ID = @BRANCHID " &
                  "ORDER BY REQUEST_DATE DESC"
            cmd.CommandText = sql
            cmd.Parameters.AddValue("@ACCID", userAccountID)
            cmd.Parameters.AddValue("@BRANCHID", userBranchID)

            Using dr = cmd.ExecuteReader()
                While dr.Read()
                    Dim drVal As String = If(dr.IsDBNull(dr.GetOrdinal("DR")), "", dr("DR").ToString())
                    Dim recVal As String = If(dr.IsDBNull(dr.GetOrdinal("RECEIVER")), "", dr("RECEIVER").ToString())
                    Dim recDateVal As String = If(dr.IsDBNull(dr.GetOrdinal("RECEIVE_DATE")), "", Convert.ToDateTime(dr("RECEIVE_DATE")).ToString("yyyy-MM-dd HH:mm"))

                    dgvReports.Rows.Add(
                        dr("PO_NUMBER").ToString(),
                        Convert.ToDateTime(dr("REQUEST_DATE")).ToString("yyyy-MM-dd"),
                        dr("STATUS").ToString(),
                        dr("BRANCH").ToString(),
                        drVal,
                        dr("PREPARED_BY").ToString(),
                        recVal,
                        recDateVal,
                        dr("TRANSACTION_TYPE").ToString(),
                        Convert.ToDecimal(dr("TOTAL")).ToString("N2")
                    )
                End While
            End Using
        End Using
    End Sub

    Private Sub dgvReports_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs) Handles dgvReports.CellFormatting
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Exit Sub

        Dim statusCell = dgvReports.Rows(e.RowIndex).Cells("STATUS")
        If statusCell.Value Is Nothing Then Return

        Dim status = statusCell.Value.ToString().Trim().ToUpper()

        If status = "RECEIVED" OrElse status = "CANCELLED" Then
            If dgvReports.Columns(e.ColumnIndex).Name = "colReceive" OrElse
               dgvReports.Columns(e.ColumnIndex).Name = "colCancel" Then
                dgvReports.Rows(e.RowIndex).Cells(e.ColumnIndex).ReadOnly = True
                e.CellStyle.BackColor = Color.LightGray
                e.CellStyle.ForeColor = Color.Gray
            End If
        End If
    End Sub

    Private Sub dgvReports_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvReports.CellClick
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 OrElse TypeOf dgvReports.Columns(e.ColumnIndex) Is DataGridViewButtonColumn Then Exit Sub

        selectedPONumber = dgvReports.Rows(e.RowIndex).Cells("PO_NUMBER").Value?.ToString()
        Dim currentStatus = dgvReports.Rows(e.RowIndex).Cells("STATUS").Value?.ToString().Trim()

        lblPONumber.Text = $"PO Number: {selectedPONumber}"
        lblStatus.Text = $"Status: {currentStatus}"

        Select Case currentStatus.ToUpper()
            Case "RECEIVED" : lblStatus.ForeColor = Color.Green
            Case "CANCELLED" : lblStatus.ForeColor = Color.Red
            Case "PENDING" : lblStatus.ForeColor = Color.Orange
            Case Else : lblStatus.ForeColor = Color.Black
        End Select

        If String.IsNullOrWhiteSpace(userAccountID) OrElse String.IsNullOrWhiteSpace(selectedPONumber) Then Return

        Using conn As NpgsqlConnection = DBConnection.CreateConnection()
            conn.Open()
            Dim cmd As New NpgsqlCommand("", conn)

            cmd.CommandText = "SELECT VENDOR_CODE, VENDOR_NAME FROM sto_data " &
                              "WHERE PO_NUMBER = @PO AND ACCOUNT_ID = @ACCID AND BRANCH_ID = @BRANCHID LIMIT 1"
            cmd.Parameters.AddValue("@ACCID", userAccountID)
            cmd.Parameters.AddValue("@BRANCHID", userBranchID)
            cmd.Parameters.AddValue("@PO", selectedPONumber)

            Using dr = cmd.ExecuteReader()
                If dr.Read() Then
                    lblVendorCode.Text = $"Vendor Code: {dr("VENDOR_CODE")?.ToString()}"
                    lblVendor.Text = $"Vendor: {dr("VENDOR_NAME")?.ToString()}"
                End If
            End Using
        End Using
    End Sub

    Private Sub dgvReports_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvReports.CellContentClick
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Exit Sub
        If Not dgvReports.EndEdit() OrElse Not Validate() Then Return
        Dim poNum = dgvReports.Rows(e.RowIndex).Cells("PO_NUMBER").Value?.ToString()
        Dim drValue = dgvReports.Rows(e.RowIndex).Cells("DR").Value?.ToString()
        Dim status = dgvReports.Rows(e.RowIndex).Cells("STATUS").Value?.ToString().Trim()

        If e.ColumnIndex = dgvReports.Columns("colView").Index Then
            Dim items As New frmStock_Items With {.SelectedPONumber = poNum}
            OpenDockedForm(Me, items, "Back to Orders")
            Return
        End If

        If e.ColumnIndex = dgvReports.Columns("colReceive").Index Then
            If Not (status.Equals("Pending", StringComparison.OrdinalIgnoreCase) OrElse
                    status.Equals("Order Placed", StringComparison.OrdinalIgnoreCase)) Then
                MessageBox.Show(Me, "This order is already received or closed.", "Notice",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            drValue = If(drValue, "").Trim()
            If drValue.Length = 0 OrElse drValue.Length > 20 Then
                MessageBox.Show(Me, "Enter a DR Number of up to 20 characters in this report before receiving stock.",
                                "DR Number Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                dgvReports.CurrentCell = dgvReports.Rows(e.RowIndex).Cells("DR")
                dgvReports.BeginEdit(True)
                Return
            End If

            Try
                Using connection As NpgsqlConnection = DBConnection.CreateConnection()
                    connection.Open()
                    Dim quantities = LoadSavedQuantities(connection, poNum)
                    Dim totalUnits = quantities.Values.Sum(Function(quantity) CLng(quantity))

                    If MessageBox.Show(Me,
                        $"Receive {totalUnits:N0} piece(s) for PO {poNum} with DR Number {drValue}?" &
                        Environment.NewLine & "This saves the receipt report and adds the saved quantities to branch inventory.",
                        "Confirm Stock Update", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                        MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return

                    Using transaction = connection.BeginTransaction()
                        frmStock_Items.ApplyReceipt(connection, transaction, poNum, userAccountID, userBranchID,
                                                    quantities, drValue, Login.LoggedInUsername)
                        transaction.Commit()
                    End Using
                End Using
            Catch ex As Exception
                MessageBox.Show(Me, "Unable to receive stock. " & ex.Message, "Receive Failed",
                                MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End Try

            MessageBox.Show(Me, "Receipt saved and branch stock updated successfully.", "Stock Updated",
                            MessageBoxButtons.OK, MessageBoxIcon.Information)
            LoadReportData()
            Return
        End If

        If e.ColumnIndex = dgvReports.Columns("colCancel").Index Then
            If status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) OrElse
               status.Equals("Received", StringComparison.OrdinalIgnoreCase) Then
                MessageBox.Show("This order cannot be cancelled.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            If MessageBox.Show("Are you sure you want to cancel this order?",
                "Confirm Cancellation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.No Then
                Return
            End If

            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()
                Dim cmd As New NpgsqlCommand("", conn)

                cmd.CommandText = "UPDATE sto_data SET STATUS = 'Cancelled' " &
                    "WHERE PO_NUMBER = @PO AND ACCOUNT_ID = @ACCID AND BRANCH_ID = @BRANCHID " &
                    "AND lower(trim(status)) IN ('pending', 'order placed')"
                cmd.Parameters.AddValue("@ACCID", userAccountID)
                cmd.Parameters.AddValue("@BRANCHID", userBranchID)
                cmd.Parameters.AddValue("@PO", poNum)
                If cmd.ExecuteNonQuery() <> 1 Then
                    MessageBox.Show(Me, "The order has changed. Refresh the reports before trying again.",
                                    "Order Changed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    LoadReportData()
                    Return
                End If
            End Using

            MessageBox.Show("Order has been Cancelled.", "Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Information)
            LoadReportData()
        End If
    End Sub

    Private Function LoadSavedQuantities(connection As NpgsqlConnection, poNumber As String) As Dictionary(Of Integer, Integer)
        Dim quantities As New Dictionary(Of Integer, Integer)()
        Using command As New NpgsqlCommand("
            SELECT id, received_pieces, expiry_date FROM stock_ordering
            WHERE po_number = @PO AND account_id = @ACCOUNT AND branch_id = @BRANCH
            ORDER BY id", connection)
            command.Parameters.AddValue("PO", poNumber)
            command.Parameters.AddValue("ACCOUNT", userAccountID)
            command.Parameters.AddValue("BRANCH", userBranchID)
            Using reader = command.ExecuteReader()
                While reader.Read()
                    If reader.IsDBNull(1) OrElse reader.GetInt32(1) <= 0 Then
                        Throw New InvalidOperationException("Click View, enter the received quantities, and save them before receiving stock.")
                    End If
                    If reader.IsDBNull(2) Then
                        Throw New InvalidOperationException("Click View and save the expiry date for every product before receiving.")
                    End If
                    quantities.Add(reader.GetInt32(0), reader.GetInt32(1))
                End While
            End Using
        End Using
        If quantities.Count = 0 Then Throw New InvalidOperationException("This order has no items to receive.")
        Return quantities
    End Function

    Private Sub btnHistory_Click(sender As Object, e As EventArgs) Handles btnHistory.Click
        Dim accountID As String = If(Login.LoggedInAccountID IsNot Nothing, Login.LoggedInAccountID.ToString().Trim(), "")
        Dim branchID As String = If(Login.LoggedInBranchID IsNot Nothing, Login.LoggedInBranchID.ToString().Trim(), "")
        Dim username As String = If(Login.LoggedInUsername IsNot Nothing, Login.LoggedInUsername.ToString().Trim(), "")

        If String.IsNullOrWhiteSpace(username) OrElse String.IsNullOrWhiteSpace(accountID) Then
            MessageBox.Show("Missing login information. Please log in again.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        DBConnection.CurrentUserAccountID = accountID
        DBConnection.CurrentUserBranchID = branchID
        DBConnection.CurrentLoggedInUser = username

        OpenDockedForm(Me, New Order_History(), "Back to Orders")
    End Sub
End Class