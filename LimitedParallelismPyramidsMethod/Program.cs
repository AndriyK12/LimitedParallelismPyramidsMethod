using System.Diagnostics;
using ConsoleTables;
using System.Text;

namespace LimitedParallelismPyramidsMethod
{
    internal class Program
    {
        static ConsoleTable finalTable = new ConsoleTable("Номер експерименту", "Кількість ядер", "Кількість потоків", "Метод", "Час (мс)", "Прискорення обчислень");
        static int experimentNumber = 0;

        public static void CalculateCycles(
            Dictionary<(int, int), double> values,
            int n,
            int m,
            int threadsAmount,
            int coresAmount,
            Func<Dictionary<(int, int), double>, int, int, Dictionary<(int, int), double>> seqCalculation,
            Func<Dictionary<(int, int), double>, int, int, int, int, Dictionary<(int, int), double>> pyramidCalculation,
            Func<Dictionary<(int, int), double>, int, int, int, int, Dictionary<(int, int), double>> modifiedPyramidCalculation,
            Func<Dictionary<(int, int), double>, Dictionary<(int, int), double>, int, int, bool> checkResuts
            )
        {
            Stopwatch sequentialStopwatch = Stopwatch.StartNew();
            Dictionary<(int, int), double> sequentialResult = seqCalculation(values, n, m);
            sequentialStopwatch.Stop();
            Console.WriteLine($"Послідовне виконання зайняло : {sequentialStopwatch.ElapsedMilliseconds} мс\n");

            Stopwatch pyramidStopwatch = Stopwatch.StartNew();
            Dictionary<(int, int), double> pyramidResult = pyramidCalculation(values, n, m, coresAmount, threadsAmount);
            pyramidStopwatch.Stop();
            Console.WriteLine($"Виконання методу пірамід зайняло: {pyramidStopwatch.ElapsedMilliseconds} мс\n");
            Console.WriteLine($"Прискорення обчислень для методу пірамід: {sequentialStopwatch.Elapsed / pyramidStopwatch.Elapsed}\n");

            Stopwatch modifiedPyramidStopwatch = Stopwatch.StartNew();
            Dictionary<(int, int), double> modifiedPyramidResult = modifiedPyramidCalculation(values, n, m, threadsAmount, coresAmount);
            modifiedPyramidStopwatch.Stop();
            Console.WriteLine($"Виконання модифікованого методу пірамід зайняло: {modifiedPyramidStopwatch.ElapsedMilliseconds} мс\n");
            Console.WriteLine($"Прискорення обчислень для модифікованого методу пірамід: {sequentialStopwatch.Elapsed / modifiedPyramidStopwatch.Elapsed}\n");

            if (checkResuts(pyramidResult, sequentialResult, n, m) && checkResuts(sequentialResult, modifiedPyramidResult, n, m))
            {
                Console.WriteLine("Результати методів однакові.");
            }
            else
            {
                Console.WriteLine("Помилка! Результати методів НЕ однакові!");
            }

            double sequentialTime = sequentialStopwatch.Elapsed.TotalMilliseconds;
            double pyramidTime = pyramidStopwatch.Elapsed.TotalMilliseconds;
            double pyramidSpeedup = sequentialTime / pyramidTime;
            double modifiedPyramidTime = modifiedPyramidStopwatch.Elapsed.TotalMilliseconds;
            double modifiedPyramidSpeedup = sequentialTime / modifiedPyramidTime;

            ConsoleTable table = new ConsoleTable("Метод", "Час (мс)", "Прискорення обчислень");
            table.AddRow("Послідовне виконання", sequentialTime.ToString("F3"), "-");
            experimentNumber++;
            finalTable.AddRow(experimentNumber, coresAmount, threadsAmount, "Послідовне виконання", sequentialTime.ToString("F3"), "-");
            table.AddRow("Пірамід", pyramidTime.ToString("F3"), pyramidSpeedup.ToString("F3"));
            experimentNumber++;
            finalTable.AddRow(experimentNumber, coresAmount, threadsAmount, "Пірамід", pyramidTime.ToString("F3"), pyramidSpeedup.ToString("F3"));
            table.AddRow("Модифікація методу пірамід", modifiedPyramidTime.ToString("F3"), modifiedPyramidSpeedup.ToString("F3"));
            experimentNumber++;
            finalTable.AddRow(experimentNumber, coresAmount, threadsAmount, "Модифікація методу пірамід", modifiedPyramidTime.ToString("F3"), modifiedPyramidSpeedup.ToString("F3"));
            Console.WriteLine(table);
        }

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            Dictionary<(int, int), double> values = new Dictionary<(int, int), double>();

            int coresAmount = 4;
            int n = 100000;
            int m = 10;
            int threadsAmount = 8;

            string baseDir = "../../../resources";
            string filepath = Path.Combine(baseDir, "1", $"test{n}x{m}f.json");

            threadsAmount = 8;

            //values = CyclesSet1.PrepareValues(n, m);

            //CyclesSet1.SaveDictionaryToFile(values, filepath);

            values = CyclesSet1.ReadDictionaryFromFile(filepath);

            Console.WriteLine("Виконання циклів (28), (29), (30):");
            CalculateCycles(values, n, m, threadsAmount, coresAmount, CyclesSet1.SequentialCalculation, CyclesSet1.PyramidMethod, CyclesSet1.ModifiedPyramidMethod, CyclesSet1.ResultsEqual);
            Console.WriteLine("--------------------------------------------------------------------------------------------------------------");

            filepath = Path.Combine(baseDir, "2", $"test{n}x{m}f.json");

            //values = CyclesSet2.PrepareValues(n, m);

            //CyclesSet2.SaveDictionaryToFile(values, filepath);

            values = CyclesSet2.ReadDictionaryFromFile(filepath);

            Console.WriteLine("Виконання циклів (25), (26), (27):");
            CalculateCycles(values, n, m, threadsAmount, coresAmount, CyclesSet2.SequentialCalculation, CyclesSet2.PyramidMethod, CyclesSet2.ModifiedPyramidMethod, CyclesSet2.ResultsEqual);
            Console.WriteLine("--------------------------------------------------------------------------------------------------------------");

            n = 10;
            m = 50000;
            filepath = Path.Combine(baseDir, "3", $"test{n}x{m}f.json");

            //values = CyclesSet3.PrepareValues(n, m);

            //CyclesSet3.SaveDictionaryToFile(values, filepath);

            values = CyclesSet3.ReadDictionaryFromFile(filepath);

            Console.WriteLine("Виконання циклів (31), (23)*, (32):");
            CalculateCycles(values, n, m, threadsAmount, coresAmount, CyclesSet3.SequentialCalculation, CyclesSet3.PyramidMethod, CyclesSet3.ModifiedPyramidMethod, CyclesSet3.ResultsEqual);
            Console.WriteLine("--------------------------------------------------------------------------------------------------------------");

            Console.WriteLine(finalTable);
        }
    }
}
