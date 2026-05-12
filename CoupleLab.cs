using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Lab_1
{
    public enum Gender
    {
        Male,
        Female
    }

    public interface IHasName
    {
        string Name { get; }
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
    public class CoupleAttribute : Attribute
    {
        public string Pair { get; init; } = string.Empty;
        public double Probability { get; init; }
        public string ChildType { get; init; } = string.Empty;
    }

    public abstract class Human : IHasName
    {
        protected Human(string name, Gender gender)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Gender = gender;
        }

        public string Name { get; init; }
        public Gender Gender { get; init; }

        public override string ToString()
        {
            return $"{GetType().Name}: {Name}";
        }

        public IHasName CreateChildName()
        {
            return new ChildName($"ChildOf{GetType().Name}_{Name}");
        }
    }

    public sealed class ChildName : IHasName
    {
        public ChildName(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    public sealed class SameSexMeetingException : Exception
    {
        public SameSexMeetingException(string message)
            : base(message)
        {
        }
    }

    public static class CoupleProcessor
    {
        private static readonly Random Random = new();

        public static bool Couple(Human first, Human second, out IHasName? child, out bool firstLikes, out bool secondLikes)
        {
            if (first == null)
                throw new ArgumentNullException(nameof(first));

            if (second == null)
                throw new ArgumentNullException(nameof(second));

            if (first.Gender == second.Gender)
                throw new SameSexMeetingException($"Two people of the same sex cannot meet: {first.Name} and {second.Name}.");

            firstLikes = DecideLikes(first, second);
            secondLikes = DecideLikes(second, first);
            child = null;

            if (!firstLikes || !secondLikes)
                return false;

            IHasName nameSource = ObtainNameFromOtherPerson(second);
            string childName = nameSource.Name;
            child = CreateChildByFirstPersonAttribute(first, second, childName);
            AttachPatronymicIfAvailable(child, first);
            return true;
        }

        private static IEnumerator<CoupleAttribute> GetCoupleAttributesEnumerator(Type type)
        {
            var attributes = type.GetCustomAttributes(typeof(CoupleAttribute), inherit: false)
                .Cast<CoupleAttribute>()
                .ToList();

            return attributes.GetEnumerator();
        }

        private static CoupleAttribute? FindMatchingCoupleAttribute(Human source, Human target)
        {
            using IEnumerator<CoupleAttribute> enumerator = GetCoupleAttributesEnumerator(source.GetType());
            while (enumerator.MoveNext())
            {
                CoupleAttribute? attribute = enumerator.Current;
                if (attribute != null && string.Equals(attribute.Pair, target.GetType().Name, StringComparison.CurrentCultureIgnoreCase))
                    return attribute;
            }

            return null;
        }

        private static bool DecideLikes(Human source, Human target)
        {
            var attribute = FindMatchingCoupleAttribute(source, target);
            if (attribute == null)
                return false;

            double roll = Random.NextDouble();
            return roll < attribute.Probability;
        }

        private static IHasName ObtainNameFromOtherPerson(Human other)
        {
            MethodInfo[] methods = other.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            foreach (MethodInfo method in methods)
            {
                if (!typeof(IHasName).IsAssignableFrom(method.ReturnType))
                    continue;

                try
                {
                    if (method.GetParameters().Length == 0)
                    {
                        var result = method.Invoke(other, null);
                        if (result is IHasName nameResult)
                            return nameResult;
                    }
                    else
                    {
                        // Catch methods that require parameters and continue searching
                        method.Invoke(other, new object?[method.GetParameters().Length]);
                    }
                }
                catch (TargetParameterCountException)
                {
                    continue;
                }
                catch
                {
                    continue;
                }
            }

            throw new InvalidOperationException($"No parameterless method returning IHasName was found on type {other.GetType().Name}.");
        }

        private static IHasName CreateChildByFirstPersonAttribute(Human first, Human second, string childName)
        {
            CoupleAttribute? attribute = FindMatchingCoupleAttribute(first, second);
            if (attribute == null)
                throw new InvalidOperationException($"No Couple attribute was found for {first.GetType().Name} pairing with {second.GetType().Name}.");

            Type? childType = GetTypeByName(attribute.ChildType);
            if (childType == null)
                throw new InvalidOperationException($"Child type '{attribute.ChildType}' was not found.");

            object? childObject;
            try
            {
                childObject = Activator.CreateInstance(childType, childName);
            }
            catch
            {
                childObject = Activator.CreateInstance(childType);
            }

            if (childObject == null)
                throw new InvalidOperationException($"Unable to create an instance of {childType.Name}.");

            if (childObject is IHasName childWithName)
            {
                if (childWithName.Name != childName)
                {
                    TrySetName(childType, childObject, childName);
                }

                return childWithName;
            }

            throw new InvalidOperationException($"Created child object of type {childType.Name} does not implement IHasName.");
        }

        private static Type? GetTypeByName(string typeName)
        {
            var assembly = Assembly.GetExecutingAssembly();
            Type? type = assembly.GetTypes().FirstOrDefault(t => string.Equals(t.Name, typeName, StringComparison.CurrentCultureIgnoreCase));
            return type;
        }

        private static void TrySetName(Type type, object target, string name)
        {
            PropertyInfo? nameProperty = type.GetProperty(nameof(IHasName.Name), BindingFlags.Public | BindingFlags.Instance);
            if (nameProperty != null && nameProperty.CanWrite)
            {
                nameProperty.SetValue(target, name);
            }
        }

        private static void AttachPatronymicIfAvailable(IHasName child, Human father)
        {
            Type childType = child.GetType();
            PropertyInfo? patronymicProperty = childType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(p => string.Equals(RemoveSpaces(p.Name), RemoveSpaces("По батькові"), StringComparison.CurrentCultureIgnoreCase));

            if (patronymicProperty == null || !patronymicProperty.CanWrite)
                return;

            string suffix = father.Gender == Gender.Female ? "овна" : "ович";
            patronymicProperty.SetValue(child, father.Name + suffix);
        }

        private static string RemoveSpaces(string text)
        {
            return text.Replace(" ", string.Empty);
        }
    }

    [Couple(Pair = "Girl", Probability = 0.7, ChildType = "Girl")]
    [Couple(Pair = "PrettyGirl", Probability = 1.0, ChildType = "PrettyGirl")]
    [Couple(Pair = "SmartGirl", Probability = 0.5, ChildType = "Girl")]
    public class Student : Human
    {
        public Student(string name)
            : base(name, Gender.Male)
        {
        }

        public IHasName ProvideChildName()
        {
            return new ChildName($"ChildOfStudent_{Name}");
        }
    }

    [Couple(Pair = "Girl", Probability = 0.7, ChildType = "SmartGirl")]
    [Couple(Pair = "PrettyGirl", Probability = 1.0, ChildType = "PrettyGirl")]
    [Couple(Pair = "SmartGirl", Probability = 0.8, ChildType = "Book")]
    public class Botan : Human
    {
        public Botan(string name)
            : base(name, Gender.Male)
        {
        }

        public IHasName ProvideChildName()
        {
            return new ChildName($"ChildOfBotan_{Name}");
        }
    }

    [Couple(Pair = "Student", Probability = 0.7, ChildType = "Girl")]
    [Couple(Pair = "Botan", Probability = 0.3, ChildType = "Girl")]
    public class Girl : Human
    {
        public Girl(string name)
            : base(name, Gender.Female)
        {
        }

        public string ПоБатькові { get; set; } = string.Empty;

        public IHasName ProvideChildName()
        {
            return new ChildName($"ChildOfGirl_{Name}");
        }
    }

    [Couple(Pair = "Student", Probability = 0.4, ChildType = "PrettyGirl")]
    [Couple(Pair = "Botan", Probability = 0.1, ChildType = "PrettyGirl")]
    public sealed class PrettyGirl : Girl
    {
        public PrettyGirl(string name)
            : base(name)
        {
        }

        public new string ПоБатькові { get; set; } = string.Empty;

        public new IHasName ProvideChildName()
        {
            return new ChildName($"ChildOfPrettyGirl_{Name}");
        }
    }

    [Couple(Pair = "Student", Probability = 0.2, ChildType = "Girl")]
    [Couple(Pair = "Botan", Probability = 0.5, ChildType = "Book")]
    public sealed class SmartGirl : Girl
    {
        public SmartGirl(string name)
            : base(name)
        {
        }

        public new string ПоБатькові { get; set; } = string.Empty;

        public new IHasName ProvideChildName()
        {
            return new ChildName($"ChildOfSmartGirl_{Name}");
        }
    }

    public class Book : IHasName
    {
        public Book()
        {
            Name = string.Empty;
        }

        public Book(string name)
        {
            Name = name;
        }

        public string Name { get; set; }

        public override string ToString()
        {
            return $"Book: {Name}";
        }
    }
}
