using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Realisation.Data;
using Realisation.Models;

namespace Realisation.Windows
{
    public partial class UserWindow : Window
    {
        private readonly User _currentUser;
        private readonly OrderRepository _orderRepository = new OrderRepository();
        private List<OrderCostItem> _allOrders = new List<OrderCostItem>();

        public UserWindow(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            GreetingTextBlock.Text = "Добро пожаловать, " + _currentUser.FIO + "!";
            LoadOrders();
            LoadProductsCatalog();
        }

        private void LoadOrders()
        {
            try
            {
                _allOrders = _orderRepository.GetOrderCosts();
                ApplyOrderFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить данные заказов:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ApplyOrderFilter()
        {
            string query = (OrderSearchTextBox.Text ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(query))
            {
                OrdersDataGrid.ItemsSource = _allOrders;
                return;
            }

            List<OrderCostItem> filtered = _allOrders
                .Where(o =>
                    (!string.IsNullOrEmpty(o.NomerZakaza) && o.NomerZakaza.ToLowerInvariant().Contains(query)) ||
                    (!string.IsNullOrEmpty(o.Zakazchik) && o.Zakazchik.ToLowerInvariant().Contains(query)) ||
                    (!string.IsNullOrEmpty(o.Produkciya) && o.Produkciya.ToLowerInvariant().Contains(query)))
                .ToList();

            OrdersDataGrid.ItemsSource = filtered;
        }

        private void LoadProductsCatalog()
        {
            try
            {
                List<ProductItem> products = _orderRepository.GetProductsWithPrice();
                ProductsDataGrid.ItemsSource = products;
                if (products.Count > 0)
                {
                    ProductsDataGrid.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить справочник продукции:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OrderSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyOrderFilter();
        }

        private void CreateOrderButton_Click(object sender, RoutedEventArgs e)
        {
            CreateOrderDialog dialog = new CreateOrderDialog(_currentUser);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void RefreshOrdersButton_Click(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void ProductsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ProductItem selectedProduct = ProductsDataGrid.SelectedItem as ProductItem;
            if (selectedProduct == null)
            {
                SpecMaterialsDataGrid.ItemsSource = null;
                MaterialCostSummaryTextBlock.Text = string.Empty;
                return;
            }

            try
            {
                List<SpecificationMaterialItem> materials = _orderRepository.GetSpecificationMaterials(selectedProduct.Id);
                SpecMaterialsDataGrid.ItemsSource = materials;
                SelectedSpecHeaderTextBlock.Text = "Спецификация для «" + selectedProduct.Naimenovanie + "»:";
                decimal totalMaterialCost = materials.Sum(m => m.StoimostNaEdinicu);
                MaterialCostSummaryTextBlock.Text = "Итого себестоимость материалов на 1 ед.: " + totalMaterialCost.ToString("N2") + " руб.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить спецификацию продукции:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }
    }
}
