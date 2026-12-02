Imports System.IO
Imports Npgsql

Public Class ADD_Branch

    Dim logoImageData() As Byte = Nothing
    Private currentAccountID As String = ""
    Private currentAccountName As String = ""

    Private Sub ADD_Branch_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        GetAccountDetails()
        GenerateBranchID()
        SetupBusinessTypeCombo()
        AuditLogger.LogAction("OPEN", "Branch Management", "Opened Add New Branch form")
    End Sub

    Private Sub SetupBusinessTypeCombo()
        cmbBusinessType.Items.Clear()
        cmbBusinessType.DropDownStyle = ComboBoxStyle.DropDownList
        Dim mainOfficeExists As Boolean = CheckIfMainOfficeExists()

        If Not mainOfficeExists Then
            cmbBusinessType.Items.Add("MAIN OFFICE")
        End If

        cmbBusinessType.Items.AddRange({
            "MAIN OFFICE",
            "BRANCH",
            "RETAIL STORE",
            "WHOLESALE OUTLET",
            "FOOD OUTLET",
            "SERVICE CENTER",
            "WAREHOUSE",
            "OFFICE ONLY"
        })
    End Sub

    Private Function CheckIfMainOfficeExists() As Boolean
        If String.IsNullOrEmpty(currentAccountID) Then Return False

        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()
                Dim cmd As New NpgsqlCommand("SELECT COUNT(*) FROM branches WHERE account_id = @AID AND business_type = 'MAIN OFFICE'", conn)
                cmd.Parameters.AddValue("@AID", currentAccountID)
                Return CInt(cmd.ExecuteScalar()) > 0
            End Using
        Catch
            Return False
        End Try
    End Function

    Private Sub GetAccountDetails()
        Try
            If String.IsNullOrEmpty(Login.LoggedInAccountID) Then
                MessageBox.Show("No logged-in account found. Please log in first.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Me.Close()
                Return
            End If

            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()
                Dim cmd As New NpgsqlCommand("SELECT account_id, account FROM account WHERE account_id = @AID", conn)
                cmd.Parameters.AddValue("@AID", Login.LoggedInAccountID)

                Using reader As NpgsqlDataReader = cmd.ExecuteReader()
                    If reader.Read() Then
                        currentAccountID = reader("ACCOUNT_ID").ToString().Trim()
                        currentAccountName = reader("ACCOUNT").ToString().Trim()
                    Else
                        MessageBox.Show("Account information not found.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        Me.Close()
                    End If
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error loading account details: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Me.Close()
        End Try
    End Sub

    Private Sub GenerateBranchID()
        Dim datePart As String = DateTime.Now.ToString("yyyyMMdd")
        Static rnd As New Random()
        lblBranchID.Text = $"{datePart}-{rnd.Next(1000, 9999)}"
    End Sub

    Private Sub picBusinessLogo_DoubleClick(sender As Object, e As EventArgs) Handles picBusinessLogo.DoubleClick
        Using ofd As New OpenFileDialog()
            ofd.Title = "Select Business Logo"
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp"

            If ofd.ShowDialog() = DialogResult.OK Then
                Try
                    picBusinessLogo.Image = Image.FromFile(ofd.FileName)
                    picBusinessLogo.SizeMode = PictureBoxSizeMode.StretchImage

                    Using ms As New MemoryStream()
                        picBusinessLogo.Image.Save(ms, picBusinessLogo.Image.RawFormat)
                        logoImageData = ms.ToArray()
                    End Using
                    AuditLogger.LogAction("UPLOAD", "Branch Management", $"Uploaded logo for branch: {txtBranch.Text.Trim()}")
                Catch ex As Exception
                    MessageBox.Show("Failed to load image: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    AuditLogger.LogAction("UPLOAD_FAILED", "Branch Management", $"Failed to upload logo: {ex.Message}")
                End Try
            End If
        End Using
    End Sub

    Private Sub ClearInputs()
        txtBranch.Clear()
        txtTIN.Clear()
        txtAddress.Clear()
        txtEmail.Clear()
        txtContact.Clear()
        txtManager.Clear() ' ✅ TextBox na ang Manager
        cmbBusinessType.SelectedIndex = -1
        picBusinessLogo.Image = Nothing
        logoImageData = Nothing
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        AuditLogger.LogAction("CANCEL", "Branch Management", "Cancelled Add New Branch form")
        Me.Close()
    End Sub

    ' ✅ TUMATAWAG MULA SA Select_Branch — Branch Name LANG ang ilalagay
    Public Sub FillBranchName(branchName As String)
        txtBranch.Text = branchName
    End Sub

    Private Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        If String.IsNullOrWhiteSpace(txtBranch.Text) Or
           String.IsNullOrWhiteSpace(txtTIN.Text) Or
           String.IsNullOrWhiteSpace(txtAddress.Text) Or
           String.IsNullOrWhiteSpace(txtEmail.Text) Or
           String.IsNullOrWhiteSpace(txtContact.Text) Or
           String.IsNullOrWhiteSpace(txtManager.Text) Or ' ✅ TextBox na
           cmbBusinessType.SelectedIndex = -1 Then

            MessageBox.Show("Please fill in all required fields.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AuditLogger.LogAction("SAVE_FAILED", "Branch Management", $"Incomplete fields when adding branch: {txtBranch.Text.Trim()}")
            Return
        End If

        If String.IsNullOrEmpty(currentAccountID) Then
            MessageBox.Show("Account data not found. Close and reopen the form.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("SAVE_FAILED", "Branch Management", "No active account found when saving branch")
            Return
        End If

        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()
                Dim cmd As New NpgsqlCommand(
                    "INSERT INTO branches (account_id, account, branch_id, branch, tin, tin_registered, business_type, branch_photo, address, email, contact, manager, sales, registration_date, status) " &
                    "VALUES (@AID, @ACC, @BID, @BRN, @TIN, 'REGISTERED', @BT, @LOGO, @ADDR, @EML, @CONT, @MGR, '0.00', CURRENT_DATE, 'ACTIVE')", conn)

                cmd.Parameters.AddValue("@AID", currentAccountID)
                cmd.Parameters.AddValue("@ACC", currentAccountName)
                cmd.Parameters.AddValue("@BID", lblBranchID.Text.Trim())
                cmd.Parameters.AddValue("@BRN", txtBranch.Text.Trim())
                cmd.Parameters.AddValue("@TIN", txtTIN.Text.Trim())
                cmd.Parameters.AddValue("@BT", cmbBusinessType.Text)
                cmd.Parameters.AddValue("@LOGO", If(logoImageData IsNot Nothing, logoImageData, DBNull.Value))
                cmd.Parameters.AddValue("@ADDR", txtAddress.Text.Trim())
                cmd.Parameters.AddValue("@EML", txtEmail.Text.Trim())
                cmd.Parameters.AddValue("@CONT", txtContact.Text.Trim())
                cmd.Parameters.AddValue("@MGR", txtManager.Text.Trim()) ' ✅ TextBox na

                cmd.ExecuteNonQuery()
            End Using

            MessageBox.Show("Branch saved successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)
            AuditLogger.LogAction("INSERT", "Branch Management", $"Added new branch | ID: {lblBranchID.Text.Trim()} | Name: {txtBranch.Text.Trim()} | Manager: {txtManager.Text.Trim()}")

            ClearInputs()
            GenerateBranchID()
            SetupBusinessTypeCombo()
        Catch ex As Exception
            MessageBox.Show("An error occurred: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("SAVE_FAILED", "Branch Management", $"Error saving branch: {ex.Message}")
        End Try
    End Sub

    ' ✅ Buksan ang Select_Branch form
    Private Sub btnSelectBranch_Click(sender As Object, e As EventArgs) Handles btnSelectBranch.Click
        Dim selBranch As New Select_Branch()
        selBranch.ShowDialog()
    End Sub

End Class