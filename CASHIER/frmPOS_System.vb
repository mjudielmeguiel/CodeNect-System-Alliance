Imports Npgsql

Public Class frmPOS_System

    Public totalAmount As Decimal = 0
    Public discountPercent As Decimal = 0
    Public discountAmount As Decimal = 0
    Public isVATExempt As Boolean = False
    Private Const VAT_RATE As Decimal = 0.12D
    Private currentOrderID As String = ""
    Public LoggedInUser As String = ""
    Public UserBranchCode As String = ""

    Public BranchName As String = ""
    Public BranchAddress As String = ""
    Public BranchTIN As String = ""
    Public BranchAccountID As String = ""

    Private finalTotal As Decimal = 0
    Private totalPaid As Decimal = 0

    Private paymentMethod As String = "Cash"
    Private cashAmount As Decimal = 0
    Private onlineAmount As Decimal = 0
    Private cashChange As Decimal = 0
    Private ReadOnly creditedOnlineReferences As New HashSet(Of String)(StringComparer.Ordinal)
    Private LoggedInUserID As Integer = 0

    Private Sub frmPOS_System_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If totalPaid > 0 Then
            e.Cancel = True
            MessageBox.Show("Complete the current paid transaction before leaving the POS.")
            Return
        End If
        SetUserStatus("OFFLINE")
        AuditLogger.LogAction("LOGOUT", "POS", $"User logged out | User: {LoggedInUser} | Branch: {UserBranchCode}")
    End Sub

    Private Sub SetUserStatus(status As String)
        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim sql As String = "
                UPDATE user_accounts
                SET status = @NewStatus, last_login = NOW()
                WHERE id = @User"

                Using cmd As New NpgsqlCommand(sql, conn)
                    cmd.Parameters.AddValue("@NewStatus", status)
                    cmd.Parameters.AddWithValue("User", LoggedInUserID)
                    conn.Open()
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Status Update Error: " & ex.Message, "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AuditLogger.LogAction("ERROR", "POS", $"Failed to update user status | User: {LoggedInUser} | Error: {ex.Message}")
        End Try
    End Sub

    Private Sub DeterminePaymentMethod()
        If cashAmount > 0 AndAlso onlineAmount > 0 Then
            paymentMethod = "Split Payment (Cash + Online)"
        ElseIf onlineAmount > 0 Then
            paymentMethod = "Online Payment"
        Else
            paymentMethod = "Cash Payment"
        End If
    End Sub

    Private Sub POS_System_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Timer1.Start()
        SetupGrid()
        txtBarcode.Clear()
        txtBarcode.Focus()

        Me.Text = "Cashier Dashboard | Point of Sale"
        LoggedInUser = Login.LoggedInUsername
        LoggedInUserID = Integer.Parse(Login.LoggedInUserID)
        UserBranchCode = Login.LoggedInBranchID
        BranchAccountID = Login.LoggedInAccountID
        txtAmountInput.Enabled = False

        GetBranchDetails()

        rtbReceipt.ReadOnly = True
        rtbReceipt.Font = New Font("Courier New", 9, FontStyle.Regular)
        rtbReceipt.Clear()

        btnCheckOut.Text = "Pay " & "₱0.00"
        lblChange.Text = "0.00"
        lblRemainingBalance.Text = ""
        lblRemainingBalance.Visible = False

        SetUserStatus("ONLINE")
        AuditLogger.LogAction("LOGIN", "POS", $"User logged in | User: {LoggedInUser} | Branch: {UserBranchCode}")
    End Sub

    Private Sub GetBranchDetails()
        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim sql As String = "SELECT branch AS BranchName, address, tin, account_id FROM branches WHERE branch_id = @BranchCode AND account_id = @AccountID"

                Using cmd As New NpgsqlCommand(sql, conn)
                    cmd.Parameters.AddValue("@AccountID", BranchAccountID)
                    cmd.Parameters.AddValue("@BranchCode", UserBranchCode)
                    conn.Open()
                    Using dr As NpgsqlDataReader = cmd.ExecuteReader()
                        If dr.Read() Then
                            BranchName = dr("BranchName").ToString().Trim()
                            BranchAddress = dr("ADDRESS").ToString().Trim()
                            BranchTIN = dr("TIN").ToString().Trim()
                            BranchAccountID = dr("ACCOUNT_ID").ToString().Trim()
                        Else
                            BranchName = UserBranchCode & " BRANCH"
                            BranchAddress = "Not Registered"
                            BranchTIN = "---"
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            BranchName = UserBranchCode & " BRANCH"
            BranchAddress = ""
            BranchTIN = ""
            AuditLogger.LogAction("WARNING", "POS", $"Using default branch details | Branch: {UserBranchCode}")
        End Try
    End Sub

    Private Sub SetupGrid()
        With dgvCart
            .Columns.Clear()
            .AutoGenerateColumns = False
            .AllowUserToAddRows = False
            .RowHeadersVisible = False
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .ReadOnly = False
            .EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2

            .Columns.Add("Barcode", "Barcode")
            .Columns.Add("ProductName", "Product Name")
            .Columns.Add("Size", "Size")
            .Columns.Add("Price", "Price")
            .Columns.Add("Qty", "Quantity")
            .Columns.Add("SubTotal", "Amount")
            .Columns.Add("Available", "Available Stock")
            .Columns("Available").DisplayIndex = .Columns("Qty").DisplayIndex
            For Each column As DataGridViewColumn In .Columns
                column.ReadOnly = column.Name <> "Qty"
            Next
            .Columns("Qty").ValueType = GetType(Integer)

            .Columns("Price").DefaultCellStyle.Format = "N2"
            .Columns("SubTotal").DefaultCellStyle.Format = "N2"
        End With
    End Sub

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        ToolStripStatusLabel3.Text = "Date and Time : " & Now.ToString("MMMM dd, yyyy hh:mm:ss tt")
    End Sub

    Private Sub txtBarcode_TextChanged(sender As Object, e As EventArgs) Handles txtBarcode.TextChanged
        Dim code As String = txtBarcode.Text.Trim()
        If Not String.IsNullOrEmpty(code) Then
            AddProduct(code)
            txtBarcode.Clear()
        End If
    End Sub

    Private Sub AddProduct(barcode As String)
        If totalPaid > 0 Then
            MessageBox.Show("Payments have already been recorded. Complete this sale before changing the cart.")
            Return
        End If
        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim sql As String = "SELECT barcode, descriptions, size, price, available FROM inventory_information WHERE TRIM(barcode) = @bcode AND TRIM(branch_id) = @branchId"
                Using cmd As New NpgsqlCommand(sql, conn)
                    cmd.Parameters.AddValue("@bcode", barcode.Trim())
                    cmd.Parameters.AddValue("@branchId", UserBranchCode.Trim())
                    conn.Open()
                    Using dr As NpgsqlDataReader = cmd.ExecuteReader()
                        If dr.Read() Then
                            Dim stockAvailable As Integer = CInt(dr("AVAILABLE"))
                            Dim existingRow As DataGridViewRow = Nothing

                            For Each row As DataGridViewRow In dgvCart.Rows
                                If row.Cells("Barcode").Value.ToString().Trim().ToUpper() = barcode.Trim().ToUpper() Then
                                    existingRow = row
                                    Exit For
                                End If
                            Next

                            If existingRow IsNot Nothing Then
                                existingRow.Cells("Available").Value = stockAvailable
                                Dim currentQty As Integer = CInt(existingRow.Cells("Qty").Value)
                                Dim newQty As Integer = currentQty + 1

                                If newQty > stockAvailable Then
                                    MessageBox.Show($"Cannot add more!{vbCrLf}Remaining stock: {stockAvailable} piece(s)", "Insufficient Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                    AuditLogger.LogAction("STOCK_ERROR", "POS", $"Add failed - insufficient stock | Barcode: {barcode} | Requested: {newQty} | Available: {stockAvailable}")
                                    Return
                                End If

                                existingRow.Cells("Qty").Value = newQty
                                existingRow.Cells("SubTotal").Value = Math.Round(CDec(existingRow.Cells("Price").Value) * newQty, 2)
                                AuditLogger.LogAction("UPDATE_CART", "POS", $"Item qty updated | Barcode: {barcode} | New Qty: {newQty} | TransID: {currentOrderID}")

                            Else
                                If stockAvailable <= 0 Then
                                    MessageBox.Show($"OUT OF STOCK!{vbCrLf}Product: {dr("DESCRIPTIONS").ToString()}", "No Stock Available", MessageBoxButtons.OK, MessageBoxIcon.Stop)
                                    AuditLogger.LogAction("OUT_OF_STOCK", "POS", $"Item out of stock | Barcode: {barcode}")
                                    Return
                                ElseIf stockAvailable = 1 Then
                                    MessageBox.Show($"NOTICE: Only 1 piece left in stock for this product.", "Low Stock Alert", MessageBoxButtons.OK, MessageBoxIcon.Information)
                                ElseIf stockAvailable <= 5 Then
                                    MessageBox.Show($"NOTICE: Only {stockAvailable} piece(s) left in stock for this product.", "Low Stock Alert", MessageBoxButtons.OK, MessageBoxIcon.Information)
                                End If

                                If dr.IsDBNull(dr.GetOrdinal("price")) Then
                                    MessageBox.Show("This product has no selling price. Ask your administrator to set it in the Admin Portal.",
                                                    "Product Pricing", MessageBoxButtons.OK, MessageBoxIcon.Information)
                                    Return
                                End If
                                Dim price As Decimal = CDec(dr("PRICE"))
                                dgvCart.Rows.Add(dr("BARCODE"), dr("DESCRIPTIONS"), dr("SIZE"), price, 1, price, stockAvailable)
                                AuditLogger.LogAction("ADD_TO_CART", "POS", $"Item added | Barcode: {barcode} | Name: {dr("DESCRIPTIONS")} | Price: {price:N2} | TransID: {currentOrderID}")
                            End If

                            ComputeTotal()

                            If String.IsNullOrEmpty(currentOrderID) Then
                                currentOrderID = New Random().Next(10000000, 99999999).ToString()
                                txtAmountInput.Enabled = True
                                AuditLogger.LogAction("NEW_TRANS", "POS", $"New transaction started | TransID: {currentOrderID} | Cashier: {LoggedInUser}")
                            End If

                        Else
                            If ProductExistsInAnyBranch(barcode) Then
                                MessageBox.Show("This product is not carried by your branch.", "Product Not Available", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                AuditLogger.LogAction("PRODUCT_NOT_BRANCH", "POS", $"Product exists but not at branch | Barcode: {barcode} | Branch: {UserBranchCode}")
                            Else
                                MessageBox.Show("Product not found in inventory.", "Invalid Barcode", MessageBoxButtons.OK, MessageBoxIcon.Error)
                                AuditLogger.LogAction("INVALID_BARCODE", "POS", $"Barcode not found | Barcode: {barcode}")
                            End If
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message, "System Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("ERROR", "POS", $"Add product error | Barcode: {barcode} | Error: {ex.Message}")
        End Try
    End Sub

    Private Function ProductExistsInAnyBranch(barcode As String) As Boolean
        Using conn As NpgsqlConnection = DBConnection.CreateConnection()
            Dim sql As String = "SELECT COUNT(*) FROM inventory_information WHERE TRIM(barcode) = @bcode"
            Using cmd As New NpgsqlCommand(sql, conn)
                cmd.Parameters.AddValue("@bcode", barcode.Trim())
                conn.Open()
                Return CInt(cmd.ExecuteScalar()) > 0
            End Using
        End Using
    End Function

    Private Sub dgvCart_KeyDown(sender As Object, e As KeyEventArgs) Handles dgvCart.KeyDown
        If e.KeyCode = Keys.Enter AndAlso dgvCart.CurrentRow IsNot Nothing AndAlso Not dgvCart.IsCurrentCellInEditMode Then
            e.SuppressKeyPress = True
            dgvCart.CurrentCell = dgvCart.CurrentRow.Cells("Qty")
            dgvCart.BeginEdit(True)
        End If
    End Sub

    Private Sub dgvCart_CellValidating(sender As Object, e As DataGridViewCellValidatingEventArgs) Handles dgvCart.CellValidating
        If e.RowIndex < 0 OrElse dgvCart.Columns(e.ColumnIndex).Name <> "Qty" OrElse Not dgvCart.IsCurrentCellDirty Then Return

        Dim row = dgvCart.Rows(e.RowIndex)
        Dim quantity As Integer
        Dim message As String = ""
        If Not Integer.TryParse(Convert.ToString(e.FormattedValue), quantity) OrElse quantity < 1 Then
            message = "Enter a whole quantity greater than zero."
        Else
            Try
                Using conn = DBConnection.CreateConnection()
                    Const sql As String = "SELECT COALESCE(available, 0) FROM inventory_information WHERE TRIM(barcode) = @barcode AND TRIM(branch_id) = @branch"
                    Using cmd As New NpgsqlCommand(sql, conn)
                        cmd.Parameters.AddValue("@barcode", CStr(row.Cells("Barcode").Value).Trim())
                        cmd.Parameters.AddValue("@branch", UserBranchCode.Trim())
                        conn.Open()
                        Dim available = Convert.ToInt32(cmd.ExecuteScalar())
                        row.Cells("Available").Value = available
                        If quantity > available Then message = $"Only {available} units are available at this branch."
                    End Using
                End Using
            Catch ex As NpgsqlException
                message = "Could not verify branch stock. Retry or press Esc to cancel."
            End Try
        End If
        row.ErrorText = message
        e.Cancel = message.Length > 0
        If e.Cancel Then MessageBox.Show(Me, message, "Quantity", MessageBoxButtons.OK, MessageBoxIcon.Warning)
    End Sub

    Private Sub dgvCart_CellEndEdit(sender As Object, e As DataGridViewCellEventArgs) Handles dgvCart.CellEndEdit
        If e.RowIndex < 0 OrElse dgvCart.Columns(e.ColumnIndex).Name <> "Qty" Then Return
        Dim row = dgvCart.Rows(e.RowIndex)
        row.ErrorText = ""
        row.Cells("SubTotal").Value = Math.Round(CDec(row.Cells("Price").Value) * CInt(row.Cells("Qty").Value), 2)
        ComputeTotal()
    End Sub

    Public Sub ApplyPWDDiscount(discountPercentValue As Integer, vatExemptStatus As Boolean)
        If totalPaid > 0 Then Return
        discountPercent = discountPercentValue
        isVATExempt = vatExemptStatus
        ComputeTotal()
        AuditLogger.LogAction("DISCOUNT_APPLY", "POS", $"Discount applied | TransID: {currentOrderID} | Percent: {discountPercentValue}% | VAT Exempt: {vatExemptStatus}")
    End Sub

    Private Function GetVatableSales() As Decimal
        Return Math.Round(totalAmount / (1 + VAT_RATE), 2)
    End Function

    Private Function GetVatAmount(vatableSales As Decimal) As Decimal
        If isVATExempt Then Return 0
        Return Math.Round(totalAmount - vatableSales, 2)
    End Function

    Public Sub ComputeTotal()
        Dim subtotal As Decimal = 0
        For Each row As DataGridViewRow In dgvCart.Rows
            subtotal += CDec(row.Cells("SubTotal").Value)
        Next

        totalAmount = Math.Round(subtotal, 2)
        Dim vatableSales As Decimal = GetVatableSales()

        discountAmount = Math.Round(vatableSales * (discountPercent / 100), 2)
        finalTotal = Math.Round(vatableSales - discountAmount + GetVatAmount(vatableSales), 2)

        RefreshDisplay()
    End Sub

    Private Sub RefreshDisplay()
        Dim itemCount As Integer = GetItemCount()
        Dim vatableSales As Decimal = GetVatableSales()
        Dim vatAmount As Decimal = GetVatAmount(vatableSales)

        Dim currentInput As Decimal = 0
        Decimal.TryParse(txtAmountInput.Text.Trim(), currentInput)
        currentInput = Math.Max(0, Math.Round(currentInput, 2))
        Dim totalNowPaid As Decimal = Math.Round(totalPaid, 2)

        Dim remainingBalance As Decimal = Math.Max(0, finalTotal - totalNowPaid)
        Dim changeAmount As Decimal = cashChange + Math.Max(0, currentInput - Math.Max(0, finalTotal - totalPaid))
        Dim amountPaidDisplay As Decimal = Math.Min(totalNowPaid, finalTotal)

        btnCheckOut.Text = finalTotal.ToString("N2")
        lblChange.Text = changeAmount.ToString("N2")
        DeterminePaymentMethod()
        Label6.Text = If(cashAmount > 0 AndAlso onlineAmount > 0, "Cash + Online", If(totalPaid = 0, "-", If(onlineAmount > 0, "Online", "Cash")))
        dgvCart.ReadOnly = totalPaid > 0

        If remainingBalance > 0 Then
            lblRemainingBalance.Text = remainingBalance.ToString("N2")
            lblRemainingBalance.Visible = True
        Else
            lblRemainingBalance.Text = ""
            lblRemainingBalance.Visible = False
        End If

        UpdateReceiptFormat(itemCount, vatableSales, vatAmount, amountPaidDisplay, remainingBalance, changeAmount)
    End Sub

    Private Sub UpdateReceiptFormat(itemCount As Integer, vatableSales As Decimal, vatAmount As Decimal,
                                     amountPaid As Decimal, remainingBalance As Decimal, changeAmount As Decimal)
        Dim sb As New Text.StringBuilder()

        sb.AppendLine(tsbranch.Text)
        sb.AppendLine("Proprietor : JUDIEL MEGUIEL MESCALLADO")
        sb.AppendLine(BranchAddress)
        sb.AppendLine($"VAT REG. TIN : {BranchTIN}")
        sb.AppendLine("MIN 39701573864721756 / S/N PC059YU6")
        sb.AppendLine($"Time/Date: {Now:HH:mm:ss dd/MM/yy}")
        sb.AppendLine($"Cashier : {LoggedInUser}")
        sb.AppendLine($"Transaction No. : {If(String.IsNullOrEmpty(currentOrderID), "-", currentOrderID)}")
        sb.AppendLine()
        sb.AppendLine()
        sb.AppendLine()

        For Each row As DataGridViewRow In dgvCart.Rows
            Dim name As String = row.Cells("ProductName").Value.ToString()
            Dim size As String = row.Cells("Size").Value.ToString()
            Dim qty As Integer = CInt(row.Cells("Qty").Value)
            Dim price As Decimal = CDec(row.Cells("Price").Value)
            Dim subtotal As Decimal = CDec(row.Cells("SubTotal").Value)

            If name.Length > 25 Then name = name.Substring(0, 22) & "..."

            sb.AppendLine($"{name} {size}")
            sb.AppendLine($"{qty,3} @ {price,6:N2} {subtotal,12:N2} V")
            sb.AppendLine()
        Next

        sb.AppendLine("----------------------------------------")

        sb.AppendLine($"TOTAL : {totalAmount,20:N2}")

        DeterminePaymentMethod()
        sb.AppendLine($"PAYMENT METHOD: {paymentMethod}")
        If cashAmount > 0 Then sb.AppendLine($"Cash Paid: {cashAmount,18:N2}")
        If onlineAmount > 0 Then sb.AppendLine($"Online Paid: {onlineAmount,16:N2}")

        sb.AppendLine($"Amount Paid : {amountPaid,12:N2}")
        sb.AppendLine($"Remaining Balance : {remainingBalance,6:N2}")
        sb.AppendLine($"Change : {changeAmount,20:N2}")
        sb.AppendLine()
        sb.AppendLine($"Item Count : {itemCount}")
        sb.AppendLine()

        sb.AppendLine("****************************************")
        sb.AppendLine($"VATABLE : {vatableSales,18:N2}")
        sb.AppendLine("ZERO RATED :              0.00")
        sb.AppendLine(If(isVATExempt, $"EXEMPT : {vatableSales,20:N2}", "EXEMPT :              0.00"))
        sb.AppendLine($"VAT : {vatAmount,25:N2}")
        sb.AppendLine($"AMOUNT DUE : {finalTotal,18:N2}")
        sb.AppendLine()
        sb.AppendLine($"O.R No. {currentOrderID}")

        rtbReceipt.Text = sb.ToString()
    End Sub

    Private Sub txtAmountInput_TextChanged(sender As Object, e As EventArgs) Handles txtAmountInput.TextChanged
        RefreshDisplay()
    End Sub

    Private Function GetItemCount() As Integer
        Dim cnt As Integer = 0
        For Each row As DataGridViewRow In dgvCart.Rows
            cnt += CInt(row.Cells("Qty").Value)
        Next
        Return cnt
    End Function

    Private Sub txtAmountInput_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtAmountInput.KeyPress
        If Not Char.IsControl(e.KeyChar) AndAlso Not Char.IsDigit(e.KeyChar) AndAlso e.KeyChar <> "." Then
            e.Handled = True
        End If
        If e.KeyChar = "." AndAlso txtAmountInput.Text.Contains(".") Then e.Handled = True
        If e.KeyChar = ChrW(Keys.Enter) Then
            e.Handled = True
            ProcessCashPayment()
        End If
    End Sub

    Private Function ProcessCashPayment() As Boolean
        Dim inputAmt As Decimal = 0
        If Not Decimal.TryParse(txtAmountInput.Text.Trim(), inputAmt) OrElse inputAmt <= 0 Then
            MessageBox.Show("Please enter a valid amount greater than zero.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AuditLogger.LogAction("PAY_FAILED", "POS", $"Invalid cash amount | TransID: {currentOrderID}")
            Return False
        End If

        inputAmt = Math.Round(inputAmt, 2)
        Dim applyAmt As Decimal = Math.Min(inputAmt, finalTotal - totalPaid)
        If applyAmt <= 0 Then
            MessageBox.Show("No remaining balance to pay.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information)
            txtAmountInput.Clear()
            Return False
        End If

        If Not SaveCashPaymentToDB(applyAmt) Then Return False
        totalPaid = Math.Round(totalPaid + applyAmt, 2)
        cashAmount += applyAmt
        cashChange += Math.Max(0, Math.Round(inputAmt, 2) - applyAmt)

        AuditLogger.LogAction("CASH_PAY", "POS", $"Cash payment added | TransID: {currentOrderID} | Amount: {applyAmt:N2}")

        txtAmountInput.Clear()
        RefreshDisplay()
        Return True
    End Function

    Private Function SaveCashPaymentToDB(amount As Decimal) As Boolean
        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim sql As String = "
                INSERT INTO payments (
                    transaction_id, account_id, branch_id, user_id, paymentmethod,
                    referencenumber, amountpaid, sender, remarks, paymentdate, status
                ) VALUES (
                    @OrderID, @AccountID, @BranchID, @UserID, 'Cash', NULL, @Amount, NULL, 'Cash payment', NOW(), 'Completed'
                )"

                Using cmd As New NpgsqlCommand(sql, conn)
                    cmd.Parameters.AddValue("@OrderID", currentOrderID)
                    cmd.Parameters.AddValue("@AccountID", Login.LoggedInAccountID)
                    cmd.Parameters.AddValue("@BranchID", UserBranchCode)
                    cmd.Parameters.AddValue("@UserID", LoggedInUserID.ToString())
                    cmd.Parameters.AddValue("@Amount", amount)
                    conn.Open()
                    cmd.ExecuteNonQuery()
                End Using
            End Using
            Return True
        Catch ex As Exception
            MessageBox.Show("Error saving cash payment: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("ERROR", "POS", $"Save cash pay error | TransID: {currentOrderID} | Error: {ex.Message}")
            Return False
        End Try
    End Function

    Private Sub SaveSalesTransaction(ByVal changeValue As Decimal)
        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim vatable = Math.Round(totalAmount / (1 + VAT_RATE), 2)
                Dim vatAmt = Math.Round(totalAmount - vatable, 2)
                Dim itemCount = GetItemCount()
                Dim discountType = If(discountPercent > 0, "PWD / Senior", "None")

                Dim sql As String = "
            INSERT INTO sales_transactions (
                transaction_id, branch_id, user_id, user_name,
                transaction_date, transaction_time, item_count, subtotal_amount, vatable_amount,
                vat_amount, discount_type, discount_percent, discount_amount,
                amount_due, amount_paid, cash_amount, online_amount,
                change_amount, payment_method, status
            ) VALUES (
                @TransID, @BranchID, @UserID, @UserName,
                CURRENT_DATE, LOCALTIMESTAMP(0), @ItemCount, @Subtotal, @VATable,
                @VAT, @DiscType, @DiscPercent, @DiscAmount,
                @AmountDue, @AmountPaid, @CashAmt, @OnlineAmt,
                @Change, @PaymentMethod, 'Completed'
            )"

                Using cmd As New NpgsqlCommand(sql, conn)
                    cmd.Parameters.AddValue("@TransID", currentOrderID)
                    cmd.Parameters.AddValue("@BranchID", UserBranchCode)
                    cmd.Parameters.AddValue("@UserID", LoggedInUserID)
                    cmd.Parameters.AddValue("@UserName", LoggedInUser)
                    cmd.Parameters.AddValue("@ItemCount", itemCount)
                    cmd.Parameters.AddValue("@Subtotal", totalAmount)
                    cmd.Parameters.AddValue("@VATable", vatable)
                    cmd.Parameters.AddValue("@VAT", vatAmt)
                    cmd.Parameters.AddValue("@DiscType", discountType)
                    cmd.Parameters.AddValue("@DiscPercent", discountPercent)
                    cmd.Parameters.AddValue("@DiscAmount", discountAmount)
                    cmd.Parameters.AddValue("@AmountDue", finalTotal)
                    cmd.Parameters.AddValue("@AmountPaid", Math.Min(totalPaid, finalTotal))
                    cmd.Parameters.AddValue("@CashAmt", cashAmount)
                    cmd.Parameters.AddValue("@OnlineAmt", onlineAmount)
                    cmd.Parameters.AddValue("@Change", Math.Round(changeValue, 2))
                    cmd.Parameters.AddValue("@PaymentMethod", paymentMethod)

                    conn.Open()
                    cmd.ExecuteNonQuery()

                    Dim updateSalesSql As String = "
                UPDATE branches
                SET sales = COALESCE(sales, 0) + @AddAmount
                WHERE TRIM(UPPER(branch_id)) = TRIM(UPPER(@BranchID))"
                    Using cmdUpdate As New NpgsqlCommand(updateSalesSql, conn)
                        cmdUpdate.Parameters.AddValue("@AddAmount", finalTotal)
                        cmdUpdate.Parameters.AddValue("@BranchID", UserBranchCode)
                        cmdUpdate.ExecuteNonQuery()
                    End Using
                End Using
            End Using
            AuditLogger.LogAction("SAVE_SALE", "POS", $"Transaction saved | TransID: {currentOrderID} | Total: {finalTotal:N2} | Paid: {totalPaid:N2} | Change: {changeValue:N2} | PayMethod: {paymentMethod}")
        Catch ex As Exception
            MessageBox.Show("Failed to save sales record: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AuditLogger.LogAction("ERROR", "POS", $"Save sale failed | TransID: {currentOrderID} | Error: {ex.Message}")
        End Try
    End Sub

    Private Sub SaveToDailySalesSummary()
        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim checkSql As String = "SELECT 1 FROM daily_sales_summary WHERE transaction_date = CURRENT_DATE AND branch_id = @BranchID AND user_id = @UserID LIMIT 1"
                Using cmdCheck As New NpgsqlCommand(checkSql, conn)
                    cmdCheck.Parameters.AddValue("@BranchID", UserBranchCode)
                    cmdCheck.Parameters.AddValue("@UserID", LoggedInUserID)
                    conn.Open()
                    Dim exists As Boolean = cmdCheck.ExecuteScalar() IsNot Nothing

                    If exists Then
                        Dim updSql As String = "
                        UPDATE daily_sales_summary
                        SET 
                            transaction_id = @TransID,
                            total_transactions = total_transactions + 1,
                            total_sales = total_sales + @SalesAmt,
                            total_cash = total_cash + @CashAmt,
                            total_online = total_online + @OnlineAmt,
                            date_added = NOW()
                        WHERE 
                            transaction_date = CURRENT_DATE
                            AND branch_id = @BranchID
                            AND user_id = @UserID"
                        Using cmdUpd As New NpgsqlCommand(updSql, conn)
                            cmdUpd.Parameters.AddValue("@TransID", currentOrderID)
                            cmdUpd.Parameters.AddValue("@BranchID", UserBranchCode)
                            cmdUpd.Parameters.AddValue("@UserID", LoggedInUserID)
                            cmdUpd.Parameters.AddValue("@SalesAmt", finalTotal)
                            cmdUpd.Parameters.AddValue("@CashAmt", cashAmount)
                            cmdUpd.Parameters.AddValue("@OnlineAmt", onlineAmount)
                            cmdUpd.ExecuteNonQuery()
                        End Using
                    Else
                        Dim insSql As String = "
                        INSERT INTO daily_sales_summary (
                            transaction_id, account_id, branch_id, user_id, cashier_name,
                            transaction_date, total_transactions, total_sales,
                            total_cash, total_online, date_added
                        )
                        VALUES (
                            @TransID, @AccountID, @BranchID, @UserID, @CashierName,
                            CURRENT_DATE, 1, @SalesAmt,
                            @CashAmt, @OnlineAmt, NOW()
                        )"
                        Using cmdIns As New NpgsqlCommand(insSql, conn)
                            cmdIns.Parameters.AddValue("@TransID", currentOrderID)
                            cmdIns.Parameters.AddValue("@AccountID", BranchAccountID)
                            cmdIns.Parameters.AddValue("@BranchID", UserBranchCode)
                            cmdIns.Parameters.AddValue("@UserID", LoggedInUserID)
                            cmdIns.Parameters.AddValue("@CashierName", LoggedInUser)
                            cmdIns.Parameters.AddValue("@SalesAmt", finalTotal)
                            cmdIns.Parameters.AddValue("@CashAmt", cashAmount)
                            cmdIns.Parameters.AddValue("@OnlineAmt", onlineAmount)
                            cmdIns.ExecuteNonQuery()
                        End Using
                    End If
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error updating daily sales summary: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AuditLogger.LogAction("ERROR", "POS", $"Daily summary error | TransID: {currentOrderID} | Error: {ex.Message}")
        End Try
    End Sub

    Private Sub btnCheckOut_Click(sender As Object, e As EventArgs) Handles btnCheckOut.Click
        If dgvCart.Rows.Count = 0 Then
            MessageBox.Show("No items in the cart.", "Empty Transaction", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AuditLogger.LogAction("CHECKOUT_FAIL", "POS", $"Checkout failed - empty cart | Cashier: {LoggedInUser}")
            Return
        End If

        Dim currentInput As Decimal = 0
        If Not String.IsNullOrWhiteSpace(txtAmountInput.Text) AndAlso
            (Not Decimal.TryParse(txtAmountInput.Text.Trim(), currentInput) OrElse currentInput < 0) Then
            MessageBox.Show("Enter a valid cash amount or clear Amount Input.")
            Return
        End If
        currentInput = Math.Round(currentInput, 2)
        Dim totalNowPaid As Decimal = Math.Round(totalPaid + currentInput, 2)

        If totalNowPaid < finalTotal Then
            Dim remaining As Decimal = Math.Round(finalTotal - totalNowPaid, 2)
            MessageBox.Show($"INSUFFICIENT PAYMENT{vbCrLf}{vbCrLf}Total Amount Due: ₱{finalTotal:N2}{vbCrLf}Amount Paid: ₱{totalNowPaid:N2}{vbCrLf}Remaining Balance: ₱{remaining:N2}{vbCrLf}{vbCrLf}Please enter the correct amount.", "Payment Not Complete", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AuditLogger.LogAction("CHECKOUT_FAIL", "POS", $"Insufficient payment | TransID: {currentOrderID} | Due: {finalTotal:N2} | Paid: {totalNowPaid:N2}")
            Return
        End If

        If currentInput > 0 AndAlso totalPaid < finalTotal Then
            If Not ProcessCashPayment() Then Return
        Else
            txtAmountInput.Clear()
        End If

        ' ✅ SIGURADUHIN MUNA ANG LAHAT NG HALAGA
        DeterminePaymentMethod()

        ' ✅ DITO NA KUNIN ANG SUKLI — HINDI NA MABABAGO KAHIT ANONG MANGYARI
        Dim finalChange As Decimal = cashChange
        RefreshDisplay()

        DeductStockFromInventory()

        ' ✅ IPASA ANG TAMANG SUKLI
        SaveSalesTransaction(finalChange)
        SaveToDailySalesSummary()

        MessageBox.Show(rtbReceipt.Text, "Official Receipt", MessageBoxButtons.OK, MessageBoxIcon.Information)
        AuditLogger.LogAction("TRANS_COMPLETE", "POS", $"Transaction completed | TransID: {currentOrderID} | Total: {finalTotal:N2} | Change: {finalChange:N2}")
        ResetAll()
    End Sub

    Private Sub DeductStockFromInventory()
        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()
                For Each row As DataGridViewRow In dgvCart.Rows
                    Dim barcode As String = row.Cells("Barcode").Value.ToString().Trim()
                    Dim qtySold As Integer = CInt(row.Cells("Qty").Value)
                    Dim updateQuery As String = "UPDATE inventory_information SET available = available - @qty WHERE TRIM(barcode) = @barcode AND TRIM(branch_id) = @branchId"
                    Using cmd As New NpgsqlCommand(updateQuery, conn)
                        cmd.Parameters.AddValue("@qty", qtySold)
                        cmd.Parameters.AddValue("@barcode", barcode.Trim())
                        cmd.Parameters.AddValue("@branchId", UserBranchCode.Trim())
                        cmd.ExecuteNonQuery()
                    End Using
                    AuditLogger.LogAction("STOCK_DEDUCT", "POS", $"Stock deducted | Barcode: {barcode} | Qty: {qtySold} | TransID: {currentOrderID}")
                Next
            End Using
        Catch ex As Exception
            MessageBox.Show("Inventory Error: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("ERROR", "POS", $"Stock deduct error | TransID: {currentOrderID} | Error: {ex.Message}")
        End Try
    End Sub

    Private Sub btnOnlinePayment_Click(sender As Object, e As EventArgs) Handles btnOnlinePayment.Click
        If dgvCart.Rows.Count = 0 Then
            MessageBox.Show("No transaction available for payment.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        'Commit the entered cash portion before offering the remaining amount online.
        If Not String.IsNullOrWhiteSpace(txtAmountInput.Text) Then
            Dim cashInput As Decimal
            If Not Decimal.TryParse(txtAmountInput.Text, cashInput) OrElse cashInput < 0 Then
                MessageBox.Show("Enter a valid cash amount or clear Amount Input before paying online.")
                Return
            End If
            If cashInput > 0 AndAlso Not ProcessCashPayment() Then Return
        End If
        Dim remainingToPay As Decimal = Math.Round(finalTotal - totalPaid, 2)
        If remainingToPay <= 0 Then
            MessageBox.Show("This transaction is already fully paid.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        AuditLogger.LogAction("OPEN_ONLINE_PAY", "POS", $"Opened online payment | TransID: {currentOrderID} | Remaining: {remainingToPay:N2}")
        Using frmOnline As New frmOnlinePayment()
            frmOnline.TransID = currentOrderID
            frmOnline.RemainingBalance = remainingToPay
            If frmOnline.ShowDialog(Me) = DialogResult.OK Then
                If Not String.IsNullOrWhiteSpace(frmOnline.ReferenceNo) AndAlso
                    Not creditedOnlineReferences.Add(frmOnline.PaymentMethod & ":" & frmOnline.ReferenceNo) Then
                    MessageBox.Show("This online payment is already included in the sale.")
                    Return
                End If
                Dim payAmount As Decimal = Math.Min(Math.Round(frmOnline.PaidAmount, 2), remainingToPay)
                totalPaid = Math.Round(totalPaid + payAmount, 2)
                onlineAmount += payAmount
                AuditLogger.LogAction("ONLINE_PAY", "POS", $"Online payment added | TransID: {currentOrderID} | Method: {frmOnline.PaymentMethod} | Amount: {payAmount:N2} | Ref: {frmOnline.ReferenceNo}")
                RefreshDisplay()
            End If
        End Using
    End Sub

    Private Sub btnDiscount_Click(sender As Object, e As EventArgs) Handles btnDiscount.Click
        If totalPaid > 0 Then
            MessageBox.Show("Apply discounts before accepting payment.")
            Return
        End If
        If dgvCart.Rows.Count = 0 Then
            MessageBox.Show("No items in the cart to apply discount.", "Empty Transaction", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        AuditLogger.LogAction("OPEN_DISC", "POS", $"Opened discount form | TransID: {currentOrderID}")
        Dim frmDisc As New frmPWDDiscount()
        frmDisc.TransactionTotal = totalAmount
        frmDisc.ORNumber = currentOrderID
        frmDisc.ShowDialog()
    End Sub

    Private Sub btnVoid_Click(sender As Object, e As EventArgs) Handles btnVoid.Click
        If totalPaid > 0 Then
            MessageBox.Show("Payments have already been recorded. Complete this sale before changing the cart.")
            Return
        End If
        If dgvCart.SelectedRows.Count = 0 Then
            MessageBox.Show("Please select an item to remove.", "No Item Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        If MessageBox.Show("Remove selected item from cart?", "CodeNect System Alliance", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            Dim barcode As String = dgvCart.SelectedRows(0).Cells("Barcode").Value.ToString().Trim()
            Dim qty As Integer = CInt(dgvCart.SelectedRows(0).Cells("Qty").Value)
            dgvCart.Rows.Remove(dgvCart.SelectedRows(0))
            ComputeTotal()
            AuditLogger.LogAction("REMOVE_ITEM", "POS", $"Item removed from cart | Barcode: {barcode} | Qty: {qty} | TransID: {currentOrderID}")
        End If
    End Sub

    Private Sub btnCancelTransaction_Click(sender As Object, e As EventArgs) Handles btnCancelTransaction.Click
        If totalPaid > 0 Then
            MessageBox.Show("This transaction has recorded payments. Complete the sale; refunds must be handled separately.")
            Return
        End If
        If MessageBox.Show("Cancel the entire transaction?", "CodeNect System Alliance", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            AuditLogger.LogAction("CANCEL_TRANS", "POS", $"Transaction cancelled | TransID: {currentOrderID} | Total: {finalTotal:N2}")
            ResetAll()
        End If
    End Sub

    Private Sub btnExit_Click(sender As Object, e As EventArgs) Handles btnExit.Click
        If MessageBox.Show("Are you sure you want to exit/logout?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            Me.Close()
        End If
    End Sub

    Private Sub ResetAll()
        dgvCart.Rows.Clear()
        btnCheckOut.Text = "0.00"
        lblChange.Text = "0.00"
        lblRemainingBalance.Text = ""
        lblRemainingBalance.Visible = False
        txtAmountInput.Clear()
        txtAmountInput.Enabled = False
        txtBarcode.Clear()
        txtBarcode.Focus()

        rtbReceipt.Clear()

        totalAmount = 0
        discountPercent = 0
        discountAmount = 0
        isVATExempt = False
        finalTotal = 0
        totalPaid = 0
        cashAmount = 0
        onlineAmount = 0
        cashChange = 0
        creditedOnlineReferences.Clear()
        dgvCart.ReadOnly = False
        Label6.Text = "-"
        paymentMethod = "Cash"
        currentOrderID = ""
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        AuditLogger.LogAction("OPEN_CASH_DECL", "POS", "Opened Cash Declaration form")
        frmCash_Declaration.Show(Me)
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        If totalPaid > 0 Then
            MessageBox.Show("Complete the partially paid sale before holding another transaction.")
            Return
        End If
        AuditLogger.LogAction("OPEN_HOLD", "POS", $"Opened Hold Transaction | TransID: {currentOrderID}")
        frmHold_Transaction.Show(Me)
        Me.Enabled = False
        frmHold_Transaction.TopMost = True
    End Sub

End Class
