using System.Data;
using GymPro.Domain.Exceptions;
using Microsoft.Data.SqlClient;

namespace GymPro.Data;

/// <summary>Chuyển lỗi SQL (mã 51xxx, vi phạm UNIQUE) thành lỗi nghiệp vụ thân thiện.</summary>
internal static class SqlGuard
{
    public static T Guard<T>(Func<T> action)
    {
        try
        {
            return action();
        }
        catch (SqlException ex) when (ex.Number >= 51000 && ex.Number < 52000)
        {
            throw new BusinessException(ex.Message);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new BusinessException("Dữ liệu bị trùng với một bản ghi đã tồn tại. Vui lòng kiểm tra lại.");
        }
        catch (SqlException ex) when (ex.Number == 3609)
        {
            throw new BusinessException("Giao dịch đã bị hủy do vi phạm ràng buộc dữ liệu.");
        }
    }

    public static void Guard(Action action)
    {
        Guard<object?>(() =>
        {
            action();
            return null;
        });
    }
}

/// <summary>Tiện ích đọc dữ liệu an toàn khỏi SqlDataReader.</summary>
internal static class ReaderExtensions
{
    public static string Str(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value == DBNull.Value ? string.Empty : Convert.ToString(value) ?? string.Empty;
    }

    public static string? StrN(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value == DBNull.Value ? null : Convert.ToString(value);
    }

    public static int Int(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value == DBNull.Value ? 0 : Convert.ToInt32(value);
    }

    public static int? IntN(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value == DBNull.Value ? null : Convert.ToInt32(value);
    }

    public static decimal Dec(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value == DBNull.Value ? 0m : Convert.ToDecimal(value);
    }

    public static decimal? DecN(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value == DBNull.Value ? null : Convert.ToDecimal(value);
    }

    public static double Dbl(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value == DBNull.Value ? 0d : Convert.ToDouble(value);
    }

    public static bool Bit(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value != DBNull.Value && Convert.ToBoolean(value);
    }

    public static DateTime Date(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value == DBNull.Value ? default : Convert.ToDateTime(value);
    }

    public static DateTime? DateN(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value == DBNull.Value ? null : Convert.ToDateTime(value);
    }

    public static TimeSpan Time(this SqlDataReader r, string column)
    {
        var value = r[column];
        return value == DBNull.Value ? TimeSpan.Zero : r.GetTimeSpan(r.GetOrdinal(column));
    }
}

/// <summary>Tiện ích thêm tham số cho SqlCommand.</summary>
internal static class CommandExtensions
{
    public static SqlCommand With(this SqlCommand command, string name, object? value)
    {
        command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    public static SqlParameter AddOutput(this SqlCommand command, string name, SqlDbType type)
    {
        var parameter = command.Parameters.Add(name, type);
        parameter.Direction = ParameterDirection.Output;
        return parameter;
    }
}
