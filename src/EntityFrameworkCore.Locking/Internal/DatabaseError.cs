using System.Data.Common;

namespace EntityFrameworkCore.Locking.Internal;

internal static class DatabaseError
{
    public static bool IsFrom(DbException exception, string typeName) => exception.GetType().FullName == typeName;

    public static DbException? Find(Exception exception, string typeName)
    {
        if (exception is DbException dbException && IsFrom(dbException, typeName))
            return dbException;

        return exception.InnerException is DbException inner && IsFrom(inner, typeName) ? inner : null;
    }
}
