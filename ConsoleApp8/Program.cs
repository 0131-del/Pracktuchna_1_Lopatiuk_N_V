using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.IO;

namespace StudentManagementSystem
{
    public enum StudentStatus { Active, AcademicLeave, Expelled, Graduated }

    public class GradeJournal
    {
        public Dictionary<string, double> SubjectGrades { get; set; } = new();
        public double CalculateAverage() => SubjectGrades.Count == 0 ? 0 : Math.Round(SubjectGrades.Values.Average(), 2);
    }

    public class Student
    {
        private string _fullName = string.Empty;
        private string _recordBookNumber = "00000000";
        private string _personalEmail = string.Empty;

        public required string Id { get; init; } 

        public string FullName
        {
            get => _fullName;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || value.Length < 5)
                    throw new ArgumentException("ПІБ має бути не порожнім (мін. 5 символів).");
                _fullName = value;
            }
        }

        public DateTime DateOfBirth { get; init; }
        public int Age => DateTime.Now.Year - DateOfBirth.Year - (DateTime.Now.DayOfYear < DateOfBirth.DayOfYear ? 1 : 0);

        public string RecordBookNumber
        {
            get => _recordBookNumber;
            set
            {
                if (!Regex.IsMatch(value, @"^\d{8}$"))
                    throw new ArgumentException("Номер заліковки має містити рівно 8 цифр.");
                _recordBookNumber = value;
            }
        }

        public double AverageGrade { get; private set; }
        public StudentStatus Status { get; set; }
        public DateTime EnrollmentDate { get; init; }
        public string? Notes { get; set; }

        public string PersonalEmail
        {
            get => _personalEmail;
            set
            {
                if (!value.Contains("@") || !value.Contains("."))
                    throw new ArgumentException("Невірний формат Email.");
                _personalEmail = value;
            }
        }

        public GradeJournal Journal { get; set; } = new();

        public void UpdateAverageGrade() => AverageGrade = Journal.CalculateAverage();
        public bool IsExcellent() => AverageGrade >= 90;
        public bool IsFailing() => AverageGrade < 60;

        public void ShowDetailedInfo()
        {
            Console.WriteLine($"[{RecordBookNumber}] {FullName,-20} | Вік: {Age} | Бал: {AverageGrade:F1} | Статус: {Status}");
        }
    }

    // --- КЛАС ГРУПА ---
    public class StudentGroup
    {
        public string GroupName { get; set; } = "New Group";
        private List<Student> _students = new();

        public void AddStudent(Student s) => _students.Add(s);
        public bool RemoveStudent(string rbn) => _students.RemoveAll(s => s.RecordBookNumber == rbn) > 0;
        public List<Student> GetAll() => _students;
        public double AverageGroupGrade => _students.Any() ? _students.Average(s => s.AverageGrade) : 0;

        public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(_students));
        public void Load(string path) { if (File.Exists(path)) _students = JsonSerializer.Deserialize<List<Student>>(File.ReadAllText(path)) ?? new(); }
    }

    // --- ТОЧКА ВХОДУ (ПРОГРАМА) ---
    class Program
    {
        static StudentGroup group = new StudentGroup();

        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            while (true)
            {
                Console.Clear();
                Console.WriteLine($"=== Управління групою: {group.GroupName} (Студентів: {group.GetAll().Count}) ===");
                Console.WriteLine("1. Додати студента");
                Console.WriteLine("2. Видалити за номером заліковки");
                Console.WriteLine("3. Показати всіх (пагінація)");
                Console.WriteLine("4. Пошук");
                Console.WriteLine("5. Статистика групи");
                Console.WriteLine("6. Зберегти у файл");
                Console.WriteLine("7. Завантажити з файлу");
                Console.WriteLine("0. Вихід");
                Console.Write("\nВаш вибір: ");

                switch (Console.ReadLine())
                {
                    case "1": AddStudentDialog(); break;
                    case "2": RemoveStudentDialog(); break;
                    case "3": ShowAllStudents(); break;
                    case "4": SearchDialog(); break;
                    case "5": ShowStats(); break;
                    case "6": group.Save("data.json"); Console.WriteLine("Збережено!"); Console.ReadKey(); break;
                    case "7": group.Load("data.json"); Console.WriteLine("Завантажено!"); Console.ReadKey(); break;
                    case "0": return;
                }
            }
        }

        static void AddStudentDialog()
        {
            try
            { 

                Console.Write("ПІБ: "); string name = Console.ReadLine()!;

                Console.Write("Дата народження (рррр-мм-дд): "); DateTime dob = DateTime.Parse(Console.ReadLine()!);
                Console.Write("Номер заліковки (8 цифр): "); string rbn = Console.ReadLine()!;
                Console.Write("Email: "); string email = Console.ReadLine()!;
                Console.Write("Початковий сер. бал: "); double grade = double.Parse(Console.ReadLine()!);

                var s = new Student { Id = Guid.NewGuid().ToString(), FullName = name, DateOfBirth = dob, RecordBookNumber = rbn, PersonalEmail = email, EnrollmentDate = DateTime.Now, Status = StudentStatus.Active };
                s.Journal.SubjectGrades["Загальний"] = grade;
                s.UpdateAverageGrade();
                group.AddStudent(s);
                Console.WriteLine("Успішно додано!");
            }
            catch (Exception ex) { Console.WriteLine($"Помилка: {ex.Message}"); }
            Console.ReadKey();
        }

        static void ShowAllStudents()
        {
            var all = group.GetAll();
            int pageSize = 10;
            for (int i = 0; i < all.Count; i += pageSize)
            {
                Console.Clear();
                Console.WriteLine($"Сторінка {(i / pageSize) + 1}");
                foreach (var s in all.Skip(i).Take(pageSize)) s.ShowDetailedInfo();
                Console.WriteLine("\nНатисніть будь-яку клавішу для наступної сторінки...");
                Console.ReadKey();
            }
        }

        static void RemoveStudentDialog()
        {
            Console.Write("Введіть номер заліковки для видалення: ");
            string rbn = Console.ReadLine()!;
            if (group.RemoveStudent(rbn)) Console.WriteLine("Студента видалено.");
            else Console.WriteLine("Не знайдено.");
            Console.ReadKey();
        }

        static void SearchDialog()
        {
            Console.Write("Введіть ПІБ або номер заліковки: ");
            string query = Console.ReadLine()!.ToLower();
            var results = group.GetAll().Where(s => s.FullName.ToLower().Contains(query) || s.RecordBookNumber.Contains(query));
            foreach (var r in results) r.ShowDetailedInfo();
            Console.ReadKey();
        }

        static void ShowStats()
        {
            var all = group.GetAll();
            if (!all.Any()) return;
            Console.WriteLine($"Середній бал групи: {group.AverageGroupGrade:F2}");
            Console.WriteLine($"Відмінників: {all.Count(s => s.IsExcellent())}");
            Console.WriteLine($"Мають заборгованість (<60): {all.Count(s => s.IsFailing())}");
            Console.ReadKey();
        }
    }
}