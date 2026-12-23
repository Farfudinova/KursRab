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

}
