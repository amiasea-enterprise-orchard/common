using Microsoft.EntityFrameworkCore;

namespace Amiasea.Tannin.Common.Data;

public abstract class DataDbContext(DbContextOptions options)
    : DbContext(options);