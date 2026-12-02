Imports System.Data.SqlTypes
Imports Npgsql

Public Class frmHome

    Private Sub frmHome_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        LoadDashboardCounts()
        AuditLogger.LogAction("OPEN", "Dashboard", "Loaded Home Dashboard overview")

        ' ✅ IPAKITA AGAD ANG DATE, TIME AT BRANCH NAME
        UpdateDateTimeLabel()
        UpdateBranchNameLabel()

        ' ✅ MAG-UPDATE NG ORAS BAWAT 1 SEGUNDO
        Timer1.Interval = 1000
        Timer1.Start()
    End Sub

    ' ✅ I-UPDATE ANG PETSA AT ORAS
    Private Sub UpdateDateTimeLabel()
        lblDateTime.Text = DateTime.Now.ToString("yyyy-MM-dd   HH:mm:ss")
    End Sub

    ' ✅ I-UPDATE ANG BRANCH NAME HINDI BRANCH ID
    Private Sub UpdateBranchNameLabel()
        Dim accID As String = DBConnection.CurrentUserAccountID
        Dim userBranchID As String = DBConnection.CurrentUserBranchID

        If String.IsNullOrWhiteSpace(userBranchID) Then
            lblbranchname.Text = "No Branch"
            Return
        End If

        ' ✅ KUNG ADMIN / MAIN OFFICE — IPALIT "MAIN OFFICE"
        If String.Equals(userBranchID, "MAIN OFFICE", StringComparison.OrdinalIgnoreCase) Then
            lblbranchname.Text = "MAIN OFFICE"
            Return
        End If

        ' ✅ KUNG HINDI ADMIN — KUNIN ANG BRANCH NAME MULA SA TABLE
        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()
                Dim sql As String = "SELECT branch FROM branches WHERE account_id = @accid AND branch_id = @branchid LIMIT 1"
                Using cmd As New NpgsqlCommand(sql, conn)
                    cmd.Parameters.AddValue("@accid", accID)
                    cmd.Parameters.AddValue("@branchid", userBranchID)
                    Dim result = cmd.ExecuteScalar()
                    If result IsNot Nothing AndAlso result IsNot DBNull.Value Then
                        lblbranchname.Text = result.ToString()
                    Else
                        lblbranchname.Text = "Unknown Branch"
                    End If
                End Using
            End Using
        Catch ex As Exception
            lblbranchname.Text = "Error: " & ex.Message
        End Try
    End Sub

    ' ✅ TIMER — BAWAT SEGUNDO AY MAG-UUPDATE ANG ORAS
    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        UpdateDateTimeLabel()
    End Sub

    Private Sub LoadDashboardCounts()
        Dim accID As String = DBConnection.CurrentUserAccountID
        Dim userBranchID As String = DBConnection.CurrentUserBranchID

        If String.IsNullOrWhiteSpace(accID) Then
            MessageBox.Show("No active account found. Please log in again.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Try
            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                conn.Open()

                ' ===== Total Users =====
                Dim sqlUsers As String
                sqlUsers = "SELECT COUNT(*) FROM user_accounts WHERE account_id = @accid AND branch_id = @branchid"
                Using cmd As New NpgsqlCommand(sqlUsers, conn)
                    cmd.Parameters.AddValue("@accid", accID)
                    cmd.Parameters.AddValue("@branchid", userBranchID)
                    lblTotalUsers.Text = cmd.ExecuteScalar().ToString()
                End Using

                ' ===== Active Users =====
                Dim sqlActive As String
                sqlActive = "SELECT COUNT(*) FROM user_accounts WHERE account_id = @accid AND branch_id = @branchid AND status = 'ACTIVE'"
                Using cmd As New NpgsqlCommand(sqlActive, conn)
                    cmd.Parameters.AddValue("@accid", accID)
                    cmd.Parameters.AddValue("@branchid", userBranchID)
                    lblActiveUsers.Text = cmd.ExecuteScalar().ToString()
                End Using

                ' ===== Locked Accounts =====
                Dim sqlLocked As String
                sqlLocked = "SELECT COUNT(*) FROM user_accounts WHERE account_id = @accid AND branch_id = @branchid AND login_attempts >= 3"
                Using cmd As New NpgsqlCommand(sqlLocked, conn)
                    cmd.Parameters.AddValue("@accid", accID)
                    cmd.Parameters.AddValue("@branchid", userBranchID)
                    lblLockedUsers.Text = cmd.ExecuteScalar().ToString()
                End Using

                ' ===== Total Branches (Account-wide, walang pagbabago) =====
                Using cmd As New NpgsqlCommand("SELECT COUNT(*) FROM branches WHERE account_id = @accid", conn)
                    cmd.Parameters.AddValue("@accid", accID)
                    lblBranches.Text = cmd.ExecuteScalar().ToString()
                End Using

                ' ===== Total Products =====
                Dim sqlProd As String
                sqlProd = "SELECT COUNT(*) FROM inventory_information WHERE account_id = @accid AND branch_id = @branchid"
                Using cmdProd As New NpgsqlCommand(sqlProd, conn)
                    cmdProd.Parameters.AddValue("@accid", accID)
                    cmdProd.Parameters.AddValue("@branchid", userBranchID)
                    lblTotalProducts.Text = cmdProd.ExecuteScalar().ToString()
                End Using

            End Using
        Catch ex As Exception
            MessageBox.Show("Error loading dashboard data: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            AuditLogger.LogAction("ERROR", "Dashboard", $"Failed to load dashboard counts: {ex.Message}")
        End Try
    End Sub
End Class