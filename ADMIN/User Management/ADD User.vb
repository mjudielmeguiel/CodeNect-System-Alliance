Imports System.IO
Imports Npgsql

Public Class Add_User

    Private rnd As New Random()

    Private Sub Add_User_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        cboUserType.Items.AddRange({
            "Branch Administrator", "IT Support", "Branch Manager", "Supervisor",
            "Cashier", "Receiving Department Unit", "Inventory Clerk", "Sales Staff"
        })
        LoadBranches()
        lblUserID.Text = GenerateUniqueUserID().ToString()
        txtPassword.Text = "Password1*"
        txtConfirmPassword.Text = "Password1*"
        txtPassword.PasswordChar = "*"c
        txtConfirmPassword.PasswordChar = "*"c
        AuditLogger.LogAction("OPEN_ADD_USER", "AddUser", "Opened Add New User form")
    End Sub

    Private Sub LoadBranches()
        Try
            cboBranch.Items.Clear()
            Using Conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim sql As String = "SELECT branch FROM branches WHERE account_id = @AccID ORDER BY branch"
                Using cmd As New NpgsqlCommand(sql, Conn)
                    cmd.Parameters.AddValue("@AccID", Login.LoggedInAccountID)
                    Conn.Open()
                    Using dr As NpgsqlDataReader = cmd.ExecuteReader()
                        While dr.Read()
                            cboBranch.Items.Add(dr("BRANCH").ToString().Trim())
                        End While
                    End Using
                End Using
            End Using
            AuditLogger.LogAction("BRANCHES_LOADED", "AddUser", "Branch list loaded for user assignment")
        Catch ex As Exception
            MessageBox.Show("Error loading branches: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("ERROR", "AddUser", $"Load branches failed | Error: {ex.Message}")
        End Try
    End Sub

    Private Function GetBranchID(branchName As String) As String
        Dim brID As String = "0"
        Try
            Using Conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim sql As String = "SELECT branch_id FROM branches WHERE branch = @Name AND account_id = @Acc"
                Using cmd As New NpgsqlCommand(sql, Conn)
                    cmd.Parameters.AddValue("@Name", branchName.Trim())
                    cmd.Parameters.AddValue("@Acc", Login.LoggedInAccountID)
                    Conn.Open()
                    Using dr As NpgsqlDataReader = cmd.ExecuteReader()
                        If dr.Read() Then brID = dr("BRANCH_ID").ToString().Trim()
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error getting details: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("ERROR", "AddUser", $"Get branch ID failed | Branch: {branchName} | Error: {ex.Message}")
            brID = "0"
        End Try
        Return brID
    End Function

    Private Function GenerateUniqueUserID() As Integer
        Dim newID As Integer
        Dim exists As Boolean
        Do
            newID = rnd.Next(100000, 1000000)
            exists = False
            Using Conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim checkSQL As String = "SELECT COUNT(*) FROM user_accounts WHERE user_id = @ID"
                Using cmd As New NpgsqlCommand(checkSQL, Conn)
                    cmd.Parameters.AddValue("@ID", newID)
                    Conn.Open()
                    If CInt(cmd.ExecuteScalar()) > 0 Then exists = True
                End Using
            End Using
        Loop While exists
        AuditLogger.LogAction("USERID_GEN", "AddUser", $"Generated unique User ID: {newID}")
        Return newID
    End Function

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        AuditLogger.LogAction("CANCEL_ADD_USER", "AddUser", "Add User cancelled by user")
        Me.Close()
    End Sub

    Private Sub btnSave_Click_1(sender As Object, e As EventArgs) Handles btnSave.Click
        Try
            Dim autoAccID As String = Login.LoggedInAccountID
            Dim brName As String = If(cboBranch.SelectedItem IsNot Nothing, cboBranch.SelectedItem.ToString().Trim(), "")
            Dim brID As String = GetBranchID(brName)
            Dim newUserID As Integer = Integer.Parse(lblUserID.Text)

            Using Conn As NpgsqlConnection = DBConnection.CreateConnection()
                Dim checkSQL As String = "SELECT COUNT(*) FROM user_accounts WHERE username = @User"
                Using cmdCheck As New NpgsqlCommand(checkSQL, Conn)
                    cmdCheck.Parameters.AddValue("@User", txtUsername.Text.Trim())
                    Conn.Open()
                    If CInt(cmdCheck.ExecuteScalar()) > 0 Then
                        MessageBox.Show("Username already exists!", "Duplicate", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        AuditLogger.LogAction("SAVE_DUPLICATE", "AddUser", $"Save cancelled - duplicate username: {txtUsername.Text.Trim()}")
                        Return
                    End If
                End Using
            End Using

            Dim saveSQL As String = "
                INSERT INTO user_accounts
                (account_id, branch_id, branch_name, user_id, username, password, full_name, user_type, contact, email, status, date_created)
                VALUES 
                (@AccID, @BrID, @BrName, @UsrID, @Usr, @Pass, @Full, @Type, @Cont, @Mail, 'OFFLINE', NOW())"

            Using Conn As NpgsqlConnection = DBConnection.CreateConnection()
                Using cmdSave As New NpgsqlCommand(saveSQL, Conn)
                    cmdSave.Parameters.AddValue("@AccID", autoAccID)
                    cmdSave.Parameters.AddValue("@BrID", brID)
                    cmdSave.Parameters.AddValue("@BrName", brName)
                    cmdSave.Parameters.AddValue("@UsrID", newUserID)
                    cmdSave.Parameters.AddValue("@Usr", txtUsername.Text.Trim())
                    cmdSave.Parameters.AddValue("@Pass", txtPassword.Text)
                    cmdSave.Parameters.AddValue("@Full", txtFullName.Text.Trim())
                    cmdSave.Parameters.AddValue("@Type", If(cboUserType.SelectedItem IsNot Nothing, cboUserType.Text.Trim(), ""))
                    cmdSave.Parameters.AddValue("@Cont", txtContact.Text.Trim())
                    cmdSave.Parameters.AddValue("@Mail", txtEmail.Text.Trim())
                    Conn.Open()
                    cmdSave.ExecuteNonQuery()
                End Using
            End Using

            MessageBox.Show("User added successfully! User ID: " & newUserID, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)
            AuditLogger.LogAction("USER_ADDED", "AddUser", $"New user created | ID: {newUserID} | Username: {txtUsername.Text.Trim()} | Type: {cboUserType.Text.Trim()} | Branch: {brName}")
            Me.Close()

        Catch ex As Exception
            MessageBox.Show("Save Error: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("SAVE_ERROR", "AddUser", $"Create user failed | Error: {ex.Message}")
        End Try
    End Sub
End Class