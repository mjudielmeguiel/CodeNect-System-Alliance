Imports Npgsql
Imports System.Data
Imports System.Drawing

Public Class frmProductlist
    Private Shared ReadOnly ProductRowFont As New Font("Segoe UI", 12.0F, FontStyle.Regular)
    Public Property VendorCodeFilter As String
    Public Property VendorNameFilter As String

    Private Sub frmProductlist_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ConfigureProductGrid()
        AuditLogger.LogAction("OPEN_PROD_LIST", "ProductList", "Opened product list form")
        LoadBranchProducts()
    End Sub

    Private Sub ConfigureProductGrid()
        With dgvProducts
            .AutoGenerateColumns = True
            .AllowUserToAddRows = False
            .AllowUserToDeleteRows = False
            .ReadOnly = True
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            .AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
            .RowTemplate.MinimumHeight = 42
            .RowTemplate.Height = 42
            .RowsDefaultCellStyle.Font = ProductRowFont
            .AlternatingRowsDefaultCellStyle.Font = ProductRowFont
            .DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft
            .ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft
            .ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True
            .ColumnHeadersHeight = 40
            .ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        End With
        SetProductColumn("id", "ID", 45, 5, DataGridViewContentAlignment.MiddleCenter, "N0")
        SetProductColumn("barcode", "Barcode", 160, 13)
        SetProductColumn("sku", "SKU", 90, 8)
        SetProductColumn("brand", "Brand", 130, 13)
        SetProductColumn("descriptions", "Product Name", 200, 28)
        SetProductColumn("category", "Category", 120, 10)
        SetProductColumn("size", "Size", 90, 7, DataGridViewContentAlignment.MiddleCenter)
        SetProductColumn("price", "Price", 95, 9, DataGridViewContentAlignment.MiddleRight, "N2")
        SetProductColumn("availability", "Availability", 120, 13, DataGridViewContentAlignment.MiddleCenter)
        SetProductColumn("available", "Current Stock", 90, 9, DataGridViewContentAlignment.MiddleCenter, "N0")
        SetProductColumn("unit", "Unit", 65, 7, DataGridViewContentAlignment.MiddleCenter)
        SetProductColumn("total", "Total", 105, 10, DataGridViewContentAlignment.MiddleRight, "N2")
        SetProductColumn("vendor", "Vendor / Supplier", 105, 12)
        SetProductColumn("vendor_code", "Vendor Code", 130, 13)
        For Each fieldName As String In {"brand", "descriptions", "availability"}
            If dgvProducts.Columns.Contains(fieldName) Then
                dgvProducts.Columns(fieldName).DefaultCellStyle.WrapMode = DataGridViewTriState.True
            End If
        Next
    End Sub

    Private Sub SetProductColumn(field As String, heading As String, minimumWidth As Integer, weight As Single,
                                 Optional alignment As DataGridViewContentAlignment = DataGridViewContentAlignment.MiddleLeft,
                                 Optional format As String = Nothing)
        If Not dgvProducts.Columns.Contains(field) Then Return
        With dgvProducts.Columns(field)
            .HeaderText = heading
            .MinimumWidth = minimumWidth
            .FillWeight = weight
            .DefaultCellStyle.Alignment = alignment
            .HeaderCell.Style.Alignment = alignment
            If format IsNot Nothing Then .DefaultCellStyle.Format = format
        End With
    End Sub

    Private Sub LoadBranchProducts(Optional SearchText As String = "")
        If String.IsNullOrEmpty(Login.LoggedInAccountID) OrElse String.IsNullOrEmpty(Login.LoggedInBranchID) Then
            MessageBox.Show("Missing account or branch info! Please log in again.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AuditLogger.LogAction("ACCESS_DENIED", "ProductList", "Missing account/branch info - cannot load products")
            Exit Sub
        End If

        Dim vendorCode As String = If(VendorCodeFilter, String.Empty).Trim()
        Dim vendorName As String = If(VendorNameFilter, String.Empty).Trim()

        Dim sqlQuery As String = "
            SELECT ID, BARCODE, SKU, BRAND, DESCRIPTIONS, CATEGORY, SIZE, PRICE,
                   CASE WHEN AVAILABLE > 0 THEN 'Available' ELSE 'Out of Stock' END AS AVAILABILITY,
                   AVAILABLE, UNIT, TOTAL, VENDOR, VENDOR_CODE
            FROM inventory_information
            WHERE ACCOUNT_ID = @aid 
              AND BRANCH_ID = @bid"

        If vendorCode.Length > 0 Then
            sqlQuery &= " AND TRIM(VENDOR_CODE) = @vendorCode"
        ElseIf vendorName.Length > 0 Then
            sqlQuery &= " AND LOWER(TRIM(VENDOR)) = LOWER(@vendorName)"
        End If

        If Not String.IsNullOrWhiteSpace(SearchText) Then
            sqlQuery &= " 
              AND (BARCODE ILIKE ('%' || @srch || '%')
                OR SKU ILIKE ('%' || @srch || '%')
                OR DESCRIPTIONS ILIKE ('%' || @srch || '%'))"
        End If

        sqlQuery &= " ORDER BY DESCRIPTIONS ASC"

        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                Using cmd As New NpgsqlCommand(sqlQuery, conn)
                    cmd.Parameters.AddValue("@aid", Login.LoggedInAccountID)
                    cmd.Parameters.AddValue("@bid", Login.LoggedInBranchID)
                    If vendorCode.Length > 0 Then
                        cmd.Parameters.AddValue("@vendorCode", vendorCode)
                    ElseIf vendorName.Length > 0 Then
                        cmd.Parameters.AddValue("@vendorName", vendorName)
                    End If

                    If Not String.IsNullOrWhiteSpace(SearchText) Then
                        cmd.Parameters.AddValue("@srch", SearchText.Trim())
                    End If
                    conn.Open()

                    Dim dt As New DataTable()
                    Using reader = cmd.ExecuteReader()
                        dt.Load(reader)
                    End Using

                    dgvProducts.DataSource = Nothing
                    dgvProducts.DataSource = dt

                    ConfigureProductGrid()

                    AuditLogger.LogAction("LOADED_PROD", "ProductList", $"Loaded {dt.Rows.Count} products | Search: '{SearchText}' | Branch: {Login.LoggedInBranchID}")
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("ERROR", "ProductList", $"Load products failed | Branch: {Login.LoggedInBranchID} | Error: {ex.Message}")
        End Try
    End Sub

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        LoadBranchProducts(txtSearch.Text.Trim())
    End Sub

    Private Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        txtSearch.Clear()
        LoadBranchProducts()
        AuditLogger.LogAction("REFRESH_LIST", "ProductList", "Product list refreshed & search cleared")
    End Sub

    Private Sub btnaddproduct_Click(sender As Object, e As EventArgs) Handles btnaddproduct.Click
        AuditLogger.LogAction("OPEN_ADD_PROD", "ProductList", "Opened add product scan form")
        frmProductScanAdd.Show()
    End Sub

End Class