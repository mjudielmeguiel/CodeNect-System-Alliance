Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms

Friend Module DockedFormNavigation
    Friend Sub OpenDockedForm(owner As Form, page As Form, backText As String, Optional onBack As Action = Nothing)
        Dim previousControls = owner.Controls.Cast(Of Control)().Where(Function(control) control.Enabled).ToArray()
        Dim host As New Panel With {.Dock = DockStyle.Fill, .BackColor = SystemColors.Control}
        Dim toolbar As New Panel With {.Dock = DockStyle.Top, .Height = 48, .Padding = New Padding(0, 6, 12, 6)}
        Dim back As New Button With {
            .Text = backText, .Dock = DockStyle.Right, .Width = 150,
            .BackColor = Color.DarkRed, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat,
            .CausesValidation = False
        }
        toolbar.Controls.Add(back)
        page.TopLevel = False
        page.FormBorderStyle = FormBorderStyle.None
        page.MinimumSize = Size.Empty
        page.Dock = DockStyle.Fill
        host.Controls.Add(page)
        host.Controls.Add(toolbar)

        AddHandler back.Click, Sub(sender, args) page.Close()
        AddHandler page.FormClosed,
            Sub(sender, args)
                host.Controls.Remove(page)
                host.Dispose()
                If owner.IsDisposed OrElse owner.Disposing Then Return
                For Each control In previousControls
                    control.Enabled = True
                Next
                onBack?.Invoke()
            End Sub

        For Each control In previousControls
            control.Enabled = False
        Next
        owner.Controls.Add(host)
        host.BringToFront()
        page.Show()
    End Sub
End Module
