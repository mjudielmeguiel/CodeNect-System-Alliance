Option Strict On

Imports System.Collections.Generic
Imports System.Data
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms

Public Class frmRTVReports
    Public Property AccountId As String
    Public Property BranchId As String
    Public Property VendorCode As String
    Public Property VendorName As String
    Public Property SelectedRTVNumber As String
    Public Property Reports As DataTable
    Public Property ReportItems As DataTable
    Public Property SelectStockOutProduct As Boolean
    Public Property SelectedReturnProduct As DataRow

    Public Property DisplayProductRows As Boolean
    Private ReadOnly Property IsProductView As Boolean
        Get
            Return SelectStockOutProduct OrElse DisplayProductRows
        End Get
    End Property

    Private appliedBarcode As String = ""

    Private Sub frmRTVReports_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ConfigureReportLayout()
        ConfigureGrid()
        txtRTVNumber.Text = If(SelectedRTVNumber, "").Trim()
        If String.IsNullOrWhiteSpace(AccountId) OrElse String.IsNullOrWhiteSpace(BranchId) Then Return
        ReloadProducts()
    End Sub

    Private Sub ConfigureGrid()
        With dgvReportItems
            .Columns.Clear()
            .ReadOnly = True
            .AutoGenerateColumns = False
            .AllowUserToAddRows = False
            .AllowUserToDeleteRows = False
            .MultiSelect = False
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            .AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
        End With
        If Not IsProductView Then
            AddColumn("rtv_number", "RTV Number", 150, 18)
            AddColumn("vendor_name", "Vendor / Supplier", 150, 20)
            AddColumn("request_date", "Pull Out Date", 110, 12, "dd/MM/yyyy")
            AddColumn("total_items", "Total Items", 90, 9, "N0")
            AddColumn("stock_out", "Stock Out", 90, 9, "N0")
            AddColumn("total", "Total Amount", 110, 12, "N2")
            AddColumn("prepared_by", "Created By", 120, 14)
            AddColumn("status", "Status", 90, 10)
            AddColumn("remarks", "Remarks", 130, 16)
            Return
        End If
        AddColumn("rtv_number", "RTV Number", 200, 20)
        AddColumn("barcode", "Barcode", 105, 10)
        AddColumn("sku", "SKU", 75, 7)
        AddColumn("descriptions", "Product Name", 220, 24)
        AddColumn("size", "Size", 75, 7)
        AddColumn("stock_out", "Stock Out", 90, 9, "N0")
        AddColumn("price", "Price / Case or Box", 130, 13, "N2")
        AddColumn("total", "Total", 110, 11, "N2")
        AddColumn("vendor_name", "Vendor / Supplier", 145, 14)
        AddColumn("status", "Status", 95, 9)
        AddColumn("prepared_by", "Created By", 150, 15)
        AddColumn("request_date", "Pull out date", 120, 12, "dd/MM/yyyy")
        dgvReportItems.Columns("descriptions").DefaultCellStyle.WrapMode = DataGridViewTriState.True
        dgvReportItems.Columns("rtv_number").DefaultCellStyle.WrapMode = DataGridViewTriState.True
    End Sub

    Private Sub AddColumn(name As String, heading As String, minimumWidth As Integer,
                          weight As Single, Optional format As String = Nothing)
        Dim column As New DataGridViewTextBoxColumn With {
            .Name = name, .DataPropertyName = name, .HeaderText = heading,
            .MinimumWidth = minimumWidth, .FillWeight = weight, .ReadOnly = True
        }
        If format IsNot Nothing Then
            column.DefaultCellStyle.Format = format
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        End If
        dgvReportItems.Columns.Add(column)
    End Sub

    Public Sub RefreshReportData()
        If dgvReportItems.Columns.Count = 0 Then ConfigureGrid()
        Using connection = DBConnection.CreateConnection()
            connection.Open()
            ReportItems = ReturnToVendorReports.LoadProductReports(connection, AccountId, BranchId,
                                                                  VendorCode, VendorName, SelectStockOutProduct)
        End Using
        Reports = BuildReportSummary(ReportItems)
        ReportItems.CaseSensitive = False
        If Not IsProductView Then
            Dim previous = cboStatus.Text
            cboStatus.Items.Clear()
            cboStatus.Items.Add("All statuses")
            For Each status In Reports.AsEnumerable().Select(Function(row) Convert.ToString(row("status"))).Distinct().OrderBy(Function(value) value)
                cboStatus.Items.Add(status)
            Next
            cboStatus.SelectedIndex = Math.Max(0, cboStatus.Items.IndexOf(previous))
        End If
        Reports.CaseSensitive = False
        dgvReportItems.DataSource = If(IsProductView, ReportItems, Reports).DefaultView
        ApplyFilters()
    End Sub

    Private Sub ReloadProducts()
        Try
            RefreshReportData()
        Catch ex As Exception
            ReportItems = Nothing
            Reports = Nothing
            dgvReportItems.DataSource = Nothing
            lblResults.Text = "Unable to load return products."
            MessageBox.Show(Me, ex.Message, "Return Reports", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Shared Function EscapeLikeValue(value As String) As String
        Dim escaped As New System.Text.StringBuilder()
        For Each character In value
            Select Case character
                Case "'"c : escaped.Append("''")
                Case "["c : escaped.Append("[[]")
                Case "]"c : escaped.Append("[]]")
                Case "*"c : escaped.Append("[*]")
                Case "%"c : escaped.Append("[%]")
                Case Else : escaped.Append(character)
            End Select
        Next
        Return escaped.ToString()
    End Function

    Private Sub ApplyFilters()
        If ReportItems Is Nothing Then Return

        Dim filters As New List(Of String)()
        Dim reportNumber = txtRTVNumber.Text.Trim()
        If reportNumber.Length > 0 Then
            If DisplayProductRows Then
                filters.Add("[rtv_number] = '" & reportNumber.Replace("'", "''") & "'")
            Else
                filters.Add("[rtv_number] LIKE '%" & EscapeLikeValue(reportNumber) & "%'")
            End If
        End If
        If appliedBarcode.Length > 0 Then
            If rdoScan.Checked Then
                filters.Add("[barcode] = '" & appliedBarcode.Replace("'", "''") & "'")
            Else
                filters.Add("[barcode] LIKE '%" & EscapeLikeValue(appliedBarcode) & "%'")
            End If
        End If

        If Not IsProductView Then
            If dtpFrom.Checked Then filters.Add("[request_date] >= #" & dtpFrom.Value.Date.ToString("MM/dd/yyyy", Globalization.CultureInfo.InvariantCulture) & "#")
            If dtpTo.Checked Then filters.Add("[request_date] < #" & dtpTo.Value.Date.AddDays(1).ToString("MM/dd/yyyy", Globalization.CultureInfo.InvariantCulture) & "#")
            If cboStatus.SelectedIndex > 0 Then filters.Add("[status] = '" & cboStatus.Text.Replace("'", "''") & "'")
        End If
        Dim view = If(IsProductView, ReportItems, Reports).DefaultView
        view.RowFilter = String.Join(" AND ", filters)
        Dim stockOut = view.Cast(Of DataRowView)().Sum(
            Function(row) If(row.Row.IsNull("stock_out"), 0L, Convert.ToInt64(row("stock_out"))))
        lblResults.Text = $"{view.Count:N0} {If(IsProductView, "product row(s)", "return report(s)")} — Stock Out: {stockOut:N0}"
    End Sub

    Private Sub txtRTVNumber_TextChanged(sender As Object, e As EventArgs) Handles txtRTVNumber.TextChanged
        ApplyFilters()
    End Sub

    Private Sub txtBarcodeSearch_TextChanged(sender As Object, e As EventArgs) Handles txtBarcodeSearch.TextChanged
        If rdoManual.Checked OrElse String.IsNullOrWhiteSpace(txtBarcodeSearch.Text) Then
            appliedBarcode = txtBarcodeSearch.Text.Trim()
            ApplyFilters()
        End If
    End Sub

    Private Sub SearchModeChanged(sender As Object, e As EventArgs) Handles rdoManual.CheckedChanged, rdoScan.CheckedChanged
        If Not DirectCast(sender, RadioButton).Checked Then Return
        appliedBarcode = ""
        txtBarcodeSearch.Clear()
        ApplyFilters()
    End Sub

    Private Sub txtBarcodeSearch_KeyDown(sender As Object, e As KeyEventArgs) Handles txtBarcodeSearch.KeyDown
        If e.KeyCode <> Keys.Enter Then Return
        e.SuppressKeyPress = True
        e.Handled = True
        appliedBarcode = txtBarcodeSearch.Text.Trim()
        ApplyFilters()
        txtBarcodeSearch.SelectAll()
    End Sub

    Private Sub dgvReportItems_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvReportItems.CellDoubleClick
        If Not IsProductView AndAlso e.RowIndex >= 0 Then
            OpenReportHistory()
            Return
        End If
        If Not SelectStockOutProduct OrElse e.RowIndex < 0 OrElse e.RowIndex >= dgvReportItems.Rows.Count Then Return
        Dim row = dgvReportItems.Rows(e.RowIndex)
        If row.IsNewRow Then Return
        Dim item = TryCast(row.DataBoundItem, DataRowView)
        If item Is Nothing OrElse String.IsNullOrWhiteSpace(Convert.ToString(item.Row("rtv_number"))) Then Return

        Dim selection = item.Row.Table.Clone()
        selection.ImportRow(item.Row)
        SelectedReturnProduct = selection.Rows(0)
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub ConfigureReportLayout()
        AddHandler dtpFrom.ValueChanged, AddressOf ReportFilterChanged
        AddHandler dtpTo.ValueChanged, AddressOf ReportFilterChanged
        AddHandler cboStatus.SelectedIndexChanged, AddressOf ReportFilterChanged
        AddHandler btnHistory.Click, Sub(sender, args) OpenReportHistory()
        If Not IsProductView Then Return

        For Each control In New Control() {lblFrom, lblTo, dtpFrom, dtpTo, cboStatus, btnHistory}
            control.Visible = False
        Next
        For Each control In New Control() {lblBarcode, txtBarcodeSearch, rdoManual, rdoScan}
            control.Visible = True
        Next
        lblTitle.Location = New Point(12, 12)
        lblRTVNumber.Location = New Point(12, 59)
        txtRTVNumber.Location = New Point(12, 82)
        txtRTVNumber.Width = 330
        btnRefresh.Top = 73
        lblResults.Top = 121
        dgvReportItems.Top = 151
        dgvReportItems.Height = ClientSize.Height - 163
    End Sub

    Private Function BuildReportSummary(items As DataTable) As DataTable
        Dim summary As New DataTable()
        For Each columnName In {"rtv_number", "vendor_name", "prepared_by", "status", "remarks"}
            summary.Columns.Add(columnName, GetType(String))
        Next
        summary.Columns.Add("request_date", GetType(DateTime))
        summary.Columns.Add("total_items", GetType(Integer))
        summary.Columns.Add("stock_out", GetType(Long))
        summary.Columns.Add("total", GetType(Decimal))
        For Each report In items.AsEnumerable().GroupBy(Function(item) Convert.ToString(item("rtv_number")))
            Dim first = report.First()
            Dim statuses = report.Select(Function(item) Convert.ToString(item("status")).Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
            Dim row = summary.NewRow()
            row("rtv_number") = report.Key
            row("vendor_name") = first("vendor_name")
            row("prepared_by") = first("prepared_by")
            row("request_date") = first("request_date")
            row("status") = If(statuses.Length = 1, statuses(0), "Mixed")
            row("remarks") = String.Join(" | ", report.Select(Function(item) Convert.ToString(item("remarks")).Trim()).Where(Function(value) value.Length > 0).Distinct())
            row("total_items") = report.Select(Function(item) Convert.ToString(item("barcode"))).Distinct().Count()
            row("stock_out") = report.Sum(Function(item) If(item.IsNull("stock_out"), 0L, Convert.ToInt64(item("stock_out"))))
            row("total") = report.Sum(Function(item) If(item.IsNull("total"), 0D, Convert.ToDecimal(item("total"))))
            summary.Rows.Add(row)
        Next
        summary.DefaultView.Sort = "request_date DESC, rtv_number DESC"
        Return summary
    End Function

    Private Sub ReportFilterChanged(sender As Object, e As EventArgs)
        ApplyFilters()
    End Sub

    Private Sub OpenReportHistory()
        Dim selected = TryCast(dgvReportItems.CurrentRow?.DataBoundItem, DataRowView)
        If selected Is Nothing Then
            MessageBox.Show(Me, "Select a return report to view its history.", "Return Reports", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        Dim details As New frmRTVReports With {
            .AccountId = AccountId, .BranchId = BranchId, .VendorCode = VendorCode,
            .VendorName = VendorName, .SelectedRTVNumber = Convert.ToString(selected("rtv_number")),
            .DisplayProductRows = True}
        OpenDockedForm(Me, details, "Back to Reports")
    End Sub

    Private Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        ReloadProducts()
    End Sub
End Class


