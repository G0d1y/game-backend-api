using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Api.Data;

public static class DbErrors
{
    // 2601 = a unique index refused the row, 2627 = the primary key did.
    public static bool IsDuplicate(this DbUpdateException e) => e.InnerException is SqlException { Number: 2601 or 2627 };
}
