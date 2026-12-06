using System;
using System.Linq;

namespace AirplaneManager.Models
{
    public abstract class Person
    {
        private int _id;
        private string _firstName = string.Empty;
        private string _lastName = string.Empty;
        private int _age;
        private string _passport = string.Empty;

        public int Id
        {
            get => _id;
            set => _id = value;
        }

        public string FirstName
        {
            get => _firstName;
            set => _firstName = ValidateName(value, "Имя не может быть пустым.", "Имя");
        }

        public string LastName
        {
            get => _lastName;
            set => _lastName = ValidateName(value, "Фамилия не может быть пустой.", "Фамилия");
        }

        // Проверка допустимости имени или фамилии: минимум 2 буквы кириллицы или латиницы
        public static bool IsValidPersonName(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            string trimmed = value.Trim();
            if (trimmed.Length < 2)
                return false;

            foreach (char ch in trimmed)
            {
                if (!IsCyrillicOrLatinLetter(ch))
                    return false;
            }

            return true;
        }

        private static bool IsCyrillicOrLatinLetter(char ch) =>
            (ch >= 'А' && ch <= 'Я') ||
            (ch >= 'а' && ch <= 'я') ||
            ch == 'Ё' || ch == 'ё' ||
            (ch >= 'A' && ch <= 'Z') ||
            (ch >= 'a' && ch <= 'z');

        private static string ValidateName(string? value, string emptyMessage, string fieldTitle)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException(emptyMessage);

            string trimmed = value.Trim();
            if (trimmed.Length < 2)
                throw new ArgumentException($"{fieldTitle}: минимальная длина — 2 буквы.");

            foreach (char ch in trimmed)
            {
                if (!IsCyrillicOrLatinLetter(ch))
                    throw new ArgumentException($"{fieldTitle}: допускаются только буквы кириллицы или латиницы.");
            }

            return trimmed;
        }

        public int Age
        {
            get => _age;
            set
            {
                if (value < 0 || value > 120)
                    throw new ArgumentOutOfRangeException(nameof(value), "Возраст должен быть в диапазоне от 0 до 120 лет.");
                _age = value;
            }
        }

        public string Passport
        {
            get => _passport;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Номер паспорта не может быть пустым.");

                string trimmed = value.Trim();

                // Проверяем формат через простую маску: 4 цифры + пробел + 6 цифр
                if (trimmed.Length != 11 || trimmed[4] != ' ' || !long.TryParse(trimmed.Replace(" ", ""), out _))
                    throw new ArgumentException("Паспорт должен быть в формате: 1234 567890 (4 цифры, пробел, 6 цифр).");

                _passport = trimmed;
            }
        }

        protected Person() { }

        protected Person(int id, string firstName, string lastName, int age, string passport)
        {
            Id = id;
            FirstName = firstName;
            LastName = lastName;
            Age = age;
            Passport = passport;
        }

        protected Person(string firstName, string lastName, int age, string passport)
            : this(0, firstName, lastName, age, passport) { }
    }
}