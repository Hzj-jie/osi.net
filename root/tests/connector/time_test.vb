
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utils

Public Class time_test
    Inherits [case]

    Private Shared Function equal(ByVal d As Date,
                                  ByVal exp As Date,
                                  ByVal _1 As Func(Of Date, Date),
                                  ByVal _2 As Func(Of Int64, Int64)) As Boolean
        assert(Not _1 Is Nothing)
        assert(Not _2 Is Nothing)
        assertion.equal(_1(d), exp)
        assertion.equal(_2(d.Ticks()), exp.Ticks())
        Return True
    End Function

    Private Shared Function this() As Boolean
        Const year As Int32 = 2001
        Const month As Int32 = 2
        Const day As Int32 = 3
        Const hour As Int32 = 4
        Const minute As Int32 = 5
        Const second As Int32 = 6
        Const milliseconds As Int32 = 7

        Dim d As New Date(year, month, day, hour, minute, second, milliseconds)
        Return equal(d,
                     New Date(year, month, day, hour, minute, second, milliseconds),
                     AddressOf thismillisecond,
                     AddressOf thismillisecond) AndAlso
               equal(d,
                     New Date(year, month, day, hour, minute, second, 0),
                     AddressOf thissecond,
                     AddressOf thissecond) AndAlso
               equal(d,
                     New Date(year, month, day, hour, minute, 0),
                     AddressOf thisminute,
                     AddressOf thisminute) AndAlso
               equal(d,
                     New Date(year, month, day, hour, 0, 0),
                     AddressOf thishour,
                     AddressOf thishour) AndAlso
               equal(d,
                     New Date(year, month, day, 0, 0, 0),
                     AddressOf thisday,
                     AddressOf thisday) AndAlso
               equal(d,
                     New Date(year, month, 1, 0, 0, 0),
                     AddressOf thismonth,
                     AddressOf thismonth) AndAlso
               equal(d,
                     New Date(year, 1, 1, 0, 0, 0, 0),
                     AddressOf thisyear,
                     AddressOf thisyear)
    End Function

    Private Shared Function low_res_concurrent_revise() As Boolean
        Dim threads(3) As Thread
        For t As Int32 = 0 To threads.Length() - 1
            Dim idx As Int32 = t
            threads(t) = New Thread(Sub()
                                        For i As Int32 = 0 To 20000
                                            If idx = 0 AndAlso (i And 15) = 0 Then
                                                low_res_ticks_retriever.force_revise()
                                            End If
                                            assertion.more(low_res_ticks_retriever.milliseconds(), 0)
                                        Next
                                    End Sub)
            threads(t).Start()
        Next
        For Each th As Thread In threads
            th.Join()
        Next
        Return True
    End Function

    Private Shared Function rate_to_ms_cases() As Boolean
        assertion.equal(0UI.rate_to_ms(100UL, 0), npos)
        assertion.equal(1UI.rate_to_ms(0UL, 0), 1000L)
        assertion.equal(1000UI.rate_to_ms(500UL, 0), 500L)
        assertion.equal(1000UI.rate_to_ms(500UL, 256), 500L)
        assertion.equal(1000UI.rate_to_ms(10UL, 256), 256L)

        assertion.equal(1000UI.rate_to_ms(CULng(max_int64), 0), max_int64)
        assertion.equal(2000UI.rate_to_ms(CULng(max_int64), 0), max_int64 \ 2)
        assertion.equal(1000UI.rate_to_ms(CULng(max_int64 \ 500), 0), max_int64 \ 500)
        Dim expected_1024 As Int64 = CLng((CULng(max_int64) \ 1024UL) * 1000UL +
                                          ((CULng(max_int64) Mod 1024UL) * 1000UL) \ 1024UL)
        assertion.equal(1024UI.rate_to_ms(CULng(max_int64), 0), expected_1024)

        assertion.equal(1UI.rate_to_ms(CULng(max_int64), 0), max_int64)
        assertion.equal(1UI.rate_to_ms(max_uint64, 0), max_int64)
        assertion.equal(500UI.rate_to_ms(CULng(max_int64), 0), max_int64)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return this() AndAlso
               low_res_concurrent_revise() AndAlso
               rate_to_ms_cases()
    End Function
End Class
