
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.connector

Public Class levenshtein_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        assertion.equal(levenshtein("ABC", "ABC", True), 0)
        assertion.equal(levenshtein("ABC", "abc", False), 0)
        assertion.equal(levenshtein(Nothing, Nothing, True), 0)
        assertion.equal(levenshtein(Nothing, Nothing, False), 0)
        assertion.equal(levenshtein("ABC", Nothing, True), 3)
        assertion.equal(levenshtein("ABC", Nothing, False), 3)
        assertion.equal(levenshtein("ABC", "", True), 3)
        assertion.equal(levenshtein("ABC", "", False), 3)
        assertion.equal(levenshtein("ABC", "ABCD", True), 1)
        assertion.equal(levenshtein("ABC", "abcd", False), 1)
        assertion.equal(levenshtein("ABC", "ABCD", False), 1)
        assertion.equal(levenshtein("ABC", "abcd", True), 4)
        assertion.equal(levenshtein("ABC", "ADC", True), 1)
        assertion.equal(levenshtein("ABC", "adc", False), 1)
        assertion.equal(levenshtein("kitten", "sitten", True), 1)
        assertion.equal(levenshtein("sitten", "sittin", True), 1)
        assertion.equal(levenshtein("sittin", "sitting", True), 1)
        assertion.equal(levenshtein("kitten", "sitting", True), 3)
        assertion.equal(levenshtein("Saturday", "Sunday", True), 3)
        Return True
    End Function
End Class

<attributes.test>
Public NotInheritable Class levenshtein_generic_test
    Private NotInheritable Class eq_item
        Implements IEquatable(Of eq_item)

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overloads Function Equals(ByVal other As eq_item) As Boolean Implements IEquatable(Of eq_item).Equals
            Return Not other Is Nothing AndAlso v = other.v
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return Equals(TryCast(obj, eq_item))
        End Function

        Public Overrides Function GetHashCode() As Int32
            Return v
        End Function
    End Class

    <attributes.test>
    Private Shared Sub handles_non_comparable_elements_nulls_and_explicit_predicates()
        Dim a() As eq_item = {New eq_item(1), New eq_item(2), New eq_item(3)}
        Dim b() As eq_item = {New eq_item(1), New eq_item(2), New eq_item(3)}
        Dim c() As eq_item = {New eq_item(1), New eq_item(9), New eq_item(3), New eq_item(4)}
        assertion.equal(levenshtein(a, b), 0)
        assertion.equal(levenshtein(a, c), 2)
        assertion.equal(levenshtein(New eq_item() {New eq_item(1), Nothing}, New eq_item() {New eq_item(1), Nothing}), 0)
        assertion.equal(levenshtein(New eq_item() {New eq_item(1), Nothing}, New eq_item() {New eq_item(1), New eq_item(2)}), 1)
        assertion.equal(levenshtein(a, b, DirectCast(Nothing, Func(Of eq_item, eq_item, Boolean))), npos)
        assertion.equal(levenshtein(a, b, DirectCast(Nothing, Func(Of eq_item, eq_item, Int32))), npos)
        assertion.equal(levenshtein(a, c, Function(ByVal x As eq_item, ByVal y As eq_item) As Boolean
                                              Return x.v = y.v
                                          End Function),
                        2)
        assertion.equal(levenshtein(a, c, Function(ByVal x As eq_item, ByVal y As eq_item) As Int32
                                              Return x.v.CompareTo(y.v)
                                          End Function),
                        2)
    End Sub

    Private Sub New()
    End Sub
End Class
