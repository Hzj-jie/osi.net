
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports counter_constants = osi.root.constants.counter

<test>
Public NotInheritable Class counter_builder_test
    <test>
    Private Shared Sub default_sample_rate_is_nonzero_and_samples_increases()
        Dim b As counter.builder = counter.builder.[New]().
            with_name(strcat("counter_builder_test_", guid_str())).
            write_average()
        assertion.equal(valuer.get_recursively(Of counter.builder, Double)(
                            b,
                            binding_flags.instance_private,
                            "sample_rate"),
                        counter_constants.default_sample_rate)
        assertion.more(counter_constants.default_sample_rate, 0.0)

        Dim id As Int64 = b.register()
        Dim sampled As Boolean = False
        For i As Int32 = 0 To 500000 - 1
            If counter.increase(id, 42) Then
                sampled = True
                Exit For
            End If
        Next
        assertion.is_true(sampled)
        Dim snap As counter.snapshot = counter.snapshot.[New](id)
        assertion.is_not_null(snap)
        assertion.is_not_null(snap.average)
        assertion.equal(+snap.average, 42L)
    End Sub

    Private Sub New()
    End Sub
End Class
