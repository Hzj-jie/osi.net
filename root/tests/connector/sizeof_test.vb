
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.envs
Imports osi.root.connector
Imports osi.root.utt

Public NotInheritable Class sizeof_test
    Inherits [case]

    Private Structure s1
    End Structure

    Private Structure s2
        Public a As Int32
        Public b As String
        Public c As Object
    End Structure

    Private Structure s3
        Public a As Int32
        Public b As Double
    End Structure

    Private Class c1
    End Class

    Private Class c2
        Public a As Int32
        Public b As String
        Public c As Object
    End Class

    Public Overrides Function run() As Boolean
        assertion.equal(sizeof("abc"), npos)
        assertion.equal(sizeof(Of String)(), npos)
        assertion.equal(sizeof(1), 32 \ bit_count_in_byte)
        assertion.equal(sizeof(Of Int32)(), 32 \ bit_count_in_byte)
        assertion.equal(sizeof(Of s1)(), 1)
        assertion.equal(sizeof(New s1()), 1)
#If Not NET8_0_OR_GREATER Then
        assertion.equal(sizeof(Of s2)(), 3 * cpu_address_width \ bit_count_in_byte)
        assertion.equal(sizeof(New s2()), 3 * cpu_address_width \ bit_count_in_byte)
#Else
        assertion.equal(sizeof(Of s2)(), npos)
        assertion.equal(sizeof(New s2()), npos)
#End If
        assertion.equal(sizeof(Of s3)(), 16)
        assertion.equal(sizeof(New s3()), 16)
        assertion.equal(sizeof(Of c1)(), npos)
        assertion.equal(sizeof(New c1()), npos)
        assertion.equal(sizeof(Of c2)(), npos)
        assertion.equal(sizeof(New c2()), npos)
        assertion.equal(sizeof(CType(Nothing, Type)), npos)
        Dim null_obj As Object = Nothing
        assertion.equal(sizeof(null_obj), npos)
        Dim null_str As String = Nothing
        assertion.equal(sizeof(null_str), npos)
        assertion.equal(sizeof(True), sizeof(Of Boolean)())
        assertion.equal(sizeof(True), 1)
        assertion.equal(sizeof(False), 1)
        assertion.equal(sizeof("a"c), sizeof(Of Char)())
        assertion.equal(sizeof("a"c), 2)
        assertion.equal(sizeof(CObj(True)), 1)
        assertion.equal(sizeof(CObj("a"c)), 2)
        Return True
    End Function
End Class
