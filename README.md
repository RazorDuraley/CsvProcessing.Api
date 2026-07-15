\# CsvProcessing API



\## Описание

API для загрузки и обработки CSV-файлов с данными измерений.



\## Технологии

\- .NET 9

\- Entity Framework Core

\- SQLite



\## Запуск

```bash

dotnet restore

dotnet ef database update

dotnet run

Методы
POST /api/csv/upload — загрузка CSV

GET /api/csv/results — получение результатов с фильтрацией

GET /api/csv/last-values — последние 10 значений по файлу

Формат CSV
text
Date;ExecutionTime;Value
2025-01-01T10-00-00.000Z;0.5;12.3
Примеры запросов
bash
curl -X POST http://localhost:5173/api/csv/upload -F "file=@test.csv"
curl http://localhost:5173/api/csv/results
curl "http://localhost:5173/api/csv/last-values?fileName=test.csv"
