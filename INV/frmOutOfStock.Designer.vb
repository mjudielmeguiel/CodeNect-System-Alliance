Imports System.Drawing
Imports System.Windows.Forms

<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmOutOfStock
    Inherits Form

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.grid = New CodeNectDataGridView()
        Me.gridColumn0 = New DataGridViewTextBoxColumn()
        Me.gridColumn1 = New DataGridViewTextBoxColumn()
        Me.gridColumn2 = New DataGridViewTextBoxColumn()
        Me.gridColumn3 = New DataGridViewTextBoxColumn()
        Me.gridColumn4 = New DataGridViewTextBoxColumn()
        Me.gridColumn5 = New DataGridViewTextBoxColumn()
        Me.gridColumn6 = New DataGridViewTextBoxColumn()
        Me.gridColumn7 = New DataGridViewTextBoxColumn()
        Me.gridColumn8 = New DataGridViewTextBoxColumn()
        Me.header = New Panel()
        Me.actions = New FlowLayoutPanel()
        Me.title = New Label()
        Me.summary = New Label()
        Me.refreshButton = New Button()
        Me.back = New Button()
        Me.viewProducts = New Button()
        CType(Me.grid, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.header.SuspendLayout()
        Me.actions.SuspendLayout()
        Me.SuspendLayout()

        Me.Text = "Out of Stock"
        Me.ClientSize = New Size(1250, 720)
        Me.Font = New Font("Segoe UI", 10.0F)
        Me.BackColor = SystemColors.Control
        Me.Padding = New Padding(12, 48, 12, 12)
        Me.grid.Name = "grid"
        Me.grid.Dock = DockStyle.Fill
        Me.grid.ReadOnly = True
        Me.grid.MultiSelect = False
        Me.grid.AllowUserToAddRows = False
        Me.grid.AllowUserToDeleteRows = False
        Me.grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        Me.grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        Me.grid.EnableHeadersVisualStyles = False
        Me.grid.BackgroundColor = Color.White
        Me.grid.RowHeadersVisible = False
        Me.grid.ColumnHeadersHeight = 40
        Me.grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(179, 57, 57)
        Me.grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        Me.gridColumn0.Name = "gridColumn0"
        Me.gridColumn0.HeaderText = "Barcode"
        Me.gridColumn0.DataPropertyName = "Barcode"
        Me.grid.Columns.Add(Me.gridColumn0)
        Me.gridColumn1.Name = "gridColumn1"
        Me.gridColumn1.HeaderText = "SKU"
        Me.gridColumn1.DataPropertyName = "SKU"
        Me.grid.Columns.Add(Me.gridColumn1)
        Me.gridColumn2.Name = "gridColumn2"
        Me.gridColumn2.HeaderText = "Brand"
        Me.gridColumn2.DataPropertyName = "Brand"
        Me.grid.Columns.Add(Me.gridColumn2)
        Me.gridColumn3.Name = "gridColumn3"
        Me.gridColumn3.HeaderText = "Product"
        Me.gridColumn3.DataPropertyName = "Product"
        Me.grid.Columns.Add(Me.gridColumn3)
        Me.gridColumn4.Name = "gridColumn4"
        Me.gridColumn4.HeaderText = "Size"
        Me.gridColumn4.DataPropertyName = "Size"
        Me.grid.Columns.Add(Me.gridColumn4)
        Me.gridColumn5.Name = "gridColumn5"
        Me.gridColumn5.HeaderText = "Category"
        Me.gridColumn5.DataPropertyName = "Category"
        Me.grid.Columns.Add(Me.gridColumn5)
        Me.gridColumn6.Name = "gridColumn6"
        Me.gridColumn6.HeaderText = "Available"
        Me.gridColumn6.DataPropertyName = "Available"
        Me.grid.Columns.Add(Me.gridColumn6)
        Me.gridColumn7.Name = "gridColumn7"
        Me.gridColumn7.HeaderText = "Vendor"
        Me.gridColumn7.DataPropertyName = "Vendor"
        Me.grid.Columns.Add(Me.gridColumn7)
        Me.gridColumn8.Name = "gridColumn8"
        Me.gridColumn8.HeaderText = "Vendor Code"
        Me.gridColumn8.DataPropertyName = "Vendor Code"
        Me.grid.Columns.Add(Me.gridColumn8)
        Me.header.Name = "header"
        Me.header.Dock = DockStyle.Top
        Me.header.Height = 90
        Me.actions.Name = "actions"
        Me.actions.Dock = DockStyle.Right
        Me.actions.WrapContents = False
        Me.actions.AutoSize = True
        Me.actions.FlowDirection = FlowDirection.RightToLeft
        Me.actions.Padding = New Padding(0, 8, 0, 0)
        Me.title.Name = "title"
        Me.title.Text = "Out of Stock"
        Me.title.Font = New Font("Segoe UI", 15.0F, FontStyle.Bold)
        Me.title.AutoSize = True
        Me.title.Location = New Point(0, 12)
        Me.summary.Name = "summary"
        Me.summary.Text = "Out-of-stock products"
        Me.summary.AutoSize = True
        Me.summary.Location = New Point(0, 62)
        Me.refreshButton.Name = "refreshButton"
        Me.refreshButton.Text = "Refresh"
        Me.refreshButton.BackColor = Color.DarkRed
        Me.refreshButton.ForeColor = Color.White
        Me.refreshButton.FlatStyle = FlatStyle.Flat
        Me.refreshButton.Size = New Size(132, 36)
        Me.back.Name = "back"
        Me.back.Text = "Back to Vendors"
        Me.back.BackColor = Color.DarkRed
        Me.back.ForeColor = Color.White
        Me.back.FlatStyle = FlatStyle.Flat
        Me.back.Size = New Size(132, 36)
        Me.viewProducts.Name = "viewProducts"
        Me.viewProducts.Text = "View Products"
        Me.viewProducts.BackColor = Color.DarkRed
        Me.viewProducts.ForeColor = Color.White
        Me.viewProducts.FlatStyle = FlatStyle.Flat
        Me.viewProducts.Size = New Size(132, 36)

        Me.actions.Controls.Add(Me.refreshButton)
        Me.actions.Controls.Add(Me.viewProducts)
        Me.actions.Controls.Add(Me.back)
        Me.header.Controls.Add(Me.actions)
        Me.header.Controls.Add(Me.title)
        Me.header.Controls.Add(Me.summary)
        Me.Controls.Add(Me.grid)
        Me.Controls.Add(Me.header)

        CType(Me.grid, System.ComponentModel.ISupportInitialize).EndInit()
        Me.actions.ResumeLayout(False)
        Me.actions.PerformLayout()
        Me.header.ResumeLayout(False)
        Me.header.PerformLayout()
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
    Friend WithEvents back As Button
    Friend WithEvents viewProducts As Button
End Class
