
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports osi.root.constants

' This class should not be involved by compare. Other classes should be able to register its comparer correctly with
' global_init_level.functor.
<global_init(global_init_level.functor)>
Friend Module _comparer_registry
    Sub New()
        comparer.register(Function(ByVal i As IPAddress, ByVal j As IPAddress) As Int32
                              assert(Not i Is Nothing)
                              assert(Not j Is Nothing)
                              If i.AddressFamily() = j.AddressFamily() Then
                                  Return memcmp(i.GetAddressBytes(), j.GetAddressBytes())
                              Else
                                  Return i.AddressFamily() - j.AddressFamily()
                              End If
                          End Function)
        comparer.register(Function(ByVal i As String, ByVal j As String) As Int32
                              Return strcmp(i, j)
                          End Function)

        comparer.register(Function(ByVal i() As Byte, ByVal j() As Byte) As Int32
                              Return memcmp(i, j)
                          End Function)

        comparer.register(Function(ByVal i As SByte, ByVal j As Byte) As Int32
                              Return CShort(i).CompareTo(j)
                          End Function)
        comparer.register(Function(ByVal i As SByte, ByVal j As Int16) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As SByte, ByVal j As UInt16) As Int32
                              Return CInt(i).CompareTo(j)
                          End Function)
        comparer.register(Function(ByVal i As SByte, ByVal j As Int32) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As SByte, ByVal j As UInt32) As Int32
                              Return CLng(i).CompareTo(CLng(j))
                          End Function)
        comparer.register(Function(ByVal i As SByte, ByVal j As Int64) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As SByte, ByVal j As UInt64) As Int32
                              Return CDec(i).CompareTo(j)
                          End Function)
        comparer.register(Function(ByVal i As SByte, ByVal j As Single) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As SByte, ByVal j As Double) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As SByte, ByVal j As Decimal) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)

        comparer.register(Function(ByVal i As Byte, ByVal j As Int16) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Byte, ByVal j As UInt16) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Byte, ByVal j As Int32) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Byte, ByVal j As UInt32) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Byte, ByVal j As Int64) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Byte, ByVal j As UInt64) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Byte, ByVal j As Single) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Byte, ByVal j As Double) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Byte, ByVal j As Decimal) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)

        comparer.register(Function(ByVal i As Int16, ByVal j As UInt16) As Int32
                              Return CInt(i).CompareTo(j)
                          End Function)
        comparer.register(Function(ByVal i As Int16, ByVal j As Int32) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Int16, ByVal j As UInt32) As Int32
                              Return CLng(i).CompareTo(j)
                          End Function)
        comparer.register(Function(ByVal i As Int16, ByVal j As Int64) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Int16, ByVal j As UInt64) As Int32
                              Return CDec(i).CompareTo(j)
                          End Function)
        comparer.register(Function(ByVal i As Int16, ByVal j As Single) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Int16, ByVal j As Double) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Int16, ByVal j As Decimal) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)

        comparer.register(Function(ByVal i As UInt16, ByVal j As Int32) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As UInt16, ByVal j As UInt32) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As UInt16, ByVal j As Int64) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As UInt16, ByVal j As UInt64) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As UInt16, ByVal j As Single) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As UInt16, ByVal j As Double) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As UInt16, ByVal j As Decimal) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)

        comparer.register(Function(ByVal i As Int32, ByVal j As UInt32) As Int32
                              Return CLng(i).CompareTo(j)
                          End Function)
        comparer.register(Function(ByVal i As Int32, ByVal j As Int64) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Int32, ByVal j As UInt64) As Int32
                              Return CDec(i).CompareTo(j)
                          End Function)
        comparer.register(Function(ByVal i As Int32, ByVal j As Single) As Int32
                              Return CDbl(i).CompareTo(CDbl(j))
                          End Function)
        comparer.register(Function(ByVal i As Int32, ByVal j As Double) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Int32, ByVal j As Decimal) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)

        comparer.register(Function(ByVal i As UInt32, ByVal j As Int64) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As UInt32, ByVal j As UInt64) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As UInt32, ByVal j As Single) As Int32
                              Return CDbl(i).CompareTo(CDbl(j))
                          End Function)
        comparer.register(Function(ByVal i As UInt32, ByVal j As Double) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As UInt32, ByVal j As Decimal) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)

        comparer.register(Function(ByVal i As Int64, ByVal j As UInt64) As Int32
                              Return CDec(i).CompareTo(j)
                          End Function)
        comparer.register(Function(ByVal i As Int64, ByVal j As Single) As Int32
                              Return comparer.reverse(compare_double_decimal(CDbl(j), CDec(i)))
                          End Function)
        comparer.register(Function(ByVal i As Int64, ByVal j As Double) As Int32
                              Return comparer.reverse(compare_double_decimal(j, CDec(i)))
                          End Function)
        comparer.register(Function(ByVal i As Int64, ByVal j As Decimal) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)

        comparer.register(Function(ByVal i As UInt64, ByVal j As Single) As Int32
                              Return comparer.reverse(compare_double_decimal(CDbl(j), CDec(i)))
                          End Function)
        comparer.register(Function(ByVal i As UInt64, ByVal j As Double) As Int32
                              Return comparer.reverse(compare_double_decimal(j, CDec(i)))
                          End Function)
        comparer.register(Function(ByVal i As UInt64, ByVal j As Decimal) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)

        comparer.register(Function(ByVal i As Single, ByVal j As Double) As Int32
                              Return comparer.reverse(j.CompareTo(i))
                          End Function)
        comparer.register(Function(ByVal i As Single, ByVal j As Decimal) As Int32
                              Return compare_double_decimal(CDbl(i), j)
                          End Function)

        comparer.register(Function(ByVal i As Double, ByVal j As Decimal) As Int32
                              Return compare_double_decimal(i, j)
                          End Function)
    End Sub

    Private Function compare_positive_double_decimal(ByVal d As Double, ByVal m As Decimal) As Int32
        assert(d > 0.0)
        assert(m > Decimal.Zero)
        If Double.IsPositiveInfinity(d) OrElse d >= 79228162514264337593543950336.0 Then
            Return 1
        End If
        Dim bits As Int64 = BitConverter.DoubleToInt64Bits(d)
        Dim raw_exp As Int32 = CInt((bits >> 52) And &H7FFL)
        If raw_exp = 0 Then
            Return -1
        End If
        Dim sig As UInt64 = CULng(bits And &HFFFFFFFFFFFFFL) Or (1UL << 52)
        Dim exp As Int32 = raw_exp - 1075
        If exp >= 0 Then
            Return (New Decimal(sig) * New Decimal(1UL << exp)).CompareTo(m)
        End If
        Dim neg_exp As Int32 = -exp
        Dim m_int As Decimal = Decimal.Truncate(m)
        Dim cmp As Int32 = (New Decimal(If(neg_exp >= 53, 0UL, sig >> neg_exp))).CompareTo(m_int)
        If cmp <> 0 Then
            Return cmp
        End If
        Dim d_num As UInt64 = If(neg_exp >= 53, sig, sig And ((1UL << neg_exp) - 1UL))
        Dim m_frac As Decimal = m - m_int
        If d_num = 0UL Then
            Return Decimal.Zero.CompareTo(m_frac)
        End If
        If m_frac = Decimal.Zero Then
            Return 1
        End If
        If neg_exp >= 147 Then
            Return -1
        End If
        For bit_pos As Int32 = 1 To neg_exp
            m_frac *= 2D
            Dim m_bit As Boolean = (m_frac >= Decimal.One)
            If m_bit Then
                m_frac -= Decimal.One
            End If
            Dim shift As Int32 = neg_exp - bit_pos
            Dim d_bit As Boolean = (shift < 53) AndAlso (((d_num >> shift) And 1UL) <> 0UL)
            If d_bit <> m_bit Then
                Return If(d_bit, 1, -1)
            End If
        Next
        Return If(m_frac = Decimal.Zero, 0, -1)
    End Function

    Private Function compare_double_decimal(ByVal d As Double, ByVal m As Decimal) As Int32
        If Double.IsNaN(d) Then
            Return -1
        End If
        If d = 0.0 Then
            Return Decimal.Zero.CompareTo(m)
        End If
        If m = Decimal.Zero Then
            Return If(d < 0.0, -1, 1)
        End If
        If d < 0.0 Then
            If m > Decimal.Zero Then
                Return -1
            End If
            Return comparer.reverse(compare_positive_double_decimal(-d, -m))
        End If
        If m < Decimal.Zero Then
            Return 1
        End If
        Return compare_positive_double_decimal(d, m)
    End Function

    Private Sub init()
    End Sub
End Module
