using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using Exam.Commands;
using Exam.Services;

namespace Exam.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private string _matrix = "";
        public string Matrix
        {
            get => _matrix;
            set { _matrix = value; OnPropertyChanged(); }
        }

        private string _solution = "";
        public string Solution
        {
            get => _solution;
            set { _solution = value; OnPropertyChanged(); }
        }

        private string _progress = "Готов";
        public string Progress
        {
            get => _progress;
            set { _progress = value; OnPropertyChanged(); }
        }

        private string _iterationsLog = "";
        public string IterationsLog
        {
            get => _iterationsLog;
            set { _iterationsLog = value; OnPropertyChanged(); }
        }

        private bool _isBusy = false;
        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); }
        }

        public RelayCommand SolveCommand { get; }
        public RelayCommand ClearCommand { get; }

        public MainViewModel()
        {
            SolveCommand = new RelayCommand(_ => Solve(), _ => !IsBusy);
            ClearCommand = new RelayCommand(_ => Clear());

            Task.Run(async () => await DbHelper.InitDbAsync());
        }

        private async void Solve()
        {
            if (IsBusy) return;
            IsBusy = true;
            IterationsLog = "";
            Progress = "Разбор матрицы...";

            await Task.Run(() =>
            {
                try
                {
                    var (A, B) = ParseMatrix(Matrix);
                    int n = A.GetLength(0);

                    // Проверка диагонального преобладания
                    for (int i = 0; i < n; i++)
                    {
                        double sum = 0;
                        for (int j = 0; j < n; j++)
                        {
                            if (i != j) sum += Math.Abs(A[i, j]);
                        }
                        if (Math.Abs(A[i, i]) <= sum)
                        {
                            throw new Exception($"Нет диагонального преобладания в строке {i + 1}. Метод может не сойтись.");
                        }
                    }

                    // Решаем с детальным выводом
                    double[] x = SolveSeidelWithLog(A, B);

                    string resultStr = FormatSolution(x);
                    string systemStr = FormatSystem(A, B);

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        Solution = resultStr;
                        Progress = "Готово! Решение сохранено в БД";
                    });

                    Task.Run(async () => await DbHelper.SaveAsync(systemStr, resultStr + "\n\n" + IterationsLog)).Wait();
                }
                catch (Exception ex)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        Solution = $"Ошибка: {ex.Message}";
                        Progress = "Ошибка";
                    });
                }
            });

            IsBusy = false;
        }

        private double[] SolveSeidelWithLog(double[,] A, double[] B)
        {
            int n = A.GetLength(0);
            double[] x = new double[n];
            double[] xPrev = new double[n];
            double epsilon = 1e-6;
            int maxIter = 1000;
            int iter = 0;

            for (int i = 0; i < n; i++)
            {
                x[i] = 0;
                xPrev[i] = 0;
            }

            string log = $"Начальное приближение: x = ({string.Join(", ", x)})\n\n";

            while (iter < maxIter)
            {
                iter++;

                // Сохраняем предыдущие значения
                for (int i = 0; i < n; i++)
                {
                    xPrev[i] = x[i];
                }

                // Вычисляем новые значения (сразу используя обновлённые)
                for (int i = 0; i < n; i++)
                {
                    double sum = 0;
                    for (int j = 0; j < n; j++)
                    {
                        if (j != i)
                        {
                            sum += A[i, j] * x[j];
                        }
                    }
                    x[i] = (B[i] - sum) / A[i, i];
                }

                // Формируем вывод итерации как в твоём примере
                log += $"Итерация {iter}:\n";
                for (int i = 0; i < n; i++)
                {
                    log += $"x{i + 1} = {x[i]:F6}\n";
                }

                // Проверка сходимости
                double maxDiff = 0;
                for (int i = 0; i < n; i++)
                {
                    double diff = Math.Abs(x[i] - xPrev[i]);
                    if (diff > maxDiff) maxDiff = diff;
                }

                log += $"Максимальная разность: {maxDiff:F6}\n";

                if (maxDiff < epsilon)
                {
                    log += $"✓ Критерий выполнен (ε = {epsilon})\n\n";
                    log += $"Приближённое решение:\n";
                    for (int i = 0; i < n; i++)
                    {
                        log += $"x{i + 1} ≈ {x[i]:F6}\n";
                    }
                    break;
                }
                else
                {
                    log += $"✗ Критерий не выполнен, продолжаем...\n\n";
                }

                // Обновляем прогресс в UI после каждой итерации
                double progress = Math.Min(iter * 100.0 / maxIter, 99);
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Progress = $"Итерация {iter}...";
                    IterationsLog = log;
                });

                System.Threading.Thread.Sleep(100); // небольшая задержка, чтобы успевать видеть итерации
            }

            if (iter >= maxIter)
            {
                log += "Превышено максимальное число итераций. Метод не сошелся.\n";
                throw new Exception("Превышено максимальное число итераций.");
            }

            Application.Current.Dispatcher.Invoke(() =>
            {
                IterationsLog = log;
            });

            return x;
        }

        private (double[,] A, double[] B) ParseMatrix(string input)
        {
            var lines = input.Trim().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int n = lines.Length;

            double[,] A = new double[n, n];
            double[] B = new double[n];

            for (int i = 0; i < n; i++)
            {
                string line = lines[i].Trim();
                string[] parts = line.Split('=');
                if (parts.Length != 2)
                    throw new Exception($"Строка {i + 1}: не найден знак '='");

                string leftPart = parts[0].Trim();
                string rightPart = parts[1].Trim();

                if (!double.TryParse(rightPart, out double b))
                    throw new Exception($"Строка {i + 1}: не удалось прочитать правую часть: {rightPart}");

                B[i] = b;

                string[] coeffs = leftPart.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                if (coeffs.Length != n)
                    throw new Exception($"Строка {i + 1}: должно быть {n} коэффициентов, найдено {coeffs.Length}");

                for (int j = 0; j < n; j++)
                {
                    if (!double.TryParse(coeffs[j], out double a))
                        throw new Exception($"Строка {i + 1}, коэффициент {j + 1}: не число '{coeffs[j]}'");

                    A[i, j] = a;
                }
            }

            return (A, B);
        }

        private string FormatSystem(double[,] A, double[] B)
        {
            int n = A.GetLength(0);
            string result = "";
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    result += $"{A[i, j]:F2}";
                    if (j < n - 1) result += " x" + (j + 1) + " + ";
                }
                result += $" = {B[i]:F2}\n";
            }
            return result;
        }

        private string FormatSolution(double[] x)
        {
            string result = "";
            for (int i = 0; i < x.Length; i++)
            {
                result += $"x{i + 1} = {x[i]:F6}\n";
            }
            return result;
        }

        private void Clear()
        {
            Matrix = "";
            Solution = "";
            IterationsLog = "";
            Progress = "Очищено";
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}