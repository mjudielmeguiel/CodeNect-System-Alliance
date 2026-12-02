Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Public Class CodeNectDataGridView
    Inherits DataGridView

    Private Shared ReadOnly Accent As Color = Color.FromArgb(179, 57, 57)
    Private Shared ReadOnly AlternateRow As Color = Color.FromArgb(248, 244, 245)
    Private Shared ReadOnly SelectedRow As Color = Color.FromArgb(242, 224, 230)
    Private Shared ReadOnly HeaderFont As New Font("Segoe UI", 9.0F, FontStyle.Bold)
    Private Shared ReadOnly BodyFont As New Font("Segoe UI", 10.0F)

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        ApplyTheme()
    End Sub

    Protected Overrides Sub OnDataBindingComplete(e As DataGridViewBindingCompleteEventArgs)
        MyBase.OnDataBindingComplete(e)
        ApplyTheme()
    End Sub

    Protected Overrides Sub OnColumnAdded(e As DataGridViewColumnEventArgs)
        MyBase.OnColumnAdded(e)
        Dim buttonColumn = TryCast(e.Column, DataGridViewButtonColumn)
        If buttonColumn Is Nothing Then Return

        If String.IsNullOrWhiteSpace(buttonColumn.HeaderText) OrElse buttonColumn.HeaderText = buttonColumn.Name Then
            buttonColumn.HeaderText = If(String.IsNullOrWhiteSpace(buttonColumn.Text), "Action", buttonColumn.Text)
        End If
    End Sub

    Protected Overrides Sub OnCellPainting(e As DataGridViewCellPaintingEventArgs)
        MyBase.OnCellPainting(e)

        If e.Handled OrElse e.RowIndex < 0 OrElse e.ColumnIndex < 0 OrElse
            Not TypeOf Columns(e.ColumnIndex) Is DataGridViewButtonColumn Then Return

        Dim caption As String = Convert.ToString(e.FormattedValue)
        Dim height = Math.Min(28, e.CellBounds.Height - 8)
        Dim width = Math.Min(e.CellBounds.Width - 12, Math.Max(48, TextRenderer.MeasureText(caption, e.CellStyle.Font).Width + 20))
        If height < 2 OrElse width < 2 Then Return

        e.Paint(e.ClipBounds, e.PaintParts And
                (DataGridViewPaintParts.Background Or DataGridViewPaintParts.Border Or DataGridViewPaintParts.SelectionBackground))

        Dim bounds As New Rectangle(e.CellBounds.X + (e.CellBounds.Width - width) \ 2,
                                    e.CellBounds.Y + (e.CellBounds.Height - height) \ 2, width, height)
        Dim diameter = Math.Min(bounds.Height, bounds.Width)
        Dim isFocused = Focused AndAlso CurrentCellAddress.X = e.ColumnIndex AndAlso CurrentCellAddress.Y = e.RowIndex
        Dim graphicsState = e.Graphics.Save()

        Try
            e.Graphics.SetClip(e.ClipBounds, CombineMode.Intersect)
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
            Using capsule As New GraphicsPath(),
                  brush As New SolidBrush(If(isFocused, Color.FromArgb(144, 42, 42), Accent))
                capsule.AddArc(bounds.Left, bounds.Top, diameter, bounds.Height, 90, 180)
                capsule.AddArc(bounds.Right - diameter, bounds.Top, diameter, bounds.Height, 270, 180)
                capsule.CloseFigure()
                e.Graphics.FillPath(brush, capsule)
            End Using

            TextRenderer.DrawText(e.Graphics, caption, e.CellStyle.Font, bounds, Color.White,
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or
                                  TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis Or
                                  TextFormatFlags.NoPrefix Or TextFormatFlags.PreserveGraphicsClipping)
        Finally
            e.Graphics.Restore(graphicsState)
        End Try
        e.Handled = True
    End Sub

    Private Sub ApplyTheme()
        BackgroundColor = Color.White
        BorderStyle = BorderStyle.None
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        GridColor = Color.FromArgb(234, 223, 227)
        EnableHeadersVisualStyles = False
        RowHeadersVisible = False
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        ColumnHeadersHeight = Math.Max(ColumnHeadersHeight, 40)
        ColumnHeadersDefaultCellStyle.Padding = New Padding(9, 0, 9, 0)
        DefaultCellStyle.Padding = New Padding(9, 0, 9, 0)
        ColumnHeadersDefaultCellStyle.Font = HeaderFont
        ColumnHeadersDefaultCellStyle.BackColor = Accent
        ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        ColumnHeadersDefaultCellStyle.SelectionBackColor = Accent
        ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White
        DefaultCellStyle.Font = BodyFont
        DefaultCellStyle.BackColor = Color.White
        DefaultCellStyle.ForeColor = Color.FromArgb(36, 36, 36)
        DefaultCellStyle.SelectionBackColor = SelectedRow
        DefaultCellStyle.SelectionForeColor = Color.FromArgb(63, 25, 25)
        RowsDefaultCellStyle.BackColor = Color.White
        RowsDefaultCellStyle.SelectionBackColor = SelectedRow
        RowsDefaultCellStyle.SelectionForeColor = DefaultCellStyle.SelectionForeColor
        AlternatingRowsDefaultCellStyle.BackColor = AlternateRow
        AlternatingRowsDefaultCellStyle.SelectionBackColor = SelectedRow
        AlternatingRowsDefaultCellStyle.SelectionForeColor = DefaultCellStyle.SelectionForeColor
        RowTemplate.Height = Math.Max(RowTemplate.Height, 38)
        DoubleBuffered = True
    End Sub
End Class
