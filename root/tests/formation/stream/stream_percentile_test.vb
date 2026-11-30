
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class stream_percentile_test
    <test>
    Private Shared Sub percentile_test()
        assertion.equal(streams.range(0, 100).aggregate(stream(Of Int32).aggregators.percentile(0.9)), 90)
        assertion.equal(streams.range(0, 100).aggregate(stream(Of Int32).aggregators.percentile(0)), 0)
        assertion.equal(streams.range(0, 100).aggregate(stream(Of Int32).aggregators.percentile(1)), 99)

        assertion.equal(streams.of(10, 20, 30).aggregate(stream(Of Int32).aggregators.percentile(0)), 10)
        assertion.equal(streams.of(10, 20, 30).aggregate(stream(Of Int32).aggregators.percentile(0.5)), 20)
        assertion.equal(streams.of(10, 20, 30).aggregate(stream(Of Int32).aggregators.percentile(1)), 30)

        assertion.equal(streams.range(0, 7).aggregate(stream(Of Int32).aggregators.percentile(0.5)), 3)
        assertion.equal(streams.of(10, 20, 30, 40, 50).aggregate(stream(Of Int32).aggregators.percentile(0.5)), 30)
        assertion.equal(streams.of(10, 20, 30, 40, 50).aggregate(stream(Of Int32).aggregators.percentile(0.25)), 20)
        assertion.equal(streams.of(10, 20, 30, 40, 50).aggregate(stream(Of Int32).aggregators.percentile(0.75)), 40)
        assertion.equal(streams.of(10, 20).aggregate(stream(Of Int32).aggregators.percentile(0.49)), 10)
        assertion.equal(streams.of(10, 20).aggregate(stream(Of Int32).aggregators.percentile(0.5)), 20)
    End Sub

    Private Sub New()
    End Sub
End Class
