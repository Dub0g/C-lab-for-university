using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;

namespace Lab_1
{
    class Program
    {
        static async Task Main()
        {
            if (DateTime.Today.DayOfWeek == DayOfWeek.Sunday)
            {
                Console.WriteLine("Сьогодні неділя. Консольне завдання не працює у неділю.");
                return;
            }

            await RunDirectorySizeDemoAsync();
        }

        private static async Task RunDirectorySizeDemoAsync()
        {
            Console.WriteLine("=== Dataflow: підрахунок розміру каталогу (Варіант 2) ===");
            Console.WriteLine("Введіть шлях до каталогу для обробки або Q для виходу.");

            while (true)
            {
                Console.Write("Шлях до каталогу: ");
                string? input = Console.ReadLine();
                if (input == null)
                    break;

                string trimmed = input.Trim();
                if (string.Equals(trimmed, "Q", StringComparison.CurrentCultureIgnoreCase))
                    break;

                if (trimmed.Length == 0)
                {
                    Console.WriteLine("Будь ласка, введіть шлях або Q для виходу.");
                    continue;
                }

                if (!Directory.Exists(trimmed))
                {
                    Console.WriteLine("Каталог не знайдено. Спробуйте ще раз.");
                    continue;
                }

                Console.WriteLine();
                await ComputeDirectorySizeAsync(trimmed);
                Console.WriteLine();
            }
        }

        private static async Task ComputeDirectorySizeAsync(string rootPath)
        {
            Console.WriteLine($"Починаю обробку каталогу: {rootPath}");

            long totalSize = 0;
            int totalDirectories = 0;
            int totalFiles = 0;
            int pendingDirectories = 1;
            var completionSource = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            ActionBlock<string>? directoryBlock = null;
            directoryBlock = new ActionBlock<string>(dirPath =>
            {
                Console.WriteLine($"Обробляється: {dirPath}");

                string[] files;
                string[] subdirs;

                try
                {
                    files = Directory.GetFiles(dirPath);
                    subdirs = Directory.GetDirectories(dirPath);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Не вдалося прочитати каталог: {ex.Message}");
                    if (Interlocked.Decrement(ref pendingDirectories) == 0)
                        completionSource.TrySetResult(true);
                    return;
                }

                long directorySize = 0;
                int filesCount = 0;

                foreach (string filePath in files)
                {
                    try
                    {
                        var fileInfo = new FileInfo(filePath);
                        directorySize += fileInfo.Length;
                        filesCount++;
                        Interlocked.Increment(ref totalFiles);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"  Помилка при читанні файлу {filePath}: {ex.Message}");
                    }
                }

                Interlocked.Add(ref totalSize, directorySize);
                Interlocked.Increment(ref totalDirectories);

                Console.WriteLine($"  Файлів: {filesCount}, Розмір: {directorySize} байт, Підкаталогів: {subdirs.Length}");

                foreach (string subdir in subdirs)
                {
                    Interlocked.Increment(ref pendingDirectories);
                    bool posted = directoryBlock!.Post(subdir);
                    if (!posted)
                    {
                        Console.WriteLine($"  Помилка: не вдалося поставити {subdir} в чергу обробки.");
                        if (Interlocked.Decrement(ref pendingDirectories) == 0)
                            completionSource.TrySetResult(true);
                    }
                }

                if (Interlocked.Decrement(ref pendingDirectories) == 0)
                {
                    completionSource.TrySetResult(true);
                }
            }, new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = Math.Max(Environment.ProcessorCount, 2),
                EnsureOrdered = false
            });

            directoryBlock.Post(rootPath);

            await completionSource.Task;
            directoryBlock.Complete();
            await directoryBlock.Completion;

            Console.WriteLine();
            Console.WriteLine($"Підсумок для каталогу: {rootPath}");
            Console.WriteLine($"  Загальний розмір: {totalSize} байт");
            Console.WriteLine($"  Каталогів оброблено: {totalDirectories}");
            Console.WriteLine($"  Файлів оброблено: {totalFiles}");
        }
    }
}
