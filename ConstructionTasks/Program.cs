using System;
using System.Collections.Generic;
using System.Linq;

namespace ConstructionTasks
{
   public enum StageStatus
    {
        Planned = 0,
        InProgress = 1,
        Done = 2,
        OnHold = 3
    } 

    internal static class Program
    {
        private static void Main()
        {
            Console.WriteLine("Система управления задачами строительной компании");
        }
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
    }

}
