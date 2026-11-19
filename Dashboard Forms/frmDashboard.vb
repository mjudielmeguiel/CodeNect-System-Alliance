Imports Npgsql

Public Class frmDashboard

    Private currentUserID As Integer

    Private Sub Button10_Click(sender As Object, e As EventArgs) Handles Button10.Click
        menupanel.Visible = Not menupanel.Visible
    End Sub

    Private Sub frmDashboard_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        menupanel.Visible = True

        SaveUserSessionToDBConnection()

        Integer.TryParse(Login.LoggedInUserID, currentUserID)
        ApplyRoleMenu(ResolveRole(Login.LoggedInUserType))

    End Sub

    Friend Shared Function ResolveRole(storedRole As String) As String
        Dim role = If(storedRole, String.Empty).Trim()
        Select Case role.ToUpperInvariant()
            Case "BRANCH ADMINISTRATOR" : Return "Branch Administrator"
            Case "IT SUPPORT" : Return "IT Support"
            Case "MANAGER", "BRANCH MANAGER" : Return "Branch Manager"
            Case "SUPERVISOR" : Return "Supervisor"
            Case "RDU", "RECEIVING DEPARTMENT UNIT" : Return "Receiving Department Unit"
            Case "INVENTORY CLERK" : Return "Inventory Clerk"
            Case "SALES STAFF" : Return "Sales Staff"
            Case Else : Return "Unassigned Role"
        End Select
    End Function

    Private Sub ApplyRoleMenu(role As String)
        Dim allowed As Button()

        Select Case role
            Case "Branch Administrator"
                allowed = Panel3.Controls.OfType(Of Button)().ToArray()
            Case "Branch Manager"
                allowed = {Button3, Button4, Button5, btnINV_Reports,
                           Button7, btnSTR_Reports, btnPO_Reports, btnRTV_Reports}
            Case "Supervisor"
                allowed = {Button3, Button4, btnINV_Reports,
                           Button7, btnSTR_Reports, btnPO_Reports, btnRTV_Reports}
            Case "Receiving Department Unit"
                allowed = {btnPO, btnSTR, btnRTV, Button7, btnSTR_Reports, btnPO_Reports, btnRTV_Reports}
            Case "Inventory Clerk"
                allowed = {btnSOTEX_Expiry, Button5, Button2, btnINV_Reports, Button7}
            Case Else
                allowed = Array.Empty(Of Button)()
        End Select

        For Each button As Button In Panel3.Controls.OfType(Of Button)()
            Dim canUse = button Is Button9 OrElse allowed.Contains(button)
            button.Visible = canUse
            button.Enabled = canUse
        Next

        lblrole.Text = role
    End Sub

    Private Sub SaveUserSessionToDBConnection()
        Dim accountID As String = If(Login.LoggedInAccountID IsNot Nothing, Login.LoggedInAccountID.Trim(), "")
        Dim branchID As String = If(Login.LoggedInBranchID IsNot Nothing, Login.LoggedInBranchID.Trim(), "")
        Dim username As String = If(Login.LoggedInUsername IsNot Nothing, Login.LoggedInUsername.Trim(), "")

        DBConnection.CurrentUserBranchID = branchID
        DBConnection.CurrentUserType = ResolveRole(Login.LoggedInUserType)

        DBConnection.CurrentUserAccountID = accountID
        DBConnection.CurrentLoggedInUser = username
    End Sub

    Private Sub Button9_Click(sender As Object, e As EventArgs) Handles Button9.Click
        If MessageBox.Show(Me, "Are you sure you want to sign out?", "Sign Out",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
            Return
        End If

        Me.Close()
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        MyBase.OnFormClosing(e)
        If e.Cancel Then Return

        Try
            Const sql As String = "UPDATE user_accounts SET status = 'OFFLINE' WHERE id = @id"

            Using conn As NpgsqlConnection = DBConnection.CreateConnection()
                Using cmd As New NpgsqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("id", NpgsqlTypes.NpgsqlDbType.Integer, currentUserID)
                    conn.Open()
                    If cmd.ExecuteNonQuery() <> 1 Then
                        Throw New InvalidOperationException("The signed-in user record could not be found.")
                    End If
                End Using
            End Using
        Catch ex As Exception
            e.Cancel = True
            MessageBox.Show(Me, "Could not set your status to OFFLINE. Check your connection and try signing out again.",
                            "Sign Out", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnPO.Click
        SaveUserSessionToDBConnection()
        Panelmenu.Controls.Clear()
        Dim STO As New Stock_Ordering
        STO.TopLevel = False
        STO.FormBorderStyle = FormBorderStyle.None
        STO.Dock = DockStyle.Fill
        Panelmenu.Controls.Add(STO)
        STO.Show()
    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        Panelmenu.Controls.Clear()
        Dim list As New frmProductlist
        list.TopLevel = False
        list.FormBorderStyle = FormBorderStyle.None
        list.Dock = DockStyle.Fill
        Panelmenu.Controls.Add(list)
        list.Show()
    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        ShelfTag_Printer.Show()
    End Sub

    Private Sub Button8_Click(sender As Object, e As EventArgs) Handles btnSTR.Click
        Panelmenu.Controls.Clear()
        Dim STR As New frmStock_Transfer
        STR.TopLevel = False
        STR.FormBorderStyle = FormBorderStyle.None
        STR.Dock = DockStyle.Fill
        Panelmenu.Controls.Add(STR)
        STR.Show()
    End Sub

    Private Sub Button5_Click(sender As Object, e As EventArgs) Handles Button5.Click
        Panelmenu.Controls.Clear()
        Dim INV As New frmPcount
        INV.TopLevel = False
        INV.FormBorderStyle = FormBorderStyle.None
        INV.Dock = DockStyle.Fill
        Panelmenu.Controls.Add(INV)
        INV.Show()
    End Sub

    Private Sub Button14_Click(sender As Object, e As EventArgs)
        Panelmenu.Controls.Clear()
        Dim INVR As New frmPcount_Report
        INVR.TopLevel = False
        INVR.FormBorderStyle = FormBorderStyle.None
        INVR.Dock = DockStyle.Fill
        Panelmenu.Controls.Add(INVR)
        INVR.Show()
    End Sub

    Private Sub Button13_Click(sender As Object, e As EventArgs) Handles btnRTV.Click
        SaveUserSessionToDBConnection()
        Panelmenu.Controls.Clear()
        Dim RTV As New frmRetun_To_Vendor
        RTV.TopLevel = False
        RTV.FormBorderStyle = FormBorderStyle.None
        RTV.Dock = DockStyle.Fill
        Panelmenu.Controls.Add(RTV)
        RTV.Show()
    End Sub

    Private Sub btnRTV_Reports_Click(sender As Object, e As EventArgs) Handles btnRTV_Reports.Click
        MsgBox("This feature is currently under development. Please check back later.", MsgBoxStyle.Information, "Feature Under Development")
    End Sub

    Private Sub Button7_Click_1(sender As Object, e As EventArgs) Handles Button7.Click
        MsgBox("This feature is currently under development. Please check back later.", MsgBoxStyle.Information, "Feature Under Development")
    End Sub

    Private Sub btnSOTEX_Reports_Click(sender As Object, e As EventArgs) Handles btnSOTEX_Reports.Click
        MsgBox("This feature is currently under development. Please check back later.", MsgBoxStyle.Information, "Feature Under Development")
    End Sub

    Private Sub btnINV_Reports_Click(sender As Object, e As EventArgs) Handles btnINV_Reports.Click
        SaveUserSessionToDBConnection()
        Panelmenu.Controls.Clear()
        Dim PCOUNTR As New frmPcount_Report
        PCOUNTR.TopLevel = False
        PCOUNTR.FormBorderStyle = FormBorderStyle.None
        PCOUNTR.Dock = DockStyle.Fill
        Panelmenu.Controls.Add(PCOUNTR)
        PCOUNTR.Show()
    End Sub

    Private Sub btnPO_Reports_Click(sender As Object, e As EventArgs) Handles btnPO_Reports.Click
        Panelmenu.Controls.Clear()
        Dim PO As New Ordering_Reports
        PO.TopLevel = False
        PO.FormBorderStyle = FormBorderStyle.None
        PO.Dock = DockStyle.Fill
        Panelmenu.Controls.Add(PO)
        PO.Show()
    End Sub

    Private Sub btnSTR_Reports_Click(sender As Object, e As EventArgs) Handles btnSTR_Reports.Click
        Panelmenu.Controls.Clear()
        Dim STRR As New Transfer_Reports
        STRR.TopLevel = False
        STRR.FormBorderStyle = FormBorderStyle.None
        STRR.Dock = DockStyle.Fill
        Panelmenu.Controls.Add(STRR)
        STRR.Show()
    End Sub

End Class