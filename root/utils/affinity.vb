
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.envs

Public Module _affinity
    Public Function thread_affinity_mask(ByVal processor_count As UInt32,
                                         ByVal processors() As UInt32,
                                         ByRef mask As Int64) As Boolean
        If isemptyarray(processors) Then
            Return False
        End If
        Dim m As Int64 = 0
        For i As Int32 = 0 To array_size_i(processors) - 1
            If processors(i) >= processor_count OrElse processors(i) >= bit_count_in_byte * sizeof_int64 Then
                Return False
            End If
            m = (m Or (1L << CInt(processors(i))))
        Next
        mask = m
        Return True
    End Function

    Public Function loop_thread_affinity_mask(ByVal processor_count As UInt32,
                                              ByVal processors() As UInt32,
                                              ByRef mask As Int64) As Boolean
        If isemptyarray(processors) OrElse processor_count = 0 Then
            Return False
        End If
        Dim p(array_size_i(processors) - 1) As UInt32
        For i As Int32 = 0 To array_size_i(processors) - 1
            p(i) = (processors(i) Mod processor_count)
        Next
        Return thread_affinity_mask(processor_count, p, mask)
    End Function

    Private Function apply_thread_affinity(ByVal mask As Int64) As Boolean
        Try
#Disable Warning CA1416
            current_process_thread().ProcessorAffinity() = New IntPtr(mask)
#Enable Warning CA1416
            Return True
        Catch ex As Exception
            raise_error(error_type.warning, "failed to set thread processor affinity, ex ", ex.Message())
            Return False
        End Try
    End Function

    Public Function set_thread_affinity(ByVal ParamArray processors() As UInt32) As Boolean
        Dim mask As Int64 = 0
        Return thread_affinity_mask(CUInt(Environment.ProcessorCount()), processors, mask) AndAlso
               apply_thread_affinity(mask)
    End Function

    Public Function loop_set_thread_affinity(ByVal ParamArray processors() As UInt32) As Boolean
        Dim mask As Int64 = 0
        Return loop_thread_affinity_mask(CUInt(Environment.ProcessorCount()), processors, mask) AndAlso
               apply_thread_affinity(mask)
    End Function
End Module
