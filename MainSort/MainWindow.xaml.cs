using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LibVLCSharp.Shared;
using MainSort.Models;
using MainSort.Services;
using MainSort.Views;

namespace MainSort
{
    public class FileDisplayItem
    {
        public int Id { get; set; }
        public string TypeBadge { get; set; } = string.Empty;
        public string CurrentName { get; set; } = string.Empty;
        public string OriginalName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public bool IsVideo { get; set; }
        public string AddedDateFormatted { get; set; } = string.Empty;
    }

    public partial class MainWindow : Window
    {
        private readonly FileManagerService _fileService = new();
        private LibVLC? _libVLC;
        private MediaPlayer? _mediaPlayer;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _libVLC = new LibVLC("--no-audio"); // Без звука для комфортного превью при наведении
            _mediaPlayer = new MediaPlayer(_libVLC);
            PreviewVideoView.MediaPlayer = _mediaPlayer;

            string? savedRoot = _fileService.GetRootStoragePath();
            if (!string.IsNullOrWhiteSpace(savedRoot))
            {
                RootPathTextBox.Text = savedRoot;
            }

            RefreshCategories();
            RefreshFiles();
        }

        private void MainWindow_Closed(object? sender, EventArgs e)
        {
            _mediaPlayer?.Stop();
            _mediaPlayer?.Dispose();
            _libVLC?.Dispose();
        }

        private void RefreshCategories()
        {
            var categories = _fileService.GetCategories();
            var list = new List<Category>
            {
                new Category { Id = 0, Name = "Все файлы" }
            };
            list.AddRange(categories);

            int prevSelectedId = (CategoriesListBox.SelectedItem as Category)?.Id ?? 0;
            CategoriesListBox.ItemsSource = list;
            CategoriesListBox.SelectedItem = list.FirstOrDefault(c => c.Id == prevSelectedId) ?? list.First();
        }

        private void RefreshFiles()
        {
            int? selectedCategoryId = (CategoriesListBox.SelectedItem as Category)?.Id;
            var files = _fileService.GetFiles(selectedCategoryId);

            FilesDataGrid.ItemsSource = files.Select(f => new FileDisplayItem
            {
                Id = f.Id,
                TypeBadge = f.IsVideo ? "🎬 Видео" : "📄 Файл",
                CurrentName = f.CurrentName,
                OriginalName = f.OriginalName,
                CategoryName = f.Category?.Name ?? "—",
                FullPath = f.FullPath,
                IsVideo = f.IsVideo,
                AddedDateFormatted = f.AddedDate.ToString("dd.MM.yyyy HH:mm")
            }).ToList();
        }

        private void SelectRootFolder_Click(object sender, RoutedEventArgs e)
        {
            using var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Выберите корневую папку для хранения отсортированных файлов"
            };

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                _fileService.SetRootStoragePath(dialog.SelectedPath);
                RootPathTextBox.Text = dialog.SelectedPath;
                StatusTextBlock.Text = $"Папка хранения установлена: {dialog.SelectedPath}";
            }
        }

        private void CreateCategory_Click(object sender, RoutedEventArgs e)
        {
            string rootPath = RootPathTextBox.Text;
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                System.Windows.MessageBox.Show("Сначала выберите папку хранения данных.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string catName = NewCategoryTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(catName))
            {
                System.Windows.MessageBox.Show("Введите название категории.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _fileService.CreateCategory(rootPath, catName);
            NewCategoryTextBox.Clear();
            RefreshCategories();
            StatusTextBlock.Text = $"Категория «{catName}» создана.";
        }

        private void CategoriesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshFiles();
        }

        private void AddFiles_Click(object sender, RoutedEventArgs e)
        {
            var openDialog = new Microsoft.Win32.OpenFileDialog
            {
                Multiselect = true,
                Title = "Выберите файлы для добавления и сортировки"
            };

            if (openDialog.ShowDialog() == true)
            {
                ProcessIncomingFiles(openDialog.FileNames);
            }
        }

        private void Window_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                ProcessIncomingFiles(files);
            }
        }

        private void ProcessIncomingFiles(string[] filePaths)
        {
            string rootPath = RootPathTextBox.Text;
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                System.Windows.MessageBox.Show("Сначала выберите папку для хранения данных!", "Не выбрана папка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var categories = _fileService.GetCategories();
            if (!categories.Any())
            {
                System.Windows.MessageBox.Show("Создайте хотя бы одну категорию перед загрузкой файлов.", "Нет категорий", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new ImportDialog(categories, filePaths.Length) { Owner = this };
            if (dialog.ShowDialog() == true && dialog.SelectedCategory != null)
            {
                int imported = 0;
                foreach (string path in filePaths)
                {
                    if (File.Exists(path))
                    {
                        _fileService.ImportFile(
                            path,
                            rootPath,
                            dialog.SelectedCategory,
                            dialog.SelectedAlgorithm,
                            dialog.CustomPrefix,
                            dialog.MoveFiles);
                        imported++;
                    }
                }

                RefreshFiles();
                StatusTextBlock.Text = $"Добавлено файлов: {imported} в категорию «{dialog.SelectedCategory.Name}».";
            }
        }

        private void FileRow_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (sender is DataGridRow row && row.Item is FileDisplayItem item)
            {
                if (item.IsVideo && File.Exists(item.FullPath) && _libVLC != null && _mediaPlayer != null)
                {
                    PreviewTitleText.Text = item.CurrentName;
                    VideoPreviewPopup.IsOpen = true;
                    using var media = new Media(_libVLC, new Uri(item.FullPath));
                    _mediaPlayer.Play(media);
                }
            }
        }

        private void FileRow_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (VideoPreviewPopup.IsOpen)
            {
                _mediaPlayer?.Stop();
                VideoPreviewPopup.IsOpen = false;
            }
        }

        private void FilesDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (FilesDataGrid.SelectedItem is FileDisplayItem item && File.Exists(item.FullPath))
            {
                Process.Start(new ProcessStartInfo(item.FullPath) { UseShellExecute = true });
            }
        }
    }
}