Imports System.Text.RegularExpressions
Imports BCrypt.Net.BCrypt
Imports Npgsql

Public Class Account_Recovery
    Private currentRecoveryID As String = String.Empty

    Private Sub Account_Recovery_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        GenerateRecoveryID()
        LoadRecoveryReasons()
        txtNewPassword.PasswordChar = "●"c
        txtConfirmPassword.PasswordChar = "●"c
        lblPasswordverification.Text = String.Empty
    End Sub

    Private Sub GenerateRecoveryID()
        Dim rnd As New Random()
        currentRecoveryID = rnd.Next(100000, 999999).ToString()
    End Sub

    Private Sub LoadRecoveryReasons()
        cboReason.DropDownStyle = ComboBoxStyle.DropDownList
        cboReason.Items.Clear()
        cboReason.Items.AddRange({
            "Forgot my password",
            "Account locked out",
            "Password compromised",
            "Security concern",
            "Unauthorized access attempt",
            "Other reason"
        })
    End Sub

    Private Sub AccountInputChanged(sender As Object, e As EventArgs) Handles txtEmail.TextChanged, txtUsername.TextChanged
        lblRecoveryError.Text = String.Empty
    End Sub

    Private Sub txtNewPassword_TextChanged(sender As Object, e As EventArgs) Handles txtNewPassword.TextChanged
        CheckPasswordStrength(txtNewPassword.Text)
    End Sub

    Private Function CountPasswordTypes(pass As String) As Integer
        Dim metCount As Integer = 0
        If Regex.IsMatch(pass, "[A-Z]") Then metCount += 1
        If Regex.IsMatch(pass, "[a-z]") Then metCount += 1
        If Regex.IsMatch(pass, "[0-9]") Then metCount += 1
        If Regex.IsMatch(pass, "[^a-zA-Z0-9]") Then metCount += 1
        Return metCount
    End Function

    Private Sub CheckPasswordStrength(pass As String)
        Dim metCount As Integer = CountPasswordTypes(pass)

        If String.IsNullOrWhiteSpace(pass) Then
            lblPasswordverification.Text = String.Empty
        ElseIf pass.Length < 8 Then
            lblPasswordverification.Text = "At least 8 characters long"
            lblPasswordverification.ForeColor = Color.OrangeRed
        ElseIf metCount < 3 Then
            lblPasswordverification.Text = $"Need at least 3 types (you have {metCount})"
            lblPasswordverification.ForeColor = Color.DarkOrange
        Else
            lblPasswordverification.Text = "Password meets requirements"
            lblPasswordverification.ForeColor = Color.Green
        End If
    End Sub

    Private Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblRecoveryError.Text = String.Empty
        Dim username As String = txtUsername.Text.Trim()
        Dim email As String = txtEmail.Text.Trim()

        If username.Length = 0 Then
            lblRecoveryError.Text = "Enter your username."
            txtUsername.Focus()
            Return
        End If

        If email.Length > 150 OrElse Not Regex.IsMatch(email, "^[^@\s]+@[^@\s]+\.[^@\s]+$") Then
            lblRecoveryError.Text = "Enter a valid email address."
            txtEmail.Focus()
            Return
        End If

        Dim matchedUsername As String
        Dim matchedEmail As String
        Dim accountID As Object
        Dim branchID As Object

        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()
                Const lookupSql As String = "
                    SELECT username, email, account_id, branch_id
                    FROM user_accounts
                    WHERE lower(trim(username)) = lower(@username)
                      AND lower(trim(email)) = lower(@email)
                      AND upper(trim(user_type)) = ANY(@roles)
                    LIMIT 2"

                Using lookup As New NpgsqlCommand(lookupSql, conn)
                    lookup.Parameters.AddWithValue("username", username)
                    lookup.Parameters.AddWithValue("email", email)
                    lookup.Parameters.AddWithValue("roles", frmDashboard.SupportedBranchRoles())
                    Using reader = lookup.ExecuteReader()
                        If Not reader.Read() Then
                            lblRecoveryError.Text = "No account matches this username and email."
                            Return
                        End If

                        matchedUsername = reader.GetString(0).Trim()
                        matchedEmail = reader.GetString(1).Trim()
                        accountID = reader.GetValue(2)
                        branchID = reader.GetValue(3)

                        If reader.Read() Then
                            lblRecoveryError.Text = "More than one account matches. Contact support."
                            Return
                        End If
                    End Using
                End Using

                Dim pass As String = txtNewPassword.Text.Trim()
                If pass.Length = 0 OrElse String.IsNullOrWhiteSpace(txtConfirmPassword.Text) Then
                    lblRecoveryError.Text = "Enter and confirm your new password."
                    Return
                End If
                If pass <> txtConfirmPassword.Text.Trim() Then
                    lblRecoveryError.Text = "Passwords do not match."
                    Return
                End If
                If pass.Length < 8 OrElse CountPasswordTypes(pass) < 3 Then
                    lblRecoveryError.Text = "Use at least 8 characters and 3 character types."
                    Return
                End If
                If cboReason.SelectedIndex = -1 Then
                    lblRecoveryError.Text = "Select a reason for the recovery request."
                    Return
                End If

                Using cmd As New NpgsqlCommand("
                    INSERT INTO recovery (
                        recovery_id, username, account_id, branch_id, email, new_password, reason, status
                    ) VALUES (
                        @RID, @USER, @ACCID, @BRNID, @EMAIL, @PASS, @REASON, 'PENDING'
                    )", conn)
                    cmd.Parameters.AddValue("@RID", currentRecoveryID)
                    cmd.Parameters.AddValue("@USER", matchedUsername)
                    cmd.Parameters.AddValue("@ACCID", accountID)
                    cmd.Parameters.AddValue("@BRNID", branchID)
                    cmd.Parameters.AddValue("@EMAIL", matchedEmail)
                    cmd.Parameters.AddValue("@PASS", BCrypt.Net.BCrypt.HashPassword(pass))
                    cmd.Parameters.AddValue("@REASON", cboReason.Text)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            lblRecoveryError.Text = "Unable to submit the recovery request. Please try again."
            AuditLogger.LogAction("RECOVERY_FAILED", "Account Recovery", "Recovery request error: " & ex.GetType().Name)
            Return
        End Try

        AuditLogger.LogAction("RECOVERY_SUBMIT", "Account Recovery", $"ID:{currentRecoveryID} | User:{matchedUsername}")
        MessageBox.Show("Request submitted successfully!" & vbCrLf & "Your request is pending review.", "Sent", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Me.Close()
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        Me.Hide()
        Application.Restart()
    End Sub
End Class