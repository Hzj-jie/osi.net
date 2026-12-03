
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.automata
Imports osi.service.automata.syntaxer

Namespace syntaxer
    Public MustInherit Class matching_test
        Inherits [case]

        Protected Class matching_case
            Public ReadOnly m As matching
            Public ReadOnly exp As Boolean
            Public ReadOnly start As UInt32
            Public ReadOnly [end] As UInt32
            Public ReadOnly v As vector(Of typed_word)

            Public Sub New(ByVal m As matching,
                           ByVal exp As Boolean,
                           ByVal start As UInt32,
                           ByVal [end] As UInt32,
                           ByVal v() As UInt32)
                assert(Not m Is Nothing)
                assert(exp OrElse [end] >= start)
                Me.m = m
                Me.exp = exp
                Me.start = start
                Me.end = [end]
                Me.v = typed_word.fakes(v)
                assert(Not Me.v Is Nothing)
            End Sub

            Public Sub New(ByVal m As matching,
                           ByVal exp As Boolean,
                           ByVal [end] As UInt32,
                           ByVal v() As UInt32)
                Me.New(m, exp, uint32_0, [end], v)
            End Sub
        End Class

        Protected ReadOnly c As syntax_collection

        Protected Sub New()
            c = New syntax_collection()
        End Sub

        Protected MustOverride Function create() As matching_case()

        Public Overrides Function run() As Boolean
            Dim ms() As matching_case = create()
            assert(Not isemptyarray(ms))
            For i As Int32 = 0 To array_size_i(ms) - 1
                Dim m As matching_case = ms(i)
                assert(Not m Is Nothing)
                Dim r As matching.result = m.m.match(m.v, m.start)
                assertion.equal(r.succeeded(), m.exp, i)
                If r.succeeded() Then
                    assertion.equal(r.suc.pos, m.end, i)
                End If
            Next
            Return True
        End Function
    End Class

    <test>
    Public NotInheritable Class matching_compare_test
        <test>
        Private Shared Sub compare_to_is_antisymmetric_transitive_and_distinguishes_wrappers()
            Dim c As New syntax_collection({"a", "b"}, {"s"})
            Dim s As syntax = Nothing
            assertion.is_true(syntax.create("s", "a", c, s))
            assertion.is_not_null(s)

            Dim inner As matching = New single_matching(c, uint32_0)
            Dim opt_w As New optional_matching_group(c, inner)
            Dim any_w As New any_matching_group(c, inner)
            Dim multi_w As New multi_matching_group(c, inner)

            Dim items() As matching = {
                New empty_matching(c),
                inner,
                New matching_group(c, uint32_0, uint32_1),
                New matching_delegate(c, uint32_0),
                s,
                opt_w,
                any_w,
                multi_w
            }

            For i As Int32 = 0 To items.Length() - 1
                assertion.equal(items(i).CompareTo(items(i)), 0)
                assertion.more(items(i).CompareTo(CType(Nothing, matching)), 0)
                assertion.more(items(i).CompareTo(CType(Nothing, Object)), 0)
                For j As Int32 = i + 1 To items.Length() - 1
                    Dim ij As Int32 = items(i).CompareTo(items(j))
                    Dim ji As Int32 = items(j).CompareTo(items(i))
                    assertion.not_equal(ij, 0)
                    assertion.equal(Math.Sign(ij), -Math.Sign(ji))
                Next
            Next

            For i As Int32 = 0 To items.Length() - 1
                For j As Int32 = 0 To items.Length() - 1
                    For k As Int32 = 0 To items.Length() - 1
                        If items(i).CompareTo(items(j)) < 0 AndAlso items(j).CompareTo(items(k)) < 0 Then
                            assertion.less(items(i).CompareTo(items(k)), 0)
                        End If
                    Next
                Next
            Next

            Dim wrappers() As matching_wrapper = {opt_w, any_w, multi_w}
            For i As Int32 = 0 To wrappers.Length() - 1
                assertion.equal(wrappers(i).CompareTo(wrappers(i)), 0)
                For j As Int32 = i + 1 To wrappers.Length() - 1
                    Dim ij As Int32 = wrappers(i).CompareTo(wrappers(j))
                    Dim ji As Int32 = wrappers(j).CompareTo(wrappers(i))
                    assertion.not_equal(ij, 0)
                    assertion.equal(Math.Sign(ij), -Math.Sign(ji))
                Next
            Next
        End Sub

        <test>
        Private Shared Sub matching_creator_preserves_pos_and_output_on_failure()
            Dim c As New syntax_collection({"a", "b"}, {"s"})
            Dim sentinel As matching = New empty_matching(c)
            Dim o As matching = sentinel
            Dim pos As UInt32 = uint32_0

            For Each bad As String In {"   ", "   [unclosed", "   []"}
                pos = uint32_0
                assertion.is_false(matching_creator.create(bad, c, pos, o), bad)
                assertion.equal(pos, uint32_0, bad)
                assertion.reference_equal(o, sentinel, bad)
            Next

            pos = uint32_1
            assertion.is_false(matching_creator.create("x   [unclosed", c, pos, o))
            assertion.equal(pos, uint32_1)
            assertion.reference_equal(o, sentinel)

            pos = uint32_0
            assertion.is_true(matching_creator.create("   a   ", c, pos, o))
            assertion.equal(pos, strlen("   a   "))
            assertion.is_not_null(o)
            assertion.not_reference_equal(o, sentinel)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
