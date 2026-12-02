Imports Npgsql

Public Class frmOnlinePayment
    Private invoice As Newtonsoft.Json.Linq.JObject
    Private processingPayment As Boolean
    Private paymentVerified As Boolean
    Private ReadOnly Property PendingInvoiceFile As String
        Get
            Dim identity = $"{Login.LoggedInAccountID}|{Login.LoggedInBranchID}|{TransID}"
            Using sha = System.Security.Cryptography.SHA256.Create()
                Dim name = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(identity))).Replace("-", "")
                Return IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodeNect", "Xendit", name & ".json")
            End Using
        End Get
    End Property

    Public Property TransID As String = ""
    Public Property RemainingBalance As Decimal = 0
    Public Property PaidAmount As Decimal = 0
    Public Property PaymentMethod As String = ""
    Public Property ReferenceNo As String = ""
    Public Property SenderName As String = ""
    Public Property Remarks As String = ""

    Private Sub frmOnlinePayment_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblTransactionID.Text = TransID
        lblTotalDue.Text = RemainingBalance.ToString("N2")

        cboPaymentMethod.Items.Clear()
        cboPaymentMethod.Items.AddRange({"GCash", "Maya", "Bank Transfer", "Credit Card", "Debit Card"})
        If cboPaymentMethod.Items.Count > 0 Then cboPaymentMethod.SelectedIndex = 0
        UpdateReferenceInput()
        Label1.Text = "Amount to pay (full or partial):"
        Label4.Text = "Xendit Reference Number:"

        txtAmountPaid.Text = RemainingBalance.ToString("N2")
        txtReferenceNumber.Clear()
        txtSender.Clear()
        rtbremarks.Clear()
        If IO.File.Exists(PendingInvoiceFile) Then
            Try
                invoice = Newtonsoft.Json.Linq.JObject.Parse(IO.File.ReadAllText(PendingInvoiceFile))
                txtAmountPaid.Text = CDec(invoice("amount")).ToString("N2")
                cboPaymentMethod.SelectedItem = CStr(invoice("pos_method"))
                txtAmountPaid.ReadOnly = True
                cboPaymentMethod.Enabled = False
                txtReferenceNumber.ReadOnly = True
                txtReferenceNumber.Text = CStr(invoice("id"))
                btnCheckOut.Text = "Check payment"
            Catch
                btnCheckOut.Enabled = False
                MessageBox.Show("Pending invoice could not be loaded. Reconcile this transaction in Xendit before accepting another payment.")
            End Try
        End If
        txtAmountPaid.Focus()
        txtAmountPaid.SelectAll()

        AuditLogger.LogAction("OPEN", "Payments", $"Opened Online Payment form | TransID: {TransID} | Balance: {RemainingBalance:N2}")
    End Sub

    Private Sub txtAmountPaid_Leave(sender As Object, e As EventArgs) Handles txtAmountPaid.Leave
        If invoice IsNot Nothing Then Return
        Dim inputAmt As Decimal = 0
        If Decimal.TryParse(txtAmountPaid.Text.Trim(), inputAmt) Then
            If inputAmt > RemainingBalance Then
                MessageBox.Show($"You can only pay up to ₱{RemainingBalance:N2}.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information)
                inputAmt = RemainingBalance
                AuditLogger.LogAction("VALIDATION", "Payments", $"Payment amount capped to balance | TransID: {TransID}")
            End If
            txtAmountPaid.Text = Math.Round(inputAmt, 2).ToString("N2")
        Else
            txtAmountPaid.Text = "0.00"
        End If
    End Sub

    Private Sub PaymentMethodChanged(sender As Object, e As EventArgs) Handles cboPaymentMethod.SelectedIndexChanged
        UpdateReferenceInput()
    End Sub

    Private Sub UpdateReferenceInput()
        Dim usesXendit = cboPaymentMethod.Text = "GCash" OrElse cboPaymentMethod.Text = "Maya"
        txtReferenceNumber.ReadOnly = usesXendit
        If invoice Is Nothing Then txtReferenceNumber.Clear()
        Label4.Text = If(usesXendit, "Xendit reference (automatic):", "Reference Number:")
    End Sub

    Private Sub txtAmountPaid_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtAmountPaid.KeyPress
        If Not Char.IsControl(e.KeyChar) AndAlso Not Char.IsDigit(e.KeyChar) AndAlso e.KeyChar <> "." Then
            e.Handled = True
        End If
        If e.KeyChar = "." AndAlso txtAmountPaid.Text.Contains(".") Then
            e.Handled = True
        End If
    End Sub

    Private Async Sub btnCheckOut_Click(sender As Object, e As EventArgs) Handles btnCheckOut.Click
        If processingPayment Then Return
        txtAmountPaid_Leave(Nothing, Nothing)

        If String.IsNullOrWhiteSpace(cboPaymentMethod.Text) Then
            MessageBox.Show("Please select a payment method first.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AuditLogger.LogAction("SAVE_FAILED", "Payments", $"No payment method selected | TransID: {TransID}")
            Return
        End If

        Dim inputAmt As Decimal
        If Not Decimal.TryParse(txtAmountPaid.Text.Trim(), inputAmt) OrElse inputAmt <= 0 Then
            MessageBox.Show("Please enter a valid amount greater than 0.", "Maling Input", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtAmountPaid.SelectAll()
            AuditLogger.LogAction("SAVE_FAILED", "Payments", $"Invalid/zero amount entered | TransID: {TransID}")
            Return
        End If
        If inputAmt > RemainingBalance Then
            MessageBox.Show("The online payment exceeds the remaining balance. Reconcile the pending invoice before continuing.")
            Return
        End If

        If cboPaymentMethod.Text = "GCash" OrElse cboPaymentMethod.Text = "Maya" Then
            processingPayment = True
            btnCheckOut.Enabled = False
            Try
                If invoice Is Nothing Then
                    Dim payload As New Newtonsoft.Json.Linq.JObject From {
                        {"external_id", $"POS-{Login.LoggedInAccountID}-{Login.LoggedInBranchID}-{TransID}-{Guid.NewGuid():N}"},
                        {"amount", Decimal.Round(inputAmt, 2)}, {"currency", "PHP"},
                        {"description", $"POS transaction {TransID}"}, {"invoice_duration", 900},
                        {"payment_methods", New Newtonsoft.Json.Linq.JArray(If(cboPaymentMethod.Text = "GCash", "GCASH", "PAYMAYA"))}
                    }
                    invoice = Await XenditRequest(System.Net.Http.HttpMethod.Post, "v2/invoices", payload)
                    invoice("pos_method") = cboPaymentMethod.Text
                    IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(PendingInvoiceFile))
                    IO.File.WriteAllText(PendingInvoiceFile, invoice.ToString())
                    txtAmountPaid.ReadOnly = True
                    cboPaymentMethod.Enabled = False
                    txtReferenceNumber.ReadOnly = True
                    txtReferenceNumber.Text = CStr(invoice("id"))
                    btnCheckOut.Text = "Check payment"
                    OpenXenditCheckout()
                End If
                Dim current = Await XenditRequest(System.Net.Http.HttpMethod.Get, "v2/invoices/" & Uri.EscapeDataString(CStr(invoice("id"))))
                If CStr(current("external_id")) <> CStr(invoice("external_id")) OrElse
                    CStr(current("currency")) <> "PHP" OrElse CDec(current("amount")) <> CDec(invoice("amount")) Then
                    Throw New InvalidOperationException("Invoice details do not match this payment.")
                End If
                Dim status = CStr(current("status"))
                If status <> "PAID" AndAlso status <> "SETTLED" Then
                    If status = "EXPIRED" Then
                        IO.File.Delete(PendingInvoiceFile)
                        invoice = Nothing
                        txtAmountPaid.ReadOnly = False
                        cboPaymentMethod.Enabled = True
                        txtReferenceNumber.ReadOnly = False
                        txtReferenceNumber.Clear()
                        btnCheckOut.Text = "Check out"
                        MessageBox.Show("Invoice expired. No payment was recorded. You can try again.")
                    Else
                        MessageBox.Show("Payment is pending. Complete checkout in the browser, then click Check payment.")
                        OpenXenditCheckout()
                    End If
                    Return
                End If
                If CDec(current("paid_amount")) <> CDec(invoice("amount")) Then Throw New InvalidOperationException("Paid amount mismatch.")
                inputAmt = CDec(invoice("amount"))
            Catch ex As Exception
                MessageBox.Show("Unable to complete Xendit payment: " & ex.Message, "Online Payment", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            Finally
                processingPayment = False
                btnCheckOut.Enabled = True
            End Try
        End If

        PaidAmount = inputAmt
        PaymentMethod = cboPaymentMethod.Text.Trim()
        ReferenceNo = txtReferenceNumber.Text.Trim()
        SenderName = txtSender.Text.Trim()
        Remarks = rtbremarks.Text.Trim()

        If SavePaymentToDatabase() Then
            paymentVerified = True
            If invoice IsNot Nothing Then
                Try
                    IO.File.Delete(PendingInvoiceFile)
                Catch
                    'A recovered invoice is deduplicated by reference when saved again.
                End Try
            End If
            AuditLogger.LogAction("INSERT", "Payments", $"Payment saved | TransID: {TransID} | Method: {PaymentMethod} | Amount: {PaidAmount:N2} | Ref: {ReferenceNo}")
            Me.DialogResult = DialogResult.OK
            Me.Close()
        End If
    End Sub

    Private Async Sub btnExit_Click(sender As Object, e As EventArgs) Handles btnExit.Click
        If processingPayment Then Return
        If invoice IsNot Nothing Then
            processingPayment = True
            Try
                Await XenditRequest(System.Net.Http.HttpMethod.Post, "invoices/" & Uri.EscapeDataString(CStr(invoice("id"))) & "/expire!")
                Dim current = Await XenditRequest(System.Net.Http.HttpMethod.Get, "v2/invoices/" & Uri.EscapeDataString(CStr(invoice("id"))))
                If CStr(current("status")) <> "EXPIRED" Then
                    MessageBox.Show("The invoice may already be paid. Click Check payment before leaving.")
                    Return
                End If
                invoice = Nothing
                IO.File.Delete(PendingInvoiceFile)
            Catch ex As Exception
                MessageBox.Show("Unable to cancel invoice. Check payment before leaving. " & ex.Message)
                Return
            Finally
                processingPayment = False
            End Try
        End If
        AuditLogger.LogAction("CANCEL", "Payments", $"Payment cancelled | TransID: {TransID}")
        Me.DialogResult = DialogResult.Cancel
        Me.Close()
    End Sub

    Private Sub OnlinePaymentClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If processingPayment OrElse (invoice IsNot Nothing AndAlso Not paymentVerified) Then
            e.Cancel = True
            If Not processingPayment Then MessageBox.Show("Use Exit to cancel the invoice or Check payment to verify it.")
        End If
    End Sub

    Private Sub OpenXenditCheckout()
        Dim address As Uri = Nothing
        If Not Uri.TryCreate(CStr(invoice("invoice_url")), UriKind.Absolute, address) OrElse address.Scheme <> "https" OrElse
            Not address.Host.EndsWith(".xendit.co", StringComparison.OrdinalIgnoreCase) Then Throw New InvalidOperationException("Invalid Xendit checkout URL.")
        Process.Start(New ProcessStartInfo(address.AbsoluteUri) With {.UseShellExecute = True})
    End Sub

    Private Shared Async Function XenditRequest(method As System.Net.Http.HttpMethod, path As String, Optional payload As Newtonsoft.Json.Linq.JObject = Nothing) As Threading.Tasks.Task(Of Newtonsoft.Json.Linq.JObject)
        'Read the latest user setting even if the POS inherited an older environment.
        Dim key = Environment.GetEnvironmentVariable("XENDIT_SECRET_KEY", EnvironmentVariableTarget.User)
        If String.IsNullOrWhiteSpace(key) Then key = Environment.GetEnvironmentVariable("XENDIT_SECRET_KEY")
        If String.IsNullOrWhiteSpace(key) Then Throw New InvalidOperationException("Set XENDIT_SECRET_KEY on this cashier computer and restart the POS.")
        key = key.Trim()
        Using client As New System.Net.Http.HttpClient() With {.BaseAddress = New Uri("https://api.xendit.co/"), .Timeout = TimeSpan.FromSeconds(30)}
            client.DefaultRequestHeaders.Authorization = New System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(key & ":")))
            Using request As New System.Net.Http.HttpRequestMessage(method, path)
                If payload IsNot Nothing Then request.Content = New System.Net.Http.StringContent(payload.ToString(), System.Text.Encoding.UTF8, "application/json")
                Using response = Await client.SendAsync(request)
                    Dim body = Await response.Content.ReadAsStringAsync()
                    If Not response.IsSuccessStatusCode Then
                        Dim code As String = ""
                        Try
                            code = CStr(Newtonsoft.Json.Linq.JObject.Parse(body)("error_code"))
                        Catch
                            'The provider can return a non-JSON gateway error.
                        End Try
                        If response.StatusCode = Net.HttpStatusCode.Forbidden Then
                            Throw New InvalidOperationException("Xendit denied this API key (HTTP 403, " & code & "). In the Xendit dashboard, select the matching Test/Live mode, open Settings > Developers > API Keys, and enable Money-in Write permission for the secret key. Then retry. No online payment has been recorded.")
                        End If
                        If response.StatusCode = Net.HttpStatusCode.Unauthorized Then
                            Throw New InvalidOperationException("Xendit rejected the secret key (HTTP 401). Update XENDIT_SECRET_KEY with a valid secret key for the correct Test/Live account.")
                        End If
                        Throw New InvalidOperationException($"Xendit returned HTTP {CInt(response.StatusCode)} ({code}). Check the payment channel and request settings in Xendit.")
                    End If
                    Return Newtonsoft.Json.Linq.JObject.Parse(body)
                End Using
            End Using
        End Using
    End Function

    Private Function SavePaymentToDatabase() As Boolean
        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim sql As String = "
                    INSERT INTO payments (
                        account_id, branch_id, transaction_id, user_id,
                        amountpaid, paymentmethod, referencenumber, sender,
                        remarks, paymentdate, status
                    ) VALUES (
                        @AccountID, @BranchID, @TransID, @UserID,
                        @Amount, @Method, @RefNo, @Sender,
                        @Remarks, NOW(), 'Completed'
                    )"

                Using cmd As New NpgsqlCommand(sql, conn)
                    cmd.Parameters.AddValue("@AccountID", Login.LoggedInAccountID)
                    cmd.Parameters.AddValue("@BranchID", Login.LoggedInBranchID)
                    cmd.Parameters.AddValue("@TransID", TransID)
                    cmd.Parameters.AddValue("@UserID", Login.LoggedInUserID)
                    cmd.Parameters.AddValue("@Amount", PaidAmount)
                    cmd.Parameters.AddValue("@Method", PaymentMethod)
                    cmd.Parameters.AddValue("@RefNo", If(String.IsNullOrWhiteSpace(ReferenceNo), DBNull.Value, ReferenceNo))
                    cmd.Parameters.AddValue("@Sender", If(String.IsNullOrWhiteSpace(SenderName), DBNull.Value, SenderName))
                    cmd.Parameters.AddValue("@Remarks", If(String.IsNullOrWhiteSpace(Remarks), DBNull.Value, Remarks))

                    conn.Open()
                    Using paymentTransaction = conn.BeginTransaction()
                        cmd.Transaction = paymentTransaction
                        If invoice IsNot Nothing Then
                            Using guard As New NpgsqlCommand("SELECT pg_advisory_xact_lock(hashtext(@reference))", conn, paymentTransaction)
                                guard.Parameters.AddValue("@reference", ReferenceNo)
                                guard.ExecuteNonQuery()
                            End Using
                            Using existing As New NpgsqlCommand("SELECT COUNT(*) FROM payments WHERE referencenumber = @reference AND status = 'Completed'", conn, paymentTransaction)
                                existing.Parameters.AddValue("@reference", ReferenceNo)
                                If Convert.ToInt64(existing.ExecuteScalar()) > 0 Then
                                    paymentTransaction.Commit()
                                    Return True
                                End If
                            End Using
                        End If
                        cmd.ExecuteNonQuery()
                        paymentTransaction.Commit()
                    End Using
                End Using
            End Using
            Return True
        Catch ex As Exception
            MessageBox.Show("Error saving payment: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("ERROR", "Payments", $"Save failed | TransID: {TransID} | Error: {ex.Message}")
            Return False
        End Try
    End Function

End Class
