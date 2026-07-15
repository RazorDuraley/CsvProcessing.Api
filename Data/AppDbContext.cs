using CsvProcessing.Api.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace CsvProcessing.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Value> Values { get; set; }
    public DbSet<Result> Results { get; set; }
}