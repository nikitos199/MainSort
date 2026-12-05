using System;
using System.IO;

namespace MainSort.Services
{
    public enum RenameAlgorithm
    {
        KeepOriginal,
        DateAndOriginal,
        CategoryAndSequential,
        CustomPrefixAndDate
    }

    public class RenameAlgorithmOption
    {
        public RenameAlgorithm Algorithm { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    public static class RenameService
    {
        public static RenameAlgorithmOption[] GetAvailableAlgorithms() => new[]
        {
            new RenameAlgorithmOption { Algorithm = RenameAlgorithm.KeepOriginal, DisplayName = "Оставить исходное имя" },
            new RenameAlgorithmOption { Algorithm = RenameAlgorithm.DateAndOriginal, DisplayName = "Дата + Исходное имя (ГГГГ-ММ-ДД_Имя)" },
            new RenameAlgorithmOption { Algorithm = RenameAlgorithm.CategoryAndSequential, DisplayName = "Категория + Порядковый номер (Категория_0001)" },
            new RenameAlgorithmOption { Algorithm = RenameAlgorithm.CustomPrefixAndDate, DisplayName = "Свой префикс + Дата и время" }
        };

        public static string GenerateNewFileName(
            string originalFilePath,
            RenameAlgorithm algorithm,
            string categoryName,
            int sequenceNumber = 1,
            string customPrefix = "")
        {
            string extension = Path.GetExtension(originalFilePath);
            string nameWithoutExt = Path.GetFileNameWithoutExtension(originalFilePath);
            string datePrefix = DateTime.Now.ToString("yyyy-MM-dd");
            string fullTimestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string prefix = string.IsNullOrWhiteSpace(customPrefix) ? "File" : customPrefix.Trim();

            string newName = algorithm switch
            {
                RenameAlgorithm.KeepOriginal => nameWithoutExt,
                RenameAlgorithm.DateAndOriginal => $"{datePrefix}_{nameWithoutExt}",
                RenameAlgorithm.CategoryAndSequential => $"{categoryName}_{sequenceNumber:D4}",
                RenameAlgorithm.CustomPrefixAndDate => $"{prefix}_{fullTimestamp}",
                _ => nameWithoutExt
            };

            foreach (char c in Path.GetInvalidFileNameChars())
            {
                newName = newName.Replace(c, '_');
            }

            return newName + extension;
        }
    }
}
