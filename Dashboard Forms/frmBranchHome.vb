Option Strict On

Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms
Imports Npgsql

Public Class frmBranchHome

    Private ReadOnly account As String = If(Login.LoggedInAccountID, "").Trim()
    Private ReadOnly branch As String = If(Login.LoggedInBranchID, "").Trim()
    Private ReadOnly actorId As Integer
    Private ReadOnly metrics As Dictionary(Of String, Label)
    Private ReadOnly showMonthlySales As Boolean
    Private ReadOnly initializedForSession As Boolean

    Public Sub New()
        InitializeComponent()
    End Sub

    Public Sub New(role As String)
        Me.New()
        Integer.TryParse(Login.LoggedInUserID, actorId)
        showMonthlySales = role = "Branch Manager"
        initializedForSession = True
        metrics = New Dictionary(Of String, Label) From {
            {"Monthly Sales", monthlySalesValue},
            {"In Stock", inStockValue},
            {"Out of Stock", outOfStockValue},
            {"Near Expiry (30 days)", nearExpiryValue},
            {"Expired Receipts", expiredValue},
            {"Open Purchase Orders", openOrdersValue},
            {"Transfer Requests", transfersValue},
            {"Pending Returns", returnsValue},
            {"Inventory Reports", inventoryReportsValue}
        }
        monthly.Columns.Clear()
        monthlySalesCard.Visible = showMonthlySales
        salesHistoryTitle.Visible = showMonthlySales
        salesHistoryHost.Visible = showMonthlySales
        profile.Text = $"Signed in as {Login.LoggedInUsername}   |   {role}   |   {branch}"
        AddHandler overview.SizeChanged, Sub(sender, args) ResizeOverview()
        AddHandler overviewRefresh.Click, Sub() RefreshOverview()
        ResizeOverview()
    End Sub

    Private Sub ResizeOverview()
        cards.MaximumSize = New Size(Math.Max(205, overview.ClientSize.Width - 40), 0)
        salesHistoryHost.Width = Math.Max(205, overview.ClientSize.Width - 45)
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If initializedForSession AndAlso Not DesignMode Then RefreshOverview()
    End Sub

    Private Sub RefreshOverview()
        For Each value In metrics.Values
            value.Text = "—"
        Next
        monthly.DataSource = Nothing
        overviewStatus.Text = ""
        If actorId <= 0 OrElse account = "" OrElse branch = "" Then Return
        Try
            Dim today = Date.Today
            Dim monthStart As New DateTime(today.Year, today.Month, 1)
            Dim result As New DataTable()
            Dim salesHistory As New DataTable()
            Using connection = DBConnection.CreateConnection()
                connection.Open()
                Using command As New NpgsqlCommand("
                    WITH scope AS (
                        SELECT b.account_id, b.branch_id, b.branch, u.full_name
                        FROM branches b JOIN user_accounts u
                          ON u.account_id = b.account_id AND u.branch_id = b.branch_id
                        WHERE u.id = @actor AND b.account_id = @account AND b.branch_id = @branch
                          AND upper(trim(u.status)) <> 'LOCKED'
                    )
                    SELECT s.branch, s.full_name, inventory.in_stock, inventory.out_of_stock,
                           expiry.near_expiry, expiry.expired,
                           (SELECT count(*) FROM sto_data p WHERE p.account_id = s.account_id AND p.branch_id = s.branch_id
                            AND upper(trim(p.status)) IN ('PENDING', 'ORDER PLACED')) AS open_orders,
                           (SELECT count(*) FROM transfer_data t WHERE t.account_id = s.account_id
                            AND (t.from_branch_id = s.branch_id OR t.to_branch_id = s.branch_id)
                            AND upper(trim(t.status)) = 'REQUESTED') AS transfers,
                           (SELECT count(DISTINCT r.po_number) FROM rtv_information r
                            WHERE r.account_id = s.account_id AND r.branch_id = s.branch_id
                            AND upper(trim(r.status)) IN ('PENDING', 'DRAFT')) AS returns,
                           (SELECT count(*) FROM inv_data i WHERE i.account_id = s.account_id AND i.branch_id = s.branch_id) AS counts
                    FROM scope s
                    CROSS JOIN LATERAL (
                        SELECT count(*) FILTER (WHERE available > 0) AS in_stock,
                               count(*) FILTER (WHERE coalesce(available, 0) <= 0) AS out_of_stock
                        FROM inventory_information i WHERE i.account_id = s.account_id AND i.branch_id = s.branch_id
                    ) inventory
                    CROSS JOIN LATERAL (
                        SELECT count(*) FILTER (WHERE expiry_date BETWEEN @today AND @through) AS near_expiry,
                               count(*) FILTER (WHERE expiry_date < @today) AS expired
                        FROM stock_ordering o WHERE o.account_id = s.account_id AND o.branch_id = s.branch_id
                          AND status = 'Received' AND expiry_date IS NOT NULL
                    ) expiry", connection)
                    Scope(command)
                    command.Parameters.Add("today", NpgsqlTypes.NpgsqlDbType.Date).Value = today
                    command.Parameters.Add("through", NpgsqlTypes.NpgsqlDbType.Date).Value = today.AddDays(30)
                    Using reader = command.ExecuteReader()
                        result.Load(reader)
                    End Using
                End Using
                If result.Rows.Count <> 1 Then
                    overviewStatus.Text = "No dashboard data is available for this branch."
                    Return
                End If
                Dim row = result.Rows(0)
                Dim name = Convert.ToString(row("full_name")).Trim()
                profile.Text = $"{Convert.ToString(row("branch"))}   |   {If(name = "", Login.LoggedInUsername, name)}"
                SetMetric("In Stock", row("in_stock"))
                SetMetric("Out of Stock", row("out_of_stock"))
                SetMetric("Near Expiry (30 days)", row("near_expiry"))
                SetMetric("Expired Receipts", row("expired"))
                SetMetric("Open Purchase Orders", row("open_orders"))
                SetMetric("Transfer Requests", row("transfers"))
                SetMetric("Pending Returns", row("returns"))
                SetMetric("Inventory Reports", row("counts"))
                overviewStatus.Text = $"As of {today:MMM d, yyyy}   |   Expiry counts are based on received product lines."

                If showMonthlySales Then
                    Using command As New NpgsqlCommand("
                        WITH months AS (
                            SELECT generate_series(@first::date, @month::date, interval '1 month')::date AS month
                        ), totals AS (
                            SELECT date_trunc('month', transaction_date)::date AS month,
                                   count(*) AS transactions, sum(amount_due) AS sales
                            FROM sales_transactions
                            WHERE branch_id = @branch AND transaction_date >= @first AND transaction_date <= @today
                              AND upper(trim(status)) = 'COMPLETED'
                            GROUP BY 1
                        )
                        SELECT to_char(m.month, 'Mon YYYY') AS ""Month"", coalesce(t.transactions, 0) AS ""Transactions"",
                               coalesce(t.sales, 0) AS ""Completed Sales""
                        FROM months m LEFT JOIN totals t USING (month)
                        WHERE EXISTS (SELECT 1 FROM user_accounts u WHERE u.id = @actor
                            AND u.account_id = @account AND u.branch_id = @branch AND upper(trim(u.status)) <> 'LOCKED'
                            AND upper(trim(u.user_type)) IN ('BRANCH MANAGER', 'MANAGER'))
                        ORDER BY m.month DESC", connection)
                        Scope(command)
                        command.Parameters.Add("first", NpgsqlTypes.NpgsqlDbType.Date).Value = monthStart.AddMonths(-5)
                        command.Parameters.Add("month", NpgsqlTypes.NpgsqlDbType.Date).Value = monthStart
                        command.Parameters.Add("today", NpgsqlTypes.NpgsqlDbType.Date).Value = today
                        Using reader = command.ExecuteReader()
                            salesHistory.Load(reader)
                        End Using
                    End Using
                End If
            End Using
            If salesHistory.Rows.Count > 0 Then
                metrics("Monthly Sales").Text = Convert.ToDecimal(salesHistory.Rows(0)("Completed Sales")).ToString("N2")
                monthly.DataSource = salesHistory
                monthly.Columns("Completed Sales").DefaultCellStyle.Format = "N2"
            End If
        Catch ex As Exception
            overviewStatus.Text = "Unable to load all dashboard figures. " & ex.Message
        End Try
    End Sub

    Private Sub SetMetric(caption As String, value As Object)
        metrics(caption).Text = Convert.ToInt64(value).ToString("N0")
    End Sub

    Private Sub Scope(command As NpgsqlCommand)
        command.Parameters.AddValue("actor", actorId)
        command.Parameters.AddValue("account", account)
        command.Parameters.AddValue("branch", branch)
    End Sub
End Class
