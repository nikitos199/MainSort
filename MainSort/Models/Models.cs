using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MainSort.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string FolderName { get; set; } = string.Empty;

        public ICollection<MediaFile> Files { get; set; } = new List<MediaFile>();
    }

    public class MediaFile
    {
        [Key]
        public int Id { get; set; }
        public string OriginalName { get; set; } = string.Empty;
        public string CurrentName { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public string Extension { get; set; } = string.Empty;
        public bool IsVideo { get; set; }
        public DateTime AddedDate { get; set; }

        public int CategoryId { get; set; }
        public Category? Category { get; set; }
    }

    public class AppSetting
    {
        [Key]
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }
}
