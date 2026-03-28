using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TodoConsole.Models;

namespace TodoConsole.Services
{
    public class TodoService
    {
        private readonly string _filePath;
        private List<TodoItem> _todos;
        private int _nextId;

        public TodoService(string filePath = "todos.json")
        {
            _filePath = filePath;
            _todos = new List<TodoItem>();
            Load();
        }

        public IReadOnlyList<TodoItem> GetAll() => _todos.AsReadOnly();

        public IReadOnlyList<TodoItem> GetPending() =>
            _todos.Where(t => !t.IsCompleted).ToList().AsReadOnly();

        public IReadOnlyList<TodoItem> GetCompleted() =>
            _todos.Where(t => t.IsCompleted).ToList().AsReadOnly();

        public IReadOnlyList<TodoItem> GetOverdue() =>
            _todos.Where(t => t.IsOverdue).ToList().AsReadOnly();

        public TodoItem GetById(int id) =>
            _todos.FirstOrDefault(t => t.Id == id);

        public TodoItem Add(string title, string description = "", Priority priority = Priority.None, string dueDate = null)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Title cannot be empty.");

            var item = new TodoItem(_nextId++, title.Trim(), description?.Trim() ?? "", priority, dueDate);
            _todos.Add(item);
            Save();
            return item;
        }

        public bool Complete(int id)
        {
            var item = GetById(id);
            if (item == null) return false;
            item.Complete();
            Save();
            return true;
        }

        public bool Uncomplete(int id)
        {
            var item = GetById(id);
            if (item == null || !item.IsCompleted) return false;
            item.IsCompleted = false;
            item.CompletedAt = null;
            Save();
            return true;
        }

        public bool Delete(int id)
        {
            var item = GetById(id);
            if (item == null) return false;
            _todos.Remove(item);
            Save();
            return true;
        }

        public bool Update(int id, string title = null, string description = null, Priority? priority = null, string dueDate = null)
        {
            var item = GetById(id);
            if (item == null) return false;

            if (title != null) item.Title = title.Trim();
            if (description != null) item.Description = description.Trim();
            if (priority.HasValue) item.Priority = priority.Value;
            if (dueDate != null) item.DueDate = dueDate;

            Save();
            return true;
        }

        public void DeleteCompleted()
        {
            _todos.RemoveAll(t => t.IsCompleted);
            Save();
        }

        private void Load()
        {
            if (!File.Exists(_filePath))
            {
                _nextId = 1;
                return;
            }

            try
            {
                var json = File.ReadAllText(_filePath);
                var data = JsonSerializer.Deserialize<SaveData>(json);
                _todos = data?.Items ?? new List<TodoItem>();
                _nextId = data?.NextId ?? (_todos.Count > 0 ? _todos.Max(t => t.Id) + 1 : 1);
            }
            catch
            {
                _todos = new List<TodoItem>();
                _nextId = 1;
            }
        }

        private void Save()
        {
            var data = new SaveData { Items = _todos, NextId = _nextId };
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_filePath, json);
        }

        private class SaveData
        {
            public List<TodoItem> Items { get; set; }
            public int NextId { get; set; }
        }
    }
}
