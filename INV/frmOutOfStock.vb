Option Strict On

Imports System.Data
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms
Imports Npgsql

Public Class frmOutOfStock

    Private ReadOnly accountId As String
    Private ReadOnly branchId As String
    Private ReadOnly vendorReport As Boolean
    Private products As DataTable
    Private selectedVendor As String

    Public Sub New()
        InitializeComponent()
    End Sub

    Public Sub New(account As String, branch As String, showVendors As Boolean)
        Me.New()
        accountId = account
        branchId = branch
        grid.Columns.Clear()
        vendorReport = showVendors
        Text = If(vendorReport, "Out of Stock Reports", "Out of Stock")
        AddHandler refreshButton.Click, Sub(sender, args) LoadStock()
        AddHandler back.Click,
            Sub(sender, args)
                selectedVendor = Nothing
                Render()
            End Sub
        AddHandler viewProducts.Click, Sub(sender, args) OpenVendor(grid.CurrentRow)
        AddHandler grid.CellDoubleClick,
            Sub(sender, args)
                If args.RowIndex >= 0 AndAlso args.ColumnIndex >= 0 Then OpenVendor(grid.Rows(args.RowIndex))
            End Sub
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If DesignMode OrElse accountId Is Nothing Then Return
        LoadStock()
    End Sub

    Private Sub LoadStock()
        Try
            If String.IsNullOrWhiteSpace(accountId) OrElse String.IsNullOrWhiteSpace(branchId) Then
                Throw New InvalidOperationException("A signed-in account and branch are required.")
            End If
            Dim result As New DataTable()
            Using conn = DBConnection.CreateConnection()
                conn.Open()
                Using cmd As New NpgsqlCommand("
                    SELECT trim(barcode) AS ""Barcode"", trim(sku) AS ""SKU"", brand AS ""Brand"",
                           descriptions AS ""Product"", size AS ""Size"", category AS ""Category"",
                           coalesce(available, 0) AS ""Available"",
                           coalesce(nullif(trim(vendor), ''), nullif(trim(vendor_code), ''), 'Unassigned vendor') AS ""Vendor"",
                           trim(vendor_code) AS ""Vendor Code""
                    FROM inventory_information
                    WHERE account_id = @account AND branch_id = @branch AND coalesce(available, 0) <= 0
                    ORDER BY ""Vendor"", descriptions, barcode, id", conn)
                    cmd.Parameters.AddValue("account", accountId)
                    cmd.Parameters.AddValue("branch", branchId)
                    Using reader = cmd.ExecuteReader()
                        result.Load(reader)
                    End Using
                End Using
            End Using
            products = result
            Render()
        Catch ex As Exception
            products = Nothing
            Render()
            summary.Text = "Unable to load out-of-stock products."
            MessageBox.Show(Me, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub Render()
        Dim showSummary = vendorReport AndAlso selectedVendor Is Nothing
        title.Text = If(showSummary, "Out of Stock Reports by Vendor",
                        If(selectedVendor Is Nothing, "Out of Stock", "Out of Stock | " & selectedVendor))
        back.Visible = vendorReport AndAlso Not showSummary
        viewProducts.Visible = showSummary
        viewProducts.Enabled = False
        grid.DataSource = Nothing
        If products Is Nothing Then Return

        If showSummary Then
            Dim vendors As New DataTable()
            vendors.Columns.Add("Vendor", GetType(String))
            vendors.Columns.Add("Out of Stock Products", GetType(Integer))
            For Each group In products.AsEnumerable().GroupBy(Function(row) row.Field(Of String)("Vendor"), StringComparer.OrdinalIgnoreCase)
                vendors.Rows.Add(group.Key, group.Count())
            Next
            grid.DataSource = vendors
            viewProducts.Enabled = vendors.Rows.Count > 0
            summary.Text = If(vendors.Rows.Count = 0, "No out-of-stock products in this branch.",
                              $"{vendors.Rows.Count:N0} vendor(s) | {products.Rows.Count:N0} out-of-stock product(s)")
        Else
            Dim rows = products.Clone()
            For Each product As DataRow In products.Rows
                If selectedVendor Is Nothing OrElse String.Equals(selectedVendor, product.Field(Of String)("Vendor"), StringComparison.OrdinalIgnoreCase) Then
                    rows.ImportRow(product)
                End If
            Next
            grid.DataSource = rows
            summary.Text = If(rows.Rows.Count = 0, "No out-of-stock products.", $"{rows.Rows.Count:N0} out-of-stock product(s)")
        End If
    End Sub

    Private Sub OpenVendor(row As DataGridViewRow)
        If Not vendorReport OrElse selectedVendor IsNot Nothing OrElse row Is Nothing Then Return
        Dim vendor = TryCast(row.DataBoundItem, DataRowView)
        If vendor Is Nothing Then Return
        selectedVendor = vendor.Row.Field(Of String)("Vendor")
        Render()
        back.Focus()
    End Sub
End Class
