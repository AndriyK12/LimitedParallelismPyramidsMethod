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
    internal class CyclesSet3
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
            for (int i = 1; i <= m; i++)
            {
                finalIterations.Add((i, n));
            }
            foreach (var key in finalIterations)
            {
                if (!dict1.TryGetValue(key, out double value1) || !dict2.TryGetValue(key, out double value2) || value1 != value2)
                {
                    bool a;
                    bool b;
                    bool c;

                    a = dict1.TryGetValue(key, out double value11);
                    b = dict2.TryGetValue(key, out double value22);
                    c = value11 == value22;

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
                        double a = deepCopyDictionary[(i, j - 1)];
                    }
                    catch
                    {
                        deepCopyDictionary[(i, j - 1)] = random.Next(1, 100);
                        values[(i, j - 1)] = deepCopyDictionary[(i, j - 1)];
                    }
                    try
                    {
                        double a = deepCopyDictionary[(i + 1, j - 1)];
                    }
                    catch
                    {
                        deepCopyDictionary[(i + 1, j - 1)] = random.Next(1, 100);
                        values[(i + 1, j - 1)] = deepCopyDictionary[(i + 1, j - 1)];
                    }
                    try
                    {
                        double a = deepCopyDictionary[(i + 2, j - 1)];
                    }
                    catch
                    {
                        deepCopyDictionary[(i + 2, j - 1)] = random.Next(1, 100);
                        values[(i + 2, j - 1)] = deepCopyDictionary[(i + 2, j - 1)];
                    }
                    deepCopyDictionary[(i, j)] = (deepCopyDictionary[(i, j - 1)])
                        + (deepCopyDictionary[(i + 1, j - 1)]) + (deepCopyDictionary[(i + 2, j - 1)]);
                }
            }
            return values;
        }

        public static Dictionary<(int, int), double> SequentialCalculation(
            Dictionary<(int, int), double> values,
            int n,
            int m)
        {
            int rowStride = n + 1;
            int totalRows = m + 3;

            double[] data = new double[totalRows * rowStride];

            foreach (var kvp in values)
            {
                int i = kvp.Key.Item1;
                int j = kvp.Key.Item2;
                if (i >= 0 && i < totalRows && j >= 0 && j < rowStride)
                {
                    data[(i * rowStride) + j] = kvp.Value;
                }
            }

            for (int j = 1; j <= n; j++)
            {
                for (int i = 1; i <= m; i++)
                {
                    double val = data[(i * rowStride) + j - 1] +
                                 data[((i + 1) * rowStride) + j - 1] +
                                 data[((i + 2) * rowStride) + j - 1];

                    double r = 3.99;
                    double x = (Math.Abs(val) % 0.8) + 0.1;
                    for (int step = 0; step < 500; step++) { x = r * x * (1.0 - x); }
                    if (x > 2.0) val += x;

                    data[(i * rowStride) + j] = val;
                }
            }

            var result = new Dictionary<(int, int), double>();
            for (int i = 1; i <= m; i++)
            {
                result[(i, n)] = data[(i * rowStride) + n];
            }
            return result;
        }

        public static Dictionary<(int, int), double> PyramidMethod(
            Dictionary<(int, int), double> values,
            int n,
            int m,
            int coresAmount,
            int threadsAmount)
        {
            int rowStride = n + 1;
            int totalRows = m + 3;
            double[] globalInitialData = new double[totalRows * rowStride];

            foreach (var kvp in values)
            {
                if (kvp.Key.Item1 >= 0 && kvp.Key.Item1 < totalRows && kvp.Key.Item2 >= 0 && kvp.Key.Item2 < rowStride)
                    globalInitialData[(kvp.Key.Item1 * rowStride) + kvp.Key.Item2] = kvp.Value;
            }

            Thread[] threads = new Thread[threadsAmount];
            double[][] localFinalCols = new double[threadsAmount][];

            int baseIterations = m / threadsAmount;
            int remainder = m % threadsAmount;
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

                    double[] localData = new double[globalInitialData.Length];
                    Array.Copy(globalInitialData, localData, globalInitialData.Length);

                    double[] myFinalCol = new double[totalRows];
                    for (int c = 0; c < totalRows; c++) myFinalCol[c] = double.NaN;
                    localFinalCols[threadId] = myFinalCol;

                    for (int k = myStartK; k <= myEndK; k++)
                    {
                        for (int j = 1; j <= n; j++)
                        {
                            int maxI = Math.Min(m, (int)(-2.0 * j + k + n * 2.0));

                            for (int i = k; i <= maxI; i++)
                            {
                                double val = localData[(i * rowStride) + j - 1] +
                                             localData[((i + 1) * rowStride) + j - 1] +
                                             localData[((i + 2) * rowStride) + j - 1];

                                double r = 3.99; double x = (Math.Abs(val) % 0.8) + 0.1;
                                for (int step = 0; step < 500; step++) { x = r * x * (1.0 - x); }
                                if (x > 2.0) val += x;

                                localData[(i * rowStride) + j] = val;

                                if (j == n) myFinalCol[i] = val;
                            }
                        }
                    }
                });
                threads[t].Start();
            }

            foreach (var thread in threads) thread.Join();

            double[] mergedFinalCol = new double[totalRows];
            for (int c = 0; c < totalRows; c++) mergedFinalCol[c] = double.NaN;

            for (int t = 0; t < threadsAmount; t++)
            {
                for (int i = 1; i <= m; i++)
                {
                    if (!double.IsNaN(localFinalCols[t][i]))
                        mergedFinalCol[i] = localFinalCols[t][i];
                }
            }

            var result = new Dictionary<(int, int), double>();
            for (int i = 1; i <= m; i++)
            {
                if (!double.IsNaN(mergedFinalCol[i])) result[(i, n)] = mergedFinalCol[i];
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
            int rowStride = n + 1;
            int totalRows = m + 3;
            double[] data = new double[totalRows * rowStride];

            foreach (var kvp in values)
            {
                if (kvp.Key.Item1 >= 0 && kvp.Key.Item1 < totalRows && kvp.Key.Item2 >= 0 && kvp.Key.Item2 < rowStride)
                    data[(kvp.Key.Item1 * rowStride) + kvp.Key.Item2] = kvp.Value;
            }

            Thread[] threads = new Thread[threadsAmount];
            Barrier barrier = new Barrier(threadsAmount);

            int baseIterations = m / threadsAmount;
            int remainder = m % threadsAmount;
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

                    int batchSize = m / threadsAmount;

                    for (int j = 1; j <= n; j++)
                    {
                        for (int k = myStartK; k <= myEndK; k += batchSize)
                        {
                            int currentBlockEndI = Math.Min(k + batchSize + 1, myEndK);
                            int pyramidMaxI = (int)(-2.0 * j + k + n * 2.0 + batchSize - 1);

                            int maxI = Math.Min(m, Math.Min(currentBlockEndI, pyramidMaxI));

                            for (int i = k; i <= maxI; i++)
                            {
                                double val = data[(i * rowStride) + j - 1] +
                                             data[((i + 1) * rowStride) + j - 1] +
                                             data[((i + 2) * rowStride) + j - 1];

                                double r = 3.99; double x = (Math.Abs(val) % 0.8) + 0.1;
                                for (int step = 0; step < 500; step++) { x = r * x * (1.0 - x); }
                                if (x > 2.0) val += x;

                                data[(i * rowStride) + j] = val;
                            }
                        }
                        barrier.SignalAndWait();
                    }
                });
                threads[t].Start();
            }

            foreach (var thread in threads) thread.Join();

            var result = new Dictionary<(int, int), double>();
            for (int i = 1; i <= m; i++)
            {
                result[(i, n)] = data[(i * rowStride) + n];
            }
            return result;
        }
    }
}
