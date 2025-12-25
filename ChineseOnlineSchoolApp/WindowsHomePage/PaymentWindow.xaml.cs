using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using ChineseOnlineSchoolApp.Models;

namespace ChineseOnlineSchoolApp.WindowsHomePage
{
    /// <summary>
    /// Логика взаимодействия для PaymentWindow.xaml
    /// </summary>
    public partial class PaymentWindow : Window
    {
        private readonly ChineseSchoolEntities _context = new ChineseSchoolEntities();
        private readonly ObservableCollection<PaymentRow> _payments = new ObservableCollection<PaymentRow>();
        private readonly ICollectionView _paymentsView;

        public bool HasChanges { get; private set; }

        public PaymentWindow()
        {
            InitializeComponent();
            _paymentsView = CollectionViewSource.GetDefaultView(_payments);
            _paymentsView.Filter = FilterPayments;

            LoadStudents();
            LoadPayments();

            PaymentDatePicker.SelectedDate = DateTime.Today;
        }

        private void LoadStudents()
        {
            var students = _context.Students
                .OrderBy(s => s.FullName)
                .ToList();

            StudentCombo.ItemsSource = students;
        }

        private void LoadPayments()
        {
            var items = _context.Payments
                .OrderByDescending(p => p.PaymentDate ?? DateTime.MinValue)
                .Select(p => new PaymentRow
                {
                    Id = p.Id,
                    StudentName = p.Students != null ? p.Students.FullName : "—",
                    Amount = p.Amount,
                    PaymentDate = p.PaymentDate ?? DateTime.Today,
                    Status = (p.PaymentDate ?? DateTime.Today) > DateTime.Today ? "Запланировано" : "Поступил",
                    Method = "Перевод"
                })
                .ToList();

            _payments.Clear();
            foreach (var item in items)
            {
                _payments.Add(item);
            }

            PaymentsDataGrid.ItemsSource = _paymentsView;
            _paymentsView.Refresh();
        }

        private void BtnAddPayment_Click(object sender, RoutedEventArgs e)
        {
            var selectedStudent = StudentCombo.SelectedItem as Students;
            if (selectedStudent == null)
            {
                MessageBox.Show("Выберите ученика.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal amount;
            if (!decimal.TryParse(TxtAmount.Text, out amount) || amount <= 0)
            {
                MessageBox.Show("Введите корректную сумму.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var paymentDate = PaymentDatePicker.SelectedDate ?? DateTime.Today;

            var payment = new Payments
            {
                StudentId = selectedStudent.Id,
                Amount = amount,
                PaymentDate = paymentDate
            };

            _context.Payments.Add(payment);
            _context.SaveChanges();

            HasChanges = true;
            TxtAmount.Text = string.Empty;
            PaymentDatePicker.SelectedDate = DateTime.Today;

            LoadPayments();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadPayments();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private bool FilterPayments(object obj)
        {
            if (!(obj is PaymentRow payment))
                return false;

            if (string.IsNullOrWhiteSpace(TxtSearch.Text))
                return true;

            return payment.StudentName.IndexOf(TxtSearch.Text, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void TxtSearch_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            _paymentsView.Refresh();
        }

        private void BtnClearSearch_Click(object sender, RoutedEventArgs e)
        {
            TxtSearch.Text = string.Empty;
            _paymentsView.Refresh();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _context.Dispose();
        }

        private class PaymentRow
        {
            public int Id { get; set; }
            public string StudentName { get; set; }
            public decimal Amount { get; set; }
            public DateTime PaymentDate { get; set; }
            public string Status { get; set; }
            public string Method { get; set; }
        }
    }
}