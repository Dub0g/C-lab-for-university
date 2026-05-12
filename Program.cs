using System;
using System.Collections.Generic;
using System.IO;

namespace Lab_1
{
    class Program
    {
        static void Main()
        {
            if (DateTime.Today.DayOfWeek == DayOfWeek.Sunday)
            {
                Console.WriteLine("Сьогодні неділя. Консольне завдання не працює у неділю.");
                return;
            }

            RunCoupleDemo();
        }

        private static void RunCoupleDemo()
        {
            Console.WriteLine("=== Couple lab console demo ===");
            Console.WriteLine("Натисніть Enter для двох випадкових пар, Q або F10 для виходу.");

            var men = new Human[]
            {
                new Student("Ivan"),
                new Botan("Bohdan")
            };

            var women = new Human[]
            {
                new Girl("Oksana"),
                new PrettyGirl("Mariya"),
                new SmartGirl("Natalia")
            };

           while (true)
        {
            ConsoleKeyInfo keyInfo = Console.ReadKey(true);

            if (keyInfo.Key == ConsoleKey.F10 || keyInfo.Key == ConsoleKey.Q)
            {
                break;
            }

            if (keyInfo.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                ShowRandomPair(men, women);
                ShowRandomPair(men, women);
                Console.WriteLine("\nНатисніть Enter для нових пар або Q/F10 для виходу.");
            }
    
        }

        }

        private static void ShowRandomPair(Human[] men, Human[] women)
        {
            var random = new Random();
            Human first = men[random.Next(men.Length)];
            Human second = women[random.Next(women.Length)];

            Console.WriteLine($"Пара: {first.GetType().Name} ({first.Name}) + {second.GetType().Name} ({second.Name})");

            try
            {
                bool result = CoupleProcessor.Couple(first, second, out IHasName? child, out bool firstLikes, out bool secondLikes);
                Console.WriteLine($"  {first.GetType().Name} " + (firstLikes ? "подобається" : "не подобається") + $" {second.GetType().Name}");
                Console.WriteLine($"  {second.GetType().Name} " + (secondLikes ? "подобається" : "не подобається") + $" {first.GetType().Name}");

                if (result && child != null)
                {
                    Console.WriteLine($"  Успіх! Створено об'єкт типу: {child.GetType().Name}");
                    Console.WriteLine($"  Ім'я нового об'єкта: {child.Name}");
                }
                else
                {
                    Console.WriteLine("  Парі не пощастило. Спільний дитячий об'єкт не створено.");
                }
            }
            catch (SameSexMeetingException ex)
            {
                Console.WriteLine($"  Помилка: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  Помилка при обробці пари: {ex.Message}");
            }

            Console.WriteLine();
        }
    }
}
