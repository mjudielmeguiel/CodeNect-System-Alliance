Imports System.Drawing
Imports System.Windows.Forms

<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmExpiryReports
    Inherits Form

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Dim DataGridViewCellStyle1 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle2 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle3 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle4 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Me.grid = New CodeNect_System_Alliance.CodeNectDataGridView()
        Me.gridColumn0 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.gridColumn1 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.gridColumn2 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.gridColumn3 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.gridColumn4 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.gridColumn5 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.gridColumn6 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.gridColumn7 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.gridColumn8 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.header = New System.Windows.Forms.Panel()
        Me.actions = New System.Windows.Forms.FlowLayoutPanel()
        Me.title = New System.Windows.Forms.Label()
        Me.view = New System.Windows.Forms.ComboBox()
        Me.refreshButton = New System.Windows.Forms.Button()
        Me.summary = New System.Windows.Forms.Label()
        CType(Me.grid, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.header.SuspendLayout()
        Me.actions.SuspendLayout()
        Me.SuspendLayout()
        '
        'grid
        '
        Me.grid.AllowUserToAddRows = False
        Me.grid.AllowUserToDeleteRows = False
        DataGridViewCellStyle1.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(245, Byte), Integer))
        DataGridViewCellStyle1.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(242, Byte), Integer), CType(CType(224, Byte), Integer), CType(CType(230, Byte), Integer))
        DataGridViewCellStyle1.SelectionForeColor = System.Drawing.Color.FromArgb(CType(CType(63, Byte), Integer), CType(CType(25, Byte), Integer), CType(CType(25, Byte), Integer))
        Me.grid.AlternatingRowsDefaultCellStyle = DataGridViewCellStyle1
        Me.grid.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill
        Me.grid.BackgroundColor = System.Drawing.Color.White
        Me.grid.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.grid.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal
        Me.grid.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None
        DataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft
        DataGridViewCellStyle2.BackColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        DataGridViewCellStyle2.Font = New System.Drawing.Font("Segoe UI", 9.0!, System.Drawing.FontStyle.Bold)
        DataGridViewCellStyle2.ForeColor = System.Drawing.Color.White
        DataGridViewCellStyle2.Padding = New System.Windows.Forms.Padding(9, 0, 9, 0)
        DataGridViewCellStyle2.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(179, Byte), Integer), CType(CType(57, Byte), Integer), CType(CType(57, Byte), Integer))
        DataGridViewCellStyle2.SelectionForeColor = System.Drawing.Color.White
        DataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.[True]
        Me.grid.ColumnHeadersDefaultCellStyle = DataGridViewCellStyle2
        Me.grid.ColumnHeadersHeight = 40
        Me.grid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        Me.grid.Columns.AddRange(New System.Windows.Forms.DataGridViewColumn() {Me.gridColumn0, Me.gridColumn1, Me.gridColumn2, Me.gridColumn3, Me.gridColumn4, Me.gridColumn5, Me.gridColumn6, Me.gridColumn7, Me.gridColumn8})
        DataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft
        DataGridViewCellStyle3.BackColor = System.Drawing.Color.White
        DataGridViewCellStyle3.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        DataGridViewCellStyle3.ForeColor = System.Drawing.Color.FromArgb(CType(CType(36, Byte), Integer), CType(CType(36, Byte), Integer), CType(CType(36, Byte), Integer))
        DataGridViewCellStyle3.Padding = New System.Windows.Forms.Padding(9, 0, 9, 0)
        DataGridViewCellStyle3.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(242, Byte), Integer), CType(CType(224, Byte), Integer), CType(CType(230, Byte), Integer))
        DataGridViewCellStyle3.SelectionForeColor = System.Drawing.Color.FromArgb(CType(CType(63, Byte), Integer), CType(CType(25, Byte), Integer), CType(CType(25, Byte), Integer))
        DataGridViewCellStyle3.WrapMode = System.Windows.Forms.DataGridViewTriState.[False]
        Me.grid.DefaultCellStyle = DataGridViewCellStyle3
        Me.grid.Dock = System.Windows.Forms.DockStyle.Fill
        Me.grid.EnableHeadersVisualStyles = False
        Me.grid.GridColor = System.Drawing.Color.FromArgb(CType(CType(234, Byte), Integer), CType(CType(223, Byte), Integer), CType(CType(227, Byte), Integer))
        Me.grid.Location = New System.Drawing.Point(12, 122)
        Me.grid.MultiSelect = False
        Me.grid.Name = "grid"
        Me.grid.ReadOnly = True
        Me.grid.RowHeadersVisible = False
        DataGridViewCellStyle4.BackColor = System.Drawing.Color.White
        DataGridViewCellStyle4.SelectionBackColor = System.Drawing.Color.FromArgb(CType(CType(242, Byte), Integer), CType(CType(224, Byte), Integer), CType(CType(230, Byte), Integer))
        DataGridViewCellStyle4.SelectionForeColor = System.Drawing.Color.FromArgb(CType(CType(63, Byte), Integer), CType(CType(25, Byte), Integer), CType(CType(25, Byte), Integer))
        Me.grid.RowsDefaultCellStyle = DataGridViewCellStyle4
        Me.grid.RowTemplate.Height = 38
        Me.grid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
        Me.grid.Size = New System.Drawing.Size(1226, 586)
        Me.grid.TabIndex = 0
        '
        'gridColumn0
        '
        Me.gridColumn0.DataPropertyName = "PO Number"
        Me.gridColumn0.HeaderText = "PO Number"
        Me.gridColumn0.Name = "gridColumn0"
        Me.gridColumn0.ReadOnly = True
        '
        'gridColumn1
        '
        Me.gridColumn1.DataPropertyName = "Barcode"
        Me.gridColumn1.HeaderText = "Barcode"
        Me.gridColumn1.Name = "gridColumn1"
        Me.gridColumn1.ReadOnly = True
        '
        'gridColumn2
        '
        Me.gridColumn2.DataPropertyName = "SKU"
        Me.gridColumn2.HeaderText = "SKU"
        Me.gridColumn2.Name = "gridColumn2"
        Me.gridColumn2.ReadOnly = True
        '
        'gridColumn3
        '
        Me.gridColumn3.DataPropertyName = "Product"
        Me.gridColumn3.HeaderText = "Product"
        Me.gridColumn3.Name = "gridColumn3"
        Me.gridColumn3.ReadOnly = True
        '
        'gridColumn4
        '
        Me.gridColumn4.DataPropertyName = "Vendor"
        Me.gridColumn4.HeaderText = "Vendor"
        Me.gridColumn4.Name = "gridColumn4"
        Me.gridColumn4.ReadOnly = True
        '
        'gridColumn5
        '
        Me.gridColumn5.DataPropertyName = "Expiry Date"
        Me.gridColumn5.HeaderText = "Expiry Date"
        Me.gridColumn5.Name = "gridColumn5"
        Me.gridColumn5.ReadOnly = True
        '
        'gridColumn6
        '
        Me.gridColumn6.DataPropertyName = "Days Left"
        Me.gridColumn6.HeaderText = "Days Left"
        Me.gridColumn6.Name = "gridColumn6"
        Me.gridColumn6.ReadOnly = True
        '
        'gridColumn7
        '
        Me.gridColumn7.DataPropertyName = "Full Cases"
        Me.gridColumn7.HeaderText = "Full Cases"
        Me.gridColumn7.Name = "gridColumn7"
        Me.gridColumn7.ReadOnly = True
        '
        'gridColumn8
        '
        Me.gridColumn8.DataPropertyName = "Received Pieces"
        Me.gridColumn8.HeaderText = "Received Pieces"
        Me.gridColumn8.Name = "gridColumn8"
        Me.gridColumn8.ReadOnly = True
        '
        'header
        '
        Me.header.Controls.Add(Me.actions)
        Me.header.Controls.Add(Me.summary)
        Me.header.Dock = System.Windows.Forms.DockStyle.Top
        Me.header.Location = New System.Drawing.Point(12, 54)
        Me.header.Name = "header"
        Me.header.Size = New System.Drawing.Size(1226, 68)
        Me.header.TabIndex = 1
        '
        'actions
        '
        Me.actions.Controls.Add(Me.title)
        Me.actions.Controls.Add(Me.view)
        Me.actions.Controls.Add(Me.refreshButton)
        Me.actions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.actions.Location = New System.Drawing.Point(0, 0)
        Me.actions.Name = "actions"
        Me.actions.Size = New System.Drawing.Size(1226, 44)
        Me.actions.TabIndex = 0
        Me.actions.WrapContents = False
        '
        'title
        '
        Me.title.AutoSize = True
        Me.title.Font = New System.Drawing.Font("Segoe UI", 15.0!, System.Drawing.FontStyle.Bold)
        Me.title.Location = New System.Drawing.Point(0, 4)
        Me.title.Margin = New System.Windows.Forms.Padding(0, 4, 6, 0)
        Me.title.Name = "title"
        Me.title.Size = New System.Drawing.Size(152, 28)
        Me.title.TabIndex = 0
        Me.title.Text = "Expiry Reports"
        '
        'view
        '
        Me.view.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.view.Items.AddRange(New Object() {"Near Expiry", "Expired Products"})
        Me.view.Location = New System.Drawing.Point(170, 7)
        Me.view.Margin = New System.Windows.Forms.Padding(12, 7, 6, 0)
        Me.view.Name = "view"
        Me.view.Size = New System.Drawing.Size(150, 25)
        Me.view.TabIndex = 1
        '
        'refreshButton
        '
        Me.refreshButton.BackColor = System.Drawing.Color.DarkRed
        Me.refreshButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.refreshButton.ForeColor = System.Drawing.Color.White
        Me.refreshButton.Location = New System.Drawing.Point(329, 3)
        Me.refreshButton.Name = "refreshButton"
        Me.refreshButton.Size = New System.Drawing.Size(110, 34)
        Me.refreshButton.TabIndex = 2
        Me.refreshButton.Text = "Refresh"
        Me.refreshButton.UseVisualStyleBackColor = False
        '
        'summary
        '
        Me.summary.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.summary.Location = New System.Drawing.Point(0, 44)
        Me.summary.Name = "summary"
        Me.summary.Size = New System.Drawing.Size(1226, 24)
        Me.summary.TabIndex = 1
        Me.summary.Text = "Received product lines"
        '
        'frmExpiryReports
        '
        Me.BackColor = System.Drawing.SystemColors.Control
        Me.ClientSize = New System.Drawing.Size(1250, 720)
        Me.Controls.Add(Me.grid)
        Me.Controls.Add(Me.header)
        Me.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.Name = "frmExpiryReports"
        Me.Padding = New System.Windows.Forms.Padding(12, 54, 12, 12)
        Me.Text = "Expiry Reports"
        CType(Me.grid, System.ComponentModel.ISupportInitialize).EndInit()
        Me.header.ResumeLayout(False)
        Me.actions.ResumeLayout(False)
        Me.actions.PerformLayout()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents grid As CodeNectDataGridView
    Friend WithEvents gridColumn0 As DataGridViewTextBoxColumn
    Friend WithEvents gridColumn1 As DataGridViewTextBoxColumn
    Friend WithEvents gridColumn2 As DataGridViewTextBoxColumn
    Friend WithEvents gridColumn3 As DataGridViewTextBoxColumn
    Friend WithEvents gridColumn4 As DataGridViewTextBoxColumn
    Friend WithEvents gridColumn5 As DataGridViewTextBoxColumn
    Friend WithEvents gridColumn6 As DataGridViewTextBoxColumn
    Friend WithEvents gridColumn7 As DataGridViewTextBoxColumn
    Friend WithEvents gridColumn8 As DataGridViewTextBoxColumn
    Friend WithEvents header As Panel
    Friend WithEvents actions As FlowLayoutPanel
    Friend WithEvents title As Label
    Friend WithEvents summary As Label
    Friend WithEvents refreshButton As Button
    Friend WithEvents view As ComboBox
End Class
