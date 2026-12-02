Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Data
Imports System.Linq
Imports Npgsql

Public Class VendorReturnItem
    Public Property Barcode As String
    Public Property Quantity As Integer
    Public Property Reason As String
    Public Property Price As Decimal
End Class

Public Module ReturnToVendorReports
    Public Sub SaveDraft(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                         reportNumber As String, accountId As String, branchId As String,
                         vendorCode As String, vendorName As String,
                         items As IEnumerable(Of VendorReturnItem))
        ValidateScope(reportNumber, accountId, branchId, vendorCode, vendorName)
        If items Is Nothing Then Throw New ArgumentNullException(NameOf(items))
        Dim returns = items.ToList()
        If returns.Count = 0 OrElse returns.Any(Function(item) item Is Nothing) Then
            Throw New InvalidOperationException("Add at least one product to the return report.")
        End If
        For Each item In returns
            If String.IsNullOrWhiteSpace(item.Barcode) OrElse item.Quantity <= 0 OrElse item.Price < 0D Then
                Throw New InvalidOperationException("Each returned product needs a barcode, positive Stock Out quantity, and valid price.")
            End If
            If If(item.Reason, "").Length > 255 Then
                Throw New InvalidOperationException("The return reason must be 255 characters or fewer.")
            End If
        Next

        Dim merged As New List(Of VendorReturnItem)()
        For Each group In returns.GroupBy(Function(item) item.Barcode.Trim(), StringComparer.Ordinal)
            If group.Select(Function(item) item.Price).Distinct().Count() <> 1 Then
                Throw New InvalidOperationException("Barcode " & group.Key & " has different prices. Use separate return reports for those prices.")
            End If
            Dim quantity = group.Sum(Function(item) CLng(item.Quantity))
            If quantity > Integer.MaxValue Then Throw New InvalidOperationException("Stock Out quantity is too large for barcode " & group.Key & ".")
            Dim reason = String.Join(" | ", group.Select(Function(item) If(item.Reason, "").Trim()).Where(Function(value) value.Length > 0).Distinct())
            If reason.Length > 255 Then Throw New InvalidOperationException("The combined return reason must be 255 characters or fewer.")
            merged.Add(New VendorReturnItem With {
                .Barcode = group.Key,
                .Quantity = CInt(quantity),
                .Price = group.First().Price,
                .Reason = reason
            })
        Next
        returns = merged

        LockReport(connection, transaction, reportNumber, accountId, branchId)
        Dim existing = ReadReportForUpdate(connection, transaction, reportNumber, accountId, branchId)
        ValidatePendingReport(existing, vendorCode, vendorName)

        ' The legacy header table has no automatic ID allocator.
        Using gate As New NpgsqlCommand("LOCK TABLE rtv_data IN SHARE ROW EXCLUSIVE MODE", connection, transaction)
            gate.ExecuteNonQuery()
        End Using
        Using header As New NpgsqlCommand("
            INSERT INTO rtv_data (id, transaction_id, request_date, prepared_by)
            SELECT (SELECT coalesce(max(id), 0) + 1 FROM rtv_data), @number, now(), @creator
            WHERE NOT EXISTS (SELECT 1 FROM rtv_data WHERE trim(transaction_id) = @number)", connection, transaction)
            header.Parameters.AddValue("number", reportNumber.Trim())
            header.Parameters.AddValue("creator", Login.LoggedInUsername)
            header.ExecuteNonQuery()
        End Using

        Dim products As New Dictionary(Of String, DataRow)(StringComparer.Ordinal)
        For Each group In returns.GroupBy(Function(item) item.Barcode.Trim(), StringComparer.Ordinal).OrderBy(Function(value) value.Key, StringComparer.Ordinal)
            Dim inventory = ReadInventory(connection, transaction, accountId, branchId, group.Key)
            RequireVendor(inventory, vendorCode, vendorName, "vendor_code", "vendor")
            Dim stock = If(inventory.IsNull("available"), 0, CInt(inventory("available")))
            Dim quantity = group.Sum(Function(item) CLng(item.Quantity))
            If quantity > stock Then Throw New InvalidOperationException("Insufficient stock for barcode " & group.Key & ".")
            products.Add(group.Key, inventory)
        Next

        Using delete As New NpgsqlCommand("
            DELETE FROM rtv_information
            WHERE po_number = @REPORT AND account_id = @ACCOUNT AND branch_id = @BRANCH", connection, transaction)
            AddScope(delete, reportNumber, accountId, branchId)
            delete.ExecuteNonQuery()
        End Using

        For Each item In returns
            Dim barcode = item.Barcode.Trim()
            Dim inventory = products(barcode)
            Using insert As New NpgsqlCommand("
                INSERT INTO rtv_information
                    (po_number, account_id, branch_id, barcode, sku, brand, descriptions, size, price,
                     order_qty, return_item, total, remarks, vendor_code, vendor_name, status)
                VALUES
                    (@REPORT, @ACCOUNT, @BRANCH, @BARCODE, @SKU, @BRAND, @DESCRIPTION, @SIZE, @PRICE,
                     @QTY, @QTY, @TOTAL, @REASON, @VENDORCODE, @VENDORNAME, 'Pending')", connection, transaction)
                AddScope(insert, reportNumber, accountId, branchId)
                insert.Parameters.AddValue("BARCODE", barcode)
                insert.Parameters.AddValue("SKU", inventory("sku"))
                insert.Parameters.AddValue("BRAND", inventory("brand"))
                insert.Parameters.AddValue("DESCRIPTION", inventory("descriptions"))
                insert.Parameters.AddValue("SIZE", inventory("size"))
                insert.Parameters.AddValue("PRICE", item.Price)
                insert.Parameters.AddValue("QTY", item.Quantity)
                insert.Parameters.AddValue("TOTAL", item.Quantity * item.Price)
                insert.Parameters.AddValue("REASON", If(item.Reason, "").Trim())
                insert.Parameters.AddValue("VENDORCODE", If(vendorCode, "").Trim())
                insert.Parameters.AddValue("VENDORNAME", If(vendorName, "").Trim())
                insert.ExecuteNonQuery()
            End Using
        Next
    End Sub

    Public Sub SubmitReport(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                            reportNumber As String, accountId As String, branchId As String,
                            vendorCode As String, vendorName As String,
                            Optional expectedItems As IEnumerable(Of VendorReturnItem) = Nothing)
        ValidateScope(reportNumber, accountId, branchId, vendorCode, vendorName)
        LockReport(connection, transaction, reportNumber, accountId, branchId)
        Dim lines = ReadReportForUpdate(connection, transaction, reportNumber, accountId, branchId)
        If lines.Rows.Count = 0 Then Throw New InvalidOperationException("Save the return report before submitting it.")
        ValidatePendingReport(lines, vendorCode, vendorName)
        If expectedItems IsNot Nothing Then
            Dim expected = expectedItems.ToList()
            If expected.Count = 0 OrElse expected.Any(Function(item) item Is Nothing OrElse
                String.IsNullOrWhiteSpace(item.Barcode) OrElse item.Quantity <= 0 OrElse item.Price < 0D) Then
                Throw New InvalidOperationException("Review the Stock Out quantities before submitting.")
            End If
            Dim expectedByBarcode = expected.GroupBy(Function(item) item.Barcode.Trim(), StringComparer.Ordinal).
                ToDictionary(Function(group) group.Key,
                             Function(group) Tuple.Create(group.Sum(Function(item) CLng(item.Quantity)), group.Sum(Function(item) item.Quantity * item.Price)),
                             StringComparer.Ordinal)
            Dim savedByBarcode = lines.Rows.Cast(Of DataRow)().GroupBy(Function(line) Convert.ToString(line("barcode")).Trim(), StringComparer.Ordinal).
                ToDictionary(Function(group) group.Key,
                             Function(group) Tuple.Create(group.Sum(Function(line) If(line.IsNull("return_item"), 0L, CLng(line("return_item")))),
                                                          group.Sum(Function(line) If(line.IsNull("return_item"), 0D, CDec(line("return_item"))) *
                                                                                  If(line.IsNull("price"), 0D, CDec(line("price"))))),
                             StringComparer.Ordinal)
            If expectedByBarcode.Count <> savedByBarcode.Count OrElse
                expectedByBarcode.Any(Function(pair) Not savedByBarcode.ContainsKey(pair.Key) OrElse
                    pair.Value.Item1 <> savedByBarcode(pair.Key).Item1 OrElse
                    pair.Value.Item2 <> savedByBarcode(pair.Key).Item2) Then
                Throw New InvalidOperationException("The return quantities or prices have changed. Save and review the return report before submitting.")
            End If
        End If

        For Each group In lines.Rows.Cast(Of DataRow)().GroupBy(Function(line) Convert.ToString(line("barcode")).Trim(), StringComparer.Ordinal).OrderBy(Function(value) value.Key, StringComparer.Ordinal)
            If String.IsNullOrWhiteSpace(group.Key) OrElse
                group.Any(Function(line) line.IsNull("return_item") OrElse CInt(line("return_item")) <= 0) Then
                Throw New InvalidOperationException("Each product in the report must have a positive Stock Out quantity.")
            End If
            Dim inventory = ReadInventory(connection, transaction, accountId, branchId, group.Key)
            RequireVendor(inventory, vendorCode, vendorName, "vendor_code", "vendor")
            Dim stock = If(inventory.IsNull("available"), 0, CInt(inventory("available")))
            Dim quantity = group.Sum(Function(line) CLng(line("return_item")))
            If quantity > stock Then Throw New InvalidOperationException("Insufficient stock for barcode " & group.Key & ".")

            Using update As New NpgsqlCommand("
                UPDATE inventory_information
                SET available = COALESCE(available, 0) - @QTY,
                    availability = CASE WHEN COALESCE(available, 0) - @QTY > 0 THEN 'Available' ELSE 'Out of Stock' END,
                    total = (COALESCE(available, 0) - @QTY)::numeric * COALESCE(price, 0)
                WHERE id = @ID AND account_id = @ACCOUNT AND branch_id = @BRANCH
                  AND COALESCE(available, 0) >= @QTY", connection, transaction)
                update.Parameters.AddValue("QTY", CInt(quantity))
                update.Parameters.AddValue("ID", CInt(inventory("id")))
                update.Parameters.AddValue("ACCOUNT", accountId)
                update.Parameters.AddValue("BRANCH", branchId)
                If update.ExecuteNonQuery() <> 1 Then
                    Throw New InvalidOperationException("The stock record changed. Review the return report before submitting again.")
                End If
            End Using
        Next

        Using complete As New NpgsqlCommand("
            UPDATE rtv_information SET status = 'Completed'
            WHERE po_number = @REPORT AND account_id = @ACCOUNT AND branch_id = @BRANCH
              AND lower(trim(status)) IN ('pending', 'draft')", connection, transaction)
            AddScope(complete, reportNumber, accountId, branchId)
            If complete.ExecuteNonQuery() <> lines.Rows.Count Then
                Throw New InvalidOperationException("The return report changed before submission.")
            End If
        End Using
    End Sub

    Public Function LoadReports(connection As NpgsqlConnection, accountId As String, branchId As String,
                                Optional vendorCode As String = Nothing, Optional vendorName As String = Nothing) As DataTable
        If String.IsNullOrWhiteSpace(accountId) OrElse String.IsNullOrWhiteSpace(branchId) Then
            Throw New InvalidOperationException("Missing account or branch information.")
        End If
        Dim sql As String = "
            SELECT trim(po_number) AS rtv_number, trim(COALESCE(vendor_code, '')) AS vendor_code,
                   trim(COALESCE(vendor_name, '')) AS vendor_name,
                   COUNT(*) AS item_count, SUM(COALESCE(return_item, 0)) AS stock_out,
                   SUM(COALESCE(total, 0)) AS total,
                   CASE WHEN bool_and(lower(trim(status)) = 'completed') THEN 'Completed'
                        WHEN bool_and(lower(trim(status)) IN ('pending', 'draft')) THEN 'Pending'
                        ELSE 'Mixed' END AS status
            FROM rtv_information
            WHERE account_id = @ACCOUNT AND branch_id = @BRANCH"
        Dim filterVendor = Not String.IsNullOrWhiteSpace(vendorCode) OrElse Not String.IsNullOrWhiteSpace(vendorName)
        If filterVendor Then sql &= VendorFilterSql()
        sql &= "
            GROUP BY po_number, trim(COALESCE(vendor_code, '')), trim(COALESCE(vendor_name, ''))
            ORDER BY trim(po_number) DESC"
        Using command As New NpgsqlCommand(sql, connection)
            command.Parameters.AddValue("ACCOUNT", accountId)
            command.Parameters.AddValue("BRANCH", branchId)
            If filterVendor Then AddVendor(command, vendorCode, vendorName)
            Return ReadTable(command)
        End Using
    End Function

    Public Function FindInventoryProductForReturn(connection As NpgsqlConnection,
                                                   accountId As String, branchId As String,
                                                   vendorCode As String, vendorName As String,
                                                   searchCode As String,
                                                   Optional requireAvailableStock As Boolean = True,
                                                   Optional inferVendor As Boolean = False) As DataRow
        If String.IsNullOrWhiteSpace(accountId) OrElse String.IsNullOrWhiteSpace(branchId) Then
            Throw New InvalidOperationException("Missing account or branch information. Sign in again before adding a returned product.")
        End If
        If Not inferVendor AndAlso String.IsNullOrWhiteSpace(vendorCode) AndAlso String.IsNullOrWhiteSpace(vendorName) Then
            Throw New InvalidOperationException("Select a vendor or supplier before adding a returned product.")
        End If
        If String.IsNullOrWhiteSpace(searchCode) Then
            Throw New InvalidOperationException("Enter or scan the product's barcode or SKU.")
        End If

        Using command As New NpgsqlCommand("
            WITH matches AS (
                SELECT id, trim(barcode) AS barcode, trim(sku) AS sku, brand, descriptions, size,
                       COALESCE(price, 0) AS price, COALESCE(available, 0) AS available,
                       vendor_code, vendor,
                       CASE WHEN trim(barcode) = @CODE THEN 0 ELSE 1 END AS match_priority
                FROM inventory_information
                WHERE account_id = @ACCOUNT AND branch_id = @BRANCH
                  AND (trim(barcode) = @CODE OR trim(sku) = @CODE)
            )
            SELECT id, barcode, sku, brand, descriptions, size, price, available, vendor_code, vendor
            FROM matches
            WHERE match_priority = (SELECT MIN(match_priority) FROM matches)
            ORDER BY id", connection)
            command.Parameters.AddValue("ACCOUNT", accountId)
            command.Parameters.AddValue("BRANCH", branchId)
            command.Parameters.AddValue("CODE", searchCode.Trim())
            Dim table = ReadTable(command)
            If table.Rows.Count = 0 Then
                Throw New InvalidOperationException("No product matches barcode or SKU " & searchCode.Trim() & " in your branch inventory.")
            End If
            If table.Rows.Count <> 1 Then
                Throw New InvalidOperationException("More than one inventory product matches barcode or SKU " & searchCode.Trim() & ". Use a unique barcode or contact support to correct duplicate stock records.")
            End If

            Dim product = table.Rows(0)
            If inferVendor Then
                If String.IsNullOrWhiteSpace(Convert.ToString(product("vendor_code"))) AndAlso
                   String.IsNullOrWhiteSpace(Convert.ToString(product("vendor"))) Then
                    Throw New InvalidOperationException("This product has no vendor assigned in branch inventory.")
                End If
            Else
                RequireVendor(product, vendorCode, vendorName, "vendor_code", "vendor")
            End If
            If String.IsNullOrWhiteSpace(Convert.ToString(product("barcode"))) Then
                Throw New InvalidOperationException("This inventory product needs a barcode before it can be added for Stock Out.")
            End If
            If requireAvailableStock AndAlso Convert.ToInt32(product("available")) <= 0 Then
                Throw New InvalidOperationException("Product " & Convert.ToString(product("barcode")) & " has no available stock to return.")
            End If
            Return product
        End Using
    End Function

    Public Function LoadProductReports(connection As NpgsqlConnection, accountId As String, branchId As String,
                                       Optional vendorCode As String = Nothing, Optional vendorName As String = Nothing,
                                       Optional excludeLinkedProducts As Boolean = False) As DataTable
        If String.IsNullOrWhiteSpace(accountId) OrElse String.IsNullOrWhiteSpace(branchId) Then
            Throw New InvalidOperationException("Missing account or branch information.")
        End If

        Dim sql As String = "
            SELECT r.id, trim(r.po_number) AS rtv_number, trim(r.barcode) AS barcode, trim(r.sku) AS sku,
                   r.brand, r.descriptions, r.size, r.return_item AS stock_out, r.price, r.total, r.remarks,
                   trim(r.vendor_code) AS vendor_code, trim(r.vendor_name) AS vendor_name, r.status,
                   coalesce((SELECT nullif(trim(u.full_name), '') FROM user_accounts u WHERE u.account_id = r.account_id AND u.username = trim(d.prepared_by) ORDER BY (u.branch_id = r.branch_id) DESC NULLS LAST, u.id LIMIT 1), nullif(trim(d.prepared_by), ''), 'Unknown') AS prepared_by, d.request_date
            FROM rtv_information r
            LEFT JOIN rtv_data d ON trim(d.transaction_id) = trim(r.po_number)
            WHERE r.account_id = @ACCOUNT AND r.branch_id = @BRANCH"
        Dim filterVendor = Not String.IsNullOrWhiteSpace(vendorCode) OrElse Not String.IsNullOrWhiteSpace(vendorName)
        If filterVendor Then sql &= VendorFilterSql()
        If excludeLinkedProducts Then
            sql &= "
                AND NOT EXISTS (
                    SELECT 1 FROM stock_receive_rtv_links saved
                    WHERE saved.account_id = r.account_id AND saved.branch_id = r.branch_id
                      AND saved.rtv_number = trim(r.po_number) AND saved.barcode = trim(r.barcode))"
        End If
        sql &= " ORDER BY trim(r.po_number) DESC, r.descriptions, r.id"

        Using command As New NpgsqlCommand(sql, connection)
            command.Parameters.AddValue("ACCOUNT", accountId)
            command.Parameters.AddValue("BRANCH", branchId)
            If filterVendor Then AddVendor(command, vendorCode, vendorName)
            Return ReadTable(command)
        End Using
    End Function
    Public Function LoadReportItems(connection As NpgsqlConnection, reportNumber As String,
                                    accountId As String, branchId As String,
                                    vendorCode As String, vendorName As String) As DataTable
        ValidateScope(reportNumber, accountId, branchId, vendorCode, vendorName)
        Using command As New NpgsqlCommand("
            SELECT id, trim(po_number) AS rtv_number, trim(barcode) AS barcode, trim(sku) AS sku,
                   brand, descriptions, size, return_item AS stock_out, price, total, remarks,
                   trim(vendor_code) AS vendor_code, trim(vendor_name) AS vendor_name, status
            FROM rtv_information
            WHERE po_number = @REPORT AND account_id = @ACCOUNT AND branch_id = @BRANCH" &
            VendorFilterSql() & " ORDER BY descriptions, id", connection)
            AddScope(command, reportNumber, accountId, branchId)
            AddVendor(command, vendorCode, vendorName)
            Return ReadTable(command)
        End Using
    End Function

    Private Sub ValidateScope(reportNumber As String, accountId As String, branchId As String,
                              vendorCode As String, vendorName As String)
        If String.IsNullOrWhiteSpace(reportNumber) OrElse reportNumber.Trim().Length > 50 OrElse
            String.IsNullOrWhiteSpace(accountId) OrElse String.IsNullOrWhiteSpace(branchId) Then
            Throw New InvalidOperationException("A report number, account, and branch are required.")
        End If
        If String.IsNullOrWhiteSpace(vendorCode) AndAlso String.IsNullOrWhiteSpace(vendorName) Then
            Throw New InvalidOperationException("Select a vendor or supplier for the return report.")
        End If
    End Sub

    Private Sub LockReport(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                           reportNumber As String, accountId As String, branchId As String)
        Using command As New NpgsqlCommand("
            SELECT pg_advisory_xact_lock(hashtextextended(
                concat_ws(chr(31), 'vendor-return', @ACCOUNT::text, @BRANCH::text, @REPORT::text), 0))",
            connection, transaction)
            AddScope(command, reportNumber.Trim(), accountId, branchId)
            command.ExecuteNonQuery()
        End Using
    End Sub

    Private Function ReadReportForUpdate(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                                         reportNumber As String, accountId As String, branchId As String) As DataTable
        Using command As New NpgsqlCommand("
            SELECT id, barcode, return_item, price, vendor_code, vendor_name, status
            FROM rtv_information
            WHERE po_number = @REPORT AND account_id = @ACCOUNT AND branch_id = @BRANCH
            ORDER BY barcode, id FOR UPDATE", connection, transaction)
            AddScope(command, reportNumber, accountId, branchId)
            Return ReadTable(command)
        End Using
    End Function

    Private Function ReadInventory(connection As NpgsqlConnection, transaction As NpgsqlTransaction,
                                   accountId As String, branchId As String, barcode As String) As DataRow
        Using command As New NpgsqlCommand("
            SELECT id, sku, brand, descriptions, size, available, vendor_code, vendor
            FROM inventory_information
            WHERE account_id = @ACCOUNT AND branch_id = @BRANCH AND barcode = @BARCODE
            ORDER BY id FOR UPDATE", connection, transaction)
            command.Parameters.AddValue("ACCOUNT", accountId)
            command.Parameters.AddValue("BRANCH", branchId)
            command.Parameters.AddValue("BARCODE", barcode)
            Dim table = ReadTable(command)
            If table.Rows.Count = 0 Then Throw New InvalidOperationException("Product " & barcode & " was not found in your branch inventory.")
            If table.Rows.Count <> 1 Then Throw New InvalidOperationException("Duplicate stock records found for barcode " & barcode & ". Contact support.")
            Return table.Rows(0)
        End Using
    End Function

    Private Sub ValidatePendingReport(lines As DataTable, vendorCode As String, vendorName As String)
        For Each line As DataRow In lines.Rows
            Dim status = Convert.ToString(line("status")).Trim()
            If Not (status.Equals("Pending", StringComparison.OrdinalIgnoreCase) OrElse status.Equals("Draft", StringComparison.OrdinalIgnoreCase)) Then
                Throw New InvalidOperationException("This return report has already been submitted or closed.")
            End If
            RequireVendor(line, vendorCode, vendorName, "vendor_code", "vendor_name")
        Next
    End Sub

    Private Sub RequireVendor(row As DataRow, vendorCode As String, vendorName As String,
                              codeColumn As String, nameColumn As String)
        Dim actualCode = Convert.ToString(row(codeColumn)).Trim()
        Dim actualName = Convert.ToString(row(nameColumn)).Trim()
        Dim requestedCode = If(vendorCode, "").Trim()
        Dim matches As Boolean
        If requestedCode.Length > 0 Then
            matches = actualCode.Equals(requestedCode, StringComparison.OrdinalIgnoreCase)
        Else
            matches = actualCode.Length = 0 AndAlso actualName.Equals(If(vendorName, "").Trim(), StringComparison.OrdinalIgnoreCase)
        End If
        If Not matches Then Throw New InvalidOperationException("All returned products must belong to the report's vendor or supplier.")
    End Sub

    Private Function VendorFilterSql() As String
        Return "
            AND ((@VENDORCODE <> '' AND lower(trim(vendor_code)) = lower(@VENDORCODE))
                 OR (@VENDORCODE = '' AND COALESCE(trim(vendor_code), '') = ''
                     AND lower(trim(vendor_name)) = lower(@VENDORNAME)))"
    End Function

    Private Sub AddScope(command As NpgsqlCommand, reportNumber As String, accountId As String, branchId As String)
        command.Parameters.AddValue("REPORT", reportNumber.Trim())
        command.Parameters.AddValue("ACCOUNT", accountId)
        command.Parameters.AddValue("BRANCH", branchId)
    End Sub

    Private Sub AddVendor(command As NpgsqlCommand, vendorCode As String, vendorName As String)
        command.Parameters.AddValue("VENDORCODE", If(vendorCode, "").Trim())
        command.Parameters.AddValue("VENDORNAME", If(vendorName, "").Trim())
    End Sub

    Private Function ReadTable(command As NpgsqlCommand) As DataTable
        Dim table As New DataTable()
        Using reader = command.ExecuteReader()
            table.Load(reader)
        End Using
        Return table
    End Function
End Module
