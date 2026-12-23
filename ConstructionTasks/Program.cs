using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Globalization;

namespace ConstructionTasks
{
   public enum StageStatus
    {
        Planned = 0,
        InProgress = 1,
        Done = 2,
        OnHold = 3
    } 

    public class Employee
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
    }

    public class Stage
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? ResponsibleId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public StageStatus Status { get; set; } = StageStatus.Planned;
        public DateTime? CompletedAt { get; set; }
        public bool IsOverdue => Status != StageStatus.Done && DateTime.Today > DueDate.Date;
    }

    public class Project
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime Deadline { get; set; }
        public List<Stage> Stages { get; set; } = new();
        public bool IsOverdue => DateTime.Today > Deadline.Date && Stages.Any(s => s.Status != StageStatus.Done);
         public int ProgressPercent => Stages.Count == 0 ? 0 : (int)Math.Round(100.0 * Stages.Count(s => s.Status == StageStatus.Done) / Stages.Count);
    }

    public class AppData
    {
        public List<Employee> Employees { get; set; } = new();
        public List<Project> Projects { get; set; } = new();
        public int NextEmployeeId { get; set; } = 1;
        public int NextProjectId { get; set; } = 1;
        public int NextStageId { get; set; } = 1;
    }

    public class TaskService
    {
        private readonly AppData _data;

        public TaskService(AppData data) => _data = data;

        public IReadOnlyList<Project> Projects => _data.Projects;
        public IReadOnlyList<Employee> Employees => _data.Employees;

        public Employee AddEmployee(string fullName, string position)
        {
            var employee = new Employee
            {
                Id = _data.NextEmployeeId++,
                FullName = fullName,
                Position = position
            };
            _data.Employees.Add(employee);
            return employee;
        }

        public Project CreateProject(string name, string description, DateTime startDate, DateTime deadline)
        {
            if (deadline < startDate)
                throw new InvalidOperationException("Срок проекта не может быть раньше даты начала.");

            var project = new Project
            {
                Id = _data.NextProjectId++,
                Name = name,
                Description = description,
                StartDate = startDate,
                Deadline = deadline
            };
            _data.Projects.Add(project);
            return project;
        }

        public Project GetProject(int projectId) =>
            _data.Projects.FirstOrDefault(p => p.Id == projectId)
            ?? throw new InvalidOperationException($"Проект с ID {projectId} не найден.");

        public Stage AddStage(int projectId, string title, DateTime startDate,
                              DateTime dueDate, int? responsibleId)
        {
            var project = GetProject(projectId);

            if (dueDate < startDate)
                throw new InvalidOperationException("Срок этапа не может быть раньше даты начала.");

            if (responsibleId.HasValue && _data.Employees.All(e => e.Id != responsibleId.Value))
                throw new InvalidOperationException($"Сотрудник с ID {responsibleId} не найден.");

            var stage = new Stage
            {
                Id = _data.NextStageId++,
                Title = title,
                StartDate = startDate,
                DueDate = dueDate,
                ResponsibleId = responsibleId
            };
            project.Stages.Add(stage);
            return stage;
        }

        public Stage GetStage(int projectId, int stageId)
        {
            var project = GetProject(projectId);
            return project.Stages.FirstOrDefault(s => s.Id == stageId)
                ?? throw new InvalidOperationException(
                    $"Этап с ID {stageId} не найден в проекте «{project.Name}».");
        }

        public void AssignResponsible(int projectId, int stageId, int employeeId)
        {
            if (_data.Employees.All(e => e.Id != employeeId))
                throw new InvalidOperationException($"Сотрудник с ID {employeeId} не найден.");

            var stage = GetStage(projectId, stageId);
            stage.ResponsibleId = employeeId;
        }

        public void ChangeStatus(int projectId, int stageId, StageStatus status)
        {
            var stage = GetStage(projectId, stageId);
            stage.Status = status;
            stage.CompletedAt = status == StageStatus.Done ? DateTime.Today : null;
        }

        public static string StatusName(StageStatus status) => status switch
        {
            StageStatus.Planned => "Запланирован",
            StageStatus.InProgress => "В работе",
            StageStatus.Done => "Завершён",
            StageStatus.OnHold => "Приостановлен",
            _ => status.ToString()
        };

        public string GetEmployeeName(int? employeeId)
        {
            if (!employeeId.HasValue)
                return "не назначен";

            var employee = _data.Employees.FirstOrDefault(e => e.Id == employeeId.Value);
            return employee == null
                ? $"(ID {employeeId})"
                : $"{employee.FullName} ({employee.Position})";
        }

        public List<(Project Project, Stage Stage)> GetOverdueStages() =>
            (from p in _data.Projects
             from s in p.Stages
             where s.IsOverdue
             orderby s.DueDate
             select (p, s)).ToList();

        public string BuildOverdueReport()
        {
            var overdue = GetOverdueStages();
            var sb = new StringBuilder();

            sb.AppendLine();
            sb.AppendLine($"=== ПРОСРОЧЕННЫЕ РАБОТЫ на {DateTime.Today:dd.MM.yyyy} ===");

            if (overdue.Count == 0)
            {
                sb.AppendLine("Просроченных этапов нет.");
                return sb.ToString();
            }

            sb.AppendLine($"Найдено просроченных этапов: {overdue.Count}");
            sb.AppendLine();

            foreach (var (project, stage) in overdue)
            {
                var days = (DateTime.Today - stage.DueDate.Date).Days;
                sb.AppendLine($"Проект «{project.Name}» (ID {project.Id})");
                sb.AppendLine($"  Этап #{stage.Id}: {stage.Title}");
                sb.AppendLine($"  Срок: {stage.DueDate:dd.MM.yyyy} — просрочено на {days} дн.");
                sb.AppendLine($"  Статус: {StatusName(stage.Status)}");
                sb.AppendLine($"  Ответственный: {GetEmployeeName(stage.ResponsibleId)}");
                sb.AppendLine();
            }

            var overdueProjects = _data.Projects.Where(p => p.IsOverdue).ToList();
            if (overdueProjects.Count > 0)
            {
                sb.AppendLine("Проекты с истёкшим сроком:");
                foreach (var p in overdueProjects)
                    sb.AppendLine($"  - «{p.Name}»: срок {p.Deadline:dd.MM.yyyy}, готовность {p.ProgressPercent}%");
            }

            return sb.ToString();
        }

        public string BuildReport()
        {
            var sb = new StringBuilder();
            var projects = _data.Projects;
            var stages = projects.SelectMany(p => p.Stages).ToList();

            sb.AppendLine();
            sb.AppendLine("==========================================================");
            sb.AppendLine($"ОТЧЁТ О ХОДЕ ВЫПОЛНЕНИЯ ПРОЕКТОВ на {DateTime.Today:dd.MM.yyyy}");
            sb.AppendLine("==========================================================");
            sb.AppendLine($"Проектов: {projects.Count} | Этапов: {stages.Count} | " +
                          $"Завершено: {stages.Count(s => s.Status == StageStatus.Done)} | " +
                          $"Просрочено: {stages.Count(s => s.IsOverdue)}");
            sb.AppendLine();

            if (projects.Count == 0)
            {
                sb.AppendLine("Проектов пока нет.");
                return sb.ToString();
            }

            foreach (var project in projects)
            {
                var done = project.Stages.Count(s => s.Status == StageStatus.Done);
                var overdue = project.Stages.Count(s => s.IsOverdue);
                var statusText = project.IsOverdue ? "ПРОСРОЧЕН" : "в графике";

                sb.AppendLine($"Проект #{project.Id}: «{project.Name}»");
                sb.AppendLine($"  Период: {project.StartDate:dd.MM.yyyy} — {project.Deadline:dd.MM.yyyy}");
                sb.AppendLine($"  Прогресс: {project.ProgressPercent}% ({done} из {project.Stages.Count} этапов)");
                sb.AppendLine($"  Состояние: {statusText}, просроченных этапов: {overdue}");

                if (project.Stages.Count == 0)
                {
                    sb.AppendLine("  Этапы не добавлены.");
                    sb.AppendLine();
                    continue;
                }

                sb.AppendLine("  Этапы:");
                foreach (var stage in project.Stages)
                {
                    var mark = stage.IsOverdue ? " [ПРОСРОЧЕН]" : string.Empty;
                    sb.AppendLine($"    #{stage.Id} {stage.Title}");
                    sb.AppendLine($"       Срок: {stage.StartDate:dd.MM.yyyy} — {stage.DueDate:dd.MM.yyyy}" +
                                  $" | Статус: {StatusName(stage.Status)}{mark}");
                    sb.AppendLine($"       Ответственный: {GetEmployeeName(stage.ResponsibleId)}");
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }
    }

    internal static class Program
    {
        private static AppData _data = new();
        private static TaskService _service = null!;

        private static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            _data = new AppData();
            _service = new TaskService(_data);

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("=== Система управления задачами строительной компании ===");
                Console.WriteLine("1. Создать проект");
                Console.WriteLine("2. Добавить этап работ");
                Console.WriteLine("3. Назначить ответственного сотрудника");
                Console.WriteLine("4. Изменить статус этапа");
                Console.WriteLine("5. Показать проекты и этапы");
                Console.WriteLine("6. Просроченные работы");
                Console.WriteLine("7. Отчёт о ходе выполнения проектов");
                Console.WriteLine("8. Добавить сотрудника");
                Console.WriteLine("9. Список сотрудников");
                Console.WriteLine("0. Выход");
                Console.Write("Выберите пункт: ");

                switch (Console.ReadLine()?.Trim())
                {
                    case "1": CreateProject(); break;
                    case "2": AddStage(); break;
                    case "3": AssignResponsible(); break;
                    case "4": ChangeStatus(); break;
                    case "5": ShowProjects(); break;
                    case "6": Console.WriteLine(_service.BuildOverdueReport()); break;
                    case "7": Console.WriteLine(_service.BuildReport()); break;
                    case "8": AddEmployee(); break;
                    case "9": ShowEmployees(); break;
                    case "0":
                        Console.WriteLine("Выход.");
                        return;
                    default:
                        Console.WriteLine("Неизвестный пункт меню.");
                        break;
                }
            }
        }

        private static void AddEmployee()
        {
            var name = ReadString("ФИО сотрудника: ");
            var position = ReadString("Должность: ");
            var employee = _service.AddEmployee(name, position);
            Console.WriteLine($"Сотрудник добавлен: #{employee.Id} {employee.FullName} — {employee.Position}");
        }

        private static void ShowEmployees()
        {
            if (_service.Employees.Count == 0)
            {
                Console.WriteLine("Сотрудников пока нет.");
                return;
            }

            Console.WriteLine("Сотрудники:");
            foreach (var e in _service.Employees)
                Console.WriteLine($"  #{e.Id} {e.FullName} — {e.Position}");
        }

        private static void CreateProject()
        {
            try
            {
                var name = ReadString("Название проекта: ");
                var description = ReadString("Описание (можно пусто): ", allowEmpty: true);
                var start = ReadDate("Дата начала");
                var deadline = ReadDate("Срок завершения");

                var project = _service.CreateProject(name, description, start, deadline);
                Console.WriteLine($"Проект создан: #{project.Id} «{project.Name}».");
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }
    
        private static void AddStage()
        {
            try
            {
                if (_service.Projects.Count == 0)
                {
                    Console.WriteLine("Сначала создайте проект.");
                    return;
                }

                PrintProjectsShort();
                var projectId = ReadInt("ID проекта: ");

                var title = ReadString("Название этапа: ");
                var start = ReadDate("Дата начала этапа");
                var due = ReadDate("Срок выполнения этапа");

                int? responsibleId = null;
                if (_service.Employees.Count > 0)
                {
                    PrintEmployeesShort();
                    var employeeId = ReadInt("ID ответственного (0 — назначить позже): ");
                    if (employeeId != 0)
                        responsibleId = employeeId;
                }

                var stage = _service.AddStage(projectId, title, start, due, responsibleId);
                Console.WriteLine($"Этап #{stage.Id} «{stage.Title}» добавлен в проект.");
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        private static void AssignResponsible()
        {
            try
            {
                if (_service.Projects.Count == 0 || _service.Employees.Count == 0)
                {
                    Console.WriteLine("Нужны хотя бы один проект и один сотрудник.");
                    return;
                }

                PrintProjectsShort();
                var projectId = ReadInt("ID проекта: ");
                var project = _service.GetProject(projectId);

                if (project.Stages.Count == 0)
                {
                    Console.WriteLine("В проекте нет этапов.");
                    return;
                }

                foreach (var s in project.Stages)
                    Console.WriteLine($"  #{s.Id} {s.Title} — {TaskService.StatusName(s.Status)} | " +
                                      $"ответственный: {_service.GetEmployeeName(s.ResponsibleId)}");

                var stageId = ReadInt("ID этапа: ");

                PrintEmployeesShort();
                var employeeId = ReadInt("ID сотрудника: ");

                _service.AssignResponsible(projectId, stageId, employeeId);
                Console.WriteLine("Ответственный назначен.");
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        private static void ChangeStatus()
        {
            try
            {
                if (_service.Projects.Count == 0)
                {
                    Console.WriteLine("Проектов пока нет.");
                    return;
                }

                PrintProjectsShort();
                var projectId = ReadInt("ID проекта: ");
                var project = _service.GetProject(projectId);

                if (project.Stages.Count == 0)
                {
                    Console.WriteLine("В проекте нет этапов.");
                    return;
                }

                foreach (var s in project.Stages)
                    Console.WriteLine($"  #{s.Id} {s.Title} — {TaskService.StatusName(s.Status)} | " +
                                      $"срок {s.DueDate:dd.MM.yyyy}");

                var stageId = ReadInt("ID этапа: ");

                Console.WriteLine("Новый статус:");
                Console.WriteLine("  1 — Запланирован");
                Console.WriteLine("  2 — В работе");
                Console.WriteLine("  3 — Завершён");
                Console.WriteLine("  4 — Приостановлен");
                var choice = ReadInt("Выберите статус: ");

                var status = choice switch
                {
                    1 => StageStatus.Planned,
                    2 => StageStatus.InProgress,
                    3 => StageStatus.Done,
                    4 => StageStatus.OnHold,
                    _ => throw new InvalidOperationException("Неверный номер статуса.")
                };

                _service.ChangeStatus(projectId, stageId, status);
                Console.WriteLine($"Статус этапа изменён на «{TaskService.StatusName(status)}».");
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        private static void ShowProjects()
        {
            if (_service.Projects.Count == 0)
            {
                Console.WriteLine("Проектов пока нет.");
                return;
            }

            foreach (var p in _service.Projects)
            {
                var status = p.IsOverdue ? "ПРОСРОЧЕН" : "в графике";
                Console.WriteLine();
                Console.WriteLine($"Проект #{p.Id} «{p.Name}» — {status}");
                Console.WriteLine($"  Описание: {(string.IsNullOrWhiteSpace(p.Description) ? "—" : p.Description)}");
                Console.WriteLine($"  Период: {p.StartDate:dd.MM.yyyy} — {p.Deadline:dd.MM.yyyy}");
                Console.WriteLine($"  Прогресс: {p.ProgressPercent}%");

                if (p.Stages.Count == 0)
                {
                    Console.WriteLine("  Этапы не добавлены.");
                    continue;
                }

                foreach (var s in p.Stages)
                {
                    var mark = s.IsOverdue ? " [ПРОСРОЧЕН]" : string.Empty;
                    Console.WriteLine($"    #{s.Id} {s.Title} — {TaskService.StatusName(s.Status)}{mark}");
                    Console.WriteLine($"       Срок: {s.StartDate:dd.MM.yyyy} — {s.DueDate:dd.MM.yyyy}; " +
                                      $"ответственный: {_service.GetEmployeeName(s.ResponsibleId)}");
                }
            }
        }


        private static string ReadString(string prompt, bool allowEmpty = false)
            {
                while (true)
                {
                    Console.Write(prompt);
                    var value = Console.ReadLine()?.Trim() ?? string.Empty;
                    if (allowEmpty || value.Length > 0)
                        return value;
                    Console.WriteLine("Значение не может быть пустым.");
                }
            }

            private static int ReadInt(string prompt)
            {
                while (true)
                {
                    Console.Write(prompt);
                    if (int.TryParse(Console.ReadLine(), out var value))
                        return value;
                    Console.WriteLine("Введите целое число.");
                }
            }

            private static DateTime ReadDate(string prompt)
            {
                while (true)
                {
                    Console.Write($"{prompt} (дд.мм.гггг): ");
                    var input = Console.ReadLine()?.Trim();
                    if (DateTime.TryParseExact(input, "dd.MM.yyyy", CultureInfo.InvariantCulture,
                            DateTimeStyles.None, out var date))
                        return date.Date;

                    Console.WriteLine("Неверный формат даты. Пример: 31.12.2025");
                }
            }
         private static void PrintProjectsShort()
        {
            Console.WriteLine("Проекты:");
            foreach (var p in _service.Projects)
                Console.WriteLine($"  #{p.Id} {p.Name} (срок {p.Deadline:dd.MM.yyyy}, этапов: {p.Stages.Count})");
        }

        private static void PrintEmployeesShort()
        {
            Console.WriteLine("Сотрудники:");
            foreach (var e in _service.Employees)
                Console.WriteLine($"  #{e.Id} {e.FullName} — {e.Position}");
        }

    }

}
