Imports System.Data
Imports Npgsql

Public Class Transfer_Reports
    Inherits Form
    Private ReadOnly myBranchID As String = ""

    ' ✅ IPASA ANG BRANCH ID MO KAPAG BINUKSAN
    Public Sub New(Optional currentBranchID As String = "")
        InitializeComponent()
        myBranchID = currentBranchID
    End Sub

    Private Sub Transfer_Reports_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        dgvReports.Columns.Clear()
        dgvReports.AutoGenerateColumns = False
        dgvReports.AllowUserToAddRows = False
        dgvReports.AllowUserToDeleteRows = False

        ' ✅ MGA COLUMN — TUGMA SA TABLE MO
        dgvReports.Columns.Add("ACCOUNT_ID", "Account ID")
        dgvReports.Columns.Add("APPROVED_BY", "Approved By")
        dgvReports.Columns.Add("DR_NUMBER", "DR Number")
        dgvReports.Columns.Add("FROM_BRANCH", "From Branch")
        dgvReports.Columns.Add("TO_BRANCH", "To Branch")
        dgvReports.Columns.Add("TRANSFER_DATE", "Transfer Date")
        dgvReports.Columns.Add("STR_NUMBER", "STR Number")
        dgvReports.Columns.Add("TOTAL_ITEMS", "Total Items")
        dgvReports.Columns.Add("TOTAL_AMOUNT", "Total Amount")
        dgvReports.Columns.Add("PREPARED_BY", "Created By")
        dgvReports.Columns.Add("RECEIVED_BY", "Received By")
        dgvReports.Columns.Add("STATUS", "Status")
        dgvReports.Columns.Add("REMARKS", "Remarks")
        dgvReports.Columns.Add("ID", "ID")

        ' ✅ NAKA-HIDE ANG MGA HINDI KAILANGAN
        dgvReports.Columns("ID").Visible = False
        dgvReports.Columns("ACCOUNT_ID").Visible = False

        For Each col As DataGridViewColumn In dgvReports.Columns
            col.ReadOnly = True
        Next

        dgvReports.Columns("TRANSFER_DATE").DefaultCellStyle.Format = "yyyy-MM-dd HH:mm"
        dgvReports.Columns("TOTAL_AMOUNT").DefaultCellStyle.Format = "N2"
        fulfillButton.Location = New Point(btnHistory.Left - fulfillButton.Width - 8, btnHistory.Top)
        Controls.Add(fulfillButton)
        AddHandler fulfillButton.Click, AddressOf FulfillRequest
        btnHistory.Text = "View Products"
        LoadReportData()
    End Sub

    Private ReadOnly fulfillButton As New Button With {
        .Text = "Fulfill Request", .BackColor = Color.DarkRed, .ForeColor = Color.White,
        .FlatStyle = FlatStyle.Flat, .Size = New Size(134, 37),
        .Anchor = AnchorStyles.Top Or AnchorStyles.Right
    }

    Private Sub LoadReportData()
        dgvReports.Rows.Clear()
        Try
            Using conn = DBConnection.CreateConnection()
                conn.Open()
                Using cmd As New NpgsqlCommand("
                    SELECT account_id, approved_by, dr_number, from_branch, to_branch, transfer_date,
                           str_number, total_items, total_amount, coalesce((SELECT nullif(trim(u.full_name), '') FROM user_accounts u WHERE u.account_id = trim(t.account_id) AND u.username = trim(t.prepared_by) ORDER BY (u.branch_id = trim(t.from_branch_id)) DESC NULLS LAST, u.id LIMIT 1), nullif(trim(t.prepared_by), ''), 'Unknown') AS prepared_by, received_by, status, remarks, id,
                           from_branch_id
                    FROM transfer_data t
                    WHERE account_id = @account AND (from_branch_id = @branch OR to_branch_id = @branch)
                    ORDER BY transfer_date DESC, str_number DESC", conn)
                    cmd.Parameters.AddValue("account", DBConnection.CurrentUserAccountID.Trim())
                    cmd.Parameters.AddValue("branch", CurrentBranch())
                    Using reader = cmd.ExecuteReader()
                        While reader.Read()
                            Dim values(13) As Object
                            For i = 0 To values.Length - 1
                                values(i) = If(reader.IsDBNull(i), Nothing, reader.GetValue(i))
                            Next
                            Dim index = dgvReports.Rows.Add(values)
                            dgvReports.Rows(index).Tag = Convert.ToString(reader("from_branch_id")).Trim()
                        End While
                    End Using
                End Using
            End Using
        Catch ex As Exception
            dgvReports.Rows.Clear()
            MessageBox.Show(Me, ex.Message, "Unable to load stock transfers", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
        UpdateFulfillButton()
    End Sub

    Private Function CurrentBranch() As String
        Return If(String.IsNullOrWhiteSpace(myBranchID), DBConnection.CurrentUserBranchID.Trim(), myBranchID.Trim())
    End Function

    Private Sub UpdateFulfillButton() Handles dgvReports.SelectionChanged
        Dim row = dgvReports.CurrentRow
        fulfillButton.Enabled = row IsNot Nothing AndAlso Convert.ToString(row.Tag) = DBConnection.CurrentUserBranchID.Trim() AndAlso
                                Convert.ToString(row.Cells("STATUS").Value) = "REQUESTED"
    End Sub

    Private Sub FulfillRequest(sender As Object, e As EventArgs)
        Dim row = dgvReports.CurrentRow
        If row Is Nothing OrElse Not fulfillButton.Enabled Then Return
        Dim number = Convert.ToString(row.Cells("STR_NUMBER").Value)
        If MessageBox.Show(Me, $"Fulfill {number} and move stock to the destination branch?", "Fulfill Request",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            Using conn = DBConnection.CreateConnection()
                conn.Open()
                Using tran = conn.BeginTransaction()
                    frmStock_Transfer.LockTransfers(conn, tran)
                    frmStock_Transfer.CompleteTransfer(conn, tran, DBConnection.CurrentUserAccountID.Trim(),
                                                       DBConnection.CurrentUserBranchID.Trim(), number)
                    tran.Commit()
                End Using
            End Using
            MessageBox.Show(Me, "Transfer complete. Both inventories have been updated.")
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, "Unable to fulfill request", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
        LoadReportData()
    End Sub

    Private Sub ViewProducts(sender As Object, e As EventArgs) Handles btnHistory.Click
        ShowTransferProducts(dgvReports.CurrentRow)
    End Sub

    Private Sub OpenProductsOnDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvReports.CellDoubleClick
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        ShowTransferProducts(dgvReports.Rows(e.RowIndex))
    End Sub

    Private Sub ShowTransferProducts(row As DataGridViewRow)
        If row Is Nothing OrElse row.IsNewRow Then Return
        Dim number = Convert.ToString(row.Cells("STR_NUMBER").Value)
        If String.IsNullOrWhiteSpace(number) Then Return
        Dim products As New DataTable()
        Try
            Using conn = DBConnection.CreateConnection()
                conn.Open()
                Using cmd As New NpgsqlCommand("
                    SELECT trim(s.barcode) AS ""Barcode"", s.descriptions AS ""Product"", s.order_qty AS ""Quantity"",
                           s.stock_out AS ""Stock Out"", s.stock_in AS ""Stock In"", s.total AS ""Amount""
                    FROM stock_transfer s JOIN transfer_data t ON t.str_number = trim(s.str_number)
                    WHERE t.str_number = @number AND t.account_id = @account
                      AND (t.from_branch_id = @branch OR t.to_branch_id = @branch)
                    ORDER BY s.id", conn)
                    cmd.Parameters.AddValue("number", number)
                    cmd.Parameters.AddValue("account", DBConnection.CurrentUserAccountID.Trim())
                    cmd.Parameters.AddValue("branch", CurrentBranch())
                    Using reader = cmd.ExecuteReader()
                        products.Load(reader)
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, "Unable to load transfer products", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End Try

        Dim details As New Panel With {.Dock = DockStyle.Fill, .BackColor = SystemColors.Control, .Padding = New Padding(12)}
        Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 52}
        Dim back As New Button With {
            .Text = "Back to Reports", .Size = New Size(134, 36), .Location = New Point(0, 6),
            .BackColor = Color.DarkRed, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat
        }
        Dim title As New Label With {
            .Text = $"Products for {number}" & If(products.Rows.Count = 0, " (no products recorded)", ""),
            .AutoSize = True, .Location = New Point(150, 15)
        }
        Dim grid As New CodeNectDataGridView With {
            .Dock = DockStyle.Fill, .DataSource = products, .ReadOnly = True,
            .AllowUserToAddRows = False, .AllowUserToDeleteRows = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        }
        header.Controls.AddRange(New Control() {back, title})
        details.Controls.Add(grid)
        details.Controls.Add(header)
        Controls.Add(details)
        details.BringToFront()
        AddHandler back.Click,
            Sub(sender, args)
                details.Dispose()
                dgvReports.Focus()
            End Sub
        back.Focus()
    End Sub
End Class
