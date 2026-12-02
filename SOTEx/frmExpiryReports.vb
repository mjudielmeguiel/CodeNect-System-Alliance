Option Strict On

Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms
Imports Npgsql

Public Class frmExpiryReports

    Private ReadOnly accountId As String
    Private ReadOnly branchId As String
    Public Sub New()
        InitializeComponent()
    End Sub

    Public Sub New(account As String, branch As String, showExpired As Boolean)
        Me.New()
        accountId = account
        branchId = branch
        grid.Columns.Clear()
        view.SelectedIndex = If(showExpired, 1, 0)
        AddHandler view.SelectedIndexChanged, Sub(sender, args) LoadReport()
        AddHandler refreshButton.Click, Sub(sender, args) LoadReport()
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If DesignMode OrElse accountId Is Nothing Then Return
        LoadReport()
    End Sub

    Private Sub LoadReport()
        grid.DataSource = Nothing
        Dim today = Date.Today
        Dim expired = view.SelectedIndex = 1
        Dim dateFilter = If(expired, " AND expiry_date < @today",
                            " AND expiry_date BETWEEN @today AND @through")
        Try
            If String.IsNullOrWhiteSpace(accountId) OrElse String.IsNullOrWhiteSpace(branchId) Then
                Throw New InvalidOperationException("Sign in to an account and branch to view expiry reports.")
            End If
            Dim rows As New DataTable()
            Using connection = DBConnection.CreateConnection()
                connection.Open()
                Using command As New NpgsqlCommand("
                    SELECT trim(po_number) AS ""PO Number"", trim(barcode) AS ""Barcode"", trim(sku) AS ""SKU"",
                           descriptions AS ""Product"", trim(vendor_name) AS ""Vendor"",
                           expiry_date AS ""Expiry Date"", stock_in AS ""Full Cases"", received_pieces AS ""Received Pieces""
                    FROM stock_ordering
                    WHERE account_id = @account AND branch_id = @branch
                      AND status = 'Received' AND expiry_date IS NOT NULL" & dateFilter &
                    " ORDER BY expiry_date, descriptions, id", connection)
                    command.Parameters.AddValue("account", accountId)
                    command.Parameters.AddValue("branch", branchId)
                    command.Parameters.Add("today", NpgsqlTypes.NpgsqlDbType.Date).Value = today
                    If Not expired Then command.Parameters.Add("through", NpgsqlTypes.NpgsqlDbType.Date).Value = today.AddDays(30)
                    Using reader = command.ExecuteReader()
                        rows.Load(reader)
                    End Using
                End Using
            End Using
            If Not expired Then
                Dim daysLeft = rows.Columns.Add("Days Left", GetType(Integer))
                daysLeft.SetOrdinal(rows.Columns("Expiry Date").Ordinal + 1)
                For Each row As DataRow In rows.Rows
                    row(daysLeft) = (Convert.ToDateTime(row("Expiry Date")).Date - today).Days
                Next
            End If
            grid.DataSource = rows
            grid.Columns("Expiry Date").DefaultCellStyle.Format = "yyyy-MM-dd"
            Dim period = If(expired, "Before today", "Today through the next 30 days")
            summary.Text = $"{period} | {rows.Rows.Count:N0} received product line(s)"
        Catch ex As Exception
            summary.Text = "Unable to load expiry dates."
            MessageBox.Show(Me, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
End Class
