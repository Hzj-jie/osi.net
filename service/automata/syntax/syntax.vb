
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation

Partial Public NotInheritable Class syntaxer
    Public NotInheritable Class syntax
        Inherits matching
        Implements IComparable(Of syntax)

        Private Const default_type As UInt32 = uint32_0
        Public ReadOnly type As UInt32
        Private ReadOnly ms() As matching

        '@VisibleForTesting
        Public Sub New(ByVal c As syntax_collection,
                       ByVal type As UInt32,
                       ByVal ParamArray ms() As matching)
            MyBase.New(c)
            Me.type = type
            assert(Not isemptyarray(ms))
            Me.ms = ms
        End Sub

        Private Shared Function create(ByVal type As UInt32,
                                       ByVal s As String,
                                       ByVal collection As syntax_collection,
                                       Optional ByRef o As syntax = Nothing) As Boolean
            If s.null_or_whitespace() Then
                Return False
            End If
            Dim ms As New vector(Of matching)()
            Dim m As matching = Nothing
            Dim pos As UInt32 = 0
            While pos < strlen(s)
                If Not matching_creator.create(s, collection, pos, m) Then
                    Return False
                End If
                ms.emplace_back(m)
            End While
            If ms.empty() Then
                Return False
            End If
            Dim r As New syntax(collection, type, +ms)
            If Not collection.set(r) Then
                Return False
            End If
            o = r
            Return True
        End Function

        Public Shared Function create(ByVal type As String,
                                      ByVal s As String,
                                      ByVal collection As syntax_collection,
                                      Optional ByRef o As syntax = Nothing) As Boolean
            If s.null_or_whitespace() Then
                Return False
            End If
            Dim i As UInt32 = 0
            Return collection.define(type, i) AndAlso
                   create(i, s, collection, o)
        End Function

        '@VisibleForTesting
        Public Shared Function create(ByVal s As String,
                                      ByVal collection As syntax_collection,
                                      Optional ByRef o As syntax = Nothing) As Boolean
            Return create(default_type, s, collection, o)
        End Function

        '@VisibleForTesting
        Public Sub New(ByVal c As syntax_collection, ByVal ParamArray ms()() As UInt32)
            Me.New(c, default_type, matching_creator.create_matchings(c, ms))
        End Sub

        '@VisibleForTesting
        Public Sub New(ByVal c As syntax_collection,
                       ByVal ParamArray ms() As UInt32)
            Me.New(c, default_type, matching_creator.create_matchings(c, ms))
        End Sub

        Public Overrides Function match(ByVal v As vector(Of typed_word), ByVal p As UInt32) As result
            If v Is Nothing OrElse v.size() <= p Then
                log_end_of_tokens(v, p, Me)
                Return result.failure(p)
            End If

            Return disallow_cycle_dependency(type,
                                             p,
                                             Function() As result
                                                 Dim nodes As New vector(Of typed_node)()
                                                 Dim op As UInt32 = p
                                                 Dim fal As New result.fal_t(uint32_0)
                                                 For i As Int32 = 0 To array_size_i(ms) - 1
                                                     Dim r As result = ms(i).match(v, p)
                                                     fal = fal Or r.fal
                                                     If r.failed() Then
                                                         log_unmatched(v, p, ms(i))
                                                         Return result.failure(fal.pos)
                                                     End If
                                                     p = r.suc.pos
                                                     nodes.emplace_back(r.suc.nodes)
                                                 Next
                                                 Dim root As typed_node = create_node(v, type, op, p)
                                                 root.attach(nodes)
                                                 log_matching(v, op, p, Me)
                                                 Return result.success(p, root) Or result.failure(fal.pos)
                                             End Function)
        End Function

        Public Shared Operator +(ByVal this As syntax) As matching()
            Return If(this Is Nothing, Nothing, this.ms)
        End Operator

        Protected Overrides Function compare_same_type(ByVal other As matching) As Int32
            Return CompareTo(cast(Of syntax)().from(other))
        End Function

        Public Overloads Function CompareTo(ByVal other As syntax) As Int32 _
                                           Implements IComparable(Of syntax).CompareTo
            Dim c As Int32 = object_compare(Me, other)
            If c <> object_compare_undetermined Then
                Return c
            End If
            assert(Not other Is Nothing)
            c = compare(Me.type, other.type)
            If c <> 0 Then
                Return c
            End If
            Return memcmp(Me.ms, other.ms)
        End Function

        Public Overrides Function ToString() As String
            Return strcat("syntax ", c.type_name(type))
        End Function
    End Class
End Class
