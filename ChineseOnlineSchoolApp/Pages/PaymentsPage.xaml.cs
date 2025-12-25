using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ChineseOnlineSchoolApp.Models;
using ChineseOnlineSchoolApp.WindowsHomePage;

namespace ChineseOnlineSchoolApp.Pages
{
    /// <summary>
    /// Логика взаимодействия для PaymentsPage.xaml
    /// </summary>
    public partial class PaymentsPage : Page, INotifyPropertyChanged
    {
        private readonly ObservableCollection<PaymentRow> _payments = new ObservableCollection<PaymentRow>();
        private readonly ICollectionView _paymentsView;
        private PaymentRow _selectedPayment;
        private string _paymentSearch = string.Empty;
        private string _paymentStatusFilter;
        private string _paymentMethodFilter;
        private DateTime? _dateFrom;
        private DateTime? _dateTo;

        public ObservableCollection<string> StatusOptions { get; }
        public ObservableCollection<string> MethodOptions { get; }

        public ICollectionView PaymentsView => _paymentsView;

        public PaymentRow SelectedPayment
        {
            get => _selectedPayment;
            set
            {
                _selectedPayment = value;
                OnPropertyChanged();
            }
        }

        public string PaymentSearch
        {
            get => _paymentSearch;
            set
            {
                _paymentSearch = value;
                OnPropertyChanged();
                _paymentsView.Refresh();
            }
        }

        public string PaymentStatusFilter
        {
            get => _paymentStatusFilter;
            set
            {
                _paymentStatusFilter = value;
                OnPropertyChanged();
                _paymentsView.Refresh();
            }
        }

        public string PaymentMethodFilter
        {
            get => _paymentMethodFilter;
            set
            {
                _paymentMethodFilter = value;
                OnPropertyChanged();
                _paymentsView.Refresh();
            }
        }

        public DateTime? DateFrom
        {
            get => _dateFrom;
            set
            {
                _dateFrom = value;
                OnPropertyChanged();
                _paymentsView.Refresh();
            }
        }

        public DateTime? DateTo
        {
            get => _dateTo;
            set
            {
                _dateTo = value;
                OnPropertyChanged();
                _paymentsView.Refresh();
            }
        }

        public decimal RevenueMonth { get; private set; }
        public decimal PendingAmount { get; private set; }
        public int PendingCount { get; private set; }
        public decimal AveragePayment { get; private set; }

        public PaymentsPage()
        {
            InitializeComponent();
            DataContext = this;

            StatusOptions = new ObservableCollection<string>(new[] { "Любой статус", "Поступил", "Ожидает" });
            MethodOptions = new ObservableCollection<string>(new[] { "Любой метод", "Карта", "Перевод", "Наличные" });

            _paymentStatusFilter = StatusOptions.First();
            _paymentMethodFilter = MethodOptions.First();

            _paymentsView = CollectionViewSource.GetDefaultView(_payments);
            _paymentsView.Filter = PaymentFilter;

            LoadPayments();
        }

        private void LoadPayments()
        {
            try
            {
                using (var context = new ChineseSchoolEntities())
                {
                    var data = context.Payments
                        .Include(p => p.Students)
                        .OrderByDescending(p => p.PaymentDate ?? DateTime.MinValue)
                        .ToList();

                    _payments.Clear();
                    foreach (var payment in data)
                    {
                        _payments.Add(new PaymentRow
                        {
                            Id = payment.Id,
                            StudentName = payment.Students?.FullName ?? "—",
                            Amount = payment.Amount,
                            PaymentDate = payment.PaymentDate ?? DateTime.Today,
                            Status = payment.PaymentDate.HasValue ? "Поступил" : "Ожидает",
                            Method = "Перевод"
                        });
                    }

                    var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                    RevenueMonth = data
                        .Where(p => p.PaymentDate.HasValue && p.PaymentDate >= monthStart)
                        .Sum(p => p.Amount);

                    PendingAmount = data.Where(p => !p.PaymentDate.HasValue).Sum(p => p.Amount);
                    PendingCount = data.Count(p => !p.PaymentDate.HasValue);
                    AveragePayment = data.Any() ? data.Average(p => p.Amount) : 0;
                }

                SelectedPayment = _payments.FirstOrDefault();
                _paymentsView.Refresh();

                OnPropertyChanged(nameof(RevenueMonth));
                OnPropertyChanged(nameof(PendingAmount));
                OnPropertyChanged(nameof(PendingCount));
                OnPropertyChanged(nameof(AveragePayment));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке платежей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private bool PaymentFilter(object obj)
        {
            if (!(obj is PaymentRow payment))
            {
                return false;
            }

            var matchesSearch = string.IsNullOrWhiteSpace(PaymentSearch) ||
                                payment.StudentName.IndexOf(PaymentSearch, StringComparison.OrdinalIgnoreCase) >= 0;

            var matchesStatus = PaymentStatusFilter == "Любой статус" || payment.Status == PaymentStatusFilter;
            var matchesMethod = PaymentMethodFilter == "Любой метод" || payment.Method == PaymentMethodFilter;
            var matchesFrom = !DateFrom.HasValue || payment.PaymentDate.Date >= DateFrom.Value.Date;
            var matchesTo = !DateTo.HasValue || payment.PaymentDate.Date <= DateTo.Value.Date;

            return matchesSearch && matchesStatus && matchesMethod && matchesFrom && matchesTo;
        }

        private void AddPayment_Click(object sender, RoutedEventArgs e)
        {
            var window = new PaymentWindow();
            if (window.ShowDialog() == true && window.HasChanges)
            {
                LoadPayments();
            }
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            PaymentSearch = string.Empty;
            PaymentStatusFilter = StatusOptions.First();
            PaymentMethodFilter = MethodOptions.First();
            DateFrom = null;
            DateTo = null;
        }

        private void MarkPaid_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedPayment == null)
            {
                MessageBox.Show("Выберите платеж.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            using (var context = new ChineseSchoolEntities())
            {
                var payment = context.Payments.FirstOrDefault(p => p.Id == SelectedPayment.Id);
                if (payment == null)
                {
                    MessageBox.Show("Платеж не найден.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                payment.PaymentDate = DateTime.Now;
                context.SaveChanges();
            }

            LoadPayments();
        }

        private void ExportReceipt_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedPayment == null)
            {
                MessageBox.Show("Выберите платеж для квитанции.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBox.Show($"Квитанция для {SelectedPayment.StudentName} будет подготовлена позже.", "Квитанция", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public class PaymentRow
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
