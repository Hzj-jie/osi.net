
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.lock

<attributes.test>
Public NotInheritable Class measurement_case_wrapper_test
    Private NotInheritable Class fixed_measurement_case
        Inherits measurement_case_wrapper

        Private ReadOnly v As atomic_int

        Public Sub New(ByVal interval_ms As Int64)
            MyBase.New(New delegate_case(Sub()
                                         End Sub),
                       interval_ms)
            v = New atomic_int()
        End Sub

        Public Sub set_value(ByVal x As Int32)
            v.set(x)
        End Sub

        Protected Overrides Function sample() As Int64
            Return +v
        End Function
    End Class

    <attributes.test>
    Private Shared Sub resets_state_and_handles_fast_case()
        Dim c As New fixed_measurement_case(50)
        c.set_value(100)
        assertion.is_true(c.run())
        assertion.more_or_equal(c.sample_count(), CLng(1))
        assertion.equal(c.max_sample(), CLng(100))
        assertion.equal(c.min_sample(), CLng(100))
        assertion.equal(c.average_sample(), CLng(100))

        c.set_value(10)
        assertion.is_true(c.run())
        assertion.more_or_equal(c.sample_count(), CLng(1))
        assertion.equal(c.max_sample(), CLng(10))
        assertion.equal(c.min_sample(), CLng(10))
        assertion.equal(c.average_sample(), CLng(10))
    End Sub

    Private Sub New()
    End Sub
End Class
