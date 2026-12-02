Option Strict On

Imports System.Collections.Generic
Imports System.Data
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms
Imports Npgsql

Public Class frmReturnToVendor
    Public Property AccountId As String
    Public Property BranchId As String
    Public Property SelectedRTVNumber As String

    Private selectedSupplier As SupplierChoice
    Private reportNumber As String = ""
    Private sourceReason As String = ""
    Private isLoading As Boolean
    Private isDirty As Boolean
    Private isSaved As Boolean
    Private isComplete As Boolean

    Private Class SupplierChoice
        Public Property Code As String
        Public Property Name As String
        Public ReadOnly Property DisplayName As String
            Get
                Return If(Name.Length = 0, Code, Name)
            End Get
        End Property
    End Class

    Private Sub frmReturnToVendor_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        AccountId = If(AccountId, DBConnection.CurrentUserAccountID).Trim()
        BranchId = If(BranchId, DBConnection.CurrentUserBranchID).Trim()
        btnNewReturn.CausesValidation = False
        btnLoadReport.CausesValidation = False
        btnViewReports.CausesValidation = False
        ConfigureGrid()
        Try
            RequireScope()
            If String.IsNullOrWhiteSpace(SelectedRTVNumber) Then
                StartNewReturn()
            Else
                Using connection = DBConnection.CreateConnection()
                    connection.Open()
                    LoadSavedReturn(connection, SelectedRTVNumber.Trim())
                End Using
            End If
        Catch ex As Exception
            isComplete = True
            UpdateState()
            ShowError(ex.Message)
        End Try
    End Sub

    Private Function HasReturnPermission() As Boolean
        Dim role = frmDashboard.ResolveRole(DBConnection.CurrentUserType)
        Return role = "Receiving Department Unit"
    End Function

    Private Sub RequireScope()
        If String.IsNullOrWhiteSpace(AccountId) OrElse String.IsNullOrWhiteSpace(BranchId) Then
            Throw New InvalidOperationException("Missing account or branch information. Please sign in again.")
        End If
        If Not HasReturnPermission() Then
            Throw New InvalidOperationException("Your role can view RTV reports but cannot create or submit returns.")
        End If
    End Sub

    Private Sub ConfigureGrid()
        With dgvReturnItems
            .CancelEdit()
            .Rows.Clear()
            .Columns.Clear()
            .ReadOnly = False
            .AutoGenerateColumns = False
            .AllowUserToAddRows = False
            .AllowUserToDeleteRows = False
            .MultiSelect = False
            .SelectionMode = DataGridViewSelectionMode.CellSelect
            .EditMode = DataGridViewEditMode.EditOnEnter
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            .AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
            .RowTemplate.MinimumHeight = 42
            .RowTemplate.Height = 42
        End With
        AddColumn("BARCODE", "Barcode", 100, 9)
        AddColumn("SKU", "SKU", 75, 6)
        AddColumn("BRAND", "Brand", 95, 8)
        AddColumn("DESCRIPTION", "Product Name", 200, 23)
        AddColumn("SIZE", "Size", 75, 7)
        AddColumn("CURRENT_STOCK", "Current Stock", 95, 8, "N0")
        AddColumn("STOCK_OUT", "Stock Out", 95, 8, "N0")
        AddColumn("PRICE", "Price / Case or Box", 130, 11, "N2")
        AddColumn("TOTAL", "Return Total", 115, 10, "N2")
        AddColumn("REASON", "Reason", 160, 17)
        dgvReturnItems.Columns.Add(New DataGridViewButtonColumn With {
            .Name = "REMOVE", .HeaderText = "Action", .Text = "Remove",
            .UseColumnTextForButtonValue = True, .MinimumWidth = 95, .FillWeight = 8
        })
        With dgvReturnItems.Columns("STOCK_OUT")
            .ReadOnly = False
            .ValueType = GetType(Integer)
            .DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            .ToolTipText = "Enter a positive whole number up to current branch stock."
        End With
        dgvReturnItems.Columns("REASON").ReadOnly = False
        DirectCast(dgvReturnItems.Columns("REASON"), DataGridViewTextBoxColumn).MaxInputLength = 255
        dgvReturnItems.Columns("DESCRIPTION").DefaultCellStyle.WrapMode = DataGridViewTriState.True
        dgvReturnItems.Columns("REASON").DefaultCellStyle.WrapMode = DataGridViewTriState.True
    End Sub

    Private Sub AddColumn(name As String, caption As String, minimum As Integer, weight As Single,
                          Optional format As String = Nothing)
        Dim column As New DataGridViewTextBoxColumn With {
            .Name = name, .HeaderText = caption, .ReadOnly = True,
            .MinimumWidth = minimum, .FillWeight = weight
        }
        If format IsNot Nothing Then
            column.DefaultCellStyle.Format = format
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        End If
        dgvReturnItems.Columns.Add(column)
    End Sub

    Private Function CurrentSupplier() As SupplierChoice
        If selectedSupplier Is Nothing Then Throw New InvalidOperationException("Add a product to identify its vendor.")
        Return selectedSupplier
    End Function

    Private Sub StartNewReturn()
        RequireScope()
        isLoading = True
        Try
            ConfigureGrid()
            reportNumber = "RTV-" & DateTime.Now.ToString("yyyyMMddHHmmss") & "-" & Guid.NewGuid().ToString("N").Substring(0, 12)
            sourceReason = ""
            isComplete = False
            isSaved = False
            isDirty = False
            SelectedRTVNumber = Nothing
            selectedSupplier = Nothing
            txtBarcode.Clear()
            txtReportNumber.Clear()
            lblRTVNumber.Text = "RTV Number: " & reportNumber
            lblStatus.Text = "Status: New"
        Finally
            isLoading = False
        End Try
        ShowInfo("Scan or enter a barcode / SKU and press Enter. The first product sets the vendor.")
        UpdateState()
    End Sub

    Private Sub AddProductForReturn(connection As NpgsqlConnection, code As String)
        RequireScope()
        If isComplete Then Throw New InvalidOperationException("This return is completed and cannot be edited.")
        If String.IsNullOrWhiteSpace(code) Then Return
        If Not dgvReturnItems.EndEdit() OrElse Not Validate() Then Return
        Dim supplier = selectedSupplier
        Dim product = ReturnToVendorReports.FindInventoryProductForReturn(connection, AccountId, BranchId,
            supplier?.Code, supplier?.Name, code.Trim(), inferVendor:=supplier Is Nothing)
        If supplier Is Nothing Then
            supplier = New SupplierChoice With {
                .Code = Convert.ToString(product("vendor_code")).Trim(),
                .Name = Convert.ToString(product("vendor")).Trim()
            }
        End If
        Dim barcode = Convert.ToString(product("barcode")).Trim()
        Dim available = CInt(product("available"))
        Dim row = dgvReturnItems.Rows.Cast(Of DataGridViewRow)().FirstOrDefault(
            Function(item) Convert.ToString(item.Cells("BARCODE").Value) = barcode)
        If row IsNot Nothing Then
            Dim quantity = CInt(row.Cells("STOCK_OUT").Value)
            If CLng(quantity) + 1 > available Then Throw New InvalidOperationException("Stock Out would exceed current stock for " & barcode & ".")
            row.Cells("CURRENT_STOCK").Value = available
            row.Cells("STOCK_OUT").Value = quantity + 1
        Else
            Dim index = dgvReturnItems.Rows.Add(barcode, product("sku"), product("brand"), product("descriptions"),
                product("size"), available, 1, product("price"), product("price"), sourceReason, "Remove")
            row = dgvReturnItems.Rows(index)
            PreserveSourceReason(row)
        End If
        selectedSupplier = supplier
        MarkDirty()
        txtBarcode.Clear()
        dgvReturnItems.CurrentCell = row.Cells("STOCK_OUT")
        ShowInfo("Product added. Edit Stock Out and the reason, then save the draft.")
    End Sub

    Private Sub LoadSavedReturn(connection As NpgsqlConnection, number As String)
        RequireScope()
        If String.IsNullOrWhiteSpace(number) OrElse number.Trim().Length > 50 Then
            Throw New InvalidOperationException("Enter a valid RTV number.")
        End If
        Dim headers As New DataTable()
        Using command As New NpgsqlCommand("
            SELECT trim(COALESCE(vendor_code, '')) AS vendor_code,
                   trim(COALESCE(vendor_name, '')) AS vendor_name,
                   CASE WHEN bool_and(lower(trim(status)) = 'completed') THEN 'Completed'
                        WHEN bool_and(lower(trim(status)) IN ('pending', 'draft')) THEN 'Pending'
                        ELSE 'Mixed' END AS status
            FROM rtv_information
            WHERE po_number = @NUMBER AND account_id = @ACCOUNT AND branch_id = @BRANCH
            GROUP BY trim(COALESCE(vendor_code, '')), trim(COALESCE(vendor_name, ''))", connection)
            command.Parameters.AddValue("NUMBER", number.Trim())
            command.Parameters.AddValue("ACCOUNT", AccountId)
            command.Parameters.AddValue("BRANCH", BranchId)
            Using reader = command.ExecuteReader()
                headers.Load(reader)
            End Using
        End Using
        If headers.Rows.Count = 0 Then Throw New InvalidOperationException("This RTV number was not found in your branch.")
        If headers.Rows.Count <> 1 OrElse CStr(headers.Rows(0)("status")) = "Mixed" Then
            Throw New InvalidOperationException("This RTV has inconsistent supplier or status information. Contact support to check the report.")
        End If
        Dim header = headers.Rows(0)
        Dim code = CStr(header("vendor_code"))
        Dim name = CStr(header("vendor_name"))
        Dim items = ReturnToVendorReports.LoadReportItems(connection, number.Trim(), AccountId, BranchId, code, name)
        Dim sourceReasons = items.Rows.Cast(Of DataRow)().Select(Function(item) Convert.ToString(item("remarks"))).
            Where(Function(reason) reason.StartsWith("Return from PO ", StringComparison.Ordinal)).Distinct().ToList()
        If sourceReasons.Count > 1 Then Throw New InvalidOperationException("This RTV contains more than one source purchase order.")
        Dim stock As New Dictionary(Of String, Integer)(StringComparer.Ordinal)
        Dim barcodes = items.Rows.Cast(Of DataRow)().Select(Function(item) CStr(item("barcode"))).Distinct().ToArray()
        Using command As New NpgsqlCommand("
            SELECT barcode, COUNT(*) AS matches, SUM(COALESCE(available, 0)) AS available
            FROM inventory_information
            WHERE account_id = @ACCOUNT AND branch_id = @BRANCH AND barcode = ANY(@BARCODES)
            GROUP BY barcode", connection)
            command.Parameters.AddValue("ACCOUNT", AccountId)
            command.Parameters.AddValue("BRANCH", BranchId)
            command.Parameters.AddWithValue("BARCODES", NpgsqlTypes.NpgsqlDbType.Array Or NpgsqlTypes.NpgsqlDbType.Text, barcodes)
            Using reader = command.ExecuteReader()
                While reader.Read()
                    If reader.GetInt64(1) <> 1 Then Throw New InvalidOperationException("Duplicate inventory records found for " & reader.GetString(0) & ".")
                    stock.Add(reader.GetString(0), Convert.ToInt32(reader(2)))
                End While
            End Using
        End Using
        ' Read everything before replacing the current form, so a failed lookup keeps the current draft.
        isLoading = True
        Try
            ConfigureGrid()
            selectedSupplier = New SupplierChoice With {.Code = code, .Name = name}
            reportNumber = number.Trim()
            sourceReason = If(sourceReasons.Count = 0, "", sourceReasons(0))
            isComplete = CStr(header("status")) = "Completed"
            For Each item As DataRow In items.Rows
                Dim barcode = CStr(item("barcode"))
                Dim index = dgvReturnItems.Rows.Add(barcode, item("sku"), item("brand"), item("descriptions"), item("size"),
                    If(stock.ContainsKey(barcode), stock(barcode), 0), item("stock_out"), item("price"), item("total"), item("remarks"), "Remove")
                PreserveSourceReason(dgvReturnItems.Rows(index))
            Next
            isSaved = True
            isDirty = False
            SelectedRTVNumber = reportNumber
            txtReportNumber.Text = reportNumber
            txtBarcode.Clear()
            lblRTVNumber.Text = "RTV Number: " & reportNumber
            lblStatus.Text = "Status: " & CStr(header("status"))
        Finally
            isLoading = False
        End Try
        UpdateState()
        ShowInfo(If(isComplete, "This return is completed. Its products and Stock Out quantities are read-only.",
            "Pending return loaded. Review Stock Out quantities before submitting. Save any changes first."))
    End Sub

    Private Sub PreserveSourceReason(row As DataGridViewRow)
        If Convert.ToString(row.Cells("REASON").Value).StartsWith("Return from PO ", StringComparison.Ordinal) Then
            row.Cells("REASON").ReadOnly = True
            row.Cells("REASON").ToolTipText = "The source purchase order is retained for Stock Receive."
        End If
    End Sub

    Private Function ReadReturnItems() As List(Of VendorReturnItem)
        Dim result As New List(Of VendorReturnItem)()
        For Each row As DataGridViewRow In dgvReturnItems.Rows
            Dim quantity As Integer
            If Not Integer.TryParse(Convert.ToString(row.Cells("STOCK_OUT").Value), quantity) OrElse quantity <= 0 Then
                Throw New InvalidOperationException("Enter a positive whole-number Stock Out quantity for each product.")
            End If
            If quantity > Convert.ToInt32(row.Cells("CURRENT_STOCK").Value) Then
                Throw New InvalidOperationException("Stock Out exceeds current stock for " & Convert.ToString(row.Cells("BARCODE").Value) & ".")
            End If
            result.Add(New VendorReturnItem With {
                .Barcode = Convert.ToString(row.Cells("BARCODE").Value), .Quantity = quantity,
                .Price = Convert.ToDecimal(row.Cells("PRICE").Value), .Reason = Convert.ToString(row.Cells("REASON").Value)
            })
        Next
        If result.Count = 0 Then Throw New InvalidOperationException("Add at least one product to return.")
        Return result
    End Function

    Private Sub MarkDirty()
        If isLoading Then Return
        isDirty = True
        If isSaved Then lblStatus.Text = "Status: Pending — unsaved changes"
        UpdateState()
    End Sub

    Private Sub UpdateState()
        lblVendorValue.Text = If(selectedSupplier?.DisplayName, "Scan or enter a barcode to identify the vendor")
        Dim canUse = HasReturnPermission() AndAlso Not String.IsNullOrWhiteSpace(AccountId) AndAlso Not String.IsNullOrWhiteSpace(BranchId)
        btnNewReturn.Enabled = canUse
        btnLoadReport.Enabled = canUse
        txtReportNumber.Enabled = canUse
        txtBarcode.Enabled = canUse AndAlso Not isComplete
        rdoManual.Enabled = txtBarcode.Enabled
        rdoScan.Enabled = txtBarcode.Enabled
        btnSaveDraft.Enabled = canUse AndAlso Not isComplete AndAlso dgvReturnItems.Rows.Count > 0
        btnSubmitReturn.Enabled = canUse AndAlso Not isComplete AndAlso isSaved AndAlso Not isDirty AndAlso dgvReturnItems.Rows.Count > 0
        Dim locked = isComplete OrElse Not canUse
        If dgvReturnItems.ReadOnly <> locked Then dgvReturnItems.ReadOnly = locked
        dgvReturnItems.Columns("REMOVE").Visible = Not locked
        Dim quantity As Long
        Dim total As Decimal
        For Each row As DataGridViewRow In dgvReturnItems.Rows
            Dim value As Integer
            Integer.TryParse(Convert.ToString(row.Cells("STOCK_OUT").Value), value)
            quantity += value
            Dim amount As Decimal
            Decimal.TryParse(Convert.ToString(row.Cells("TOTAL").Value), amount)
            total += amount
        Next
        lblTotals.Text = $"{dgvReturnItems.Rows.Count:N0} products  |  Stock Out: {quantity:N0}  |  Total: {total:N2}"
    End Sub

    Private Sub ShowError(message As String)
        lblMessage.ForeColor = Color.FromArgb(179, 57, 57)
        lblMessage.Text = message
    End Sub

    Private Sub ShowInfo(message As String)
        lblMessage.ForeColor = Color.FromArgb(70, 70, 70)
        lblMessage.Text = message
    End Sub

    Private Sub txtBarcode_KeyDown(sender As Object, e As KeyEventArgs) Handles txtBarcode.KeyDown
        If e.KeyCode <> Keys.Enter Then Return
        e.Handled = True
        e.SuppressKeyPress = True
        Try
            Using connection = DBConnection.CreateConnection()
                connection.Open()
                AddProductForReturn(connection, txtBarcode.Text)
            End Using
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
        txtBarcode.Focus()
        txtBarcode.SelectAll()
    End Sub

    Private Sub BarcodeModeChanged(sender As Object, e As EventArgs) Handles rdoManual.CheckedChanged, rdoScan.CheckedChanged
        If Not DirectCast(sender, RadioButton).Checked Then Return
        txtBarcode.Clear()
        txtBarcode.Focus()
    End Sub

    Private Sub dgvReturnItems_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs) Handles dgvReturnItems.CellValueChanged
        If isLoading OrElse e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        Dim name = dgvReturnItems.Columns(e.ColumnIndex).Name
        Dim row = dgvReturnItems.Rows(e.RowIndex)
        If name = "STOCK_OUT" Then
            Dim quantity As Integer
            Dim price As Decimal
            Integer.TryParse(Convert.ToString(row.Cells("STOCK_OUT").Value), quantity)
            Decimal.TryParse(Convert.ToString(row.Cells("PRICE").Value), price)
            row.Cells("TOTAL").Value = quantity * price
        End If
        If name = "STOCK_OUT" OrElse name = "REASON" Then MarkDirty()
    End Sub

    Private Sub dgvReturnItems_CellValidating(sender As Object, e As DataGridViewCellValidatingEventArgs) Handles dgvReturnItems.CellValidating
        If isLoading OrElse isComplete OrElse e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        If dgvReturnItems.Columns(e.ColumnIndex).Name <> "STOCK_OUT" Then Return
        Dim row = dgvReturnItems.Rows(e.RowIndex)
        Dim quantity As Integer
        If Not Integer.TryParse(Convert.ToString(e.FormattedValue), quantity) OrElse quantity <= 0 OrElse
            quantity > Convert.ToInt32(row.Cells("CURRENT_STOCK").Value) Then
            e.Cancel = True
            row.Cells("STOCK_OUT").ErrorText = "Enter a positive whole number up to current stock."
            ShowError(row.Cells("STOCK_OUT").ErrorText)
        Else
            row.Cells("STOCK_OUT").ErrorText = ""
        End If
    End Sub

    Private Sub dgvReturnItems_DataError(sender As Object, e As DataGridViewDataErrorEventArgs) Handles dgvReturnItems.DataError
        e.ThrowException = False
        e.Cancel = True
        ShowError("Enter a valid whole-number Stock Out quantity.")
    End Sub

    Private Sub dgvReturnItems_CellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs) Handles dgvReturnItems.CellPainting
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 OrElse dgvReturnItems.Columns(e.ColumnIndex).Name <> "STOCK_OUT" OrElse isComplete Then Return
        e.Paint(e.ClipBounds, e.PaintParts)
        Dim bounds = Rectangle.Inflate(e.CellBounds, -3, -3)
        Using pen As New Pen(Color.FromArgb(179, 57, 57))
            e.Graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1)
        End Using
        e.Handled = True
    End Sub

    Private Sub dgvReturnItems_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvReturnItems.CellContentClick
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 OrElse isComplete Then Return
        If dgvReturnItems.Columns(e.ColumnIndex).Name <> "REMOVE" Then Return
        dgvReturnItems.Rows.RemoveAt(e.RowIndex)
        If Not isSaved AndAlso dgvReturnItems.Rows.Count = 0 Then selectedSupplier = Nothing
        MarkDirty()
    End Sub

    Private Function ConfirmDiscard() As Boolean
        If Not isDirty AndAlso Not dgvReturnItems.IsCurrentCellDirty Then Return True
        Return MessageBox.Show(Me, "Discard the unsaved changes to this return?", "Unsaved Return",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) = DialogResult.Yes
    End Function

    Private Sub btnNewReturn_Click(sender As Object, e As EventArgs) Handles btnNewReturn.Click
        Try
            RequireScope()
            If Not ConfirmDiscard() Then Return
            StartNewReturn()
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
    End Sub

    Private Sub btnLoadReport_Click(sender As Object, e As EventArgs) Handles btnLoadReport.Click
        If Not ConfirmDiscard() Then Return
        Try
            Using connection = DBConnection.CreateConnection()
                connection.Open()
                LoadSavedReturn(connection, txtReportNumber.Text.Trim())
            End Using
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
    End Sub

    Private Sub txtReportNumber_KeyDown(sender As Object, e As KeyEventArgs) Handles txtReportNumber.KeyDown
        If e.KeyCode <> Keys.Enter Then Return
        e.Handled = True
        e.SuppressKeyPress = True
        btnLoadReport.PerformClick()
    End Sub

    Private Sub btnSaveDraft_Click(sender As Object, e As EventArgs) Handles btnSaveDraft.Click
        Try
            RequireScope()
            If isComplete OrElse Not dgvReturnItems.EndEdit() OrElse Not Validate() Then Return
            Dim supplier = CurrentSupplier()
            Dim items = ReadReturnItems()
            If MessageBox.Show(Me, $"Save RTV {reportNumber}?" & Environment.NewLine &
                $"Stock Out: {items.Sum(Function(item) CLng(item.Quantity)):N0}    Total: {items.Sum(Function(item) item.Quantity * item.Price):N2}" &
                Environment.NewLine & "This saves a Pending report. Inventory is updated only when you submit the return.",
                "Confirm Save Draft", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return
            Using connection = DBConnection.CreateConnection()
                connection.Open()
                Using transaction = connection.BeginTransaction()
                    ReturnToVendorReports.SaveDraft(connection, transaction, reportNumber, AccountId, BranchId,
                        supplier.Code, supplier.Name, items)
                    transaction.Commit()
                End Using
            End Using
            isSaved = True
            isDirty = False
            SelectedRTVNumber = reportNumber
            txtReportNumber.Text = reportNumber
            lblStatus.Text = "Status: Pending"
            ShowInfo("Draft saved. Review the products, then click Submit Return to deduct Stock Out from inventory.")
            UpdateState()
        Catch ex As Exception
            ShowError("Unable to save the return. " & ex.Message)
        End Try
    End Sub

    Private Sub btnSubmitReturn_Click(sender As Object, e As EventArgs) Handles btnSubmitReturn.Click
        Try
            RequireScope()
            If isComplete OrElse Not dgvReturnItems.EndEdit() OrElse Not Validate() Then Return
            If Not isSaved OrElse isDirty Then
                ShowError("Save the draft and review the quantities before submitting.")
                Return
            End If
            Dim supplier = CurrentSupplier()
            Dim items = ReadReturnItems()
            If MessageBox.Show(Me, $"Submit RTV {reportNumber} to {supplier.DisplayName}?" & Environment.NewLine &
                $"Stock Out: {items.Sum(Function(item) CLng(item.Quantity)):N0}    Total: {items.Sum(Function(item) item.Quantity * item.Price):N2}" &
                Environment.NewLine & "This will deduct these quantities from branch inventory and complete the return.",
                "Confirm Return to Vendor", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return
            Using connection = DBConnection.CreateConnection()
                connection.Open()
                Using transaction = connection.BeginTransaction()
                    ReturnToVendorReports.SubmitReport(connection, transaction, reportNumber, AccountId, BranchId,
                        supplier.Code, supplier.Name, items)
                    transaction.Commit()
                End Using
            End Using
        Catch ex As Exception
            ShowError("The return was not submitted. " & ex.Message)
            Return
        End Try
        isComplete = True
        isDirty = False
        lblStatus.Text = "Status: Completed"
        UpdateState()
        ShowInfo("Return completed. The Stock Out quantities have been deducted from branch inventory.")
        Try
            Using connection = DBConnection.CreateConnection()
                connection.Open()
                LoadSavedReturn(connection, reportNumber)
            End Using
        Catch ex As Exception
            ShowInfo("Return completed and stock updated. Reload the RTV to refresh current stock.")
        End Try
    End Sub

    Private Sub btnViewReports_Click(sender As Object, e As EventArgs) Handles btnViewReports.Click
        Dim reports As New frmRTVReports With {.AccountId = AccountId, .BranchId = BranchId}
        OpenDockedForm(Me, reports, "Back to Return", AddressOf RefreshSavedReturn)
    End Sub

    Private Sub RefreshSavedReturn()
        If isSaved AndAlso Not isDirty Then
            Try
                Using connection = DBConnection.CreateConnection()
                    connection.Open()
                    LoadSavedReturn(connection, reportNumber)
                End Using
            Catch ex As Exception
                ShowError(ex.Message)
            End Try
        End If
    End Sub

    Private Sub frmReturnToVendor_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If (isDirty OrElse dgvReturnItems.IsCurrentCellDirty) AndAlso Not ConfirmDiscard() Then e.Cancel = True
    End Sub
End Class