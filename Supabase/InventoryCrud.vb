Option Strict On

Imports System
Imports System.Data
Imports System.Threading.Tasks
Imports Npgsql
Imports NpgsqlTypes

Public Class InventoryProduct
    Public Property Barcode As String
    Public Property Sku As String
    Public Property Description As String
    Public Property Brand As String
    Public Property Category As String
    Public Property Size As String
    Public Property Unit As String
    Public Property Price As Decimal?
    Public Property VendorCode As String
    Public Property Vendor As String
    Public Property ProductImage As String
End Class

Public Module InventoryCrud
    Public Async Function CreateAsync(accountId As String, product As InventoryProduct) As Task(Of Integer)
        Const sql As String =
            "INSERT INTO codenect.admin_inventory_file
                (account_id, barcode, sku, descriptions, brand, category, size, unit,
                 price, vendor_code, vendor, product_image)
             VALUES
                (@account_id, @barcode, @sku, @descriptions, @brand, @category, @size, @unit,
                 @price, @vendor_code, @vendor, @product_image)
             RETURNING id"

        Using connection = SupabaseConnection.CreateConnection()
            Using command As New NpgsqlCommand(sql, connection)
                AddAccount(command, accountId)
                AddProduct(command, product)
                Await connection.OpenAsync()
                Return CInt(Await command.ExecuteScalarAsync())
            End Using
        End Using
    End Function

    Public Async Function ReadAsync(accountId As String, Optional barcode As String = Nothing) As Task(Of DataTable)
        Dim sql As String =
            "SELECT id, account_id, barcode, sku, descriptions, brand, category, size, unit,
                    price, vendor_code, vendor, product_image, date_added
             FROM codenect.admin_inventory_file
             WHERE account_id = @account_id"
        If barcode IsNot Nothing Then
            sql &= " AND barcode = @barcode"
        End If
        sql &= " ORDER BY barcode"

        Using connection = SupabaseConnection.CreateConnection()
            Using command As New NpgsqlCommand(sql, connection)
                AddAccount(command, accountId)
                If barcode IsNot Nothing Then
                    command.Parameters.AddWithValue("barcode", NpgsqlDbType.Varchar, barcode)
                End If

                Await connection.OpenAsync()
                Using reader = Await command.ExecuteReaderAsync()
                    Dim products As New DataTable()
                    products.Load(reader)
                    Return products
                End Using
            End Using
        End Using
    End Function

    Public Async Function UpdateAsync(accountId As String, id As Integer, product As InventoryProduct) As Task(Of Boolean)
        Const sql As String =
            "UPDATE codenect.admin_inventory_file
             SET barcode = @barcode, sku = @sku, descriptions = @descriptions,
                 brand = @brand, category = @category, size = @size, unit = @unit,
                 price = @price, vendor_code = @vendor_code, vendor = @vendor,
                 product_image = @product_image
             WHERE account_id = @account_id AND id = @id"

        Using connection = SupabaseConnection.CreateConnection()
            Using command As New NpgsqlCommand(sql, connection)
                AddAccount(command, accountId)
                command.Parameters.AddWithValue("id", NpgsqlDbType.Integer, id)
                AddProduct(command, product)
                Await connection.OpenAsync()
                Return (Await command.ExecuteNonQueryAsync()) = 1
            End Using
        End Using
    End Function

    Public Async Function DeleteAsync(accountId As String, id As Integer) As Task(Of Boolean)
        Const sql As String =
            "DELETE FROM codenect.admin_inventory_file WHERE account_id = @account_id AND id = @id"

        Using connection = SupabaseConnection.CreateConnection()
            Using command As New NpgsqlCommand(sql, connection)
                AddAccount(command, accountId)
                command.Parameters.AddWithValue("id", NpgsqlDbType.Integer, id)
                Await connection.OpenAsync()
                Return (Await command.ExecuteNonQueryAsync()) = 1
            End Using
        End Using
    End Function

    Private Sub AddAccount(command As NpgsqlCommand, accountId As String)
        If String.IsNullOrWhiteSpace(accountId) Then
            Throw New ArgumentException("An account ID is required.", NameOf(accountId))
        End If
        command.Parameters.AddWithValue("account_id", NpgsqlDbType.Varchar, accountId)
    End Sub

    Private Sub AddProduct(command As NpgsqlCommand, product As InventoryProduct)
        If product Is Nothing Then Throw New ArgumentNullException(NameOf(product))

        AddText(command, "barcode", product.Barcode)
        AddText(command, "sku", product.Sku)
        AddText(command, "descriptions", product.Description)
        AddText(command, "brand", product.Brand)
        AddText(command, "category", product.Category)
        AddText(command, "size", product.Size)
        AddText(command, "unit", product.Unit)
        command.Parameters.AddWithValue("price", NpgsqlDbType.Numeric, If(CObj(product.Price), DBNull.Value))
        AddText(command, "vendor_code", product.VendorCode)
        AddText(command, "vendor", product.Vendor)
        AddText(command, "product_image", product.ProductImage)
    End Sub

    Private Sub AddText(command As NpgsqlCommand, name As String, value As String)
        command.Parameters.AddWithValue(name, NpgsqlDbType.Varchar, If(CObj(value), DBNull.Value))
    End Sub
End Module
