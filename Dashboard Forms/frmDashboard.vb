Imports Npgsql

Public Class frmDashboard

    Private currentUserID As Integer
    Private homeButton As Button

    Private Sub Button10_Click(sender As Object, e As EventArgs) Handles Button10.Click
        menupanel.Visible = Not menupanel.Visible
    End Sub

    Private Sub frmDashboard_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        menupanel.Visible = True

        SaveUserSessionToDBConnection()

        Integer.TryParse(Login.LoggedInUserID, currentUserID)
        homeButton = New Button With {
            .Text = "Dashboard", .Dock = DockStyle.Top, .Height = 47,
            .TextAlign = ContentAlignment.MiddleLeft, .FlatStyle = FlatStyle.Flat,
            .BackColor = SystemColors.ControlLight
        }
        Panel3.Controls.Add(homeButton)
        AddHandler homeButton.Click, Sub() ShowBranchHome()
        ApplyRoleMenu(ResolveRole(Login.LoggedInUserType))
        ArrangeSidebar()
        ShowBranchHome()

    End Sub

    Private Sub ArrangeSidebar()
        Dim menuFont As New Font("Segoe UI", 10.5F)
        Dim sectionFont As New Font("Segoe UI", 9.0F, FontStyle.Bold)
        AddHandler Disposed,
            Sub()
                menuFont.Dispose()
                sectionFont.Dispose()
            End Sub

        btnINV_Reports.Text = "Inventory Reports"
        btnSTR_Reports.Text = "Stock Transfer Reports"
        Button7.Text = "Out of Stock Reports"
        Button3.Text = "Product Descriptions"
        Button4.Text = "Print Shelf Tags"

        Dim icons As New Dictionary(Of Button, Integer) From {
            {homeButton, &HE80A}, {Button5, &HE7B8}, {Button3, &HE8A5}, {Button2, &HE783},
            {btnSOTEX_Expiry, &HE823}, {btnSOTEX_Reports, &HE7BA},
            {btnPO, &HE7BF}, {btnSTR, &HE8AB}, {btnRTV, &HE7A7},
            {btnINV_Reports, &HE9D9}, {btnPO_Reports, &HE8F1}, {btnSTR_Reports, &HE9D2},
            {Button7, &HE946}, {btnRTV_Reports, &HE9F9}, {Button4, &HE749}, {Button9, &HE8AC}
        }

        Panel3.SuspendLayout()
        Dim ordered As New List(Of Control) From {Panel4, homeButton}
        AddSidebarSection(ordered, "Inventory", sectionFont,
                          Button5, Button3, Button2, btnSOTEX_Expiry, btnSOTEX_Reports)
        AddSidebarSection(ordered, "Stock Operations", sectionFont, btnPO, btnSTR, btnRTV)
        AddSidebarSection(ordered, "Reports", sectionFont,
                          btnINV_Reports, btnPO_Reports, btnSTR_Reports, Button7, btnRTV_Reports)
        AddSidebarSection(ordered, "Tools", sectionFont, Button4)
        ordered.Add(Button9)

        For Each item In ordered
            Dim button = TryCast(item, Button)
            If button IsNot Nothing Then
                SetSidebarIcon(button, icons(button))
                button.Font = menuFont
                button.Height = 42
                button.TextAlign = ContentAlignment.MiddleLeft
                button.Padding = New Padding(14, 0, 10, 0)
                button.FlatAppearance.BorderSize = 0
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(239, 224, 224)
                button.BackColor = If(button Is homeButton, Color.FromArgb(239, 224, 224), Panel3.BackColor)
                button.ForeColor = Color.FromArgb(39, 35, 35)
            End If
            Panel3.Controls.SetChildIndex(item, 0)
        Next
        Panel3.ResumeLayout()
    End Sub

    Private Shared Sub SetSidebarIcon(button As Button, glyph As Integer)
        Dim icon As New Bitmap(22, 20)
        Using canvas = Graphics.FromImage(icon),
              symbol As New Font("Segoe MDL2 Assets", 15.0F, FontStyle.Regular, GraphicsUnit.Pixel),
              ink As New SolidBrush(Color.FromArgb(105, 35, 35)),
              alignment As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
            canvas.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit
            canvas.DrawString(Char.ConvertFromUtf32(glyph), symbol, ink, New RectangleF(0, 0, 19, 20), alignment)
        End Using
        button.Image = icon
        button.ImageAlign = ContentAlignment.MiddleLeft
        button.TextImageRelation = TextImageRelation.ImageBeforeText
        AddHandler button.Disposed, Sub() icon.Dispose()
    End Sub

    Private Sub AddSidebarSection(ordered As List(Of Control), caption As String, sectionFont As Font,
                                  ParamArray buttons As Button())
        If buttons.Any(Function(button) button.Enabled) Then
            Dim heading As New Label With {
                .Text = caption, .Dock = DockStyle.Top, .Height = 29, .Font = sectionFont,
                .ForeColor = Color.FromArgb(110, 48, 48), .TextAlign = ContentAlignment.BottomLeft,
                .Padding = New Padding(14, 0, 0, 4)
            }
            Panel3.Controls.Add(heading)
            ordered.Add(heading)
        End If
        ordered.AddRange(buttons)
    End Sub

    Private Sub ShowBranchHome()
        Dim home As New frmBranchHome(ResolveRole(Login.LoggedInUserType)) With {
            .TopLevel = False, .FormBorderStyle = FormBorderStyle.None, .Dock = DockStyle.Fill
        }
        Panelmenu.Controls.Clear()
        Panelmenu.Controls.Add(home)
        home.Show()
    End Sub

    Private Shared ReadOnly BranchRoles As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"CASHIER", "Cashier"},
        {"IT SUPPORT", "IT Support"},
        {"MANAGER", "Branch Manager"},
        {"BRANCH MANAGER", "Branch Manager"},
        {"SUPERVISOR", "Supervisor"},
        {"RDU", "Receiving Department Unit"},
        {"RECEIVING DEPARTMENT UNIT", "Receiving Department Unit"},
        {"INVENTORY CLERK", "Inventory Clerk"},
        {"SALES STAFF", "Sales Staff"}
    }

    Friend Shared Function SupportedBranchRoles() As String()
        Return BranchRoles.Keys.ToArray()
    End Function

    Friend Shared Function ResolveRole(storedRole As String) As String
        Dim role As String = Nothing
        If BranchRoles.TryGetValue(If(storedRole, "").Trim(), role) Then Return role
        Return "Unassigned Role"
    End Function

    Private Sub ApplyRoleMenu(role As String)
        Dim allowed As Button()

        Select Case role
            Case "Branch Manager"
                allowed = {Button3, Button4, Button5, btnINV_Reports,
                           Button7, btnSTR_Reports, btnPO_Reports, btnRTV_Reports}
            Case "Supervisor"
                allowed = {Button3, Button4, btnINV_Reports,
                           Button7, btnSTR_Reports, btnPO_Reports, btnRTV_Reports}
            Case "Receiving Department Unit"
                allowed = {Button3, Button5, btnPO, btnSTR, btnRTV, btnINV_Reports,
                           Button7, btnSTR_Reports, btnPO_Reports, btnRTV_Reports, btnSOTEX_Expiry, btnSOTEX_Reports}
            Case "Inventory Clerk"
                allowed = {btnSOTEX_Expiry, btnSOTEX_Reports, Button5, Button2, btnINV_Reports, Button7}
            Case Else
                allowed = Array.Empty(Of Button)()
        End Select

        For Each button As Button In Panel3.Controls.OfType(Of Button)()
            Dim canUse = button Is Button9 OrElse button Is homeButton OrElse allowed.Contains(button)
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
        Dim RTV As New frmReturnToVendor
        RTV.TopLevel = False
        RTV.FormBorderStyle = FormBorderStyle.None
        RTV.Dock = DockStyle.Fill
        Panelmenu.Controls.Add(RTV)
        RTV.Show()
    End Sub

    Private Sub btnRTV_Reports_Click(sender As Object, e As EventArgs) Handles btnRTV_Reports.Click
        SaveUserSessionToDBConnection()
        Panelmenu.Controls.Clear()
        Dim reports As New frmRTVReports With {
            .AccountId = DBConnection.CurrentUserAccountID,
            .BranchId = DBConnection.CurrentUserBranchID,
            .TopLevel = False,
            .FormBorderStyle = FormBorderStyle.None,
            .Dock = DockStyle.Fill
        }
        Panelmenu.Controls.Add(reports)
        reports.Show()
    End Sub

    Private Sub OpenOutOfStockList(sender As Object, e As EventArgs) Handles Button2.Click
        ShowOutOfStock(False)
    End Sub

    Private Sub OpenOutOfStockReports(sender As Object, e As EventArgs) Handles Button7.Click
        ShowOutOfStock(True)
    End Sub

    Private Sub ShowOutOfStock(showVendors As Boolean)
        SaveUserSessionToDBConnection()
        Dim report As New frmOutOfStock(DBConnection.CurrentUserAccountID, DBConnection.CurrentUserBranchID, showVendors) With {
            .TopLevel = False, .FormBorderStyle = FormBorderStyle.None, .Dock = DockStyle.Fill
        }
        Panelmenu.Controls.Clear()
        Panelmenu.Controls.Add(report)
        report.Show()
    End Sub

    Private Sub OpenNearExpiry(sender As Object, e As EventArgs) Handles btnSOTEX_Expiry.Click
        ShowExpiryReports(False)
    End Sub

    Private Sub OpenExpiredProducts(sender As Object, e As EventArgs) Handles btnSOTEX_Reports.Click
        ShowExpiryReports(True)
    End Sub

    Private Sub ShowExpiryReports(showExpired As Boolean)
        SaveUserSessionToDBConnection()
        Dim report As New frmExpiryReports(DBConnection.CurrentUserAccountID, DBConnection.CurrentUserBranchID, showExpired) With {
            .TopLevel = False, .FormBorderStyle = FormBorderStyle.None, .Dock = DockStyle.Fill
        }
        Panelmenu.Controls.Clear()
        Panelmenu.Controls.Add(report)
        report.Show()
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