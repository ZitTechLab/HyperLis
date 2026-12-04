using System;
using System.Collections.Generic;

namespace HyperLisUI.Services.StorageAnalyzer;

public enum StorageItemKind
{
    Dir,
    File,
    SmallFiles,
    Mount
}

public class StorageNode
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public long Size { get; set; }
    public long FileCount { get; set; }
    public int ParentId { get; set; } = -1;
    public List<int> ChildrenIds { get; } = new(8);
    public StorageItemKind Kind { get; set; } = StorageItemKind.Dir;
    public string Category { get; set; } = StorageCategoryHelper.CatOther;
    public bool IsDenied { get; set; }
    public DateTime? LastModified { get; set; }

    public bool IsDirectory => Kind == StorageItemKind.Dir;

    public string DisplayType => Kind switch
    {
        StorageItemKind.Dir => Helpers.LocalizationService.Get("SSA_FolderType"),
        StorageItemKind.SmallFiles => Helpers.LocalizationService.Get("SSA_SmallFilesType"),
        StorageItemKind.Mount => Helpers.LocalizationService.Get("SSA_MountType"),
        _ => StorageCategoryHelper.GetLocalizedName(Category)
    };

    public string FormattedSize => FormatBytes(Size);

    public static string FormatBytes(long bytes)
    {
        if (bytes < 0) bytes = 0;
        string[] units = { "B", "KB", "MB", "GB", "TB", "PB" };
        double val = bytes;
        int unitIndex = 0;
        while (val >= 1024 && unitIndex < units.Length - 1)
        {
            val /= 1024;
            unitIndex++;
        }
        return unitIndex == 0 ? $"{val:0} {units[unitIndex]}" : $"{val:0.#} {units[unitIndex]}";
    }
}

