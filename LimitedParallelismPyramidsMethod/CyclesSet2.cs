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
    internal class CyclesSet2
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
            foreach (var key in finalIterations)
            {
                dict2.TryGetValue(key, out double value212321312312);
                var a = value212321312312;
                if (!dict1.TryGetValue(key, out double value1) || !dict2.TryGetValue(key, out double value2) || value1 != value2)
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
                        double a = deepCopyDictionary[(i - 1, j - 1)];
                    }
                    catch
                    {
                        deepCopyDictionary[(i - 1, j - 1)] = random.Next(1, 100);
                        values[(i - 1, j - 1)] = deepCopyDictionary[(i - 1, j - 1)];
                    }
                    deepCopyDictionary[(i, j)] = (8 * (deepCopyDictionary[(i - 1, j)])) + 4 * ((deepCopyDictionary[(i - 1, j - 1)]) / 13);
                }
            }
            return values;
        }

        public static Dictionary<(int, int), double> SequentialCalculation(
            Dictionary<(int, int), double> values,
            int n,
            int m)
        {
            const int COL_OFFSET = 1;
            int rowStride = n + COL_OFFSET;
            int totalRows = m + 1;

            double[] data = new double[totalRows * rowStride];

            foreach (var kvp in values)
            {
                int i = kvp.Key.Item1;
                int j = kvp.Key.Item2 + COL_OFFSET - 1;
                if (i >= 0 && i <= totalRows && j >= 0 && j <= rowStride)
                {
                    data[(i * rowStride) + j] = kvp.Value;
                }
            }

            for (int i = 1; i <= m; i++)
            {
                int currRow = i * rowStride;
                int prevRow = (i - 1) * rowStride;

                for (int j = 1; j <= n; j++)
                {
                    double val = 8 * data[prevRow + j] + 4 * data[prevRow + j - 1] / 13;

                    double r = 3.99;
                    double x = (Math.Abs(val) % 0.8) + 0.1;
                    for (int step = 0; step < 500; step++) { x = r * x * (1.0 - x); }
                    if (x > 2.0) val += x;

                    data[currRow + j] = val;
                }
            }

            var result = new Dictionary<(int, int), double>();
            int finalRow = m * rowStride;
            for (int j = 1; j <= n; j++) result[(m, j)] = data[finalRow + j + COL_OFFSET - 1];
            return result;
        }

        public static Dictionary<(int, int), double> PyramidMethod(
            Dictionary<(int, int), double> values,
            int n,
            int m,
            int coresAmount,
            int threadsAmount)
        {
            const int ROW_OFFSET = 0;
            const int COL_OFFSET = 1;
            const int RIGHT_PAD = 0;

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

                    for (int k = myStartK; k <= myEndK;)
                    {
                        for (int i = 1; i <= m; i++)
                        {
                            int currRowPtr = i * rowStride;
                            int prevRowPtr = (i - 1) * rowStride;

                            int startJ = Math.Max(1, k - (m - i));
                            int endJ = Math.Min(k + batchSize - 1, myEndK);

                            for (int j = startJ; j <= endJ; j++)
                            {
                                int colIdx = j + COL_OFFSET - 1;

                                double val =  8 * localData[prevRowPtr + colIdx] + 4 * localData[prevRowPtr + colIdx - 1] / 13;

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
                        if (k < n && (k + batchSize) > n)
                        {
                            k = n;
                        }
                        else
                        {
                            k += batchSize;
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
            int coresAmount,
            int threadsAmount)
        {
            const int COL_OFFSET = 1;
            int rowStride = n + COL_OFFSET;
            int totalRows = m + 1;

            double[] data = new double[totalRows * rowStride];

            foreach (var kvp in values)
            {
                int i = kvp.Key.Item1;
                int j = kvp.Key.Item2 + COL_OFFSET - 1;
                if (i >= 0 && i <= totalRows && j >= 0 && j <= rowStride)
                {
                    data[(i * rowStride) + j] = kvp.Value;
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
                        int currRowPtr = (i) * rowStride;
                        int prevRowPtr = (i - 1) * rowStride;

                        for (int k = myStartK; k <= myEndK;)
                        {
                            int currentBlockEndJ = Math.Min(k + batchSize - 1, myEndK);

                            for (int j = k; j <= currentBlockEndJ; j++)
                            {
                                int colIdx = j + COL_OFFSET - 1;

                                double val = 8 * data[prevRowPtr + colIdx];
                                val += 4 * data[prevRowPtr + colIdx - 1] / 13;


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
                            if (k < n && (k + batchSize) > n)
                            {
                                k = n;
                            }
                            else
                            {
                                k += batchSize;
                            }
                        }

                        barrier.SignalAndWait();
                    }
                });
                threads[t].Start();
            }

            foreach (var thread in threads) thread.Join();

            Dictionary<(int, int), double> result = new Dictionary<(int, int), double>();
            int finalRowPtr = m * rowStride;

            for (int j = 1; j <= n; j++)
            {
                result[(m, j)] = data[finalRowPtr + j + COL_OFFSET - 1];
            }

            return result;
        }
    }
}
