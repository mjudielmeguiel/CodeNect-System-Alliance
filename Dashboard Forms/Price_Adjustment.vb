Public Class Price_Adjustment
    Private Sub Price_Adjustment_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        MessageBox.Show("Product prices are managed in the Admin Portal under Products.",
                        "Product Pricing", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Me.Close()
    End Sub
End Class