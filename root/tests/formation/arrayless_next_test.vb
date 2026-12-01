
Imports System.Threading
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utt

Public Class arrayless_next_test
    Inherits [case]

    Private Shared Function alloc_fail_case() As Boolean
        Const size As UInt32 = 100
        Dim p As UInt32 = 0
        Dim v As Object = Nothing
        Using code_block
            Dim current As Object = Nothing
            Dim a As arrayless(Of Object) = arrayless.[New](Function() As Object
                                                                Return current
                                                            End Function,
                                size)
            current = Nothing
            assertion.is_false(a.next(p, v))
            assertion.equal(a.created_count(), uint32_0)
            current = New Object()
            assertion.is_true(a.next(p, v))
            assertion.equal(p, uint32_0)
            assertion.reference_equal(v, current)
        End Using
        Using code_block
            Dim a As arrayless(Of Object) = arrayless.[New](Function(ByVal i As UInt32) As Object
                                                                If (i And 1) = 0 Then
                                                                    Return Nothing
                                                                Else
                                                                    Return New Object()
                                                                End If
                                                            End Function,
                                size)
            For i As UInt32 = 0 To (size >> 1) - 1
                assertion.is_true(a.next(p, v))
                assertion.equal(p, (i << 1) + 1)
                assertion.is_not_null(v)
            Next
            assertion.is_false(a.next(p, v))
        End Using
        Return True
    End Function

    Private Shared Function value_type_never_fail_case(Of T)() As Boolean
        Const size As UInt32 = 100
        Dim a As arrayless(Of T) = arrayless.[New](Function() As T
                                                       Return Nothing
                                                   End Function,
                            size)
        Dim v As T = Nothing
        Dim p As UInt32 = 0
        For i As UInt32 = 0 To size - 1
            assertion.is_true(a.[next](p, v))
            assertion.equal(p, i)
            assertion.equal(v, Nothing)
        Next
        assertion.is_false(a.[next](p, v))
        Return True
    End Function

    Private Shared Function value_type_never_fail_case() As Boolean
        Return value_type_never_fail_case(Of Int32)() AndAlso
               value_type_never_fail_case(Of Int64)() AndAlso
               value_type_never_fail_case(Of UInt32)()
    End Function

    Private Shared Function zero_size_and_concurrent_erase_case() As Boolean
        Dim empty As New arrayless(Of Object)(uint32_0)
        assertion.equal(empty.size(), uint32_0)
        assertion.equal(empty.created_count(), uint32_0)
        Dim p As UInt32 = 0
        Dim v As Object = Nothing
        assertion.is_false(empty.next(p, v))
        empty.clear()

        Dim a As New arrayless(Of Object)(CUInt(4))
        Dim done As New atomic_bool()
        Dim eraser As New Thread(Sub()
                                     While Not (+done)
                                         a.erase(uint32_0)
                                     End While
                                 End Sub)
        eraser.Start()
        For i As Int32 = 0 To 20000
            Dim o As Object = Nothing
            assertion.is_true(a.[New](uint32_0, o))
            assertion.is_not_null(o)
        Next
        done.set(True)
        eraser.Join()
        Return True
    End Function

    Private Shared Function new_alloc_fail_case() As Boolean
        Const size As UInt32 = 16
        Dim current As Object = Nothing
        Dim a As arrayless(Of Object) = arrayless.[New](Function() As Object
                                                            Return current
                                                        End Function,
                                                        size)
        Dim sentinel As New Object()
        Dim o As Object = sentinel
        assertion.is_false(a.[New](uint32_0, o))
        assertion.reference_equal(o, sentinel)
        assertion.equal(a.created_count(), uint32_0)
        assertion.is_false(a.has(uint32_0))

        assertion.is_false(a.[New](uint32_0,
                                   Function(ByVal id As UInt32) As Object
                                       assertion.equal(id, uint32_0)
                                       Return Nothing
                                   End Function,
                                   o))
        assertion.reference_equal(o, sentinel)
        assertion.equal(a.created_count(), uint32_0)
        assertion.is_false(a.has(uint32_0))

        current = New Object()
        assertion.is_true(a.[New](uint32_0, o))
        assertion.reference_equal(o, current)
        assertion.equal(a.created_count(), uint32_1)
        assertion.is_true(a.has(uint32_0))

        Dim o2 As Object = Nothing
        assertion.is_true(a.[New](uint32_0,
                                  Function(ByVal id As UInt32) As Object
                                      Return Nothing
                                  End Function,
                                  o2))
        assertion.reference_equal(o2, current)
        assertion.equal(a.created_count(), uint32_1)
        Return True
    End Function

    Private Shared Function new_value_type_never_fail_case(Of T)() As Boolean
        Const size As UInt32 = 16
        Dim a As arrayless(Of T) = arrayless.[New](Function() As T
                                                       Return Nothing
                                                   End Function,
                                                   size)
        For i As UInt32 = 0 To size - uint32_1
            Dim v As T = Nothing
            assertion.is_true(a.[New](i, v))
            assertion.equal(v, Nothing)
            assertion.is_true(a.has(i))
            assertion.equal(a.created_count(), i + uint32_1)
        Next
        Return True
    End Function

    Private Shared Function new_value_type_never_fail_case() As Boolean
        Return new_value_type_never_fail_case(Of Int32)() AndAlso
               new_value_type_never_fail_case(Of Int64)() AndAlso
               new_value_type_never_fail_case(Of UInt32)()
    End Function

    Public Overrides Function run() As Boolean
        Return value_type_never_fail_case() AndAlso
               alloc_fail_case() AndAlso
               zero_size_and_concurrent_erase_case() AndAlso
               new_alloc_fail_case() AndAlso
               new_value_type_never_fail_case()
    End Function
End Class
