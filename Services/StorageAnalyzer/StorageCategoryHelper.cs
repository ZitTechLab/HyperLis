using System;
using System.IO;

namespace HyperLisUI.Services.StorageAnalyzer;

public static class StorageCategoryHelper
{
    public const string CatSystem = "System & Windows";
    public const string CatApps = "Applications";
    public const string CatMedia = "Media & Photos";
    public const string CatArchives = "Archives & Disk Images";
    public const string CatDocuments = "Documents & Code";
    public const string CatOther = "Other";

    public static string DetectCategory(string fullPath, bool isDirectory)
    {
        if (isDirectory)
        {
            string lower = fullPath.ToLowerInvariant();
            if (lower.Contains(@"\windows") || lower.Contains(@"\recovery") || lower.Contains(@"\$recycle.bin"))
                return CatSystem;
            if (lower.Contains(@"\program files") || lower.Contains(@"\program files (x86)") || lower.Contains(@"\programdata\package cache"))
                return CatApps;
            return CatOther;
        }

        string ext = Path.GetExtension(fullPath).ToLowerInvariant();
        return ext switch
        {
            ".sys" or ".dll" or ".drv" or ".ocx" or ".cat" or ".mui" or ".dat" or ".bin" or ".manifest" => CatSystem,
            ".exe" or ".msi" or ".msp" or ".appx" or ".msix" or ".lnk" or ".bat" or ".cmd" or ".ps1" => CatApps,
            ".mp4" or ".mkv" or ".avi" or ".mov" or ".wmv" or ".flv" or ".webm" or
            ".mp3" or ".flac" or ".wav" or ".m4a" or ".aac" or ".ogg" or
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".webp" or ".svg" or ".ico" or ".psd" or ".raw" => CatMedia,
            ".zip" or ".rar" or ".7z" or ".tar" or ".gz" or ".bz2" or ".xz" or
            ".iso" or ".wim" or ".esd" or ".vhd" or ".vhdx" or ".vmdk" => CatArchives,
            ".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx" or ".ppt" or ".pptx" or
            ".txt" or ".csv" or ".rtf" or ".json" or ".xml" or ".md" or ".log" or
            ".cs" or ".cpp" or ".c" or ".h" or ".py" or ".rs" or ".js" or ".ts" or ".html" or ".css" => CatDocuments,
            _ => CatOther
        };
    }

    public static string GetLocalizedName(string category)
    {
        return category switch
        {
            CatSystem => Helpers.LocalizationService.Get("SSA_CatSystem"),
            CatApps => Helpers.LocalizationService.Get("SSA_CatApps"),
            CatMedia => Helpers.LocalizationService.Get("SSA_CatMedia"),
            CatArchives => Helpers.LocalizationService.Get("SSA_CatArchives"),
            CatDocuments => Helpers.LocalizationService.Get("SSA_CatDocuments"),
            CatOther => Helpers.LocalizationService.Get("SSA_CatOther"),
            _ => category
        };
    }
}

