Option Strict On

Imports System
Imports System.Threading.Tasks
Imports Npgsql

Public Module SupabaseConnection
    Public Function CreateConnection() As NpgsqlConnection
        Dim settings = Environment.GetEnvironmentVariable("CODENECT_POSTGRES_CONNECTION")
        If String.IsNullOrWhiteSpace(settings) Then
            Throw New InvalidOperationException("Set CODENECT_POSTGRES_CONNECTION before starting the application.")
        End If

        Dim builder As New NpgsqlConnectionStringBuilder(settings) With {
            .SslMode = SslMode.VerifyFull
        }
        Return New NpgsqlConnection(builder.ConnectionString)
    End Function

    Public Async Function TestConnectionAsync() As Task(Of Boolean)
        Using connection = CreateConnection()
            Await connection.OpenAsync()
            Using command As New NpgsqlCommand("SELECT 1", connection)
                Return Convert.ToInt32(Await command.ExecuteScalarAsync()) = 1
            End Using
        End Using
    End Function
End Module
