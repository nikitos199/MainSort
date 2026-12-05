using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using MainSort.Models;
using MainSort.Services;

namespace MainSort.Views
{
    public partial class ImportDialog : Window
    {
        public Category? SelectedCategory { get; private set; }
        public RenameAlgorithm SelectedAlgorithm { get; private set; }
        public string CustomPrefix => CustomPrefixTextBox.Text;
        public bool MoveFiles => MoveFilesCheckBox.IsChecked == true;

        public ImportDialog(List<Category> categories, int filesCount)
        {
            InitializeComponent();
            FilesCountText.Text = $"Выбрано файлов для добавления: {filesCount}";

            CategoryComboBox.ItemsSource = categories;
            if (categories.Any())
                CategoryComboBox.SelectedIndex = 0;

            AlgorithmComboBox.ItemsSource = RenameService.GetAvailableAlgorithms();
            AlgorithmComboBox.SelectedIndex = 0;
        }

        private void AlgorithmComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AlgorithmComboBox.SelectedItem is RenameAlgorithmOption option)
            {
                CustomPrefixPanel.Visibility = option.Algorithm == RenameAlgorithm.CustomPrefixAndDate
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (CategoryComboBox.SelectedItem is not Category category)
            {
                System.Windows.MessageBox.Show("Пожалуйста, выберите категорию.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SelectedCategory = category;
            if (AlgorithmComboBox.SelectedItem is RenameAlgorithmOption option)
            {
                SelectedAlgorithm = option.Algorithm;
            }

            DialogResult = true;
            Close();
        }
    }
}
