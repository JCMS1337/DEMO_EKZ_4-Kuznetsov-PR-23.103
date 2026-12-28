using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using Realisation.Data;
using Realisation.Models;

namespace Realisation.Windows
{
    public partial class CreateOrderDialog : Window
    {
        private readonly User _currentUser;
        private readonly OrderRepository _orderRepository = new OrderRepository();
        private readonly ObservableCollection<NewOrderLineItem> _lines = new ObservableCollection<NewOrderLineItem>();

        public CreateOrderDialog(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            OrderLinesDataGrid.ItemsSource = _lines;
            LoadDictionaries();
        }

        private void LoadDictionaries()
        {
            try
            {
                var buyers = _orderRepository.GetBuyers();
                CustomerComboBox.ItemsSource = buyers;
                if (buyers.Count > 0)
                {
                    CustomerComboBox.SelectedIndex = 0;
                }

                var products = _orderRepository.GetProductsWithPrice();
                ProductComboBox.ItemsSource = products;
                if (products.Count > 0)
                {
                    ProductComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить справочники заказчиков и продукции:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private bool TryAddCurrentSelection()
        {
            ProductItem product = ProductComboBox.SelectedItem as ProductItem;
            if (product == null)
            {
                MessageBox.Show("Выберите продукцию.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            string qtyRaw = (QuantityTextBox.Text ?? string.Empty).Trim().Replace(',', '.');
            decimal qty;
            if (!decimal.TryParse(qtyRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out qty) || qty <= 0)
            {
                MessageBox.Show(
                    "Укажите корректное положительное количество продукции.",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            NewOrderLineItem existing = _lines.FirstOrDefault(l => l.IdProdukcii == product.Id);
            if (existing != null)
            {
                existing.Kolichestvo += qty;
                OrderLinesDataGrid.Items.Refresh();
            }
            else
            {
                NewOrderLineItem line = new NewOrderLineItem();
                line.IdProdukcii = product.Id;
                line.ProdukciyaNaimenovanie = product.Naimenovanie;
                line.Kolichestvo = qty;
                line.Cena = product.Cena;
                _lines.Add(line);
            }

            UpdateTotal();
            return true;
        }

        private void UpdateTotal()
        {
            decimal total = _lines.Sum(l => l.Summa);
            OrderTotalTextBlock.Text = "Итого по ценам продажи: " + total.ToString("N2") + " руб.";
        }

        private void AddLineButton_Click(object sender, RoutedEventArgs e)
        {
            TryAddCurrentSelection();
        }

        private void SaveOrderButton_Click(object sender, RoutedEventArgs e)
        {
            CustomerItem customer = CustomerComboBox.SelectedItem as CustomerItem;
            if (customer == null)
            {
                MessageBox.Show("Выберите заказчика.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_lines.Count == 0 && !TryAddCurrentSelection())
            {
                return;
            }

            try
            {
                string orderNumber = _orderRepository.CreateOrder(customer.Id, _currentUser.Id, _lines.ToList());
                MessageBox.Show(
                    "Заказ № " + orderNumber + " успешно оформлен и сохранен в базе данных.",
                    "Заказ создан",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка при сохранении заказа:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
