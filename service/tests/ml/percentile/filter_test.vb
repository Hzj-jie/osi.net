
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports p = osi.service.ml.percentile

Namespace percentile
    <test>
    Public NotInheritable Class filter_test
        Private Shared Function samples(ByVal lower As UInt32, ByVal upper As UInt32) _
                                    As vector(Of tuple(Of String, UInt32))
            Return streams.range(lower, upper).
                           map(Function(ByVal i As Int32) As tuple(Of String, UInt32)
                                   Return tuple.of(strcat("""", i.ToString(), """"), CUInt(i))
                               End Function).
                           collect_to(Of vector(Of tuple(Of String, UInt32)))()
        End Function

        Private Shared Function samples() As vector(Of tuple(Of String, UInt32))
            Return samples(0, 100)
        End Function

        <test>
        Private Shared Sub ascent()
            Dim v As vector(Of tuple(Of String, UInt32)) = samples()
            assertion.equal(
                v.stream().filter(p.ascent.filter(v, 0.1)).collect_to(Of vector(Of tuple(Of String, UInt32))),
                samples(0, 11))
        End Sub

        <test>
        Private Shared Sub desent()
            Dim v As vector(Of tuple(Of String, UInt32)) = samples()
            assertion.equal(
                v.stream().filter(p.descent.filter(v, 0.1)).collect_to(Of vector(Of tuple(Of String, UInt32))),
                samples(89, 100))
        End Sub

        <test>
        Private Shared Sub two_samples()
            Dim v As vector(Of tuple(Of String, UInt32)) = vector.of(tuple.of("1", uint32_1), tuple.of("1", uint32_1))
            assertion.equal(v.stream().
                              filter(p.descent.filter(v, 0.95)).
                              collect_to(Of vector(Of tuple(Of String, UInt32))),
                            v)
        End Sub

        <test>
        Private Shared Sub two_samples_low_percentile()
            Dim v As vector(Of tuple(Of String, UInt32)) = vector.of(tuple.of("1", uint32_1), tuple.of("1", uint32_1))
            assertion.equal(v.stream().
                              filter(p.descent.filter(v, 0.1)).
                              collect_to(Of vector(Of tuple(Of String, UInt32))),
                            v)
        End Sub

        <test>
        Private Shared Sub one_sample()
            Dim v As vector(Of tuple(Of String, UInt32)) = vector.of(tuple.of("1", uint32_1))
            assertion.equal(v.stream().
                              filter(p.descent.filter(v, 0.95)).
                              collect_to(Of vector(Of tuple(Of String, UInt32))),
                            v)
        End Sub

        <test>
        Private Shared Sub one_sample_low_percentile()
            Dim v As vector(Of tuple(Of String, UInt32)) = vector.of(tuple.of("1", uint32_1))
            assertion.equal(v.stream().
                              filter(p.descent.filter(v, 0.1)).
                              collect_to(Of vector(Of tuple(Of String, UInt32))),
                            v)
        End Sub

        <test>
        Private Shared Sub edge_percentiles_and_invalid_inputs()
            Dim two As vector(Of tuple(Of String, UInt32)) = vector.of(tuple.of("1", uint32_1), tuple.of("2", 2UI))
            Dim one As vector(Of tuple(Of String, UInt32)) = vector.of(tuple.of("1", uint32_1))
            Dim empty As New vector(Of tuple(Of String, UInt32))()

            assertion.is_true(two.stream().
                                filter(p.ascent.filter(two, 0)).
                                collect_to(Of vector(Of tuple(Of String, UInt32))).
                                empty())
            assertion.equal(two.stream().
                              filter(p.ascent.filter(two, 1)).
                              collect_to(Of vector(Of tuple(Of String, UInt32))),
                            two)
            For Each valid_p As Double In {0.0R, 0.5R, 1.0R}
                assertion.is_true(empty.stream().
                                    filter(p.ascent.filter(empty, valid_p)).
                                    collect_to(Of vector(Of tuple(Of String, UInt32))).
                                    empty())
            Next

            assertion.death(Sub()
                                p.ascent.filter(DirectCast(Nothing, vector(Of tuple(Of String, UInt32))), 0)
                            End Sub)
            assertion.death(Sub()
                                p.ascent.filter(DirectCast(Nothing, vector(Of tuple(Of String, UInt32))), 0.5)
                            End Sub)
            For Each bad_p As Double In {-0.1R, 1.1R, Double.NaN, Double.NegativeInfinity, Double.PositiveInfinity}
                Dim bp As Double = bad_p
                assertion.death(Sub()
                                    p.ascent.filter(one, bp)
                                End Sub)
                assertion.death(Sub()
                                    p.ascent.filter(two, bp)
                                End Sub)
            Next
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
