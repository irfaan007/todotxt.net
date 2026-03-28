using System;
using System.Linq;
using TodoConsole.Models;
using TodoConsole.Services;

namespace TodoConsole
{
    class Program
    {
        static readonly TodoService _service = new TodoService();

        static void Main(string[] args)
        {
            Console.WriteLine("=== Todo App ===");
            Console.WriteLine("Type 'help' for available commands.\n");

            while (true)
            {
                Console.Write("> ");
                var input = Console.ReadLine()?.Trim();
                if (string.IsNullOrEmpty(input)) continue;

                var parts = input.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                var command = parts[0].ToLower();
                var rest = parts.Length > 1 ? parts[1] : "";

                try
                {
                    switch (command)
                    {
                        case "add":    CmdAdd(rest); break;
                        case "list":   CmdList(rest); break;
                        case "done":   CmdDone(rest); break;
                        case "undone": CmdUndone(rest); break;
                        case "delete": CmdDelete(rest); break;
                        case "update": CmdUpdate(rest); break;
                        case "show":   CmdShow(rest); break;
                        case "clear":  CmdClear(); break;
                        case "help":   PrintHelp(); break;
                        case "exit":
                        case "quit":   return;
                        default:
                            Console.WriteLine($"Unknown command '{command}'. Type 'help' for usage.");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }

                Console.WriteLine();
            }
        }

        static void CmdAdd(string args)
        {
            // Usage: add <title> [--desc <description>] [--priority low|medium|high] [--due yyyy-mm-dd]
            var title = ParseFlag(ref args, null, out _) ? "" : ExtractValue(ref args);
            var desc = ParseFlag(ref args, "--desc", out var descVal) ? descVal : "";
            var priorityStr = ParseFlag(ref args, "--priority", out var priVal) ? priVal : "";
            var due = ParseFlag(ref args, "--due", out var dueVal) ? dueVal : null;

            if (string.IsNullOrWhiteSpace(title))
                title = args.Trim();

            if (string.IsNullOrWhiteSpace(title))
            {
                Console.WriteLine("Usage: add <title> [--desc <text>] [--priority low|medium|high] [--due yyyy-mm-dd]");
                return;
            }

            var priority = ParsePriority(priorityStr);
            var item = _service.Add(title, desc, priority, due);
            Console.WriteLine($"Added: {item}");
        }

        static void CmdList(string filter)
        {
            var items = filter?.ToLower() switch
            {
                "done" or "completed" => _service.GetCompleted(),
                "overdue"             => _service.GetOverdue(),
                "pending" or ""       => _service.GetPending(),
                "all"                 => _service.GetAll(),
                _                     => _service.GetAll()
            };

            if (!items.Any())
            {
                Console.WriteLine("No tasks found.");
                return;
            }

            Console.WriteLine($"{"Status",-5} {"#",-4} {"Title",-35} {"Priority",-10} {"Due Date",-12}");
            Console.WriteLine(new string('-', 70));
            foreach (var t in items)
            {
                var status = t.IsCompleted ? "[x]" : t.IsOverdue ? "[!]" : "[ ]";
                var priority = t.Priority != Priority.None ? t.Priority.ToString() : "-";
                var due = t.DueDate ?? "-";
                Console.WriteLine($"{status,-5} {t.Id,-4} {Truncate(t.Title, 35),-35} {priority,-10} {due,-12}");
            }
            Console.WriteLine($"\n{items.Count} task(s).");
        }

        static void CmdDone(string args)
        {
            if (!int.TryParse(args.Trim(), out int id))
            {
                Console.WriteLine("Usage: done <id>");
                return;
            }
            Console.WriteLine(_service.Complete(id) ? $"Task {id} marked as done." : $"Task {id} not found.");
        }

        static void CmdUndone(string args)
        {
            if (!int.TryParse(args.Trim(), out int id))
            {
                Console.WriteLine("Usage: undone <id>");
                return;
            }
            Console.WriteLine(_service.Uncomplete(id) ? $"Task {id} marked as pending." : $"Task {id} not found or not completed.");
        }

        static void CmdDelete(string args)
        {
            if (!int.TryParse(args.Trim(), out int id))
            {
                Console.WriteLine("Usage: delete <id>");
                return;
            }
            Console.WriteLine(_service.Delete(id) ? $"Task {id} deleted." : $"Task {id} not found.");
        }

        static void CmdUpdate(string args)
        {
            // Usage: update <id> [--title <text>] [--desc <text>] [--priority low|medium|high] [--due yyyy-mm-dd]
            var idStr = ExtractValue(ref args);
            if (!int.TryParse(idStr, out int id))
            {
                Console.WriteLine("Usage: update <id> [--title <text>] [--desc <text>] [--priority low|medium|high] [--due yyyy-mm-dd]");
                return;
            }

            string newTitle = ParseFlag(ref args, "--title", out var tv) ? tv : null;
            string newDesc = ParseFlag(ref args, "--desc", out var dv) ? dv : null;
            Priority? newPriority = ParseFlag(ref args, "--priority", out var pv) ? ParsePriority(pv) : (Priority?)null;
            string newDue = ParseFlag(ref args, "--due", out var duv) ? duv : null;

            if (_service.Update(id, newTitle, newDesc, newPriority, newDue))
                Console.WriteLine($"Task {id} updated.");
            else
                Console.WriteLine($"Task {id} not found.");
        }

        static void CmdShow(string args)
        {
            if (!int.TryParse(args.Trim(), out int id))
            {
                Console.WriteLine("Usage: show <id>");
                return;
            }
            var item = _service.GetById(id);
            if (item == null) { Console.WriteLine($"Task {id} not found."); return; }

            Console.WriteLine($"ID:          {item.Id}");
            Console.WriteLine($"Title:       {item.Title}");
            Console.WriteLine($"Description: {(string.IsNullOrEmpty(item.Description) ? "-" : item.Description)}");
            Console.WriteLine($"Status:      {(item.IsCompleted ? "Completed" : item.IsOverdue ? "Overdue" : "Pending")}");
            Console.WriteLine($"Priority:    {item.Priority}");
            Console.WriteLine($"Due Date:    {item.DueDate ?? "-"}");
            Console.WriteLine($"Created:     {item.CreatedAt:yyyy-MM-dd HH:mm}");
            if (item.CompletedAt.HasValue)
                Console.WriteLine($"Completed:   {item.CompletedAt:yyyy-MM-dd HH:mm}");
        }

        static void CmdClear()
        {
            var completed = _service.GetCompleted().Count;
            if (completed == 0) { Console.WriteLine("No completed tasks to clear."); return; }
            Console.Write($"Delete {completed} completed task(s)? (y/n) ");
            if (Console.ReadLine()?.Trim().ToLower() == "y")
            {
                _service.DeleteCompleted();
                Console.WriteLine("Cleared completed tasks.");
            }
        }

        static void PrintHelp()
        {
            Console.WriteLine(@"Commands:
  add <title> [--desc <text>] [--priority low|medium|high] [--due yyyy-mm-dd]
                         Add a new task
  list [all|pending|done|overdue]
                         List tasks (default: pending)
  show <id>              Show task details
  done <id>              Mark task as completed
  undone <id>            Mark task as pending
  update <id> [--title <text>] [--desc <text>] [--priority ...] [--due ...]
                         Update a task
  delete <id>            Delete a task
  clear                  Delete all completed tasks
  help                   Show this help
  exit / quit            Exit the application");
        }

        // --- Helpers ---

        static string ExtractValue(ref string args)
        {
            args = args.TrimStart();
            var end = args.IndexOf(' ');
            if (end < 0) { var val = args; args = ""; return val; }
            var result = args[..end];
            args = args[end..].TrimStart();
            return result;
        }

        static bool ParseFlag(ref string args, string flag, out string value)
        {
            value = "";
            if (flag == null) return false;
            var idx = args.IndexOf(flag, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return false;

            var after = args[(idx + flag.Length)..].TrimStart();
            // Value ends at next '--' or end of string
            var nextFlag = after.IndexOf(" --", StringComparison.Ordinal);
            value = nextFlag >= 0 ? after[..nextFlag].Trim() : after.Trim();
            args = args[..idx].Trim() + (nextFlag >= 0 ? " " + after[nextFlag..].Trim() : "");
            return true;
        }

        static Priority ParsePriority(string s) => s?.ToLower() switch
        {
            "low"    => Priority.Low,
            "medium" => Priority.Medium,
            "high"   => Priority.High,
            _        => Priority.None
        };

        static string Truncate(string s, int max) =>
            s.Length <= max ? s : s[..(max - 3)] + "...";
    }
}
