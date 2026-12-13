using Microsoft.EntityFrameworkCore;

namespace Amiasea.Tannin.Common.Data;

public static class DataDbContextOptionsExtensions
{
    public static DbContextOptionsBuilder UseReadUncommitted(
        this DbContextOptionsBuilder optionsBuilder,
        bool enabled = false)
    {
        if (enabled)
        {
            optionsBuilder.AddInterceptors(
                new ReadUncommittedConnectionInterceptor());
        }

        return optionsBuilder;
    }
}