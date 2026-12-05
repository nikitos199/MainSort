using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MainSort.Data;
using MainSort.Models;
using Microsoft.EntityFrameworkCore;

namespace MainSort.Services
{
    public class FileManagerService
    {
        private static readonly string[] VideoExtensions =
            { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm", ".m4v" };

        public static bool IsVideoFile(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            return VideoExtensions.Contains(ext);
        }

        public string? GetRootStoragePath()
        {
            using var db = new AppDbContext();
            return db.Settings.FirstOrDefault(s => s.Key == "RootStoragePath")?.Value;
        }

        public void SetRootStoragePath(string path)
        {
            using var db = new AppDbContext();
            var setting = db.Settings.FirstOrDefault(s => s.Key == "RootStoragePath");
            if (setting == null)
            {
                db.Settings.Add(new AppSetting { Key = "RootStoragePath", Value = path });
            }
            else
            {
                setting.Value = path;
            }
            db.SaveChanges();
        }

        public List<Category> GetCategories()
        {
            using var db = new AppDbContext();
            return db.Categories.OrderBy(c => c.Name).ToList();
        }

        public List<MediaFile> GetFiles(int? categoryId = null)
        {
            using var db = new AppDbContext();
            var query = db.MediaFiles.Include(f => f.Category).AsQueryable();
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(f => f.CategoryId == categoryId.Value);
            }
            return query.OrderByDescending(f => f.AddedDate).ToList();
        }

        public Category CreateCategory(string rootStoragePath, string categoryName)
        {
            using var db = new AppDbContext();

            string safeFolderName = string.Join("_", categoryName.Split(Path.GetInvalidFileNameChars())).Trim();
            if (string.IsNullOrWhiteSpace(safeFolderName))
                safeFolderName = "Category_" + DateTime.Now.Ticks;

            string fullCategoryPath = Path.Combine(rootStoragePath, safeFolderName);
            Directory.CreateDirectory(fullCategoryPath);

            var category = new Category
            {
                Name = categoryName.Trim(),
                FolderName = safeFolderName
            };

            db.Categories.Add(category);
            db.SaveChanges();
            return category;
        }

        public MediaFile ImportFile(
            string sourceFilePath,
            string rootStoragePath,
            Category targetCategory,
            RenameAlgorithm algorithm,
            string customPrefix = "",
            bool moveFile = false)
        {
            using var db = new AppDbContext();

            int countInCategory = db.MediaFiles.Count(f => f.CategoryId == targetCategory.Id) + 1;

            string newFileName = RenameService.GenerateNewFileName(
                sourceFilePath, algorithm, targetCategory.Name, countInCategory, customPrefix);

            string targetDirectory = Path.Combine(rootStoragePath, targetCategory.FolderName);
            Directory.CreateDirectory(targetDirectory);

            string destinationPath = Path.Combine(targetDirectory, newFileName);

            int duplicateCounter = 1;
            while (File.Exists(destinationPath))
            {
                string nameOnly = Path.GetFileNameWithoutExtension(newFileName);
                string ext = Path.GetExtension(newFileName);
                destinationPath = Path.Combine(targetDirectory, $"{nameOnly}({duplicateCounter}){ext}");
                duplicateCounter++;
            }

            if (moveFile)
                File.Move(sourceFilePath, destinationPath);
            else
                File.Copy(sourceFilePath, destinationPath);

            var mediaFile = new MediaFile
            {
                OriginalName = Path.GetFileName(sourceFilePath),
                CurrentName = Path.GetFileName(destinationPath),
                FullPath = destinationPath,
                Extension = Path.GetExtension(destinationPath).ToLowerInvariant(),
                IsVideo = IsVideoFile(destinationPath),
                AddedDate = DateTime.Now,
                CategoryId = targetCategory.Id
            };

            db.MediaFiles.Add(mediaFile);
            db.SaveChanges();

            return mediaFile;
        }
    }
}
