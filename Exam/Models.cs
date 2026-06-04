using System.Collections.ObjectModel;

namespace Exam.Models
{
    public class LinearSystem
    {
        public ObservableCollection<ObservableCollection<double>> A { get; set; } = new(); // матрица коэффициентов
        public ObservableCollection<double> B { get; set; } = new(); // вектор правой части
        public int Size { get; set; } = 3; // размерность системы

        public LinearSystem()
        {
            Initialize();
        }

        public void Initialize()
        {
            A.Clear();
            B.Clear();

            for (int i = 0; i < Size; i++)
            {
                A.Add(new ObservableCollection<double>());
                for (int j = 0; j < Size; j++)
                {
                    A[i].Add(0);
                }
                B.Add(0);
            }
        }
    }
}