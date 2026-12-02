Imports System.IO
Imports System.Net.Sockets
Imports System.Xml
Imports Npgsql

Public Class Login

    Public Shared LoggedInBranchID As String = ""
    Public Shared LoggedInAccountID As String = ""
    Public Shared LoggedInUserID As String = ""
    Private Shared Function VerifyBranchPassword(entered As String, stored As String) As Boolean
        If stored Is Nothing OrElse Not stored.StartsWith("$2", StringComparison.Ordinal) Then Return stored = entered
        Try
            Return BCrypt.Net.BCrypt.Verify(entered, stored)
        Catch ex As ArgumentException
            Return False
        Catch ex As BCrypt.Net.SaltParseException
            Return False
        End Try
    End Function

    Public Shared LoggedInUsername As String = ""
    Public Shared LoggedInUserType As String = ""

    Const maxAttempts As Integer = 3
    Private Const PLACEHOLDER_USER As String = "Enter Username"
    Private Const PLACEHOLDER_PASS As String = "Enter Password"

    Private Sub txt_GotFocus(sender As Object, e As EventArgs) Handles txtUsername.GotFocus, txtPassword.GotFocus
        Dim txt As TextBox = CType(sender, TextBox)
        lblError.Text = ""
        If txt.Text = PLACEHOLDER_USER OrElse txt.Text = PLACEHOLDER_PASS Then
            txt.Text = ""
            txt.ForeColor = Color.Black
            If txt.Name = "txtPassword" Then txt.PasswordChar = "●"c
        End If
    End Sub

    Private Sub txt_LostFocus(sender As Object, e As EventArgs) Handles txtUsername.LostFocus, txtPassword.LostFocus
        Dim txt As TextBox = CType(sender, TextBox)
        If String.IsNullOrWhiteSpace(txt.Text) Then
            If txt.Name = "txtUsername" Then
                txt.Text = PLACEHOLDER_USER
                txt.ForeColor = Color.Gray
            Else
                txt.Text = PLACEHOLDER_PASS
                txt.ForeColor = Color.Gray
                txt.PasswordChar = Nothing
            End If
        End If
    End Sub

    Private Sub btnlogin_Click(sender As Object, e As EventArgs) Handles btnlogin.Click
        lblError.Text = ""
        Dim username As String = If(txtUsername.Text = PLACEHOLDER_USER, "", txtUsername.Text.Trim())
        Dim password As String = If(txtPassword.Text = PLACEHOLDER_PASS, "", txtPassword.Text.Trim())

        If String.IsNullOrWhiteSpace(username) Then
            lblError.Text = "Please enter your Username"
            lblError.ForeColor = Color.OrangeRed
            txtUsername.Focus()
            AuditLogger.LogAction("LOGIN_VALIDATION", "Authentication", "Login attempt with empty username")
            Return
        End If
        If String.IsNullOrWhiteSpace(password) Then
            lblError.Text = "Please enter your Password"
            lblError.ForeColor = Color.OrangeRed
            txtPassword.Focus()
            AuditLogger.LogAction("LOGIN_VALIDATION", "Authentication", $"Login attempt with empty password for username: [{username}]")
            Return
        End If

        Try
            Dim userFound As Boolean = False

            Dim uid As String = ""
            Dim aid As String = ""
            Dim bid As String = ""
            Dim roleOrType As String = ""
            Dim stat As String = ""
            Dim uname As String = ""
            Dim pass As String = ""
            Dim attempts As String = "0"

            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()

                ' =====================================================
                ' 🎯 BRANCH USER (user_accounts table)
                ' =====================================================
                Dim qUser As String = "SELECT id, account_id, branch_id, user_type, status, username, password, login_attempts
                                      FROM user_accounts
                                      WHERE lower(trim(username)) = lower(trim(@u))
                                        AND upper(trim(user_type)) = ANY(@roles)
                                      LIMIT 1"

                Using cmdUser As New NpgsqlCommand(qUser, conn)
                    cmdUser.Parameters.AddValue("@u", username)
                    cmdUser.Parameters.AddWithValue("roles", frmDashboard.SupportedBranchRoles())
                    Using drUser = cmdUser.ExecuteReader()
                        If drUser.Read() Then
                            userFound = True
                            uid = drUser("id").ToString()
                            aid = drUser("account_id").ToString() ' ✅ Belongs to this Account
                            bid = drUser("branch_id").ToString()    ' ✅ RESTRICTED to THIS Branch ONLY
                            roleOrType = drUser("user_type").ToString().Trim()
                            stat = drUser("status").ToString().ToUpper()
                            uname = drUser("username").ToString()
                            pass = drUser("password").ToString()
                            attempts = drUser("login_attempts").ToString()
                        End If
                    End Using
                End Using

                ' =====================================================
                ' ✅ PROCESS LOGIN
                ' =====================================================
                If userFound Then
                    Dim attemptCount As Integer = Convert.ToInt32(attempts)

                    If stat = "LOCKED" Then
                        lblError.Text = "Account is LOCKED."
                        lblError.ForeColor = Color.Red
                        AuditLogger.LogAction("LOGIN_DENIED", "Authentication", $"Login rejected for [{uname}] – account locked")
                        Return
                    End If

                    If VerifyBranchPassword(password, pass) Then

                        If frmDashboard.ResolveRole(roleOrType) = "Cashier" AndAlso (String.IsNullOrWhiteSpace(bid) OrElse String.IsNullOrWhiteSpace(aid)) Then
                            lblError.Text = "A cashier account needs an assigned branch and account."
                            Return
                        End If
                        ' Update status & reset attempts
                        Using upd = New NpgsqlCommand("UPDATE user_accounts SET status='ONLINE', login_attempts=0 WHERE id=@id", conn)
                            upd.Parameters.AddValue("@id", uid)
                            upd.ExecuteNonQuery()
                        End Using

                        ' ✅ SESSION & SCOPE SETUP
                        LoggedInUserID = uid
                        LoggedInAccountID = aid
                        LoggedInBranchID = bid
                        LoggedInUsername = uname
                        LoggedInUserType = roleOrType

                        DBConnection.CurrentUserAccountID = aid
                        DBConnection.CurrentUserBranchID = bid
                        DBConnection.CurrentLoggedInUser = uname
                        DBConnection.CurrentUserType = roleOrType

                        AuditLogger.LogAction("LOGIN_SUCCESS", "Authentication",
                            $"User [{uname}] | AccountID: [{aid}] | BranchID: [{bid}]")

                        Dim landing As Form
                        If frmDashboard.ResolveRole(roleOrType) = "Cashier" Then
                            landing = frmPOS_System
                        Else
                            landing = frmDashboard
                        End If
                        AddHandler landing.FormClosed, AddressOf BranchMenuClosed
                        landing.Show()
                        Me.Hide()
                        Return
                    Else

                        attemptCount += 1

                        If attemptCount >= maxAttempts Then
                            Using lck = New NpgsqlCommand("UPDATE user_accounts SET status='LOCKED', login_attempts=@att WHERE id=@id", conn)
                                lck.Parameters.AddValue("@att", attemptCount)
                                lck.Parameters.AddValue("@id", uid)
                                lck.ExecuteNonQuery()
                            End Using
                            lblError.Text = "ACCOUNT LOCKED! Too many failed attempts."
                            lblError.ForeColor = Color.Red
                        Else
                            Using updAtt = New NpgsqlCommand("UPDATE user_accounts SET login_attempts=@att WHERE id=@id", conn)
                                updAtt.Parameters.AddValue("@att", attemptCount)
                                updAtt.Parameters.AddValue("@id", uid)
                                updAtt.ExecuteNonQuery()
                            End Using
                            lblError.Text = "Wrong Password. Attempts left: " & (maxAttempts - attemptCount)
                            lblError.ForeColor = Color.OrangeRed
                        End If
                        Return
                    End If
                End If

                If Not userFound Then
                    AuditLogger.LogAction("LOGIN_FAILED", "Authentication", $"Username not found: [{username}]")
                    lblError.Text = "No desktop account matches this username."
                    lblError.ForeColor = Color.OrangeRed
                End If

            End Using

        Catch ex As Exception
            Dim dnsException = TryCast(ex.GetBaseException(), SocketException)
            If dnsException IsNot Nothing AndAlso
                (dnsException.SocketErrorCode = SocketError.HostNotFound OrElse
                 dnsException.SocketErrorCode = SocketError.NoData OrElse
                 dnsException.SocketErrorCode = SocketError.TryAgain) Then
                lblError.Text = "Cannot find the database server. Check your internet connection."
            Else
                lblError.Text = "System Error: " & ex.Message
            End If
            lblError.ForeColor = Color.Red
            AuditLogger.LogAction("SYSTEM_ERROR", "Authentication", $"Login error: {ex.Message}")
        End Try
    End Sub

    Private Sub BranchMenuClosed(sender As Object, e As FormClosedEventArgs)
        If e.CloseReason <> CloseReason.ApplicationExitCall Then Me.Close()
    End Sub

    Private Sub btnShowPass_Click(sender As Object, e As EventArgs) Handles btnShowPass.Click
        txtPassword.PasswordChar = If(txtPassword.PasswordChar = "●"c, Char.MinValue, "●"c)
    End Sub

    Private Sub LinkLabel1_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles LinkLabel1.LinkClicked
        Me.Hide()
        Account_Recovery.Show()
    End Sub
End Class