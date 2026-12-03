
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.utils

Public MustInherit Class measurement_case_wrapper
    Inherits case_wrapper

    Private ReadOnly interval_ms As Int64 = 0
    Private _max As Int64 = min_int64
    Private _min As Int64 = max_int64
    Private _count As Int64 = 0
    Private _average As Int64 = 0
    Private _last_sample As Int64 = 0
    Private _fs As Int64 = 0
    Private sampling As singleentry

    Protected Sub New(ByVal c As [case], Optional ByVal interval_ms As Int64 = second_milli)
        MyBase.New(c)
        Me.interval_ms = interval_ms
    End Sub

    Protected MustOverride Function sample() As Int64

    Public Function max_sample() As Int64
        Return _max
    End Function

    Public Function min_sample() As Int64
        Return _min
    End Function

    Public Function sample_count() As Int64
        Return _count
    End Function

    Public Function average_sample() As Int64
        Return _average
    End Function

    Public Function first_sample() As Int64
        Return _fs
    End Function

    Protected Overridable Function max_lower_bound() As Int64
        Return min_int64
    End Function

    Protected Overridable Function max_upper_bound() As Int64
        Return max_int64
    End Function

    Protected Overridable Function min_lower_bound() As Int64
        Return min_int64
    End Function

    Protected Overridable Function min_upper_bound() As Int64
        Return max_int64
    End Function

    Protected Overridable Function count_lower_bound() As Int64
        Return min_int64
    End Function

    Protected Overridable Function count_upper_bound() As Int64
        Return max_int64
    End Function

    Protected Overridable Function average_lower_bound() As Int64
        Return min_int64
    End Function

    Protected Overridable Function average_upper_bound() As Int64
        Return max_int64
    End Function

    Protected Overridable Function last_sample_lower_bound() As Int64
        Return min_int64
    End Function

    Protected Overridable Function last_sample_upper_bound() As Int64
        Return max_int64
    End Function

    Public NotOverridable Overrides Function reserved_processors() As Int16
        Return CShort(min(Environment.ProcessorCount(), CInt(max_int16)))
    End Function

    Public NotOverridable Overrides Function run() As Boolean
        _max = min_int64
        _min = max_int64
        _count = 0
        _average = 0
        _last_sample = 0
        Dim sum As Decimal = 0D
        Dim finished As New atomic_bool()
        Dim stopped As New atomic_bool()
        _fs = sample()
        stopwatch.repeat(interval_ms,
                         Function() As Boolean
                             assert(sampling.mark_in_use())
                             _last_sample = sample()
                             If _last_sample > _max Then
                                 _max = _last_sample
                             End If
                             If _last_sample < _min Then
                                 _min = _last_sample
                             End If
                             sum += CDec(_last_sample)
                             _count += 1
                             _average = CLng(sum / CDec(_count))
                             Dim keep_running As Boolean = Not +finished
                             If Not keep_running Then
                                 stopped.set(True)
                             End If
                             sampling.release()
                             Return keep_running
                         End Function)

        Dim rtn As Boolean = False
        Try
            rtn = MyBase.run()
        Finally
            finished.set(True)
            lazy_wait_when(Function() Not +stopped OrElse sampling.in_use())
        End Try
        raise_error("finished measurement case ",
                    name,
                    ", max = ",
                    _max,
                    ", min = ",
                    _min,
                    ", count = ",
                    _count,
                    ", average = ",
                    _average)
        assertion.less(_max, max_upper_bound(), "max")
        assertion.more(_max, max_lower_bound(), "max")
        assertion.less(_min, min_upper_bound(), "min")
        assertion.more(_min, min_lower_bound(), "min")
        assertion.less(_count, count_upper_bound(), "count")
        assertion.more(_count, count_lower_bound(), "count")
        assertion.less(_average, average_upper_bound(), "average")
        assertion.more(_average, average_lower_bound(), "average")
        assertion.less(_last_sample, last_sample_upper_bound(), "last_sample")
        assertion.more(_last_sample, last_sample_lower_bound(), "last_sample")
        Return rtn
    End Function
End Class
