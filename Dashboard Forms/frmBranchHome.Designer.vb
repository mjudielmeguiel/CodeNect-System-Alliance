Imports System.Drawing
Imports System.Windows.Forms

<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmBranchHome
    Inherits Form

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Dim DataGridViewCellStyle1 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle2 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle3 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle4 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Me.heading = New System.Windows.Forms.Label()
        Me.tabs = New System.Windows.Forms.TabControl()
        Me.overview = New System.Windows.Forms.TabPage()
        Me.overviewLayout = New System.Windows.Forms.FlowLayoutPanel()
        Me.toolbar = New System.Windows.Forms.FlowLayoutPanel()
        Me.profile = New System.Windows.Forms.Label()
        Me.overviewRefresh = New System.Windows.Forms.Button()
        Me.cards = New System.Windows.Forms.FlowLayoutPanel()
        Me.monthlySalesCard = New System.Windows.Forms.Panel()
        Me.monthlySalesCaption = New System.Windows.Forms.Label()
        Me.monthlySalesValue = New System.Windows.Forms.Label()
        Me.inStockCard = New System.Windows.Forms.Panel()
        Me.inStockCaption = New System.Windows.Forms.Label()
        Me.inStockValue = New System.Windows.Forms.Label()
        Me.outOfStockCard = New System.Windows.Forms.Panel()
        Me.outOfStockCaption = New System.Windows.Forms.Label()
        Me.outOfStockValue = New System.Windows.Forms.Label()
        Me.nearExpiryCard = New System.Windows.Forms.Panel()
        Me.nearExpiryCaption = New System.Windows.Forms.Label()
        Me.nearExpiryValue = New System.Windows.Forms.Label()
        Me.expiredCard = New System.Windows.Forms.Panel()
        Me.expiredCaption = New System.Windows.Forms.Label()
        Me.expiredValue = New System.Windows.Forms.Label()
        Me.openOrdersCard = New System.Windows.Forms.Panel()
        Me.openOrdersCaption = New System.Windows.Forms.Label()
        Me.openOrdersValue = New System.Windows.Forms.Label()
        Me.transfersCard = New System.Windows.Forms.Panel()
        Me.transfersCaption = New System.Windows.Forms.Label()
        Me.transfersValue = New System.Windows.Forms.Label()
        Me.returnsCard = New System.Windows.Forms.Panel()
        Me.returnsCaption = New System.Windows.Forms.Label()
        Me.returnsValue = New System.Windows.Forms.Label()
        Me.inventoryReportsCard = New System.Windows.Forms.Panel()
        Me.inventoryReportsCaption = New System.Windows.Forms.Label()
        Me.inventoryReportsValue = New System.Windows.Forms.Label()
        Me.overviewStatus = New System.Windows.Forms.Label()
        Me.salesHistoryTitle = New System.Windows.Forms.Label()
        Me.salesHistoryHost = New System.Windows.Forms.Panel()
        Me.monthly = New CodeNect_System_Alliance.CodeNectDataGridView()
        Me.monthlyColumn0 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.monthlyColumn1 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.monthlyColumn2 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.tabs.SuspendLayout()
        Me.overview.SuspendLayout()
        Me.overviewLayout.SuspendLayout()
        Me.toolbar.SuspendLayout()
        Me.cards.SuspendLayout()
        Me.monthlySalesCard.SuspendLayout()
        Me.inStockCard.SuspendLayout()
        Me.outOfStockCard.SuspendLayout()
        Me.nearExpiryCard.SuspendLayout()
        Me.expiredCard.SuspendLayout()
        Me.openOrdersCard.SuspendLayout()
        Me.transfersCard.SuspendLayout()
        Me.returnsCard.SuspendLayout()
        Me.inventoryReportsCard.SuspendLayout()
        Me.salesHistoryHost.SuspendLayout()
        CType(Me.monthly, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'heading
        '
        Me.heading.Dock = System.Windows.Forms.DockStyle.Top
        Me.heading.Font = New System.Drawing.Font("Segoe UI", 17.0!, System.Drawing.FontStyle.Bold)
        Me.heading.Location = New System.Drawing.Point(16, 28)
        Me.heading.Name = "heading"
        Me.heading.Size = New System.Drawing.Size(1228, 47)
        Me.heading.TabIndex = 1
        Me.heading.Text = "User Dashboard"
        '
        'tabs
        '
        Me.tabs.Controls.Add(Me.overview)
        Me.tabs.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabs.Location = New System.Drawing.Point(16, 75)
        Me.tabs.Name = "tabs"
        Me.tabs.SelectedIndex = 0
        Me.tabs.Size = New System.Drawing.Size(1228, 653)
        Me.tabs.TabIndex = 0
        '
        'overview
        '
        Me.overview.AutoScroll = True
        Me.overview.Controls.Add(Me.overviewLayout)
        Me.overview.Location = New System.Drawing.Point(4, 26)
        Me.overview.Name = "overview"
        Me.overview.Size = New System.Drawing.Size(1220, 623)
        Me.overview.TabIndex = 0
        Me.overview.Text = "Overview"
        '
        'overviewLayout
        '
        Me.overviewLayout.AutoSize = True
        Me.overviewLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.overviewLayout.Controls.Add(Me.toolbar)
        Me.overviewLayout.Controls.Add(Me.cards)
        Me.overviewLayout.Controls.Add(Me.overviewStatus)
        Me.overviewLayout.Controls.Add(Me.salesHistoryTitle)
        Me.overviewLayout.Controls.Add(Me.salesHistoryHost)
        Me.overviewLayout.Dock = System.Windows.Forms.DockStyle.Top
        Me.overviewLayout.FlowDirection = System.Windows.Forms.FlowDirection.TopDown
        Me.overviewLayout.Location = New System.Drawing.Point(0, 0)
        Me.overviewLayout.Name = "overviewLayout"
        Me.overviewLayout.Padding = New System.Windows.Forms.Padding(4)
        Me.overviewLayout.Size = New System.Drawing.Size(1220, 611)
        Me.overviewLayout.TabIndex = 0
        Me.overviewLayout.WrapContents = False
        '
        'toolbar
        '
        Me.toolbar.AutoSize = True
        Me.toolbar.Controls.Add(Me.profile)
        Me.toolbar.Controls.Add(Me.overviewRefresh)
        Me.toolbar.Location = New System.Drawing.Point(7, 7)
        Me.toolbar.Name = "toolbar"
        Me.toolbar.Size = New System.Drawing.Size(214, 38)
        Me.toolbar.TabIndex = 0
        Me.toolbar.WrapContents = False
        '
        'profile
        '
        Me.profile.AutoSize = True
        Me.profile.Location = New System.Drawing.Point(12, 10)
        Me.profile.Margin = New System.Windows.Forms.Padding(12, 10, 12, 6)
        Me.profile.Name = "profile"
        Me.profile.Size = New System.Drawing.Size(109, 19)
        Me.profile.TabIndex = 0
        Me.profile.Text = "Branch overview"
        '
        'overviewRefresh
        '
        Me.overviewRefresh.AutoSize = True
        Me.overviewRefresh.BackColor = System.Drawing.Color.DarkRed
        Me.overviewRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.overviewRefresh.ForeColor = System.Drawing.Color.White
        Me.overviewRefresh.Location = New System.Drawing.Point(136, 3)
        Me.overviewRefresh.Name = "overviewRefresh"
        Me.overviewRefresh.Size = New System.Drawing.Size(75, 32)
        Me.overviewRefresh.TabIndex = 1
        Me.overviewRefresh.Text = "Refresh"
        Me.overviewRefresh.UseVisualStyleBackColor = False
        '
        'cards
        '
        Me.cards.AutoSize = True
        Me.cards.Controls.Add(Me.monthlySalesCard)
        Me.cards.Controls.Add(Me.inStockCard)
        Me.cards.Controls.Add(Me.outOfStockCard)
        Me.cards.Controls.Add(Me.nearExpiryCard)
        Me.cards.Controls.Add(Me.openOrdersCard)
        Me.cards.Controls.Add(Me.transfersCard)
        Me.cards.Controls.Add(Me.returnsCard)
        Me.cards.Controls.Add(Me.inventoryReportsCard)
        Me.cards.Controls.Add(Me.expiredCard)
        Me.cards.Location = New System.Drawing.Point(7, 51)
        Me.cards.MaximumSize = New System.Drawing.Size(1175, 0)
        Me.cards.Name = "cards"
        Me.cards.Size = New System.Drawing.Size(1060, 188)
        Me.cards.TabIndex = 1
        '
        'monthlySalesCard
        '
        Me.monthlySalesCard.BackColor = System.Drawing.Color.White
        Me.monthlySalesCard.Controls.Add(Me.monthlySalesCaption)
        Me.monthlySalesCard.Controls.Add(Me.monthlySalesValue)
        Me.monthlySalesCard.Location = New System.Drawing.Point(8, 8)
        Me.monthlySalesCard.Margin = New System.Windows.Forms.Padding(8)
        Me.monthlySalesCard.Name = "monthlySalesCard"
        Me.monthlySalesCard.Size = New System.Drawing.Size(196, 78)
        Me.monthlySalesCard.TabIndex = 0
        '
        'monthlySalesCaption
        '
        Me.monthlySalesCaption.AutoSize = True
        Me.monthlySalesCaption.Location = New System.Drawing.Point(12, 10)
        Me.monthlySalesCaption.Name = "monthlySalesCaption"
        Me.monthlySalesCaption.Size = New System.Drawing.Size(95, 19)
        Me.monthlySalesCaption.TabIndex = 0
        Me.monthlySalesCaption.Text = "Monthly Sales"
        '
        'monthlySalesValue
        '
        Me.monthlySalesValue.AutoSize = True
        Me.monthlySalesValue.Font = New System.Drawing.Font("Segoe UI", 17.0!, System.Drawing.FontStyle.Bold)
        Me.monthlySalesValue.ForeColor = System.Drawing.Color.DarkRed
        Me.monthlySalesValue.Location = New System.Drawing.Point(12, 32)
        Me.monthlySalesValue.Name = "monthlySalesValue"
        Me.monthlySalesValue.Size = New System.Drawing.Size(37, 31)
        Me.monthlySalesValue.TabIndex = 1
        Me.monthlySalesValue.Text = "—"
        '
        'inStockCard
        '
        Me.inStockCard.BackColor = System.Drawing.Color.White
        Me.inStockCard.Controls.Add(Me.inStockCaption)
        Me.inStockCard.Controls.Add(Me.inStockValue)
        Me.inStockCard.Location = New System.Drawing.Point(220, 8)
        Me.inStockCard.Margin = New System.Windows.Forms.Padding(8)
        Me.inStockCard.Name = "inStockCard"
        Me.inStockCard.Size = New System.Drawing.Size(196, 78)
        Me.inStockCard.TabIndex = 1
        '
        'inStockCaption
        '
        Me.inStockCaption.AutoSize = True
        Me.inStockCaption.Location = New System.Drawing.Point(12, 10)
        Me.inStockCaption.Name = "inStockCaption"
        Me.inStockCaption.Size = New System.Drawing.Size(58, 19)
        Me.inStockCaption.TabIndex = 0
        Me.inStockCaption.Text = "In Stock"
        '
        'inStockValue
        '
        Me.inStockValue.AutoSize = True
        Me.inStockValue.Font = New System.Drawing.Font("Segoe UI", 17.0!, System.Drawing.FontStyle.Bold)
        Me.inStockValue.ForeColor = System.Drawing.Color.DarkRed
        Me.inStockValue.Location = New System.Drawing.Point(12, 32)
        Me.inStockValue.Name = "inStockValue"
        Me.inStockValue.Size = New System.Drawing.Size(37, 31)
        Me.inStockValue.TabIndex = 1
        Me.inStockValue.Text = "—"
        '
        'outOfStockCard
        '
        Me.outOfStockCard.BackColor = System.Drawing.Color.White
        Me.outOfStockCard.Controls.Add(Me.outOfStockCaption)
        Me.outOfStockCard.Controls.Add(Me.outOfStockValue)
        Me.outOfStockCard.Location = New System.Drawing.Point(432, 8)
        Me.outOfStockCard.Margin = New System.Windows.Forms.Padding(8)
        Me.outOfStockCard.Name = "outOfStockCard"
        Me.outOfStockCard.Size = New System.Drawing.Size(196, 78)
        Me.outOfStockCard.TabIndex = 2
        '
        'outOfStockCaption
        '
        Me.outOfStockCaption.AutoSize = True
        Me.outOfStockCaption.Location = New System.Drawing.Point(12, 10)
        Me.outOfStockCaption.Name = "outOfStockCaption"
        Me.outOfStockCaption.Size = New System.Drawing.Size(86, 19)
        Me.outOfStockCaption.TabIndex = 0
        Me.outOfStockCaption.Text = "Out of Stock"
        '
        'outOfStockValue
        '
        Me.outOfStockValue.AutoSize = True
        Me.outOfStockValue.Font = New System.Drawing.Font("Segoe UI", 17.0!, System.Drawing.FontStyle.Bold)
        Me.outOfStockValue.ForeColor = System.Drawing.Color.DarkRed
        Me.outOfStockValue.Location = New System.Drawing.Point(12, 32)
        Me.outOfStockValue.Name = "outOfStockValue"
        Me.outOfStockValue.Size = New System.Drawing.Size(37, 31)
        Me.outOfStockValue.TabIndex = 1
        Me.outOfStockValue.Text = "—"
        '
        'nearExpiryCard
        '
        Me.nearExpiryCard.BackColor = System.Drawing.Color.White
        Me.nearExpiryCard.Controls.Add(Me.nearExpiryCaption)
        Me.nearExpiryCard.Controls.Add(Me.nearExpiryValue)
        Me.nearExpiryCard.Location = New System.Drawing.Point(644, 8)
        Me.nearExpiryCard.Margin = New System.Windows.Forms.Padding(8)
        Me.nearExpiryCard.Name = "nearExpiryCard"
        Me.nearExpiryCard.Size = New System.Drawing.Size(196, 78)
        Me.nearExpiryCard.TabIndex = 3
        '
        'nearExpiryCaption
        '
        Me.nearExpiryCaption.AutoSize = True
        Me.nearExpiryCaption.Location = New System.Drawing.Point(12, 10)
        Me.nearExpiryCaption.Name = "nearExpiryCaption"
        Me.nearExpiryCaption.Size = New System.Drawing.Size(138, 19)
        Me.nearExpiryCaption.TabIndex = 0
        Me.nearExpiryCaption.Text = "Near Expiry (30 days)"
        '
        'nearExpiryValue
        '
        Me.nearExpiryValue.AutoSize = True
        Me.nearExpiryValue.Font = New System.Drawing.Font("Segoe UI", 17.0!, System.Drawing.FontStyle.Bold)
        Me.nearExpiryValue.ForeColor = System.Drawing.Color.DarkRed
        Me.nearExpiryValue.Location = New System.Drawing.Point(12, 32)
        Me.nearExpiryValue.Name = "nearExpiryValue"
        Me.nearExpiryValue.Size = New System.Drawing.Size(37, 31)
        Me.nearExpiryValue.TabIndex = 1
        Me.nearExpiryValue.Text = "—"
        '
        'expiredCard
        '
        Me.expiredCard.BackColor = System.Drawing.Color.White
        Me.expiredCard.Controls.Add(Me.expiredCaption)
        Me.expiredCard.Controls.Add(Me.expiredValue)
        Me.expiredCard.Location = New System.Drawing.Point(644, 102)
        Me.expiredCard.Margin = New System.Windows.Forms.Padding(8)
        Me.expiredCard.Name = "expiredCard"
        Me.expiredCard.Size = New System.Drawing.Size(196, 78)
        Me.expiredCard.TabIndex = 4
        '
        'expiredCaption
        '
        Me.expiredCaption.AutoSize = True
        Me.expiredCaption.Location = New System.Drawing.Point(12, 10)
        Me.expiredCaption.Name = "expiredCaption"
        Me.expiredCaption.Size = New System.Drawing.Size(107, 19)
        Me.expiredCaption.TabIndex = 0
        Me.expiredCaption.Text = "Expired Receipts"
        '
        'expiredValue
        '
        Me.expiredValue.AutoSize = True
        Me.expiredValue.Font = New System.Drawing.Font("Segoe UI", 17.0!, System.Drawing.FontStyle.Bold)
        Me.expiredValue.ForeColor = System.Drawing.Color.DarkRed
        Me.expiredValue.Location = New System.Drawing.Point(12, 32)
        Me.expiredValue.Name = "expiredValue"
        Me.expiredValue.Size = New System.Drawing.Size(37, 31)
        Me.expiredValue.TabIndex = 1
        Me.expiredValue.Text = "—"
        '
        'openOrdersCard
        '
        Me.openOrdersCard.BackColor = System.Drawing.Color.White
        Me.openOrdersCard.Controls.Add(Me.openOrdersCaption)
        Me.openOrdersCard.Controls.Add(Me.openOrdersValue)
        Me.openOrdersCard.Location = New System.Drawing.Point(856, 8)
        Me.openOrdersCard.Margin = New System.Windows.Forms.Padding(8)
        Me.openOrdersCard.Name = "openOrdersCard"
        Me.openOrdersCard.Size = New System.Drawing.Size(196, 78)
        Me.openOrdersCard.TabIndex = 5
        '
        'openOrdersCaption
        '
        Me.openOrdersCaption.AutoSize = True
        Me.openOrdersCaption.Location = New System.Drawing.Point(12, 10)
        Me.openOrdersCaption.Name = "openOrdersCaption"
        Me.openOrdersCaption.Size = New System.Drawing.Size(148, 19)
        Me.openOrdersCaption.TabIndex = 0
        Me.openOrdersCaption.Text = "Open Purchase Orders"
        '
        'openOrdersValue
        '
        Me.openOrdersValue.AutoSize = True
        Me.openOrdersValue.Font = New System.Drawing.Font("Segoe UI", 17.0!, System.Drawing.FontStyle.Bold)
        Me.openOrdersValue.ForeColor = System.Drawing.Color.DarkRed
        Me.openOrdersValue.Location = New System.Drawing.Point(12, 32)
        Me.openOrdersValue.Name = "openOrdersValue"
        Me.openOrdersValue.Size = New System.Drawing.Size(37, 31)
        Me.openOrdersValue.TabIndex = 1
        Me.openOrdersValue.Text = "—"
        '
        'transfersCard
        '
        Me.transfersCard.BackColor = System.Drawing.Color.White
        Me.transfersCard.Controls.Add(Me.transfersCaption)
        Me.transfersCard.Controls.Add(Me.transfersValue)
        Me.transfersCard.Location = New System.Drawing.Point(8, 102)
        Me.transfersCard.Margin = New System.Windows.Forms.Padding(8)
        Me.transfersCard.Name = "transfersCard"
        Me.transfersCard.Size = New System.Drawing.Size(196, 78)
        Me.transfersCard.TabIndex = 6
        '
        'transfersCaption
        '
        Me.transfersCaption.AutoSize = True
        Me.transfersCaption.Location = New System.Drawing.Point(12, 10)
        Me.transfersCaption.Name = "transfersCaption"
        Me.transfersCaption.Size = New System.Drawing.Size(116, 19)
        Me.transfersCaption.TabIndex = 0
        Me.transfersCaption.Text = "Transfer Requests"
        '
        'transfersValue
        '
        Me.transfersValue.AutoSize = True
        Me.transfersValue.Font = New System.Drawing.Font("Segoe UI", 17.0!, System.Drawing.FontStyle.Bold)
        Me.transfersValue.ForeColor = System.Drawing.Color.DarkRed
        Me.transfersValue.Location = New System.Drawing.Point(12, 32)
        Me.transfersValue.Name = "transfersValue"
        Me.transfersValue.Size = New System.Drawing.Size(37, 31)
        Me.transfersValue.TabIndex = 1
        Me.transfersValue.Text = "—"
        '
        'returnsCard
        '
        Me.returnsCard.BackColor = System.Drawing.Color.White
        Me.returnsCard.Controls.Add(Me.returnsCaption)
        Me.returnsCard.Controls.Add(Me.returnsValue)
        Me.returnsCard.Location = New System.Drawing.Point(220, 102)
        Me.returnsCard.Margin = New System.Windows.Forms.Padding(8)
        Me.returnsCard.Name = "returnsCard"
        Me.returnsCard.Size = New System.Drawing.Size(196, 78)
        Me.returnsCard.TabIndex = 7
        '
        'returnsCaption
        '
        Me.returnsCaption.AutoSize = True
        Me.returnsCaption.Location = New System.Drawing.Point(12, 10)
        Me.returnsCaption.Name = "returnsCaption"
        Me.returnsCaption.Size = New System.Drawing.Size(109, 19)
        Me.returnsCaption.TabIndex = 0
        Me.returnsCaption.Text = "Pending Returns"
        '
        'returnsValue
        '
        Me.returnsValue.AutoSize = True
        Me.returnsValue.Font = New System.Drawing.Font("Segoe UI", 17.0!, System.Drawing.FontStyle.Bold)
        Me.returnsValue.ForeColor = System.Drawing.Color.DarkRed
        Me.returnsValue.Location = New System.Drawing.Point(12, 32)
        Me.returnsValue.Name = "returnsValue"
        Me.returnsValue.Size = New System.Drawing.Size(37, 31)
        Me.returnsValue.TabIndex = 1
        Me.returnsValue.Text = "—"
        '
        'inventoryReportsCard
        '
        Me.inventoryReportsCard.BackColor = System.Drawing.Color.White
        Me.inventoryReportsCard.Controls.Add(Me.inventoryReportsCaption)
        Me.inventoryReportsCard.Controls.Add(Me.inventoryReportsValue)
        Me.inventoryReportsCard.Location = New System.Drawing.Point(432, 102)
        Me.inventoryReportsCard.Margin = New System.Windows.Forms.Padding(8)
        Me.inventoryReportsCard.Name = "inventoryReportsCard"
        Me.inventoryReportsCard.Size = New System.Drawing.Size(196, 78)
        Me.inventoryReportsCard.TabIndex = 8
        '
        'inventoryReportsCaption
        '
        Me.inventoryReportsCaption.AutoSize = True
        Me.inventoryReportsCaption.Location = New System.Drawing.Point(12, 10)
        Me.inventoryReportsCaption.Name = "inventoryReportsCaption"
        Me.inventoryReportsCaption.Size = New System.Drawing.Size(119, 19)
        Me.inventoryReportsCaption.TabIndex = 0
        Me.inventoryReportsCaption.Text = "Inventory Reports"
        '
        'inventoryReportsValue
        '
        Me.inventoryReportsValue.AutoSize = True
        Me.inventoryReportsValue.Font = New System.Drawing.Font("Segoe UI", 17.0!, System.Drawing.FontStyle.Bold)
        Me.inventoryReportsValue.ForeColor = System.Drawing.Color.DarkRed
        Me.inventoryReportsValue.Location = New System.Drawing.Point(12, 32)
        Me.inventoryReportsValue.Name = "inventoryReportsValue"
        Me.inventoryReportsValue.Size = New System.Drawing.Size(37, 31)
        Me.inventoryReportsValue.TabIndex = 1
        Me.inventoryReportsValue.Text = "—"
        '
        'overviewStatus
        '
        Me.overviewStatus.AutoSize = True
        Me.overviewStatus.Location = New System.Drawing.Point(16, 250)
        Me.overviewStatus.Margin = New System.Windows.Forms.Padding(12, 8, 0, 0)
        Me.overviewStatus.Name = "overviewStatus"
        Me.overviewStatus.Size = New System.Drawing.Size(313, 19)
        Me.overviewStatus.TabIndex = 2
        Me.overviewStatus.Text = "Expiry counts are based on received product lines."
        '
        'salesHistoryTitle
        '
        Me.salesHistoryTitle.AutoSize = True
        Me.salesHistoryTitle.Font = New System.Drawing.Font("Segoe UI", 12.0!, System.Drawing.FontStyle.Bold)
        Me.salesHistoryTitle.Location = New System.Drawing.Point(16, 285)
        Me.salesHistoryTitle.Margin = New System.Windows.Forms.Padding(12, 16, 0, 4)
        Me.salesHistoryTitle.Name = "salesHistoryTitle"
        Me.salesHistoryTitle.Size = New System.Drawing.Size(178, 21)
        Me.salesHistoryTitle.TabIndex = 3
        Me.salesHistoryTitle.Text = "Monthly Sales History"
        '
        'salesHistoryHost
        '
        Me.salesHistoryHost.Controls.Add(Me.monthly)
        Me.salesHistoryHost.Location = New System.Drawing.Point(16, 310)
        Me.salesHistoryHost.Margin = New System.Windows.Forms.Padding(12, 0, 12, 12)
        Me.salesHistoryHost.Name = "salesHistoryHost"
        Me.salesHistoryHost.Size = New System.Drawing.Size(1140, 285)
        Me.salesHistoryHost.TabIndex = 4
        '
        'monthly
        '
        Me.monthly.AllowUserToAddRows = False
        Me.monthly.AllowUserToDeleteRows = False
        DataGridViewCellStyle1.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(245, Byte), Integer))
        DataGridViewCellStyle1.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(242, Byte), Integer), CType(CType(224, Byte), Integer), CType(CType(230, Byte), Integer))
        DataGridViewCellStyle1.SelectionForeColor = System.Drawing.Color.FromArgb(CType(CType(63, Byte), Integer), CType(CType(25, Byte), Integer), CType(CType(25, Byte), Integer))
        Me.monthly.AlternatingRowsDefaultCellStyle = DataGridViewCellStyle1
        Me.monthly.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill
        Me.monthly.BackgroundColor = System.Drawing.Color.White
        Me.monthly.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.monthly.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal
        Me.monthly.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None
        DataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft
        DataGridViewCellStyle2.BackColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        DataGridViewCellStyle2.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        DataGridViewCellStyle2.ForeColor = System.Drawing.Color.White
        DataGridViewCellStyle2.Padding = New System.Windows.Forms.Padding(9, 0, 9, 0)
        DataGridViewCellStyle2.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        DataGridViewCellStyle2.SelectionForeColor = System.Drawing.Color.White
        DataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.[True]
        Me.monthly.ColumnHeadersDefaultCellStyle = DataGridViewCellStyle2
        Me.monthly.ColumnHeadersHeight = 40
        Me.monthly.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        Me.monthly.Columns.AddRange(New System.Windows.Forms.DataGridViewColumn() {Me.monthlyColumn0, Me.monthlyColumn1, Me.monthlyColumn2})
        DataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft
        DataGridViewCellStyle3.BackColor = System.Drawing.Color.White
        DataGridViewCellStyle3.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        DataGridViewCellStyle3.ForeColor = System.Drawing.Color.FromArgb(CType(CType(36, Byte), Integer), CType(CType(36, Byte), Integer), CType(CType(36, Byte), Integer))
        DataGridViewCellStyle3.Padding = New System.Windows.Forms.Padding(9, 0, 9, 0)
        DataGridViewCellStyle3.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(242, Byte), Integer), CType(CType(224, Byte), Integer), CType(CType(230, Byte), Integer))
        DataGridViewCellStyle3.SelectionForeColor = System.Drawing.Color.FromArgb(CType(CType(63, Byte), Integer), CType(CType(25, Byte), Integer), CType(CType(25, Byte), Integer))
        DataGridViewCellStyle3.WrapMode = System.Windows.Forms.DataGridViewTriState.[False]
        Me.monthly.DefaultCellStyle = DataGridViewCellStyle3
        Me.monthly.Dock = System.Windows.Forms.DockStyle.Fill
        Me.monthly.EnableHeadersVisualStyles = False
        Me.monthly.GridColor = System.Drawing.Color.FromArgb(CType(CType(234, Byte), Integer), CType(CType(223, Byte), Integer), CType(CType(227, Byte), Integer))
        Me.monthly.Location = New System.Drawing.Point(0, 0)
        Me.monthly.MultiSelect = False
        Me.monthly.Name = "monthly"
        Me.monthly.ReadOnly = True
        Me.monthly.RowHeadersVisible = False
        DataGridViewCellStyle4.BackColor = System.Drawing.Color.White
        DataGridViewCellStyle4.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(242, Byte), Integer), CType(CType(224, Byte), Integer), CType(CType(230, Byte), Integer))
        DataGridViewCellStyle4.SelectionForeColor = System.Drawing.Color.FromArgb(CType(CType(63, Byte), Integer), CType(CType(25, Byte), Integer), CType(CType(25, Byte), Integer))
        Me.monthly.RowsDefaultCellStyle = DataGridViewCellStyle4
        Me.monthly.RowTemplate.Height = 38
        Me.monthly.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
        Me.monthly.Size = New System.Drawing.Size(1140, 285)
        Me.monthly.TabIndex = 0
        '
        'monthlyColumn0
        '
        Me.monthlyColumn0.DataPropertyName = "Month"
        Me.monthlyColumn0.HeaderText = "Month"
        Me.monthlyColumn0.Name = "monthlyColumn0"
        Me.monthlyColumn0.ReadOnly = True
        '
        'monthlyColumn1
        '
        Me.monthlyColumn1.DataPropertyName = "Transactions"
        Me.monthlyColumn1.HeaderText = "Transactions"
        Me.monthlyColumn1.Name = "monthlyColumn1"
        Me.monthlyColumn1.ReadOnly = True
        '
        'monthlyColumn2
        '
        Me.monthlyColumn2.DataPropertyName = "Completed Sales"
        Me.monthlyColumn2.HeaderText = "Completed Sales"
        Me.monthlyColumn2.Name = "monthlyColumn2"
        Me.monthlyColumn2.ReadOnly = True
        '
        'frmBranchHome
        '
        Me.BackColor = System.Drawing.SystemColors.Control
        Me.ClientSize = New System.Drawing.Size(1260, 740)
        Me.Controls.Add(Me.tabs)
        Me.Controls.Add(Me.heading)
        Me.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.Name = "frmBranchHome"
        Me.Padding = New System.Windows.Forms.Padding(16, 28, 16, 12)
        Me.Text = "User Dashboard"
        Me.tabs.ResumeLayout(False)
        Me.overview.ResumeLayout(False)
        Me.overview.PerformLayout()
        Me.overviewLayout.ResumeLayout(False)
        Me.overviewLayout.PerformLayout()
        Me.toolbar.ResumeLayout(False)
        Me.toolbar.PerformLayout()
        Me.cards.ResumeLayout(False)
        Me.monthlySalesCard.ResumeLayout(False)
        Me.monthlySalesCard.PerformLayout()
        Me.inStockCard.ResumeLayout(False)
        Me.inStockCard.PerformLayout()
        Me.outOfStockCard.ResumeLayout(False)
        Me.outOfStockCard.PerformLayout()
        Me.nearExpiryCard.ResumeLayout(False)
        Me.nearExpiryCard.PerformLayout()
        Me.expiredCard.ResumeLayout(False)
        Me.expiredCard.PerformLayout()
        Me.openOrdersCard.ResumeLayout(False)
        Me.openOrdersCard.PerformLayout()
        Me.transfersCard.ResumeLayout(False)
        Me.transfersCard.PerformLayout()
        Me.returnsCard.ResumeLayout(False)
        Me.returnsCard.PerformLayout()
        Me.inventoryReportsCard.ResumeLayout(False)
        Me.inventoryReportsCard.PerformLayout()
        Me.salesHistoryHost.ResumeLayout(False)
        CType(Me.monthly, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents heading As Label
    Friend WithEvents tabs As TabControl
    Friend WithEvents overview As TabPage
    Friend WithEvents overviewLayout As FlowLayoutPanel
    Friend WithEvents toolbar As FlowLayoutPanel
    Friend WithEvents profile As Label
    Friend WithEvents overviewRefresh As Button
    Friend WithEvents cards As FlowLayoutPanel
    Friend WithEvents monthlySalesCard As Panel
    Friend WithEvents monthlySalesCaption As Label
    Friend WithEvents monthlySalesValue As Label
    Friend WithEvents inStockCard As Panel
    Friend WithEvents inStockCaption As Label
    Friend WithEvents inStockValue As Label
    Friend WithEvents outOfStockCard As Panel
    Friend WithEvents outOfStockCaption As Label
    Friend WithEvents outOfStockValue As Label
    Friend WithEvents nearExpiryCard As Panel
    Friend WithEvents nearExpiryCaption As Label
    Friend WithEvents nearExpiryValue As Label
    Friend WithEvents expiredCard As Panel
    Friend WithEvents expiredCaption As Label
    Friend WithEvents expiredValue As Label
    Friend WithEvents openOrdersCard As Panel
    Friend WithEvents openOrdersCaption As Label
    Friend WithEvents openOrdersValue As Label
    Friend WithEvents transfersCard As Panel
    Friend WithEvents transfersCaption As Label
    Friend WithEvents transfersValue As Label
    Friend WithEvents returnsCard As Panel
    Friend WithEvents returnsCaption As Label
    Friend WithEvents returnsValue As Label
    Friend WithEvents inventoryReportsCard As Panel
    Friend WithEvents inventoryReportsCaption As Label
    Friend WithEvents inventoryReportsValue As Label
    Friend WithEvents overviewStatus As Label
    Friend WithEvents salesHistoryTitle As Label
    Friend WithEvents salesHistoryHost As Panel
    Friend WithEvents monthly As CodeNectDataGridView
    Friend WithEvents monthlyColumn0 As DataGridViewTextBoxColumn
    Friend WithEvents monthlyColumn1 As DataGridViewTextBoxColumn
    Friend WithEvents monthlyColumn2 As DataGridViewTextBoxColumn
End Class
