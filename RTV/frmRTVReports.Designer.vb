<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmRTVReports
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
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblRTVNumber = New System.Windows.Forms.Label()
        Me.txtRTVNumber = New System.Windows.Forms.TextBox()
        Me.lblBarcode = New System.Windows.Forms.Label()
        Me.txtBarcodeSearch = New System.Windows.Forms.TextBox()
        Me.rdoManual = New System.Windows.Forms.RadioButton()
        Me.rdoScan = New System.Windows.Forms.RadioButton()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.lblResults = New System.Windows.Forms.Label()
        Me.dgvReportItems = New CodeNectDataGridView()
        Me.lblFrom = New System.Windows.Forms.Label()
        Me.lblTo = New System.Windows.Forms.Label()
        Me.dtpFrom = New System.Windows.Forms.DateTimePicker()
        Me.dtpTo = New System.Windows.Forms.DateTimePicker()
        Me.cboStatus = New System.Windows.Forms.ComboBox()
        Me.btnHistory = New System.Windows.Forms.Button()
        Me.summaryColumn0 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.summaryColumn1 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.summaryColumn2 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.summaryColumn3 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.summaryColumn4 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.summaryColumn5 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.summaryColumn6 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.summaryColumn7 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.summaryColumn8 = New System.Windows.Forms.DataGridViewTextBoxColumn()
        CType(Me.dgvReportItems, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        Me.lblTitle.Font = New System.Drawing.Font("Segoe UI", 14.0!, System.Drawing.FontStyle.Bold)
        Me.lblTitle.Location = New System.Drawing.Point(12, 60)
        Me.lblTitle.Size = New System.Drawing.Size(370, 38)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Return to Vendor Reports"
        Me.lblRTVNumber.Location = New System.Drawing.Point(540, 115)
        Me.lblRTVNumber.Size = New System.Drawing.Size(300, 20)
        Me.lblRTVNumber.Name = "lblRTVNumber"
        Me.lblRTVNumber.Text = "Search RTV Number"
        Me.txtRTVNumber.Location = New System.Drawing.Point(540, 138)
        Me.txtRTVNumber.Size = New System.Drawing.Size(220, 25)
        Me.txtRTVNumber.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.txtRTVNumber.Name = "txtRTVNumber"
        Me.txtRTVNumber.TabIndex = 0
        Me.lblBarcode.Location = New System.Drawing.Point(365, 59)
        Me.lblBarcode.Size = New System.Drawing.Size(300, 20)
        Me.lblBarcode.Name = "lblBarcode"
        Me.lblBarcode.Text = "Search / Scan Barcode"
        Me.txtBarcodeSearch.Location = New System.Drawing.Point(365, 82)
        Me.txtBarcodeSearch.Size = New System.Drawing.Size(270, 25)
        Me.txtBarcodeSearch.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.txtBarcodeSearch.Name = "txtBarcodeSearch"
        Me.txtBarcodeSearch.TabIndex = 1
        Me.rdoManual.Location = New System.Drawing.Point(650, 81)
        Me.rdoManual.Size = New System.Drawing.Size(80, 27)
        Me.rdoManual.Name = "rdoManual"
        Me.rdoManual.Text = "Manual"
        Me.rdoManual.TabIndex = 2
        Me.rdoScan.Location = New System.Drawing.Point(735, 81)
        Me.rdoScan.Size = New System.Drawing.Size(70, 27)
        Me.rdoScan.Name = "rdoScan"
        Me.rdoScan.Text = "Scan"
        Me.rdoScan.TabIndex = 3
        Me.btnRefresh.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btnRefresh.Location = New System.Drawing.Point(1106, 128)
        Me.btnRefresh.Size = New System.Drawing.Size(132, 35)
        Me.btnRefresh.BackColor = System.Drawing.Color.FromArgb(179, 57, 57)
        Me.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnRefresh.ForeColor = System.Drawing.Color.White
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"
        Me.btnRefresh.TabIndex = 4
        Me.lblResults.Location = New System.Drawing.Point(12, 172)
        Me.lblResults.Size = New System.Drawing.Size(1000, 25)
        Me.lblResults.Name = "lblResults"
        Me.lblResults.Text = "0 product rows"
        Me.dgvReportItems.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.dgvReportItems.Location = New System.Drawing.Point(12, 201)
        Me.dgvReportItems.Size = New System.Drawing.Size(1226, 487)
        Me.dgvReportItems.Name = "dgvReportItems"
        Me.dgvReportItems.TabIndex = 5
        Me.dgvReportItems.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill
        Me.dgvReportItems.RowHeadersVisible = False
        Me.dgvReportItems.EnableHeadersVisualStyles = False
        Me.dgvReportItems.ColumnHeadersDefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(179, 57, 57)
        Me.dgvReportItems.ColumnHeadersDefaultCellStyle.ForeColor = System.Drawing.Color.White
        Me.summaryColumn0.Name = "summaryColumn0"
        Me.summaryColumn0.HeaderText = "RTV Number"
        Me.dgvReportItems.Columns.Add(Me.summaryColumn0)
        Me.summaryColumn1.Name = "summaryColumn1"
        Me.summaryColumn1.HeaderText = "Vendor / Supplier"
        Me.dgvReportItems.Columns.Add(Me.summaryColumn1)
        Me.summaryColumn2.Name = "summaryColumn2"
        Me.summaryColumn2.HeaderText = "Pull Out Date"
        Me.dgvReportItems.Columns.Add(Me.summaryColumn2)
        Me.summaryColumn3.Name = "summaryColumn3"
        Me.summaryColumn3.HeaderText = "Total Items"
        Me.dgvReportItems.Columns.Add(Me.summaryColumn3)
        Me.summaryColumn4.Name = "summaryColumn4"
        Me.summaryColumn4.HeaderText = "Stock Out"
        Me.dgvReportItems.Columns.Add(Me.summaryColumn4)
        Me.summaryColumn5.Name = "summaryColumn5"
        Me.summaryColumn5.HeaderText = "Total Amount"
        Me.dgvReportItems.Columns.Add(Me.summaryColumn5)
        Me.summaryColumn6.Name = "summaryColumn6"
        Me.summaryColumn6.HeaderText = "Created By"
        Me.dgvReportItems.Columns.Add(Me.summaryColumn6)
        Me.summaryColumn7.Name = "summaryColumn7"
        Me.summaryColumn7.HeaderText = "Status"
        Me.dgvReportItems.Columns.Add(Me.summaryColumn7)
        Me.summaryColumn8.Name = "summaryColumn8"
        Me.summaryColumn8.HeaderText = "Remarks"
        Me.dgvReportItems.Columns.Add(Me.summaryColumn8)
        Me.Font = New System.Drawing.Font("Segoe UI", 9.0!)
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.SystemColors.Control
        Me.ClientSize = New System.Drawing.Size(1250, 700)
        Me.lblBarcode.Visible = False
        Me.txtBarcodeSearch.Visible = False
        Me.rdoManual.Visible = False
        Me.rdoScan.Visible = False
        Me.lblFrom.Text = "From:"
        Me.lblFrom.AutoSize = True
        Me.lblFrom.Location = New System.Drawing.Point(12, 115)
        Me.lblTo.Text = "To:"
        Me.lblTo.AutoSize = True
        Me.lblTo.Location = New System.Drawing.Point(270, 115)
        Me.dtpFrom.Location = New System.Drawing.Point(12, 138)
        Me.dtpFrom.Size = New System.Drawing.Size(245, 25)
        Me.dtpFrom.ShowCheckBox = True
        Me.dtpFrom.Checked = False
        Me.dtpTo.Location = New System.Drawing.Point(270, 138)
        Me.dtpTo.Size = New System.Drawing.Size(245, 25)
        Me.dtpTo.ShowCheckBox = True
        Me.dtpTo.Checked = False
        Me.cboStatus.Location = New System.Drawing.Point(390, 65)
        Me.cboStatus.Size = New System.Drawing.Size(140, 25)
        Me.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboStatus.Items.Add("All statuses")
        Me.cboStatus.SelectedIndex = 0
        Me.btnHistory.Text = "View History"
        Me.btnHistory.BackColor = System.Drawing.Color.DarkRed
        Me.btnHistory.ForeColor = System.Drawing.Color.White
        Me.btnHistory.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnHistory.Location = New System.Drawing.Point(1106, 60)
        Me.btnHistory.Size = New System.Drawing.Size(132, 35)
        Me.btnHistory.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right
        Me.lblFrom.Name = "lblFrom"
        Me.Controls.Add(Me.lblFrom)
        Me.lblTo.Name = "lblTo"
        Me.Controls.Add(Me.lblTo)
        Me.dtpFrom.Name = "dtpFrom"
        Me.Controls.Add(Me.dtpFrom)
        Me.dtpTo.Name = "dtpTo"
        Me.Controls.Add(Me.dtpTo)
        Me.cboStatus.Name = "cboStatus"
        Me.Controls.Add(Me.cboStatus)
        Me.btnHistory.Name = "btnHistory"
        Me.Controls.Add(Me.btnHistory)
        Me.Controls.Add(Me.lblTitle)
        Me.Controls.Add(Me.lblRTVNumber)
        Me.Controls.Add(Me.txtRTVNumber)
        Me.Controls.Add(Me.lblBarcode)
        Me.Controls.Add(Me.txtBarcodeSearch)
        Me.Controls.Add(Me.rdoManual)
        Me.Controls.Add(Me.rdoScan)
        Me.Controls.Add(Me.btnRefresh)
        Me.Controls.Add(Me.lblResults)
        Me.Controls.Add(Me.dgvReportItems)
        Me.MinimumSize = New System.Drawing.Size(1050, 500)
        Me.Name = "frmRTVReports"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Return to Vendor Reports"
        CType(Me.dgvReportItems, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()
        Me.rdoManual.Checked = True
    End Sub

    Friend WithEvents lblTitle As Label
    Friend WithEvents lblRTVNumber As Label
    Friend WithEvents txtRTVNumber As TextBox
    Friend WithEvents lblBarcode As Label
    Friend WithEvents txtBarcodeSearch As TextBox
    Friend WithEvents rdoManual As RadioButton
    Friend WithEvents rdoScan As RadioButton
    Friend WithEvents btnRefresh As Button
    Friend WithEvents lblResults As Label
    Friend WithEvents dgvReportItems As CodeNectDataGridView
    Friend WithEvents lblFrom As System.Windows.Forms.Label
    Friend WithEvents lblTo As System.Windows.Forms.Label
    Friend WithEvents dtpFrom As System.Windows.Forms.DateTimePicker
    Friend WithEvents dtpTo As System.Windows.Forms.DateTimePicker
    Friend WithEvents cboStatus As System.Windows.Forms.ComboBox
    Friend WithEvents btnHistory As System.Windows.Forms.Button
    Friend WithEvents summaryColumn0 As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents summaryColumn1 As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents summaryColumn2 As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents summaryColumn3 As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents summaryColumn4 As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents summaryColumn5 As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents summaryColumn6 As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents summaryColumn7 As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents summaryColumn8 As System.Windows.Forms.DataGridViewTextBoxColumn
End Class
