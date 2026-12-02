Option Strict On

Imports System.Runtime.CompilerServices
Imports Npgsql
Imports NpgsqlTypes

Friend Module PostgresParameters
    <Extension>
    Friend Sub AddValue(parameters As NpgsqlParameterCollection, name As String, value As Object)
        ' Let the destination column determine the SQL type for UI text and NULL values.
        If value Is Nothing OrElse TypeOf value Is DBNull OrElse TypeOf value Is String Then
            parameters.AddWithValue(name, NpgsqlDbType.Unknown, If(value, DBNull.Value))
        Else
            parameters.AddWithValue(name, value)
        End If
    End Sub
End Module
