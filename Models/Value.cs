namespace CsvProcessing.Api.Models;

public class Value
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public double ExecutionTime { get; set; }
    public double MetricValue { get; set; }
    public string FileName { get; set; } = string.Empty;
}