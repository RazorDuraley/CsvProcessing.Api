using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CsvProcessing.Api.Data;
using CsvProcessing.Api.Models;
using System.Globalization;

namespace CsvProcessing.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CsvController : ControllerBase
{
    private readonly AppDbContext _context;

    public CsvController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("Файл не загружен");

        if (file.Length > 10 * 1024 * 1024)
            return BadRequest("Файл слишком большой (максимум 10 МБ)");

        var fileName = file.FileName;

        using var reader = new StreamReader(file.OpenReadStream());
        var lines = new List<string>();
        while (!reader.EndOfStream)
            lines.Add(await reader.ReadLineAsync());

        if (lines.Count < 1 || lines.Count > 10000)
            return BadRequest($"Количество строк должно быть от 1 до 10000. Получено: {lines.Count}");

        var values = new List<Value>();
        var dates = new List<DateTime>();

        for (int i = 1; i < lines.Count; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var parts = line.Split(';');
            if (parts.Length != 3)
                return BadRequest($"Неверный формат строки {i + 1}: {line}");

            if (!DateTime.TryParseExact(parts[0].Trim(), "yyyy-MM-ddTHH-mm-ss.fffZ", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out DateTime date))
                return BadRequest($"Неверная дата в строке {i + 1}: {parts[0]}");

            if (!double.TryParse(parts[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double execTime))
                return BadRequest($"Неверное время выполнения в строке {i + 1}: {parts[1]}");
            if (execTime < 0)
                return BadRequest($"Время выполнения не может быть отрицательным в строке {i + 1}: {execTime}");

            if (!double.TryParse(parts[2].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double metricValue))
                return BadRequest($"Неверное значение в строке {i + 1}: {parts[2]}");
            if (metricValue < 0)
                return BadRequest($"Значение не может быть отрицательным в строке {i + 1}: {metricValue}");

            values.Add(new Value
            {
                Date = date,
                ExecutionTime = execTime,
                MetricValue = metricValue,
                FileName = fileName
            });

            dates.Add(date);
        }

        if (values.Count == 0)
            return BadRequest("Файл не содержит данных");

        var oldValues = _context.Values.Where(v => v.FileName == fileName);
        _context.Values.RemoveRange(oldValues);
        await _context.SaveChangesAsync();

        _context.Values.AddRange(values);
        await _context.SaveChangesAsync();

        var result = new Result
        {
            FileName = fileName,
            DeltaSeconds = (dates.Max() - dates.Min()).TotalSeconds,
            StartDate = dates.Min(),
            AvgExecutionTime = values.Average(v => v.ExecutionTime),
            AvgValue = values.Average(v => v.MetricValue),
            MedianValue = CalculateMedian(values.Select(v => v.MetricValue).ToList()),
            MaxValue = values.Max(v => v.MetricValue),
            MinValue = values.Min(v => v.MetricValue)
        };

        var existingResult = _context.Results.FirstOrDefault(r => r.FileName == fileName);
        if (existingResult != null)
            _context.Results.Remove(existingResult);

        _context.Results.Add(result);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Файл успешно обработан", rows = values.Count });
    }

    [HttpGet("results")]
    public async Task<IActionResult> GetResults(
        string? fileName,
        DateTime? startDateFrom, DateTime? startDateTo,
        double? avgValueFrom, double? avgValueTo,
        double? avgExecTimeFrom, double? avgExecTimeTo)
    {
        var query = _context.Results.AsQueryable();

        if (!string.IsNullOrEmpty(fileName))
            query = query.Where(r => r.FileName.Contains(fileName));

        if (startDateFrom.HasValue)
            query = query.Where(r => r.StartDate >= startDateFrom.Value);
        if (startDateTo.HasValue)
            query = query.Where(r => r.StartDate <= startDateTo.Value);

        if (avgValueFrom.HasValue)
            query = query.Where(r => r.AvgValue >= avgValueFrom.Value);
        if (avgValueTo.HasValue)
            query = query.Where(r => r.AvgValue <= avgValueTo.Value);

        if (avgExecTimeFrom.HasValue)
            query = query.Where(r => r.AvgExecutionTime >= avgExecTimeFrom.Value);
        if (avgExecTimeTo.HasValue)
            query = query.Where(r => r.AvgExecutionTime <= avgExecTimeTo.Value);

        var results = await query.ToListAsync();
        return Ok(results);
    }

    [HttpGet("last-values")]
    public async Task<IActionResult> GetLastValues(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return BadRequest("Имя файла обязательно");

        var values = await _context.Values
            .Where(v => v.FileName == fileName)
            .OrderByDescending(v => v.Date)
            .Take(10)
            .ToListAsync();

        if (!values.Any())
            return NotFound($"Файл '{fileName}' не найден");

        return Ok(values);
    }

    private static double CalculateMedian(List<double> numbers)
    {
        if (numbers.Count == 0) return 0;
        numbers.Sort();
        int mid = numbers.Count / 2;
        if (numbers.Count % 2 == 0)
            return (numbers[mid - 1] + numbers[mid]) / 2.0;
        return numbers[mid];
    }
}