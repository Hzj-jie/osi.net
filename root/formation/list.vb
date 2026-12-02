
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants

Public Module _list
    <Extension()> Public Function stream(Of T)(ByVal this As list(Of T)) As stream(Of T)
        Return New stream(Of T).container(Of list(Of T))(this)
    End Function
End Module

Public NotInheritable Class list
    Private Shared Function create(Of T)(ByVal vs() As T, ByVal require_copy As Boolean) As list(Of T)
        Dim r As New list(Of T)()
        If require_copy Then
            For i As Int32 = 0 To array_size_i(vs) - 1
                r.push_back(vs(i))
            Next
        Else
            For i As Int32 = 0 To array_size_i(vs) - 1
                r.emplace_back(vs(i))
            Next
        End If
        Return r
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Shared Function [of](Of T)(ByVal ParamArray v() As T) As list(Of T)
        Return create(v, True)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Shared Function emplace_of(Of T)(ByVal ParamArray v() As T) As list(Of T)
        Return create(v, False)
    End Function

    Private Sub New()
    End Sub
End Class

Partial Public NotInheritable Class list(Of T)
    Implements IComparable(Of list(Of T)), IComparable, IEquatable(Of list(Of T)), ICloneable, ICloneable(Of list(Of T))

    Friend NotInheritable Class node
        Inherits ref_node(Of T)

        Private Const _ref_count As UInt32 = 2

        Private Enum ref_index As UInt32
            last = 0
            [next] = 1
        End Enum

        Public Function last() As node
            Return direct_cast(Of node)(ref(ref_index.last))
        End Function

        Public Function [next]() As node
            Return direct_cast(Of node)(ref(ref_index.next))
        End Function

        Public Sub appendlast(ByVal that As node)
            assert(Not Object.ReferenceEquals(Me, that), "should not append last to a node itself.")
            ref(ref_index.last) = that
            If Not that Is Nothing Then
                that.ref(ref_index.next) = Me
            End If
        End Sub

        Public Sub appendnext(ByVal that As node)
            assert(Not Object.ReferenceEquals(Me, that), "should not append next to a node itself.")
            ref(ref_index.next) = that
            If Not that Is Nothing Then
                that.ref(ref_index.last) = Me
            End If
        End Sub

        Public Shared Function [of](ByVal new_data As T) As node
            Dim r As New node()
            r.emplace(new_data)
            Return r
        End Function

        Private Sub New()
            MyBase.New(_ref_count)
        End Sub
    End Class

    Private Shared ReadOnly _end As iterator = iterator.end
    Private _front As node
    Private _back As node
    Private _size As UInt32

    Public Function begin() As iterator
        If empty() Then
            Return _end
        End If
        Return New iterator(_front)
    End Function

    Public Function rbegin() As iterator
        If empty() Then
            Return _end
        End If
        Return New iterator(_back)
    End Function

    Public Function [end]() As iterator
        Return _end
    End Function

    Public Function rend() As iterator
        Return _end
    End Function

    Public Property front() As T
        Get
            Return +_front
        End Get
        Set(ByVal value As T)
            assert(Not empty())
            _front.data() = value
        End Set
    End Property

    Public Property back() As T
        Get
            Return +_back
        End Get
        Set(ByVal value As T)
            assert(Not empty())
            _back.data() = value
        End Set
    End Property

    Private Function find(ByVal index As UInt32) As node
        If Not available_index(index) Then
            Return Nothing
        End If
        Dim rtn As node = Nothing
        If index <= (_size >> 1) Then
            rtn = _front
            While index > uint32_0
                rtn = rtn.next
                index -= uint32_1
            End While
        Else
            rtn = _back
            index = _size - index - uint32_1
            While index > uint32_0
                rtn = rtn.last
                index -= uint32_1
            End While
        End If

        Return rtn
    End Function

    Public Function [goto](ByVal index As UInt32) As iterator
        Return New iterator(find(index))
    End Function

    Public Function find(ByVal v As T) As iterator
        Dim it As iterator = begin()
        While it <> [end]()
            If equal(v, +it) Then
                Return it
            End If

            it += 1
        End While

        Return [end]()
    End Function

    Public Function rfind(ByVal v As T) As iterator
        Dim it As iterator = rbegin()
        While it <> rend()
            If equal(v, +it) Then
                Return it
            End If

            it -= 1
        End While

        Return rend()
    End Function

    Private Function available_index(ByVal index As UInt32) As Boolean
        Return index >= uint32_0 And index < size()
    End Function

    Public Function size() As UInt32
        Return _size
    End Function

    Default Public Property at(ByVal index As UInt32) As T
        Get
            Dim rtn As node = find(index)
            Return +rtn
        End Get
        Set(ByVal value As T)
            Dim rtn As node = find(index)
            If Not rtn Is Nothing Then
                rtn.data = value
            End If
        End Set
    End Property

    Public Function empty() As Boolean
        Return size() = 0
    End Function

    Public Function emplace_back(ByVal new_data As T) As Boolean
        Dim add As node = node.of(new_data)
        If Not _back Is Nothing Then
            _back.appendnext(add)
        Else
            _front = add
        End If
        _back = add
        _size += uint32_1

        Return True
    End Function

    Public Function push_back(ByVal new_data As T) As Boolean
        Return emplace_back(copy_no_error(new_data))
    End Function

    Public Function emplace_front(ByVal new_data As T) As Boolean
        Dim add As node = node.of(new_data)
        If Not _front Is Nothing Then
            _front.appendlast(add)
        Else
            _back = add
        End If
        _front = add
        _size += uint32_1

        Return True
    End Function

    Public Function push_front(ByVal new_data As T) As Boolean
        Return emplace_front(copy_no_error(new_data))
    End Function

    Public Function pop_back() As Boolean
        If empty() Then
            Return False
        End If
        [erase](_back)
        Return True
    End Function

    Public Function pop_front() As Boolean
        If empty() Then
            Return False
        End If
        [erase](_front)
        Return True
    End Function

    Public Function emplace(ByVal it As iterator, ByVal newdata As T) As iterator
        Return emplace(it.node(), newdata)
    End Function

    Public Function insert(ByVal it As iterator, ByVal newdata As T) As iterator
        Return emplace(it.node(), copy_no_error(newdata))
    End Function

    Private Function emplace(ByVal it As node, ByVal newdata As T) As iterator
        Dim work As node = Nothing
        If it Is Nothing Then
            Return [end]()
        End If
        work = node.of(newdata)
        'it.next will be changed after work.appendlast(it)
        work.appendnext(it.next)
        work.appendlast(it)
        If Object.ReferenceEquals(it, _back) Then
            _back = work
        End If
        _size += uint32_1
        it = it.next()
        assert(Not it Is Nothing, "it.next() is nothing after insert.")

        Return New iterator(it)
    End Function

    Public Function emplace(ByVal index As UInt32, ByVal new_data As T) As iterator
        Return emplace(find(index), new_data)
    End Function

    Public Function insert(ByVal index As UInt32, ByVal new_data As T) As iterator
        Return emplace(find(index), copy_no_error(new_data))
    End Function

    Public Function emplace(ByVal newdata As T) As iterator
        emplace_back(newdata)
        Return rbegin()
    End Function

    Public Function insert(ByVal newdata As T) As iterator
        push_back(newdata)
        Return rbegin()
    End Function

    Private Function [erase](ByVal it As node) As iterator
        If it Is Nothing Then
            Return [end]()
        End If
        Dim n As node = it.next
        If Not it.last Is Nothing Then
            it.last.appendnext(n)
        ElseIf Not n Is Nothing Then
            n.appendlast(it.last)
        End If
        If Object.ReferenceEquals(it, _front) Then
            _front = n
        End If
        If Object.ReferenceEquals(it, _back) Then
            _back = it.last
        End If
        _size -= uint32_1
        it.appendlast(Nothing)
        it.appendnext(Nothing)
        If n Is Nothing Then
            Return [end]()
        End If
        Return New iterator(n)
    End Function

    Public Function [erase](ByVal it As iterator) As iterator
        Return [erase](it.node())
    End Function

    Public Function [erase](ByVal index As UInt32) As iterator
        Return [erase](find(index))
    End Function

    Public Function [erase](ByVal s As T) As iterator
        Return [erase](find(s))
    End Function

    Public Sub clear()
        _front = Nothing
        _back = Nothing
        _size = 0
    End Sub

    Public Function CloneT() As list(Of T) Implements ICloneable(Of list(Of T)).Clone
        Dim rtn As New list(Of T)()
        Dim it As node = _front
        While Not it Is Nothing
            rtn.push_back(it.data)
            it = it.next
        End While

        Return rtn
    End Function

    Public Function Clone() As Object Implements ICloneable.Clone
        Return CloneT()
    End Function

    Public Sub New()
        clear()
    End Sub

    Public Function contains(ByVal v As T) As Boolean
        Return find(v) <> [end]()
    End Function

    Public Function CompareTo(ByVal that As list(Of T)) As Int32 Implements IComparable(Of list(Of T)).CompareTo
        Dim c As Int32 = object_compare(Me, that)
        If c <> object_compare_undetermined Then
            Return c
        End If
        assert(Not that Is Nothing)

        Dim i As iterator = Nothing
        Dim j As iterator = Nothing

        i = begin()
        j = that.begin()
        While i <> [end]() AndAlso j <> that.end()
            assert(Not i.is_null() AndAlso Not j.is_null())
            Dim cmp As Int32 = i.node().CompareTo(j.node())
            If cmp <> 0 Then
                Return cmp
            End If

            i += 1
            j += 1
        End While

        If i = [end]() AndAlso j = that.end() Then
            Return 0
        End If
        If i = [end]() Then
            Return -1
        End If
        Return 1
    End Function

    Public Function CompareTo(ByVal that As Object) As Int32 Implements IComparable.CompareTo
        Return CompareTo(cast(Of list(Of T))(that, False))
    End Function

    Public Overloads Function Equals(ByVal that As list(Of T)) As Boolean _
                                    Implements IEquatable(Of list(Of T)).Equals
        Dim c As Int32 = object_compare(Me, that)
        If c <> object_compare_undetermined Then
            Return c = 0
        End If
        assert(Not that Is Nothing)
        If size() <> that.size() Then
            Return False
        End If
        Dim i As iterator = begin()
        Dim j As iterator = that.begin()
        While i <> [end]()
            If Not equal(+i, +j) Then
                Return False
            End If
            i += 1
            j += 1
        End While
        Return True
    End Function

    Public Overrides Function Equals(ByVal obj As Object) As Boolean
        Return Equals(TryCast(obj, list(Of T)))
    End Function

    Public Overrides Function GetHashCode() As Int32
        If empty() Then
            Return 0
        End If
        Dim r As UInt32 = 5381UI
        Dim it As iterator = begin()
        While it <> [end]()
            r = (r << 5).unchecked_inc(r).unchecked_inc(fast_to_uint32(Of T).on(+it))
            it += 1
        End While
        Return uint32_int32(r)
    End Function

    Public Shared Operator =(ByVal this As list(Of T), ByVal that As list(Of T)) As Boolean
        Return equal(this, that)
    End Operator

    Public Shared Operator <>(ByVal this As list(Of T), ByVal that As list(Of T)) As Boolean
        Return Not (this = that)
    End Operator

    Public Shared Operator =(ByVal this As list(Of T), ByVal that As Object) As Boolean
        Dim c As Int32 = object_compare(this, that)
        If c <> object_compare_undetermined Then
            Return c = 0
        End If
        assert(Not this Is Nothing)
        Return this.Equals(that)
    End Operator

    Public Shared Operator <>(ByVal this As list(Of T), ByVal that As Object) As Boolean
        Return Not (this = that)
    End Operator

    Public Overloads Function ToString(ByVal seperator As String) As String
        Dim it As iterator = begin()
        Dim r As New StringBuilder()
        While it <> [end]()
            r.Append(+it)
            it += 1
            If it <> [end]() Then
                r.Append(seperator)
            End If
        End While
        Return Convert.ToString(r)
    End Function

    Public Overrides Function ToString() As String
        Return ToString(character.tab)
    End Function
End Class
