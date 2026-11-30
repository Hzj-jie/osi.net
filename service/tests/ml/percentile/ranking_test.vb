
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports p = osi.service.ml.percentile

<test>
Public NotInheritable Class ranking_test
    <test>
    Private Shared Sub ascent_case()
        Dim v As vector(Of Int32) = streams.range(0, 100).collect_to(Of vector(Of Int32))()
        assertion.near_match(p.ascent.ranking(v, 79), 0.8, 0.00001)
        assertion.near_match(p.ascent.ranking(v, 99), 1, 0.00001)
        assertion.near_match(p.ascent.ranking(v, 0), 0.01, 0.00001)
        assertion.near_match(p.ascent.ranking(v, 1), 0.02, 0.00001)
    End Sub

    <test>
    Private Shared Sub descent_case()
        Dim v As vector(Of Int32) = streams.range(0, 100).collect_to(Of vector(Of Int32))()
        assertion.near_match(p.descent.ranking(v, 80), 0.2, 0.00001)
        assertion.near_match(p.descent.ranking(v, 99), 0.01, 0.00001)
        assertion.near_match(p.descent.ranking(v, 0), 1, 0.00001)
        assertion.near_match(p.descent.ranking(v, 1), 0.99, 0.00001)
    End Sub

    <test>
    Private Shared Sub duplicate_values_use_upper_bound()
        Dim all_ones As vector(Of Int32) = vector.of(1, 1, 1, 1, 1)
        assertion.near_match(p.ascent.ranking(all_ones, 1), 1.0, 0.00001)
        assertion.near_match(p.ascent.ranking(all_ones, 0), 0.0, 0.00001)
        assertion.near_match(p.descent.ranking(all_ones, 1), 1.0, 0.00001)

        Dim dups As vector(Of Int32) = vector.of(1, 2, 2, 2, 3)
        assertion.near_match(p.ascent.ranking(dups, 2), 0.8, 0.00001)
        assertion.near_match(p.descent.ranking(dups, 2), 0.8, 0.00001)
    End Sub

    <test>
    Private Shared Sub empty_vector_asserts()
        assertion.death(Sub()
                            p.ascent.ranking(New vector(Of Int32)(), 1)
                        End Sub)
    End Sub

    <test>
    Private Shared Sub large_range_case()
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000).collect_to(Of vector(Of Int32))(),
                                              9000),
                             0.9001,
                             0.05)
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000).collect_to(Of vector(Of Int32))(),
                                              5000),
                             0.5001,
                             0.05)
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000).collect_to(Of vector(Of Int32))(),
                                              1000),
                             0.1001,
                             0.05)
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000).collect_to(Of vector(Of Int32))(),
                                              8000),
                             0.8001,
                             0.05)
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000).collect_to(Of vector(Of Int32))(),
                                              4000),
                             0.4001,
                             0.05)
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000).collect_to(Of vector(Of Int32))(),
                                              2000),
                             0.2001,
                             0.05)
    End Sub

    <test>
    Private Shared Sub large_range_case2()
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000000).collect_to(Of vector(Of Int32))(),
                                              9123456),
                             0.9123457,
                             0.05)
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000000).collect_to(Of vector(Of Int32))(),
                                              4987654),
                             0.4987655,
                             0.05)
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000000).collect_to(Of vector(Of Int32))(),
                                              1234567),
                             0.1234568,
                             0.05)
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000000).collect_to(Of vector(Of Int32))(),
                                              7543210),
                             0.7543211,
                             0.05)
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000000).collect_to(Of vector(Of Int32))(),
                                              5432109),
                             0.543211,
                             0.05)
        assertion.near_match(p.ascent.ranking(streams.range(0, 10000000).collect_to(Of vector(Of Int32))(),
                                              987654),
                             0.0987655,
                             0.05)
    End Sub

    Private Sub New()
    End Sub
End Class
