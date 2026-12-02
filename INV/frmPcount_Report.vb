Imports Npgsql

Public Class frmPcount_Report
    Inherits Form
    Private selectedInvNo As String = Nothing
    Private ReadOnly currentAccountId As String = DBConnection.CurrentUserAccountID
    Private ReadOnly currentBranchId As String = DBConnection.CurrentUserBranchID

    Private Sub frmPcount_Report_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        dtpFrom.Value = New DateTime(2020, 1, 1)
        dtpTo.Value = DateTime.Now.Date

        lblStatus.Text = "Status: -"
        lblStatus.ForeColor = Color.Black
        lblInvNumber.Text = "INV Number: -"
        lblItemCount.Text = "Item Count: -"
        lblTotalAmount.Text = "Total Amount: -"

        ConfigureReportGrid()
    End Sub

    ' ✅ PAGKABUKAS NA NG FORM — SAKA MAG-LOAD NG DATA
    Private Sub frmPcount_Report_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        LoadReportData()
    End Sub

    Private Sub ConfigureReportGrid()
        With dgvReports
            .Columns.Clear()
            .AutoGenerateColumns = False
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .MultiSelect = False
            .AllowUserToResizeRows = False
            .DefaultCellStyle.WrapMode = DataGridViewTriState.False
        End With

        AddReportColumn("TRANSACTION_ID", "Inventory No.", 190, 26)
        AddReportColumn("REPORT_DATE", "Report Date", 120, 14)
        AddReportColumn("STATUS", "Status", 100, 13)
        AddReportColumn("ITEM_COUNT", "Items", 70, 9, DataGridViewContentAlignment.MiddleRight)
        AddReportColumn("TOTAL", "Total Amount", 125, 15, DataGridViewContentAlignment.MiddleRight)
        AddReportColumn("TRANSACTION_TYPE", "Type", 155, 23)

        AddReportColumn("CREATOR", "Created By", 120, 16)
        dgvReports.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "REPORT_ID", .Visible = False})

        dgvReports.Columns.Add(New DataGridViewButtonColumn With {
            .Name = "colView",
            .HeaderText = "Action",
            .Text = "View",
            .UseColumnTextForButtonValue = True,
            .AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            .Width = 100
        })
    End Sub

    Private Sub AddReportColumn(name As String, heading As String, minWidth As Integer, weight As Single,
                                Optional alignment As DataGridViewContentAlignment = DataGridViewContentAlignment.MiddleLeft)
        Dim column As New DataGridViewTextBoxColumn With {
            .Name = name,
            .HeaderText = heading,
            .ReadOnly = True,
            .MinimumWidth = minWidth,
            .FillWeight = weight
        }
        column.DefaultCellStyle.Alignment = alignment
        column.HeaderCell.Style.Alignment = alignment
        dgvReports.Columns.Add(column)
    End Sub

    Private Sub LoadReportData()
        ' ✅ SIGURADUHIN MUNA NA MAY COLUMNS — KUNG WALA, HUWAG TUMULOY
        If dgvReports.Columns.Count = 0 Then Exit Sub

        dgvReports.Rows.Clear()
        If String.IsNullOrWhiteSpace(currentAccountId) OrElse String.IsNullOrWhiteSpace(currentBranchId) Then Return
        Dim grandTotal As Decimal = 0

        Using conn As NpgsqlConnection = DBConnection.CreateConnection()
            conn.Open()
            Const cmdText As String = "
                SELECT h.transaction_id, h.report_date, h.status, h.item_count, h.total, h.transaction_type, h.id,
                       coalesce((
                           SELECT nullif(trim(u.full_name), '')
                           FROM user_accounts u
                           WHERE u.account_id = trim(h.account_id) AND u.branch_id = trim(h.branch_id)
                             AND u.username = trim(coalesce(nullif(trim(h.created_by), ''), h.prepared_by))
                           ORDER BY u.id LIMIT 1
                       ), nullif(trim(coalesce(nullif(trim(h.created_by), ''), h.prepared_by)), ''), 'Unknown') AS creator
                FROM inv_data h
                WHERE h.account_id = @ACCID AND h.branch_id = @BRNCHID
                  AND h.report_date BETWEEN @FROMDATE AND @TODATE
                ORDER BY h.report_date DESC"

            Using cmd As New NpgsqlCommand(cmdText, conn)
                cmd.Parameters.AddValue("@ACCID", currentAccountId)
                cmd.Parameters.AddValue("@FROMDATE", dtpFrom.Value.Date)
                cmd.Parameters.AddValue("@TODATE", dtpTo.Value.Date.AddDays(1).AddSeconds(-1))
                cmd.Parameters.AddValue("@BRNCHID", currentBranchId)

                Using dr = cmd.ExecuteReader()
                    While dr.Read()
                        ' ✅ LIGTAS NA PETSA
                        Dim reportDateStr As String = ""
                        If Not dr.IsDBNull(dr.GetOrdinal("REPORT_DATE")) Then
                            reportDateStr = Convert.ToDateTime(dr("REPORT_DATE")).ToString("yyyy-MM-dd")
                        End If

                        ' ✅ KABUUAN
                        Dim rowTotal As Decimal = 0
                        If Not dr.IsDBNull(dr.GetOrdinal("TOTAL")) Then
                            rowTotal = Convert.ToDecimal(dr("TOTAL"))
                            grandTotal += rowTotal
                        End If

                        ' ✅ TUGMA SA 6 DATA COLUMNS — WALANG SOBRANG HALAGA
                        dgvReports.Rows.Add(
                            dr("TRANSACTION_ID").ToString(),
                            reportDateStr,
                            dr("STATUS").ToString(),
                            Convert.ToInt32(dr("ITEM_COUNT")).ToString(),
                            rowTotal.ToString("N2"),
                            dr("TRANSACTION_TYPE").ToString(),
                            dr("CREATOR").ToString(),
                            dr("ID")
                        )
                    End While
                End Using
            End Using
        End Using

        lblTotalAmount.Text = $"GRAND TOTAL: {grandTotal.ToString("N2")}"
    End Sub

    Private Sub dtpFrom_ValueChanged(sender As Object, e As EventArgs) Handles dtpFrom.ValueChanged
        LoadReportData()
    End Sub

    Private Sub dtpTo_ValueChanged(sender As Object, e As EventArgs) Handles dtpTo.ValueChanged
        LoadReportData()
    End Sub

    Private Sub dgvReports_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs) Handles dgvReports.CellFormatting
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 OrElse e.Value Is Nothing Then Return
        If dgvReports.Columns(e.ColumnIndex).Name <> "STATUS" Then Return

        Select Case e.Value.ToString().Trim().ToUpperInvariant()
            Case "COMPLETED" : e.CellStyle.ForeColor = Color.Green
            Case "DRAFT" : e.CellStyle.ForeColor = Color.Orange
            Case "CANCELLED" : e.CellStyle.ForeColor = Color.Red
        End Select
    End Sub

    Private Sub dgvReports_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvReports.CellClick
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 OrElse TypeOf dgvReports.Columns(e.ColumnIndex) Is DataGridViewButtonColumn Then Exit Sub
        selectedInvNo = dgvReports.Rows(e.RowIndex).Cells("TRANSACTION_ID").Value?.ToString()
        Dim currentStatus = dgvReports.Rows(e.RowIndex).Cells("STATUS").Value?.ToString().Trim()
        Dim itemCount = dgvReports.Rows(e.RowIndex).Cells("ITEM_COUNT").Value?.ToString()
        Dim totalAmt = dgvReports.Rows(e.RowIndex).Cells("TOTAL").Value?.ToString()

        lblInvNumber.Text = $"INV Number: {selectedInvNo}"
        lblStatus.Text = $"Status: {currentStatus}"
        lblItemCount.Text = $"Item Count: {itemCount}"
        lblTotalAmount.Text = $"Total Amount: {totalAmt}"

        Select Case currentStatus.ToUpper()
            Case "COMPLETED" : lblStatus.ForeColor = Color.Green
            Case "CANCELLED" : lblStatus.ForeColor = Color.Red
            Case "DRAFT" : lblStatus.ForeColor = Color.Orange
            Case Else : lblStatus.ForeColor = Color.Black
        End Select
    End Sub

    Private Sub dgvReports_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvReports.CellContentClick
        If e.RowIndex < 0 OrElse e.ColumnIndex <> dgvReports.Columns("colView").Index Then Return
        ShowReportProducts(dgvReports.Rows(e.RowIndex))
    End Sub

    Private Sub dgvReports_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvReports.CellDoubleClick
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 OrElse e.ColumnIndex = dgvReports.Columns("colView").Index Then Return
        ShowReportProducts(dgvReports.Rows(e.RowIndex))
    End Sub

    Private Sub ShowReportProducts(row As DataGridViewRow)
        If String.IsNullOrWhiteSpace(currentAccountId) OrElse String.IsNullOrWhiteSpace(currentBranchId) Then Return

        Dim invNo = Convert.ToString(row.Cells("TRANSACTION_ID").Value)
        If String.IsNullOrWhiteSpace(invNo) Then Return

        Dim products As New DataTable()
        Try
            Using conn = DBConnection.CreateConnection()
                conn.Open()
                Using cmd As New NpgsqlCommand("
                    SELECT i.barcode AS ""Barcode"", coalesce(nullif(trim(i.sku), ''), product.sku) AS ""SKU"",
                           coalesce(nullif(trim(i.brand), ''), product.brand) AS ""Brand"",
                           coalesce(nullif(trim(i.descriptions), ''), product.descriptions) AS ""Product"",
                           coalesce(nullif(trim(i.size), ''), product.size) AS ""Size"",
                           i.previous_qty AS ""Previous Qty"", i.quantity AS ""Counted Qty"",
                           i.variance AS ""Variance"", i.price AS ""Price"", i.total AS ""Total""
                    FROM inv_data h
                    JOIN inv_information i ON i.transaction_id = h.transaction_id
                        AND trim(i.account_id) = trim(h.account_id)
                        AND trim(i.branch_id) IS NOT DISTINCT FROM trim(h.branch_id)
                    LEFT JOIN LATERAL (
                        SELECT p.sku, p.brand, p.descriptions, p.size
                        FROM inventory_information p
                        WHERE p.account_id = trim(h.account_id) AND p.branch_id = trim(h.branch_id)
                          AND p.barcode = trim(i.barcode)
                        ORDER BY p.id LIMIT 1
                    ) product ON true
                    WHERE h.id = @id AND h.account_id = @account
                      AND h.branch_id = @branch
                    ORDER BY ""Product"", i.barcode, i.id", conn)
                    cmd.Parameters.AddValue("id", Convert.ToInt32(row.Cells("REPORT_ID").Value))
                    cmd.Parameters.AddValue("account", currentAccountId)
                    cmd.Parameters.AddValue("branch", currentBranchId)
                    Using reader = cmd.ExecuteReader()
                        products.Load(reader)
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, "Unable to load inventory report products", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End Try

        Dim details As New Panel With {.Dock = DockStyle.Fill, .BackColor = SystemColors.Control, .Padding = New Padding(12)}
        Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 52}
        Dim back As New Button With {
            .Text = "Back to Reports", .Size = New Size(134, 36), .Location = New Point(0, 6),
            .BackColor = Color.DarkRed, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat
        }
        Dim title As New Label With {
            .Text = $"Products for {invNo}" & If(products.Rows.Count = 0, " (no products recorded)", ""),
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
