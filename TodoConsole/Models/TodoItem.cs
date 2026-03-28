using System;

namespace TodoConsole.Models
{
    public enum Priority { None, Low, Medium, High }

    public class TodoItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public bool IsCompleted { get; set; }
        public Priority Priority { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string DueDate { get; set; }

        public TodoItem() { }

        public TodoItem(int id, string title, string description = "", Priority priority = Priority.None, string dueDate = null)
        {
            Id = id;
            Title = title;
            Description = description;
            Priority = priority;
            DueDate = dueDate;
            IsCompleted = false;
            CreatedAt = DateTime.Now;
        }

        public void Complete()
        {
            IsCompleted = true;
            CompletedAt = DateTime.Now;
        }

        public bool IsOverdue =>
            !IsCompleted &&
            !string.IsNullOrEmpty(DueDate) &&
            DateTime.TryParse(DueDate, out var due) &&
            due.Date < DateTime.Today;

        public override string ToString()
        {
            var status = IsCompleted ? "[x]" : "[ ]";
            var priority = Priority != Priority.None ? $" [{Priority}]" : "";
            var due = !string.IsNullOrEmpty(DueDate) ? $" (due: {DueDate})" : "";
            var overdue = IsOverdue ? " OVERDUE" : "";
            return $"{status} {Id,3}. {Title}{priority}{due}{overdue}";
        }
    }
}
