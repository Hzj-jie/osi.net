
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

Public Class map_compare_test
    Inherits repeat_case_wrapper

    Public Sub New()
        MyBase.New(New map_compare_case(), 100 * If(isdebugbuild(), 1, 20))
    End Sub

    Private Class map_compare_case
        Inherits [case]

        Private Shared Function create_map(ByVal v As vector(Of pair(Of String, String))) As map(Of String, String)
            assert(Not v Is Nothing)
            assert(Not v.empty())
            Dim r As New map(Of String, String)()
            Dim b() As Boolean = Nothing
            ReDim b(CInt(v.size()) - 1)
            For i As Int32 = 0 To CInt(v.size()) - 1
                Dim j As Int32 = rnd_int(0, CInt(v.size()))
                While b(j)
                    j = rnd_int(0, CInt(v.size()))
                End While
                b(j) = True
                r(v(CUInt(j)).first) = v(CUInt(j)).second
            Next
            Return r
        End Function

        Private Shared Function create_pair() As pair(Of String, String)
            Return pair.emplace_of(guid_str(), guid_str())
        End Function

        Private Shared Function create_vector() As vector(Of pair(Of String, String))
            Dim r As New vector(Of pair(Of String, String))()
            Dim c As Int32 = rnd_int(If(isdebugbuild(), 10, 100), If(isdebugbuild(), 100, 1000))
            While c > 0
                c -= 1
                r.emplace_back(create_pair())
            End While
            Return r
        End Function

        Private Shared Function run_case(ByVal l As vector(Of pair(Of String, String)),
                                         ByVal r As vector(Of pair(Of String, String)),
                                         ByVal exp As Int32) As Boolean
            assertion.equal_to_compare(create_map(l), create_map(r), exp)
            assertion.consistently_compare(
                create_map(l).direct_cast_to(Of bt(Of first_const_pair(Of String, String)))(),
                create_map(r).direct_cast_to(Of bt(Of first_const_pair(Of String, String)))())
            Return True
        End Function

        Private Shared Function equal_case() As Boolean
            Dim v As vector(Of pair(Of String, String)) = create_vector()
            Return run_case(v, v, 0)
        End Function

        Private Shared Function unequal_case() As Boolean
            Dim v As vector(Of pair(Of String, String)) = create_vector()
            Dim v2 As vector(Of pair(Of String, String)) = Nothing
            copy(v2, v)
            v2.emplace_back(create_pair())
            Return run_case(v, v2, -1)
        End Function

        Public Overrides Function run() As Boolean
            Return equal_case() AndAlso
                   unequal_case()
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class binary_tree_equality_test
    Private Shared Function populate(Of T As obst(Of Int32))(ByVal factory As Func(Of T),
                                                             ByVal ParamArray values() As Int32) As T
        Dim r As T = factory()
        For Each v As Int32 In values
            assertion.is_true(r.insert(v).second)
        Next
        Return r
    End Function

    Private Shared Sub verify_tree_equality(Of T As obst(Of Int32))(ByVal factory As Func(Of T),
                                                                    Optional ByVal cloner As Func(Of T, T) = Nothing)
        Dim a As T = populate(factory, 3, 1, 2)
        Dim b As T = populate(factory, 1, 2, 3)
        Dim diff_val As T = populate(factory, 1, 2, 4)
        Dim shorter As T = populate(factory, 1, 2)

        assertion.is_true(a.Equals(a))
        assertion.is_true(a.Equals(DirectCast(b, obst(Of Int32))))
        assertion.is_true(DirectCast(a, IEquatable(Of obst(Of Int32))).Equals(b))
        assertion.is_true(DirectCast(a, IEquatable(Of bt(Of Int32))).Equals(b))
        assertion.is_true(CObj(a).Equals(CObj(b)))
        assertion.equal(a.GetHashCode(), b.GetHashCode())
        assertion.equal(a.CompareTo(CObj(b)), 0)
        assertion.equal(DirectCast(a, bt(Of Int32)).CompareTo(CObj(b)), 0)

        If Not cloner Is Nothing Then
            Dim cloned As T = cloner(a)
            assertion.is_true(a.Equals(DirectCast(cloned, obst(Of Int32))))
            assertion.is_true(CObj(a).Equals(CObj(cloned)))
            assertion.equal(a.GetHashCode(), cloned.GetHashCode())
        End If

        assertion.is_false(a.Equals(DirectCast(diff_val, obst(Of Int32))))
        assertion.is_false(CObj(a).Equals(CObj(diff_val)))
        assertion.is_false(a.Equals(DirectCast(shorter, obst(Of Int32))))
        assertion.is_false(CObj(a).Equals(CObj(shorter)))
        assertion.is_false(a.Equals(DirectCast(Nothing, obst(Of Int32))))
        assertion.is_false(DirectCast(a, bt(Of Int32)).Equals(DirectCast(Nothing, bt(Of Int32))))

        Dim bad_objs() As Object = {Nothing, 1, "wrong", New Object()}
        For Each bad As Object In bad_objs
            assertion.is_false(CObj(a).Equals(bad))
            assertion.equal(a.CompareTo(bad), 1)
            assertion.equal(DirectCast(a, bt(Of Int32)).CompareTo(bad), 1)
        Next

        Dim hs As New System.Collections.Generic.HashSet(Of T)()
        assertion.is_true(hs.Add(a))
        assertion.is_false(hs.Add(b))
        assertion.is_true(hs.Add(diff_val))
        assertion.is_true(hs.Add(shorter))
        assertion.equal(hs.Count, 3)
    End Sub

    <attributes.test>
    Private Shared Sub bt_and_obst_subclasses_implement_value_equality_and_hash_code()
        verify_tree_equality(Function() New obst(Of Int32)(), Function(x) x.clone())
        verify_tree_equality(Function() New bbst(Of Int32)())
        verify_tree_equality(Function() New sbst(Of Int32)())
        verify_tree_equality(Function() New oset(Of Int32)(), Function(x) x.clone())
        verify_tree_equality(Function() New sset(Of Int32)(), Function(x) x.clone())

        Dim oset1 As oset(Of Int32) = populate(Function() New oset(Of Int32)(), 1, 2, 3)
        Dim sset1 As sset(Of Int32) = populate(Function() New sset(Of Int32)(), 1, 2, 3)
        Dim obst1 As obst(Of Int32) = populate(Function() New obst(Of Int32)(), 1, 2, 3)
        Dim bset1 As bset(Of Int32) = populate(Function() New bset(Of Int32)(), 1, 2, 3)
        Dim bset2 As bset(Of Int32) = populate(Function() New bset(Of Int32)(), 3, 2, 1)

        assertion.is_false(oset1.Equals(CObj(bset1)))
        assertion.is_false(bset1.Equals(CObj(oset1)))
        assertion.is_false(oset1.Equals(DirectCast(bset1, obst(Of Int32))))
        assertion.is_false(oset1.Equals(DirectCast(sset1, obst(Of Int32))))
        assertion.is_false(oset1.Equals(CObj(obst1)))
        assertion.is_false(obst1.Equals(CObj(oset1)))
        assertion.is_true(DirectCast(bset1, bt(Of Int32)).Equals(DirectCast(bset2, bt(Of Int32))))
        assertion.equal(bset1.GetHashCode(), bset2.GetHashCode())

        Dim poly As New System.Collections.Generic.HashSet(Of bt(Of Int32))()
        assertion.is_true(poly.Add(oset1))
        assertion.is_true(poly.Add(sset1))
        assertion.is_true(poly.Add(bset1))
        assertion.is_false(poly.Add(bset2))
        assertion.equal(poly.Count, 3)
    End Sub

    Private Sub New()
    End Sub
End Class
