Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Data
Imports System.Linq
Imports Npgsql

Public Class StockReceiveReturnSelection
    Public Property ReportNumber As String
    Public Property Barcode As String
    Public Property Quantity As Integer
    Public Property Price As Decimal
End Class

Public Module StockReceiveReturnLinks
    Public Sub SaveLinks(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                         poNumber As String, accountId As String, branchId As String,
                         vendorCode As String, vendorName As String,
                         selections As IEnumerable(Of StockReceiveReturnSelection))
        ValidateScope(poNumber, accountId, branchId)
        If connection Is Nothing Then Throw New ArgumentNullException(NameOf(connection))
        If transaction Is Nothing Then Throw New ArgumentNullException(NameOf(transaction))
        If Not Object.ReferenceEquals(transaction.Connection, connection) Then
            Throw New InvalidOperationException("The stock quantities and RTV selections must use the same transaction.")
        End If
        If selections Is Nothing Then Throw New ArgumentNullException(NameOf(selections))
        If String.IsNullOrWhiteSpace(vendorCode) AndAlso String.IsNullOrWhiteSpace(vendorName) Then
            Throw New InvalidOperationException("Select a vendor or supplier before saving RTV quantities.")
        End If

        Dim requested = selections.ToList()
        If requested.Any(Function(item) item Is Nothing OrElse String.IsNullOrWhiteSpace(item.ReportNumber) OrElse
            item.ReportNumber.Trim().Length > 50 OrElse String.IsNullOrWhiteSpace(item.Barcode) OrElse
            item.Barcode.Trim().Length > 50 OrElse item.Quantity <= 0 OrElse item.Price < 0D) Then
            Throw New InvalidOperationException("Each selected RTV product needs a report number, barcode, positive Stock Out quantity, and valid price.")
        End If
        If requested.Count = 0 Then Return

        Dim unique As New List(Of StockReceiveReturnSelection)()
        For Each group In requested.GroupBy(Function(item) Tuple.Create(item.ReportNumber.Trim(), item.Barcode.Trim()))
            If group.Select(Function(item) Tuple.Create(item.Quantity, item.Price)).Distinct().Count() <> 1 Then
                Throw New InvalidOperationException("The same RTV product has conflicting quantities or prices. Refresh the report list.")
            End If
            unique.Add(New StockReceiveReturnSelection With {
                .ReportNumber = group.Key.Item1, .Barcode = group.Key.Item2,
                .Quantity = group.First().Quantity, .Price = group.First().Price
            })
        Next

        LockPurchaseOrder(connection, transaction, poNumber.Trim(), accountId, branchId, vendorCode, vendorName)
        For Each number In unique.Select(Function(item) item.ReportNumber).Distinct(StringComparer.Ordinal).OrderBy(Function(value) value, StringComparer.Ordinal)
            ' Use the same report lock as draft edits and submission, including draft row replacement.
            Using command As New NpgsqlCommand("
                SELECT pg_advisory_xact_lock(hashtextextended(
                    concat_ws(chr(31), 'vendor-return', @ACCOUNT::text, @BRANCH::text, @REPORT::text), 0))",
                connection, transaction)
                command.Parameters.AddValue("ACCOUNT", accountId)
                command.Parameters.AddValue("BRANCH", branchId)
                command.Parameters.AddValue("REPORT", number)
                command.ExecuteNonQuery()
            End Using
        Next

        For Each item In unique.OrderBy(Function(value) value.ReportNumber, StringComparer.Ordinal).
                                ThenBy(Function(value) value.Barcode, StringComparer.Ordinal)
            Dim source = ReadSourceItem(connection, transaction, accountId, branchId, item.ReportNumber, item.Barcode)
            RequireVendor(source, vendorCode, vendorName)
            Dim status = Convert.ToString(source("source_status"))
            If Not (status.Equals("Pending", StringComparison.OrdinalIgnoreCase) OrElse
                    status.Equals("Draft", StringComparison.OrdinalIgnoreCase) OrElse
                    status.Equals("Completed", StringComparison.OrdinalIgnoreCase)) Then
                Throw New InvalidOperationException("This RTV product is no longer available to save. Refresh the report list.")
            End If
            If CInt(source("stock_out")) <> item.Quantity OrElse CDec(source("price")) <> item.Price Then
                Throw New InvalidOperationException("The selected RTV quantity or price has changed. Refresh the report list before saving.")
            End If

            Using command As New NpgsqlCommand("
                INSERT INTO stock_receive_rtv_links AS saved
                    (account_id, branch_id, rtv_number, barcode, po_number, stock_out,
                     vendor_code, vendor_name, sku, brand, descriptions, size, price, source_status, saved_at)
                VALUES
                    (@ACCOUNT, @BRANCH, @REPORT, @BARCODE, @PO, @QTY,
                     @VENDORCODE, @VENDORNAME, @SKU, @BRAND, @DESCRIPTION, @SIZE, @PRICE, @STATUS, CURRENT_TIMESTAMP)
                ON CONFLICT (account_id, branch_id, rtv_number, barcode) DO UPDATE
                SET stock_out = EXCLUDED.stock_out, vendor_code = EXCLUDED.vendor_code,
                    vendor_name = EXCLUDED.vendor_name, sku = EXCLUDED.sku, brand = EXCLUDED.brand,
                    descriptions = EXCLUDED.descriptions, size = EXCLUDED.size,
                    price = EXCLUDED.price, source_status = EXCLUDED.source_status, saved_at = EXCLUDED.saved_at
                WHERE saved.po_number = EXCLUDED.po_number", connection, transaction)
                command.Parameters.AddValue("ACCOUNT", accountId)
                command.Parameters.AddValue("BRANCH", branchId)
                command.Parameters.AddValue("REPORT", item.ReportNumber)
                command.Parameters.AddValue("BARCODE", item.Barcode)
                command.Parameters.AddValue("PO", poNumber.Trim())
                command.Parameters.AddValue("QTY", item.Quantity)
                command.Parameters.AddValue("VENDORCODE", source("vendor_code"))
                command.Parameters.AddValue("VENDORNAME", source("vendor_name"))
                command.Parameters.AddValue("SKU", source("sku"))
                command.Parameters.AddValue("BRAND", source("brand"))
                command.Parameters.AddValue("DESCRIPTION", source("descriptions"))
                command.Parameters.AddValue("SIZE", source("size"))
                command.Parameters.AddValue("PRICE", source("price"))
                command.Parameters.AddValue("STATUS", source("source_status"))
                If command.ExecuteNonQuery() <> 1 Then
                    Throw New InvalidOperationException("This RTV product has already been saved to another purchase order. Refresh the report list.")
                End If
            End Using
        Next
    End Sub

    Public Function LoadLinks(connection As NpgsqlConnection, poNumber As String,
                              accountId As String, branchId As String) As DataTable
        ValidateScope(poNumber, accountId, branchId)
        Using command As New NpgsqlCommand("
            SELECT saved.*,
                   COALESCE((SELECT SUM(COALESCE(inventory.available, 0))
                             FROM inventory_information inventory
                             WHERE inventory.account_id = saved.account_id
                               AND inventory.branch_id = saved.branch_id
                               AND trim(inventory.barcode) = saved.barcode), 0) AS current_stock
            FROM stock_receive_rtv_links saved
            WHERE saved.po_number = @PO AND saved.account_id = @ACCOUNT AND saved.branch_id = @BRANCH
            ORDER BY saved.saved_at, saved.rtv_number, saved.barcode", connection)
            command.Parameters.AddValue("PO", poNumber.Trim())
            command.Parameters.AddValue("ACCOUNT", accountId)
            command.Parameters.AddValue("BRANCH", branchId)
            Return ReadTable(command)
        End Using
    End Function

    Private Sub LockPurchaseOrder(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                                  poNumber As String, accountId As String, branchId As String,
                                  vendorCode As String, vendorName As String)
        Using command As New NpgsqlCommand("
            SELECT id, trim(COALESCE(status, '')) AS status,
                   trim(COALESCE(vendor_code, '')) AS vendor_code,
                   trim(COALESCE(vendor_name, '')) AS vendor_name
            FROM sto_data
            WHERE po_number = @PO AND account_id = @ACCOUNT AND branch_id = @BRANCH
            ORDER BY id FOR UPDATE", connection, transaction)
            command.Parameters.AddValue("PO", poNumber)
            command.Parameters.AddValue("ACCOUNT", accountId)
            command.Parameters.AddValue("BRANCH", branchId)
            Dim table = ReadTable(command)
            If table.Rows.Count = 0 Then Throw New InvalidOperationException("The purchase order was not found in your branch.")
            If table.Rows.Count <> 1 Then Throw New InvalidOperationException("Duplicate purchase order records were found. Contact support to check them.")
            Dim header = table.Rows(0)
            Dim status = CStr(header("status"))
            If Not (status.Equals("Pending", StringComparison.OrdinalIgnoreCase) OrElse
                    status.Equals("Order Placed", StringComparison.OrdinalIgnoreCase) OrElse
                    status.Equals("Received", StringComparison.OrdinalIgnoreCase)) Then
                Throw New InvalidOperationException("This purchase order is closed for saving RTV quantities.")
            End If
            RequireVendor(header, vendorCode, vendorName)
        End Using
    End Sub

    Private Function ReadSourceItem(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                                    accountId As String, branchId As String,
                                    reportNumber As String, barcode As String) As DataRow
        Using command As New NpgsqlCommand("
            SELECT id, COALESCE(return_item, 0) AS stock_out, COALESCE(price, 0) AS price,
                   trim(COALESCE(vendor_code, '')) AS vendor_code,
                   trim(COALESCE(vendor_name, '')) AS vendor_name,
                   trim(COALESCE(sku, '')) AS sku, COALESCE(brand, '') AS brand,
                   COALESCE(descriptions, '') AS descriptions, COALESCE(size, '') AS size,
                   trim(COALESCE(status, '')) AS source_status
            FROM rtv_information
            WHERE po_number = @REPORT AND trim(barcode) = @BARCODE
              AND account_id = @ACCOUNT AND branch_id = @BRANCH
            ORDER BY id FOR UPDATE", connection, transaction)
            command.Parameters.AddValue("REPORT", reportNumber)
            command.Parameters.AddValue("BARCODE", barcode)
            command.Parameters.AddValue("ACCOUNT", accountId)
            command.Parameters.AddValue("BRANCH", branchId)
            Dim table = ReadTable(command)
            If table.Rows.Count = 0 Then Throw New InvalidOperationException("The selected RTV product was not found in your branch. Refresh the report list.")
            If table.Rows.Count <> 1 Then Throw New InvalidOperationException("This RTV contains duplicate product lines. Contact support to check the report before saving.")
            Return table.Rows(0)
        End Using
    End Function

    Private Sub RequireVendor(row As DataRow, vendorCode As String, vendorName As String)
        Dim expectedCode = If(vendorCode, "").Trim()
        Dim actualCode = Convert.ToString(row("vendor_code")).Trim()
        Dim matches As Boolean
        If expectedCode.Length > 0 Then
            matches = actualCode.Equals(expectedCode, StringComparison.OrdinalIgnoreCase)
        Else
            matches = actualCode.Length = 0 AndAlso Convert.ToString(row("vendor_name")).Trim().
                Equals(If(vendorName, "").Trim(), StringComparison.OrdinalIgnoreCase)
        End If
        If Not matches Then Throw New InvalidOperationException("The purchase order and selected RTV products must belong to the same vendor or supplier.")
    End Sub

    Private Sub ValidateScope(poNumber As String, accountId As String, branchId As String)
        If String.IsNullOrWhiteSpace(poNumber) OrElse poNumber.Trim().Length > 15 OrElse
            String.IsNullOrWhiteSpace(accountId) OrElse String.IsNullOrWhiteSpace(branchId) Then
            Throw New InvalidOperationException("A valid purchase order, account, and branch are required to save or load RTV quantities.")
        End If
    End Sub

    Private Function ReadTable(command As NpgsqlCommand) As DataTable
        Dim table As New DataTable()
        Using reader = command.ExecuteReader()
            table.Load(reader)
        End Using
        Return table
    End Function
End Module