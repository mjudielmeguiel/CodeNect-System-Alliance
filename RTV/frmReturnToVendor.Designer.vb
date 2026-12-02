<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmReturnToVendor
    Inherits System.Windows.Forms.Form

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then components.Dispose()
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Dim DataGridViewCellStyle1 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle2 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle3 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle4 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Me.tlpMain = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlHeading = New System.Windows.Forms.Panel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblRTVNumber = New System.Windows.Forms.Label()
        Me.lblStatus = New System.Windows.Forms.Label()
        Me.pnlReportLookup = New System.Windows.Forms.Panel()
        Me.lblLoadReport = New System.Windows.Forms.Label()
        Me.txtReportNumber = New System.Windows.Forms.TextBox()
        Me.btnLoadReport = New System.Windows.Forms.Button()
        Me.tlpFilters = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlSupplier = New System.Windows.Forms.Panel()
        Me.lblSupplier = New System.Windows.Forms.Label()
        Me.lblVendorValue = New System.Windows.Forms.Label()
        Me.pnlBarcode = New System.Windows.Forms.Panel()
        Me.lblBarcode = New System.Windows.Forms.Label()
        Me.tlpBarcodeInput = New System.Windows.Forms.TableLayoutPanel()
        Me.txtBarcode = New System.Windows.Forms.TextBox()
        Me.rdoManual = New System.Windows.Forms.RadioButton()
        Me.rdoScan = New System.Windows.Forms.RadioButton()
        Me.lblMessage = New System.Windows.Forms.Label()
        Me.dgvReturnItems = New CodeNect_System_Alliance.CodeNectDataGridView()
        Me.tlpFooter = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTotals = New System.Windows.Forms.Label()
        Me.btnNewReturn = New System.Windows.Forms.Button()
        Me.btnSaveDraft = New System.Windows.Forms.Button()
        Me.btnSubmitReturn = New System.Windows.Forms.Button()
        Me.btnViewReports = New System.Windows.Forms.Button()
        Me.tlpMain.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.pnlHeading.SuspendLayout()
        Me.pnlReportLookup.SuspendLayout()
        Me.tlpFilters.SuspendLayout()
        Me.pnlSupplier.SuspendLayout()
        Me.pnlBarcode.SuspendLayout()
        Me.tlpBarcodeInput.SuspendLayout()
        CType(Me.dgvReturnItems, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpFooter.SuspendLayout()
        Me.SuspendLayout()
        '
        'tlpMain
        '
        Me.tlpMain.ColumnCount = 1
        Me.tlpMain.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpMain.Controls.Add(Me.tlpHeader, 0, 0)
        Me.tlpMain.Controls.Add(Me.tlpFilters, 0, 1)
        Me.tlpMain.Controls.Add(Me.lblMessage, 0, 2)
        Me.tlpMain.Controls.Add(Me.dgvReturnItems, 0, 3)
        Me.tlpMain.Controls.Add(Me.tlpFooter, 0, 4)
        Me.tlpMain.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpMain.Location = New System.Drawing.Point(0, 0)
        Me.tlpMain.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpMain.Name = "tlpMain"
        Me.tlpMain.Padding = New System.Windows.Forms.Padding(20, 14, 20, 12)
        Me.tlpMain.RowCount = 5
        Me.tlpMain.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 108.0!))
        Me.tlpMain.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 84.0!))
        Me.tlpMain.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40.0!))
        Me.tlpMain.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpMain.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 64.0!))
        Me.tlpMain.Size = New System.Drawing.Size(1360, 760)
        Me.tlpMain.TabIndex = 0
        '
        'tlpHeader
        '
        Me.tlpHeader.ColumnCount = 2
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 420.0!))
        Me.tlpHeader.Controls.Add(Me.pnlHeading, 0, 0)
        Me.tlpHeader.Controls.Add(Me.pnlReportLookup, 1, 0)
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpHeader.Location = New System.Drawing.Point(20, 14)
        Me.tlpHeader.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.Size = New System.Drawing.Size(1320, 108)
        Me.tlpHeader.TabIndex = 0
        '
        'pnlHeading
        '
        Me.pnlHeading.Controls.Add(Me.lblTitle)
        Me.pnlHeading.Controls.Add(Me.lblRTVNumber)
        Me.pnlHeading.Controls.Add(Me.lblStatus)
        Me.pnlHeading.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlHeading.Location = New System.Drawing.Point(0, 0)
        Me.pnlHeading.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlHeading.Name = "pnlHeading"
        Me.pnlHeading.Size = New System.Drawing.Size(900, 108)
        Me.pnlHeading.TabIndex = 0
        '
        'lblTitle
        '
        Me.lblTitle.AutoSize = True
        Me.lblTitle.Font = New System.Drawing.Font("Segoe UI", 18.0!, System.Drawing.FontStyle.Bold)
        Me.lblTitle.ForeColor = System.Drawing.Color.FromArgb(CType(CType(72, Byte), Integer), CType(CType(30, Byte), Integer), CType(CType(30, Byte), Integer))
        Me.lblTitle.Location = New System.Drawing.Point(0, 2)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Size = New System.Drawing.Size(211, 32)
        Me.lblTitle.TabIndex = 0
        Me.lblTitle.Text = "Return to Vendor"
        '
        'lblRTVNumber
        '
        Me.lblRTVNumber.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblRTVNumber.AutoEllipsis = True
        Me.lblRTVNumber.Location = New System.Drawing.Point(2, 46)
        Me.lblRTVNumber.Name = "lblRTVNumber"
        Me.lblRTVNumber.Size = New System.Drawing.Size(880, 23)
        Me.lblRTVNumber.TabIndex = 1
        Me.lblRTVNumber.Text = "RTV Number: -"
        '
        'lblStatus
        '
        Me.lblStatus.AutoSize = True
        Me.lblStatus.ForeColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        Me.lblStatus.Location = New System.Drawing.Point(2, 74)
        Me.lblStatus.Name = "lblStatus"
        Me.lblStatus.Size = New System.Drawing.Size(69, 15)
        Me.lblStatus.TabIndex = 2
        Me.lblStatus.Text = "Status: New"
        '
        'pnlReportLookup
        '
        Me.pnlReportLookup.Controls.Add(Me.lblLoadReport)
        Me.pnlReportLookup.Controls.Add(Me.txtReportNumber)
        Me.pnlReportLookup.Controls.Add(Me.btnLoadReport)
        Me.pnlReportLookup.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlReportLookup.Location = New System.Drawing.Point(914, 0)
        Me.pnlReportLookup.Margin = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.pnlReportLookup.Name = "pnlReportLookup"
        Me.pnlReportLookup.Size = New System.Drawing.Size(406, 108)
        Me.pnlReportLookup.TabIndex = 1
        '
        'lblLoadReport
        '
        Me.lblLoadReport.AutoSize = True
        Me.lblLoadReport.Location = New System.Drawing.Point(0, 17)
        Me.lblLoadReport.Name = "lblLoadReport"
        Me.lblLoadReport.Size = New System.Drawing.Size(137, 15)
        Me.lblLoadReport.TabIndex = 0
        Me.lblLoadReport.Text = "Open saved RTV number"
        '
        'txtReportNumber
        '
        Me.txtReportNumber.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.txtReportNumber.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        Me.txtReportNumber.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.txtReportNumber.Location = New System.Drawing.Point(0, 42)
        Me.txtReportNumber.Name = "txtReportNumber"
        Me.txtReportNumber.Size = New System.Drawing.Size(278, 25)
        Me.txtReportNumber.TabIndex = 0
        '
        'btnLoadReport
        '
        Me.btnLoadReport.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btnLoadReport.BackColor = System.Drawing.Color.White
        Me.btnLoadReport.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        Me.btnLoadReport.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnLoadReport.ForeColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        Me.btnLoadReport.Location = New System.Drawing.Point(290, 38)
        Me.btnLoadReport.Name = "btnLoadReport"
        Me.btnLoadReport.Size = New System.Drawing.Size(116, 34)
        Me.btnLoadReport.TabIndex = 1
        Me.btnLoadReport.Text = "Load RTV"
        Me.btnLoadReport.UseVisualStyleBackColor = False
        '
        'tlpFilters
        '
        Me.tlpFilters.ColumnCount = 2
        Me.tlpFilters.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 40.0!))
        Me.tlpFilters.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 60.0!))
        Me.tlpFilters.Controls.Add(Me.pnlSupplier, 0, 0)
        Me.tlpFilters.Controls.Add(Me.pnlBarcode, 1, 0)
        Me.tlpFilters.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpFilters.Location = New System.Drawing.Point(20, 122)
        Me.tlpFilters.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpFilters.Name = "tlpFilters"
        Me.tlpFilters.RowCount = 1
        Me.tlpFilters.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFilters.Size = New System.Drawing.Size(1320, 84)
        Me.tlpFilters.TabIndex = 1
        '
        'pnlSupplier
        '
        Me.pnlSupplier.Controls.Add(Me.lblSupplier)
        Me.pnlSupplier.Controls.Add(Me.lblVendorValue)
        Me.pnlSupplier.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlSupplier.Location = New System.Drawing.Point(0, 8)
        Me.pnlSupplier.Margin = New System.Windows.Forms.Padding(0, 8, 24, 0)
        Me.pnlSupplier.Name = "pnlSupplier"
        Me.pnlSupplier.Size = New System.Drawing.Size(504, 76)
        Me.pnlSupplier.TabIndex = 0
        '
        'lblSupplier
        '
        Me.lblSupplier.AutoSize = True
        Me.lblSupplier.Location = New System.Drawing.Point(0, 0)
        Me.lblSupplier.Name = "lblSupplier"
        Me.lblSupplier.Size = New System.Drawing.Size(98, 15)
        Me.lblSupplier.TabIndex = 0
        Me.lblSupplier.Text = "Vendor / Supplier"
        '
        'lblVendorValue
        '
        Me.lblVendorValue.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblVendorValue.AutoEllipsis = True
        Me.lblVendorValue.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.lblVendorValue.Location = New System.Drawing.Point(0, 25)
        Me.lblVendorValue.Name = "lblVendorValue"
        Me.lblVendorValue.Size = New System.Drawing.Size(504, 25)
        Me.lblVendorValue.TabIndex = 0
        Me.lblVendorValue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        '
        'pnlBarcode
        '
        Me.pnlBarcode.Controls.Add(Me.lblBarcode)
        Me.pnlBarcode.Controls.Add(Me.tlpBarcodeInput)
        Me.pnlBarcode.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlBarcode.Location = New System.Drawing.Point(528, 8)
        Me.pnlBarcode.Margin = New System.Windows.Forms.Padding(0, 8, 0, 0)
        Me.pnlBarcode.Name = "pnlBarcode"
        Me.pnlBarcode.Size = New System.Drawing.Size(792, 76)
        Me.pnlBarcode.TabIndex = 1
        '
        'lblBarcode
        '
        Me.lblBarcode.AutoSize = True
        Me.lblBarcode.Location = New System.Drawing.Point(0, 0)
        Me.lblBarcode.Name = "lblBarcode"
        Me.lblBarcode.Size = New System.Drawing.Size(187, 15)
        Me.lblBarcode.TabIndex = 0
        Me.lblBarcode.Text = "Barcode / SKU - press Enter to add"
        '
        'tlpBarcodeInput
        '
        Me.tlpBarcodeInput.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.tlpBarcodeInput.ColumnCount = 3
        Me.tlpBarcodeInput.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpBarcodeInput.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 90.0!))
        Me.tlpBarcodeInput.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 72.0!))
        Me.tlpBarcodeInput.Controls.Add(Me.txtBarcode, 0, 0)
        Me.tlpBarcodeInput.Controls.Add(Me.rdoManual, 1, 0)
        Me.tlpBarcodeInput.Controls.Add(Me.rdoScan, 2, 0)
        Me.tlpBarcodeInput.Location = New System.Drawing.Point(0, 22)
        Me.tlpBarcodeInput.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpBarcodeInput.Name = "tlpBarcodeInput"
        Me.tlpBarcodeInput.RowCount = 1
        Me.tlpBarcodeInput.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpBarcodeInput.Size = New System.Drawing.Size(792, 32)
        Me.tlpBarcodeInput.TabIndex = 1
        '
        'txtBarcode
        '
        Me.txtBarcode.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        Me.txtBarcode.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtBarcode.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.txtBarcode.Location = New System.Drawing.Point(0, 3)
        Me.txtBarcode.Margin = New System.Windows.Forms.Padding(0, 3, 16, 3)
        Me.txtBarcode.Name = "txtBarcode"
        Me.txtBarcode.Size = New System.Drawing.Size(614, 25)
        Me.txtBarcode.TabIndex = 0
        '
        'rdoManual
        '
        Me.rdoManual.AutoSize = True
        Me.rdoManual.Checked = True
        Me.rdoManual.Dock = System.Windows.Forms.DockStyle.Fill
        Me.rdoManual.Location = New System.Drawing.Point(633, 3)
        Me.rdoManual.Name = "rdoManual"
        Me.rdoManual.Size = New System.Drawing.Size(84, 26)
        Me.rdoManual.TabIndex = 1
        Me.rdoManual.TabStop = True
        Me.rdoManual.Text = "Manual"
        Me.rdoManual.UseVisualStyleBackColor = True
        '
        'rdoScan
        '
        Me.rdoScan.AutoSize = True
        Me.rdoScan.Dock = System.Windows.Forms.DockStyle.Fill
        Me.rdoScan.Location = New System.Drawing.Point(723, 3)
        Me.rdoScan.Name = "rdoScan"
        Me.rdoScan.Size = New System.Drawing.Size(66, 26)
        Me.rdoScan.TabIndex = 2
        Me.rdoScan.Text = "Scan"
        Me.rdoScan.UseVisualStyleBackColor = True
        '
        'lblMessage
        '
        Me.lblMessage.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblMessage.ForeColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        Me.lblMessage.Location = New System.Drawing.Point(20, 206)
        Me.lblMessage.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblMessage.Name = "lblMessage"
        Me.lblMessage.Size = New System.Drawing.Size(1320, 34)
        Me.lblMessage.TabIndex = 2
        Me.lblMessage.Text = "Scan or enter a barcode / SKU and press Enter. The first product sets the vendor." &
    ""
        Me.lblMessage.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        '
        'dgvReturnItems
        '
        Me.dgvReturnItems.AllowUserToAddRows = False
        Me.dgvReturnItems.AllowUserToDeleteRows = False
        DataGridViewCellStyle1.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(245, Byte), Integer))
        DataGridViewCellStyle1.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(242, Byte), Integer), CType(CType(224, Byte), Integer), CType(CType(230, Byte), Integer))
        DataGridViewCellStyle1.SelectionForeColor = System.Drawing.Color.FromArgb(CType(CType(63, Byte), Integer), CType(CType(25, Byte), Integer), CType(CType(25, Byte), Integer))
        Me.dgvReturnItems.AlternatingRowsDefaultCellStyle = DataGridViewCellStyle1
        Me.dgvReturnItems.BackgroundColor = System.Drawing.Color.White
        Me.dgvReturnItems.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.dgvReturnItems.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal
        Me.dgvReturnItems.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None
        DataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft
        DataGridViewCellStyle2.BackColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        DataGridViewCellStyle2.Font = New System.Drawing.Font("Segoe UI", 9.0!, System.Drawing.FontStyle.Bold)
        DataGridViewCellStyle2.ForeColor = System.Drawing.Color.White
        DataGridViewCellStyle2.Padding = New System.Windows.Forms.Padding(9, 0, 9, 0)
        DataGridViewCellStyle2.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        DataGridViewCellStyle2.SelectionForeColor = System.Drawing.Color.White
        DataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.[True]
        Me.dgvReturnItems.ColumnHeadersDefaultCellStyle = DataGridViewCellStyle2
        Me.dgvReturnItems.ColumnHeadersHeight = 40
        Me.dgvReturnItems.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        DataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft
        DataGridViewCellStyle3.BackColor = System.Drawing.Color.White
        DataGridViewCellStyle3.Font = New System.Drawing.Font("Segoe UI", 9.0!)
        DataGridViewCellStyle3.ForeColor = System.Drawing.Color.FromArgb(CType(CType(36, Byte), Integer), CType(CType(36, Byte), Integer), CType(CType(36, Byte), Integer))
        DataGridViewCellStyle3.Padding = New System.Windows.Forms.Padding(9, 0, 9, 0)
        DataGridViewCellStyle3.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(242, Byte), Integer), CType(CType(224, Byte), Integer), CType(CType(230, Byte), Integer))
        DataGridViewCellStyle3.SelectionForeColor = System.Drawing.Color.FromArgb(CType(CType(63, Byte), Integer), CType(CType(25, Byte), Integer), CType(CType(25, Byte), Integer))
        DataGridViewCellStyle3.WrapMode = System.Windows.Forms.DataGridViewTriState.[False]
        Me.dgvReturnItems.DefaultCellStyle = DataGridViewCellStyle3
        Me.dgvReturnItems.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvReturnItems.EnableHeadersVisualStyles = False
        Me.dgvReturnItems.GridColor = System.Drawing.Color.FromArgb(CType(CType(234, Byte), Integer), CType(CType(223, Byte), Integer), CType(CType(227, Byte), Integer))
        Me.dgvReturnItems.Location = New System.Drawing.Point(20, 246)
        Me.dgvReturnItems.Margin = New System.Windows.Forms.Padding(0)
        Me.dgvReturnItems.Name = "dgvReturnItems"
        Me.dgvReturnItems.RowHeadersVisible = False
        DataGridViewCellStyle4.BackColor = System.Drawing.Color.White
        DataGridViewCellStyle4.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(242, Byte), Integer), CType(CType(224, Byte), Integer), CType(CType(230, Byte), Integer))
        DataGridViewCellStyle4.SelectionForeColor = System.Drawing.Color.FromArgb(CType(CType(63, Byte), Integer), CType(CType(25, Byte), Integer), CType(CType(25, Byte), Integer))
        Me.dgvReturnItems.RowsDefaultCellStyle = DataGridViewCellStyle4
        Me.dgvReturnItems.RowTemplate.Height = 38
        Me.dgvReturnItems.Size = New System.Drawing.Size(1320, 438)
        Me.dgvReturnItems.TabIndex = 2
        '
        'tlpFooter
        '
        Me.tlpFooter.ColumnCount = 5
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 124.0!))
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 126.0!))
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 140.0!))
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 158.0!))
        Me.tlpFooter.Controls.Add(Me.lblTotals, 0, 0)
        Me.tlpFooter.Controls.Add(Me.btnNewReturn, 1, 0)
        Me.tlpFooter.Controls.Add(Me.btnSaveDraft, 2, 0)
        Me.tlpFooter.Controls.Add(Me.btnSubmitReturn, 3, 0)
        Me.tlpFooter.Controls.Add(Me.btnViewReports, 4, 0)
        Me.tlpFooter.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpFooter.Location = New System.Drawing.Point(20, 684)
        Me.tlpFooter.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpFooter.Name = "tlpFooter"
        Me.tlpFooter.RowCount = 1
        Me.tlpFooter.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFooter.Size = New System.Drawing.Size(1320, 64)
        Me.tlpFooter.TabIndex = 3
        '
        'lblTotals
        '
        Me.lblTotals.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblTotals.Font = New System.Drawing.Font("Segoe UI", 10.0!, System.Drawing.FontStyle.Bold)
        Me.lblTotals.ForeColor = System.Drawing.Color.FromArgb(CType(CType(72, Byte), Integer), CType(CType(30, Byte), Integer), CType(CType(30, Byte), Integer))
        Me.lblTotals.Location = New System.Drawing.Point(0, 12)
        Me.lblTotals.Margin = New System.Windows.Forms.Padding(0, 12, 12, 0)
        Me.lblTotals.Name = "lblTotals"
        Me.lblTotals.Size = New System.Drawing.Size(760, 52)
        Me.lblTotals.TabIndex = 0
        Me.lblTotals.Text = "Products: 0   Stock Out: 0   Total: 0.00"
        Me.lblTotals.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        '
        'btnNewReturn
        '
        Me.btnNewReturn.BackColor = System.Drawing.Color.White
        Me.btnNewReturn.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnNewReturn.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        Me.btnNewReturn.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnNewReturn.ForeColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        Me.btnNewReturn.Location = New System.Drawing.Point(772, 16)
        Me.btnNewReturn.Margin = New System.Windows.Forms.Padding(0, 16, 8, 8)
        Me.btnNewReturn.Name = "btnNewReturn"
        Me.btnNewReturn.Size = New System.Drawing.Size(116, 40)
        Me.btnNewReturn.TabIndex = 0
        Me.btnNewReturn.Text = "New Return"
        Me.btnNewReturn.UseVisualStyleBackColor = False
        '
        'btnSaveDraft
        '
        Me.btnSaveDraft.BackColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        Me.btnSaveDraft.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnSaveDraft.FlatAppearance.BorderSize = 0
        Me.btnSaveDraft.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSaveDraft.ForeColor = System.Drawing.Color.White
        Me.btnSaveDraft.Location = New System.Drawing.Point(896, 16)
        Me.btnSaveDraft.Margin = New System.Windows.Forms.Padding(0, 16, 8, 8)
        Me.btnSaveDraft.Name = "btnSaveDraft"
        Me.btnSaveDraft.Size = New System.Drawing.Size(118, 40)
        Me.btnSaveDraft.TabIndex = 1
        Me.btnSaveDraft.Text = "Save Draft"
        Me.btnSaveDraft.UseVisualStyleBackColor = False
        '
        'btnSubmitReturn
        '
        Me.btnSubmitReturn.BackColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        Me.btnSubmitReturn.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnSubmitReturn.FlatAppearance.BorderSize = 0
        Me.btnSubmitReturn.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSubmitReturn.ForeColor = System.Drawing.Color.White
        Me.btnSubmitReturn.Location = New System.Drawing.Point(1022, 16)
        Me.btnSubmitReturn.Margin = New System.Windows.Forms.Padding(0, 16, 8, 8)
        Me.btnSubmitReturn.Name = "btnSubmitReturn"
        Me.btnSubmitReturn.Size = New System.Drawing.Size(132, 40)
        Me.btnSubmitReturn.TabIndex = 2
        Me.btnSubmitReturn.Text = "Submit Return"
        Me.btnSubmitReturn.UseVisualStyleBackColor = False
        '
        'btnViewReports
        '
        Me.btnViewReports.BackColor = System.Drawing.Color.White
        Me.btnViewReports.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnViewReports.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        Me.btnViewReports.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnViewReports.ForeColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        Me.btnViewReports.Location = New System.Drawing.Point(1162, 16)
        Me.btnViewReports.Margin = New System.Windows.Forms.Padding(0, 16, 0, 8)
        Me.btnViewReports.Name = "btnViewReports"
        Me.btnViewReports.Size = New System.Drawing.Size(158, 40)
        Me.btnViewReports.TabIndex = 3
        Me.btnViewReports.Text = "View RTV Reports"
        Me.btnViewReports.UseVisualStyleBackColor = False
        '
        'frmReturnToVendor
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(245, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(1360, 760)
        Me.Controls.Add(Me.tlpMain)
        Me.Font = New System.Drawing.Font("Segoe UI", 9.0!)
        Me.MinimumSize = New System.Drawing.Size(1016, 689)
        Me.Name = "frmReturnToVendor"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Return to Vendor"
        Me.tlpMain.ResumeLayout(False)
        Me.tlpHeader.ResumeLayout(False)
        Me.pnlHeading.ResumeLayout(False)
        Me.pnlHeading.PerformLayout()
        Me.pnlReportLookup.ResumeLayout(False)
        Me.pnlReportLookup.PerformLayout()
        Me.tlpFilters.ResumeLayout(False)
        Me.pnlSupplier.ResumeLayout(False)
        Me.pnlSupplier.PerformLayout()
        Me.pnlBarcode.ResumeLayout(False)
        Me.pnlBarcode.PerformLayout()
        Me.tlpBarcodeInput.ResumeLayout(False)
        Me.tlpBarcodeInput.PerformLayout()
        CType(Me.dgvReturnItems, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpFooter.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents tlpMain As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlHeading As System.Windows.Forms.Panel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents lblRTVNumber As System.Windows.Forms.Label
    Friend WithEvents lblStatus As System.Windows.Forms.Label
    Friend WithEvents pnlReportLookup As System.Windows.Forms.Panel
    Friend WithEvents lblLoadReport As System.Windows.Forms.Label
    Friend WithEvents txtReportNumber As System.Windows.Forms.TextBox
    Friend WithEvents btnLoadReport As System.Windows.Forms.Button
    Friend WithEvents tlpFilters As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlSupplier As System.Windows.Forms.Panel
    Friend WithEvents lblSupplier As System.Windows.Forms.Label
    Friend WithEvents lblVendorValue As System.Windows.Forms.Label
    Friend WithEvents pnlBarcode As System.Windows.Forms.Panel
    Friend WithEvents lblBarcode As System.Windows.Forms.Label
    Friend WithEvents tlpBarcodeInput As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents txtBarcode As System.Windows.Forms.TextBox
    Friend WithEvents rdoManual As System.Windows.Forms.RadioButton
    Friend WithEvents rdoScan As System.Windows.Forms.RadioButton
    Friend WithEvents lblMessage As System.Windows.Forms.Label
    Friend WithEvents dgvReturnItems As CodeNectDataGridView
    Friend WithEvents tlpFooter As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTotals As System.Windows.Forms.Label
    Friend WithEvents btnNewReturn As System.Windows.Forms.Button
    Friend WithEvents btnSaveDraft As System.Windows.Forms.Button
    Friend WithEvents btnSubmitReturn As System.Windows.Forms.Button
    Friend WithEvents btnViewReports As System.Windows.Forms.Button
End Class