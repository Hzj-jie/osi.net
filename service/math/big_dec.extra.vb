
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector

Partial Public NotInheritable Class big_dec
    Public Function divide(ByVal that As big_udec,
                           ByRef divide_by_zero As Boolean) As big_dec
        Return divide(share(that), divide_by_zero)
    End Function

    Public Function divide(ByVal that As big_dec,
                           ByRef divide_by_zero As Boolean) As big_dec
        If that Is Nothing OrElse that.is_zero() Then
            divide_by_zero = True
            Return Me
        End If
        Dim n As Boolean = negative()
        d.divide(that.d, divide_by_zero)
        confirm_signal()
        If n = that.negative() Then
            set_positive()
        Else
            set_negative()
        End If
        Return Me
    End Function

    Public Function divide(ByVal that As big_udec) As big_dec
        Return divide(share(that))
    End Function

    Public Function divide(ByVal that As big_dec) As big_dec
        Dim r As Boolean = False
        divide(that, r)
        If r Then
            Throw divide_by_zero()
        End If
        Return Me
    End Function

    Public Function assert_divide(ByVal that As big_udec) As big_dec
        Return assert_divide(share(that))
    End Function

    Public Function assert_divide(ByVal that As big_dec) As big_dec
        Dim r As Boolean = False
        divide(that, r)
        assert(Not r)
        Return Me
    End Function

    Public Function power(ByVal that As big_udec,
                          ByRef divide_by_zero As Boolean,
                          ByRef imaginary_number As Boolean) As big_dec
        Return power(share(that), divide_by_zero, imaginary_number)
    End Function

    Public Function power(ByVal that As big_dec,
                          ByRef divide_by_zero As Boolean,
                          ByRef imaginary_number As Boolean) As big_dec
        divide_by_zero = False
        imaginary_number = False
        If that Is Nothing OrElse that.is_zero() Then
            set_positive()
            set_one()
            Return Me
        End If
        If is_zero() Then
            divide_by_zero = that.negative()
            Return Me
        End If
        Dim e As big_udec = that.d.CloneT()
        e.reduce_fraction()
        If negative() AndAlso e.denominator_even() Then
            imaginary_number = True
            Return Me
        End If
        If Not is_one_or_negative_one() Then
            d.power(e)
            If that.negative() Then
                Dim r As big_udec = d.reciprocal(divide_by_zero)
                If divide_by_zero Then
                    Return Me
                End If
                assert(d.replace_by(r))
            End If
        End If
        If e.numerator_even() Then
            set_positive()
        End If
        confirm_signal()
        Return Me
    End Function

    Public Function power(ByVal that As big_udec) As big_dec
        Return power(share(that))
    End Function

    Public Function power(ByVal that As big_dec) As big_dec
        Dim d As Boolean = False
        Dim i As Boolean = False
        power(that, d, i)
        If d Then
            Throw divide_by_zero()
        End If
        If i Then
            Throw imaginary_number()
        End If
        Return Me
    End Function

    Public Function assert_power(ByVal that As big_udec) As big_dec
        Return assert_power(share(that))
    End Function

    Public Function assert_power(ByVal that As big_dec) As big_dec
        Dim d As Boolean = False
        Dim i As Boolean = False
        power(that, d, i)
        assert(Not d)
        assert(Not i)
        Return Me
    End Function

    Public Function extract(ByVal that As big_udec,
                            ByRef divide_by_zero As Boolean,
                            ByRef imaginary_number As Boolean) As big_dec
        Return extract(share(that), divide_by_zero, imaginary_number)
    End Function

    Public Function extract(ByVal that As big_dec,
                            ByRef divide_by_zero As Boolean,
                            ByRef imaginary_number As Boolean) As big_dec
        divide_by_zero = False
        imaginary_number = False
        If that Is Nothing OrElse that.is_zero() Then
            divide_by_zero = Not is_one()
            Return Me
        End If
        If is_zero() Then
            divide_by_zero = that.negative()
            Return Me
        End If
        Dim e As big_udec = that.d.CloneT()
        e.reduce_fraction()
        If negative() AndAlso e.numerator_even() Then
            imaginary_number = True
            Return Me
        End If
        If Not is_one_or_negative_one() Then
            d.extract(e, divide_by_zero)
            If divide_by_zero Then
                Return Me
            End If
            If that.negative() Then
                Dim r As big_udec = d.reciprocal(divide_by_zero)
                If divide_by_zero Then
                    Return Me
                End If
                assert(d.replace_by(r))
            End If
        End If
        If e.denominator_even() Then
            set_positive()
        End If
        confirm_signal()
        Return Me
    End Function

    Public Function extract(ByVal that As big_udec) As big_dec
        Return extract(share(that))
    End Function

    Public Function extract(ByVal that As big_dec) As big_dec
        Dim d As Boolean = False
        Dim i As Boolean = False
        extract(that, d, i)
        If d Then
            Throw divide_by_zero()
        End If
        If i Then
            Throw imaginary_number()
        End If
        Return Me
    End Function

    Public Function assert_extract(ByVal that As big_udec) As big_dec
        Return assert_extract(share(that))
    End Function

    Public Function assert_extract(ByVal that As big_dec) As big_dec
        Dim d As Boolean = False
        Dim i As Boolean = False
        extract(that, d, i)
        assert(Not d)
        assert(Not i)
        Return Me
    End Function

    Public Shared Operator /(ByVal this As big_dec, ByVal that As big_dec) As big_dec
        Return this.CloneT().divide(that)
    End Operator
End Class
