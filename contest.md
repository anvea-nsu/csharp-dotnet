# Конкурс стратегий

## Формат сдачи

- Отдельный C#-проект (`.csproj`, **.NET 10**, актуальная LTS).
- **Один класс**, реализующий `ISkipStrategy`.
- **Без внешних NuGet-зависимостей**, чтобы все присланные решения собирались и запускались общим раннером одинаково.

## Оценка

- Результат — среднее удовольствие по **1000 итерациям** (семестрам).
- 1000 итераций должны проходить **быстрее 10 минут**.
- Таймаута на выполнение `DecideDay` нет.

## Интерфейс

```csharp
public enum Subject
{
    Calculus,           // Матанализ
    LinearAlgebra,      // Линейная алгебра
    DiscreteMath,       // Дискретная математика
    Programming,        // Программирование
    Physics,            // Физика
    English             // Английский язык
}

public interface ISkipStrategy
{
    string Name { get; }

    /// <summary>
    /// Решение на день: для каждого предмета — идти на пару (true) или прогулять (false).
    /// Вызывается один раз в начале каждого дня, до того как станут известны сегодняшние исходы.
    /// </summary>
    bool[] DecideDay(int day, IReadOnlyStudentHistory history);
}

public interface IReadOnlyStudentHistory
{
    /// <summary>Был ли студент на паре по предмету в указанный день.</summary>
    bool Attended(int day, Subject subject);

    /// <summary>
    /// Спросили ли по предмету в указанный день — известно только если Attended(day, subject) == true.
    /// Если информации еще нет то null
    /// </summary>
    bool? WasAsked(int day, Subject subject);
}
```
