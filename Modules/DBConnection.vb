Imports System.Net.Security
Imports System.Security.Cryptography
Imports System.Security.Cryptography.X509Certificates
Imports Npgsql
Imports System.Windows.Forms

Module DBConnection
    Public Function CreateConnection() As NpgsqlConnection
        Dim settings = Environment.GetEnvironmentVariable("CODENECT_POSTGRES_CONNECTION", EnvironmentVariableTarget.User)
        If String.IsNullOrWhiteSpace(settings) Then
            settings = Environment.GetEnvironmentVariable("CODENECT_POSTGRES_CONNECTION")
        End If
        If String.IsNullOrWhiteSpace(settings) Then
            Throw New InvalidOperationException("Set CODENECT_POSTGRES_CONNECTION before connecting to Supabase.")
        End If

        Dim builder As New NpgsqlConnectionStringBuilder(settings) With {
            .SslMode = SslMode.VerifyFull,
            .SearchPath = "codenect",
            .Timezone = "Asia/Manila"
        }
        Dim rootPath = builder.RootCertificate
        If String.IsNullOrWhiteSpace(rootPath) Then
            Return New NpgsqlConnection(builder.ConnectionString)
        End If

        ' .NET Framework needs a custom chain check for an application-scoped root CA.
        builder.RootCertificate = Nothing
        builder.SslMode = SslMode.Require
        Dim connection As New NpgsqlConnection(builder.ConnectionString)
        connection.UserCertificateValidationCallback =
            Function(sender, certificate, chain, errors) VerifyServerCertificate(rootPath, certificate, chain, errors)
        Return connection
    End Function

    Private Function VerifyServerCertificate(rootPath As String,
                                             certificate As X509Certificate,
                                             suppliedChain As X509Chain,
                                             errors As SslPolicyErrors) As Boolean
        If certificate Is Nothing OrElse suppliedChain Is Nothing OrElse
            (errors And Not SslPolicyErrors.RemoteCertificateChainErrors) <> SslPolicyErrors.None Then
            Return False
        End If

        Using root As New X509Certificate2(rootPath),
              server As New X509Certificate2(certificate),
              chain As New X509Chain()
            chain.ChainPolicy.ExtraStore.Add(root)
            For Each element As X509ChainElement In suppliedChain.ChainElements
                chain.ChainPolicy.ExtraStore.Add(element.Certificate)
            Next
            chain.ChainPolicy.ApplicationPolicy.Add(New Oid("1.3.6.1.5.5.7.3.1"))
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck
            chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority

            Return chain.Build(server) AndAlso
                chain.ChainElements(chain.ChainElements.Count - 1).Certificate.RawData.SequenceEqual(root.RawData)
        End Using
    End Function

    Public CurrentUserBranchID As String = ""
    Public CurrentUserAccountID As String = ""
    Public CurrentLoggedInUser As String = ""
    Public CurrentUserType As String = ""

    Public Function TestConnection() As Boolean
        Try
            Using testConn As NpgsqlConnection = CreateConnection()
                testConn.Open()
                MessageBox.Show("✅ Connected to Supabase PostgreSQL.", "Database", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return True
            End Using
        Catch ex As Exception
            MessageBox.Show("❌ Connection Failed:" & vbCrLf & ex.Message, "Database Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

End Module