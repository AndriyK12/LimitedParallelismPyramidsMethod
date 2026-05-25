using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace LimitedParallelismPyramidsMethod
{
    internal class CyclesSet1
    {
        public static class ThreadAffinity
        {
            [DllImport("kernel32.dll")]
            private static extern IntPtr GetCurrentThread();

            [DllImport("kernel32.dll")]
            private static extern IntPtr SetThreadAffinityMask(IntPtr hThread, IntPtr dwThreadAffinityMask);

            public static void SetThreadAffinity(int coreId)
            {
                if (coreId < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(coreId));
                }

                IntPtr affinityMask = new IntPtr(1L << coreId);

                IntPtr threadHandle = GetCurrentThread();
                var result = SetThreadAffinityMask(threadHandle, affinityMask);

                if (result == IntPtr.Zero)
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }
            }
        }

        public class KeyValuePairDto
        {
            public int KeyItem1 { get; set; }
            public int KeyItem2 { get; set; }
            public double Value { get; set; }
        }

        public static void SaveDictionaryToFile(
            Dictionary<(int, int), double> dictionary,
            string filePath)
        {
            var dataList = new List<KeyValuePairDto>();
            foreach (var kvp in dictionary)
            {
                dataList.Add(new KeyValuePairDto
                {
                    KeyItem1 = kvp.Key.Item1,
                    KeyItem2 = kvp.Key.Item2,
                    Value = kvp.Value
                });
            }

            string jsonString = JsonSerializer.Serialize(dataList, new JsonSerializerOptions { WriteIndented = true });

            File.WriteAllText(filePath, jsonString);
            Console.WriteLine($"Словник успішно збережено у файл: {filePath}");
        }

        public static Dictionary<(int, int), double>? ReadDictionaryFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                Console.WriteLine($"Помилка: Файл не знайдено за шляхом: {filePath}");
                return null;
            }

            try
            {
                string jsonString = File.ReadAllText(filePath);

                var dataList = JsonSerializer.Deserialize<List<KeyValuePairDto>>(jsonString);

                if (dataList == null) return null;

                var dictionary = new Dictionary<(int, int), double>();
                foreach (var item in dataList)
                {
                    var key = (item.KeyItem1, item.KeyItem2);
                    dictionary[key] = item.Value;
                }

                Console.WriteLine($"Словник успішно вичитано з файлу: {filePath}");
                return dictionary;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Виникла неочікувана помилка: {ex.Message}");
                return null;
            }
        }

        public static bool ResultsEqual(Dictionary<(int, int), double> dict1, Dictionary<(int, int), double> dict2, int n, int m)
        {
            bool areEqual = true;
            List<(int, int)> finalIterations = new List<(int, int)>();
            for (int j = 1; j <= n; j++)
            {
                finalIterations.Add((m, j));
            }
            dict1.TryGetValue((10, 1), out double somevalue);
            dict2.TryGetValue((10, 1), out double somevalue2);
            if (somevalue == somevalue2 && Double.IsInfinity(somevalue))
            {
                areEqual = false;
                Console.WriteLine("Infinity Error!");
                return areEqual;
            }
            foreach (var key in finalIterations)
            {
                if (!dict1.TryGetValue(key, out double value1) || !dict2.TryGetValue(key, out double value2) || value1 != value2 || Double.IsInfinity(value1) || Double.IsInfinity(value2))
                {
                    areEqual = false;
                    break;
                }
            }
            return areEqual;
        }

        public static Dictionary<(int, int), double> PrepareValues(int n, int m)
        {
            Dictionary<(int, int), double> values = new Dictionary<(int, int), double>();
            Random random = new Random();
            Dictionary<(int, int), int> deepCopyDictionary = new Dictionary<(int, int), int>();
            for (int i = 1; i <= m; i++)
            {
                for (int j = 1; j <= n; j++)
                {
                    try
                    {
                        double a = deepCopyDictionary[(i - 1, j)];
                    }
                    catch
                    {
                        deepCopyDictionary[(i - 1, j)] = random.Next(1, 100);
                        values[(i - 1, j)] = deepCopyDictionary[(i - 1, j)];
                    }
                    try
                    {
                        double a = deepCopyDictionary[(i - 1, j - 3)];
                    }
                    catch
                    {
                        deepCopyDictionary[(i - 1, j - 3)] = random.Next(1, 100);
                        values[(i - 1, j - 3)] = deepCopyDictionary[(i - 1, j - 3)];
                    }
                    try
                    {
                        double a = deepCopyDictionary[(i - 2, j + 1)];
                    }
                    catch
                    {
                        deepCopyDictionary[(i - 2, j + 1)] = random.Next(1, 100);
                        values[(i - 2, j + 1)] = deepCopyDictionary[(i - 2, j + 1)];
                    }
                    deepCopyDictionary[(i, j)] = (deepCopyDictionary[(i - 1, j)])
                        + (deepCopyDictionary[(i - 1, j - 3)]) + (deepCopyDictionary[(i - 2, j + 1)]);
                }
            }
            return values;
        }

        public static Dictionary<(int, int), double> SequentialCalculation(
            Dictionary<(int, int), double> values,
            int n,
            int m)
        {
            const int ROW_OFFSET = 1;
            const int COL_OFFSET = 3;
            const int RIGHT_PAD = 1;

            int rowStride = n + COL_OFFSET + RIGHT_PAD;
            int totalRows = m + 1 + ROW_OFFSET;

            double[] data = new double[totalRows * rowStride];

            foreach (var kvp in values)
            {
                int physRow = kvp.Key.Item1 + ROW_OFFSET;
                int physCol = kvp.Key.Item2 + COL_OFFSET - 1;

                if (physRow >= 0 && physRow < totalRows &&
                    physCol >= 0 && physCol < rowStride)
                {
                    data[(physRow * rowStride) + physCol] = kvp.Value;
                }
            }

            for (int i = 1; i <= m; i++)
            {
                int currRowPtr = (i + ROW_OFFSET) * rowStride;
                int prevRowPtr = (i - 1 + ROW_OFFSET) * rowStride;
                int prevPrevRowPtr = (i - 2 + ROW_OFFSET) * rowStride;

                for (int j = 1; j <= n; j++)
                {
                    int colIdx = j + COL_OFFSET - 1;

                    double val = data[prevRowPtr + colIdx];

                    val += data[prevRowPtr + colIdx - 3];
                    val += data[prevPrevRowPtr + colIdx + 1];

                    double r = 3.99;
                    double x = (Math.Abs(val) % 0.8) + 0.1;

                    for (int step = 0; step < 500; step++)
                    {
                        x = r * x * (1.0 - x);
                    }

                    if (x > 2.0)
                    {
                        val += x;
                    }

                    data[currRowPtr + colIdx] = val;
                }
            }

            Dictionary<(int, int), double> result = new Dictionary<(int, int), double>();
            int finalRowPtr = (m + ROW_OFFSET) * rowStride;

            for (int j = 1; j <= n; j++)
            {
                result[(m, j)] = data[finalRowPtr + j + COL_OFFSET - 1];
            }

            return result;
        }

        public static Dictionary<(int, int), double> PyramidMethod(
            Dictionary<(int, int), double> values,
            int n,
            int m,
            int threadsAmount,
            int coresAmount)
        {
            const int ROW_OFFSET = 1;
            const int COL_OFFSET = 3;
            const int RIGHT_PAD = 1;

            int rowStride = n + COL_OFFSET + RIGHT_PAD;
            int totalRows = m + 1 + ROW_OFFSET;

            double[] globalInitialData = new double[totalRows * rowStride];

            foreach (var kvp in values)
            {
                int physRow = kvp.Key.Item1 + ROW_OFFSET;
                int physCol = kvp.Key.Item2 + COL_OFFSET - 1;

                if (physRow >= 0 && physRow < totalRows && physCol >= 0 && physCol < rowStride)
                {
                    globalInitialData[(physRow * rowStride) + physCol] = kvp.Value;
                }
            }

            Thread[] threads = new Thread[threadsAmount];

            double[][] localFinalRows = new double[threadsAmount][];

            int baseIterations = n / threadsAmount;
            int remainder = n % threadsAmount;
            var threadRanges = new (int startK, int endK)[threadsAmount];
            int currentStartK = 1;

            for (int t = 0; t < threadsAmount; t++)
            {
                int iterations = baseIterations + (t < remainder ? 1 : 0);
                threadRanges[t] = (currentStartK, currentStartK + iterations - 1);
                currentStartK += iterations;
            }

            for (int t = 0; t < threadsAmount; t++)
            {
                int threadId = t;
                int coreId = t % coresAmount;

                threads[t] = new Thread(() =>
                {
                    ThreadAffinity.SetThreadAffinity(coreId);

                    int myStartK = threadRanges[threadId].startK;
                    int myEndK = threadRanges[threadId].endK;

                    int batchSize = n / threadsAmount;

                    double[] localData = new double[globalInitialData.Length];
                    Array.Copy(globalInitialData, localData, globalInitialData.Length);

                    double[] myFinalRow = new double[rowStride];
                    for (int c = 0; c < rowStride; c++) myFinalRow[c] = double.NaN;
                    localFinalRows[threadId] = myFinalRow;

                    int a = m * 3;
                    int b = m / 2;

                    for (int k = myStartK; k <= myEndK; k += batchSize)
                    {
                        for (int i = 1; i <= m; i++)
                        {
                            int currRowPtr = (i + ROW_OFFSET) * rowStride;
                            int prevRowPtr = (i - 1 + ROW_OFFSET) * rowStride;
                            int prevPrevRowPtr = (i - 2 + ROW_OFFSET) * rowStride;

                            int maxJ = Math.Max(1, 3 * i - a + k);
                            int minJ = Math.Min(n, (int)Math.Floor(-i / 2.0 + k + b + batchSize - 1));

                            for (int j = maxJ; j <= minJ; j++)
                            {
                                int colIdx = j + COL_OFFSET - 1;

                                double val = localData[prevRowPtr + colIdx];
                                val += localData[prevRowPtr + colIdx - 3];
                                val += localData[prevPrevRowPtr + colIdx + 1];

                                double r = 3.99;
                                double x = (Math.Abs(val) % 0.8) + 0.1;

                                for (int step = 0; step < 500; step++)
                                {
                                    x = r * x * (1.0 - x);
                                }

                                if (x > 2.0) val += x;

                                localData[currRowPtr + colIdx] = val;

                                if (i == m)
                                {
                                    myFinalRow[colIdx] = val;
                                }
                            }
                        }
                    }
                });

                threads[t].Start();
            }

            foreach (var thread in threads) thread.Join();

            double[] mergedFinalRow = new double[rowStride];
            for (int c = 0; c < rowStride; c++) mergedFinalRow[c] = double.NaN;

            for (int t = 0; t < threadsAmount; t++)
            {
                for (int c = 0; c < rowStride; c++)
                {
                    if (!double.IsNaN(localFinalRows[t][c]))
                    {
                        mergedFinalRow[c] = localFinalRows[t][c];
                    }
                }
            }

            var result = new Dictionary<(int, int), double>();
            for (int j = 1; j <= n; j++)
            {
                int colIdx = j + COL_OFFSET - 1;
                if (!double.IsNaN(mergedFinalRow[colIdx]))
                {
                    result[(m, j)] = mergedFinalRow[colIdx];
                }
            }

            return result;
        }

        public static Dictionary<(int, int), double> ModifiedPyramidMethod(
            Dictionary<(int, int), double> values,
            int n,
            int m,
            int threadsAmount,
            int coresAmount)
        {
            const int ROW_OFFSET = 1;
            const int COL_OFFSET = 3;
            const int RIGHT_PAD = 1;

            int rowStride = n + COL_OFFSET + RIGHT_PAD;
            int totalRows = m + 1 + ROW_OFFSET;

            double[] data = new double[totalRows * rowStride];

            foreach (var kvp in values)
            {
                int physRow = kvp.Key.Item1 + ROW_OFFSET;
                int physCol = kvp.Key.Item2 + COL_OFFSET - 1;

                if (physRow >= 0 && physRow < totalRows &&
                    physCol >= 0 && physCol < rowStride)
                {
                    data[(physRow * rowStride) + physCol] = kvp.Value;
                }
            }

            Thread[] threads = new Thread[threadsAmount];
            Barrier barrier = new Barrier(threadsAmount);

            int baseIterations = n / threadsAmount;
            int remainder = n % threadsAmount;

            var threadRanges = new (int startK, int endK)[threadsAmount];
            int currentStartK = 1;

            for (int t = 0; t < threadsAmount; t++)
            {
                int iterations = baseIterations + (t < remainder ? 1 : 0);
                threadRanges[t] = (currentStartK, currentStartK + iterations - 1);
                currentStartK += iterations;
            }

            for (int t = 0; t < threadsAmount; t++)
            {
                int threadId = t;
                int coreId = t % coresAmount;

                threads[t] = new Thread(() =>
                {
                    ThreadAffinity.SetThreadAffinity(coreId);

                    int myStartK = threadRanges[threadId].startK;
                    int myEndK = threadRanges[threadId].endK;
                    int batchSize = n / threadsAmount;
                    double b = m / 2.0;

                    for (int i = 1; i <= m; i++)
                    {
                        int currRowPtr = (i + ROW_OFFSET) * rowStride;
                        int prevRowPtr = (i - 1 + ROW_OFFSET) * rowStride;
                        int prevPrevRowPtr = (i - 2 + ROW_OFFSET) * rowStride;

                        for (int k = myStartK; k <= myEndK; k += batchSize)
                        {
                            int currentBlockEndK = Math.Min(k + batchSize - 1, myEndK);

                            int maxJ = Math.Min(n, (int)Math.Floor(-i / 2.0 + k + b + batchSize - 1));

                            for (int j = k; j <= maxJ; j++)
                            {
                                int colIdx = j + COL_OFFSET - 1;

                                double val = data[prevRowPtr + colIdx];

                                val += data[prevRowPtr + colIdx - 3];

                                val += data[prevPrevRowPtr + colIdx + 1];

                                double r = 3.99;

                                double x = (Math.Abs(val) % 0.8) + 0.1;

                                for (int step = 0; step < 500; step++)
                                {
                                    x = r * x * (1.0 - x);
                                }

                                if (x > 2.0)
                                {
                                    val += x;
                                }

                                data[currRowPtr + colIdx] = val;
                            }
                        }
                        barrier.SignalAndWait();
                    }
                });
                threads[t].Start();
            }

            foreach (var thread in threads) thread.Join();

            Dictionary<(int, int), double> result = new Dictionary<(int, int), double>();
            int finalRowPtr = (m + ROW_OFFSET) * rowStride;

            for (int j = 1; j <= n; j++)
            {
                result[(m, j)] = data[finalRowPtr + j + COL_OFFSET - 1];
            }

            return result;
        }
    }
}
