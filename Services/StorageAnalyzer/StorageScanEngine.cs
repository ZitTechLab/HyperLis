using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace HyperLisUI.Services.StorageAnalyzer;

public class StorageScanProgress
{
    public long ScannedFiles { get; set; }
    public long ScannedFolders { get; set; }
    public long ScannedBytes { get; set; }
    public long ErrorCount { get; set; }
    public string CurrentDirectory { get; set; } = string.Empty;
    public double Percent { get; set; }
    public double ElapsedSeconds { get; set; }
}

public class StorageScanEngine
{
    #region Win32 API
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern uint GetCompressedFileSizeW(string lpFileName, out uint lpFileSizeHigh);

    private const uint INVALID_FILE_SIZE = 0xFFFFFFFF;
    private const int FILE_ATTRIBUTE_OFFLINE = 0x00001000;
    private const int FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS = 0x00400000;
    private const int FILE_ATTRIBUTE_RECALL_ON_OPEN = 0x00040000;
    private const int FILE_ATTRIBUTE_SPARSE_FILE = 0x00000200;
    private const int FILE_ATTRIBUTE_COMPRESSED = 0x00000800;

    private static long GetAllocatedFileSize(string filePath, long logicalLength, FileAttributes attributes)
    {
        int attrVal = (int)attributes;
        // Check if cloud file placeholder (OneDrive, Dropbox, etc.)
        if ((attrVal & (FILE_ATTRIBUTE_OFFLINE | FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS)) != 0)
        {
            return 0;
        }

        // Check if compressed or sparse
        if ((attrVal & (FILE_ATTRIBUTE_COMPRESSED | FILE_ATTRIBUTE_SPARSE_FILE | FILE_ATTRIBUTE_RECALL_ON_OPEN)) != 0)
        {
            uint high;
            uint low = GetCompressedFileSizeW(filePath, out high);
            if (low != INVALID_FILE_SIZE || Marshal.GetLastWin32Error() == 0)
            {
                return ((long)high << 32) | low;
            }
        }

        // Standard NTFS 4KB cluster alignment
        if (logicalLength <= 700) return 0; // Resident in MFT
        return (logicalLength + 4095) & ~4095;
    }
    #endregion

    public const int MaxFilesPerDirectory = 60;
    public const long MinFileKeepSize = 1024 * 1024; // 1 MB

    public event Action<StorageScanProgress>? ProgressChanged;

    public async Task<StorageTree> ScanDriveOrFolderAsync(string rootPath, string displayName, CancellationToken ct)
    {
        return await Task.Run(() => RunScan(rootPath, displayName, ct), ct);
    }

    private StorageTree RunScan(string rootPath, string displayName, CancellationToken ct)
    {
        var tree = new StorageTree(rootPath, displayName);
        var queue = new ConcurrentQueue<(int ParentNodeId, string DirPath)>();

        queue.Enqueue((tree.RootId, rootPath));

        long totalFiles = 0;
        long totalDirs = 0;
        long totalBytes = 0;
        long totalErrors = 0;
        string currentDir = rootPath;

        var stopwatch = Stopwatch.StartNew();
        var lastReportTime = Stopwatch.StartNew();

        int workerCount = Math.Clamp(Environment.ProcessorCount, 2, 8);
        int activeWorkers = 0;
        var wakeEvent = new ManualResetEventSlim(false);

        var workers = new Task[workerCount];
        for (int w = 0; w < workerCount; w++)
        {
            workers[w] = Task.Run(() =>
            {
                while (!ct.IsCancellationRequested)
                {
                    if (queue.TryDequeue(out var job))
                    {
                        Interlocked.Increment(ref activeWorkers);
                        wakeEvent.Reset();

                        try
                        {
                            currentDir = job.DirPath;
                            ProcessDirectory(tree, job.ParentNodeId, job.DirPath, queue,
                                ref totalFiles, ref totalDirs, ref totalBytes, ref totalErrors);
                        }
                        catch (Exception)
                        {
                            Interlocked.Increment(ref totalErrors);
                        }
                        finally
                        {
                            if (Interlocked.Decrement(ref activeWorkers) == 0 && queue.IsEmpty)
                            {
                                wakeEvent.Set();
                            }
                        }
                    }
                    else
                    {
                        if (Volatile.Read(ref activeWorkers) == 0 && queue.IsEmpty)
                        {
                            break;
                        }
                        // Short sleep waiting for other workers to enqueue subdirectories
                        Thread.Sleep(5);
                    }

                    // Throttled progress report
                    if (lastReportTime.ElapsedMilliseconds >= 120)
                    {
                        lock (lastReportTime)
                        {
                            if (lastReportTime.ElapsedMilliseconds >= 120)
                            {
                                lastReportTime.Restart();
                                ProgressChanged?.Invoke(new StorageScanProgress
                                {
                                    ScannedFiles = Volatile.Read(ref totalFiles),
                                    ScannedFolders = Volatile.Read(ref totalDirs),
                                    ScannedBytes = Volatile.Read(ref totalBytes),
                                    ErrorCount = Volatile.Read(ref totalErrors),
                                    CurrentDirectory = currentDir,
                                    ElapsedSeconds = stopwatch.Elapsed.TotalSeconds
                                });
                            }
                        }
                    }
                }
            }, ct);
        }

        Task.WaitAll(workers, CancellationToken.None);

        ProgressChanged?.Invoke(new StorageScanProgress
        {
            ScannedFiles = totalFiles,
            ScannedFolders = totalDirs,
            ScannedBytes = totalBytes,
            ErrorCount = totalErrors,
            CurrentDirectory = "Completed",
            Percent = 100,
            ElapsedSeconds = stopwatch.Elapsed.TotalSeconds
        });

        return tree;
    }

    private void ProcessDirectory(
        StorageTree tree,
        int parentNodeId,
        string dirPath,
        ConcurrentQueue<(int ParentNodeId, string DirPath)> queue,
        ref long totalFiles,
        ref long totalDirs,
        ref long totalBytes,
        ref long totalErrors)
    {
        DirectoryInfo dirInfo;
        try
        {
            dirInfo = new DirectoryInfo(dirPath);
            if (!dirInfo.Exists) return;
        }
        catch (Exception)
        {
            Interlocked.Increment(ref totalErrors);
            return;
        }

        var subDirsToQueue = new List<(int NodeId, string Path)>();
        var filesList = new List<(string Name, string FullPath, long Size, string Category, DateTime? Modified)>();

        long dirAddedBytes = 0;
        long dirAddedFiles = 0;

        // 1. Enumerate Subdirectories
        try
        {
            foreach (var subDir in dirInfo.EnumerateDirectories())
            {
                // Skip Reparse Points (Junctions, Symlinks) to prevent infinite loops and double counting
                if ((subDir.Attributes & FileAttributes.ReparsePoint) != 0)
                    continue;

                // Skip unhydrated cloud placeholder directories
                int attrVal = (int)subDir.Attributes;
                if ((attrVal & (FILE_ATTRIBUTE_OFFLINE | FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS)) != 0)
                    continue;

                string subName = subDir.Name;
                string subPath = subDir.FullName;
                string category = StorageCategoryHelper.DetectCategory(subPath, true);

                int subNodeId = tree.AddNode(parentNodeId, subName, subPath, StorageItemKind.Dir, 0, 0, category, false, subDir.LastWriteTime);
                subDirsToQueue.Add((subNodeId, subPath));
                Interlocked.Increment(ref totalDirs);
            }
        }
        catch (UnauthorizedAccessException)
        {
            Interlocked.Increment(ref totalErrors);
            var node = tree.GetNode(parentNodeId);
            if (node != null) node.IsDenied = true;
        }
        catch (Exception)
        {
            Interlocked.Increment(ref totalErrors);
        }

        // 2. Enumerate Files
        try
        {
            foreach (var file in dirInfo.EnumerateFiles())
            {
                long allocSize = GetAllocatedFileSize(file.FullName, file.Length, file.Attributes);
                string cat = StorageCategoryHelper.DetectCategory(file.FullName, false);
                filesList.Add((file.Name, file.FullName, allocSize, cat, file.LastWriteTime));

                dirAddedBytes += allocSize;
                dirAddedFiles++;
            }
        }
        catch (UnauthorizedAccessException)
        {
            Interlocked.Increment(ref totalErrors);
            var node = tree.GetNode(parentNodeId);
            if (node != null) node.IsDenied = true;
        }
        catch (Exception)
        {
            Interlocked.Increment(ref totalErrors);
        }

        // 3. Compact file storage: Keep top N files, fold small ones
        if (filesList.Count > MaxFilesPerDirectory)
        {
            var sorted = filesList.OrderByDescending(f => f.Size).ToList();
            long smallSize = 0;
            int smallCount = 0;

            for (int i = 0; i < sorted.Count; i++)
            {
                var f = sorted[i];
                if (i < MaxFilesPerDirectory && f.Size >= MinFileKeepSize)
                {
                    tree.AddNode(parentNodeId, f.Name, f.FullPath, StorageItemKind.File, f.Size, 1, f.Category, false, f.Modified);
                }
                else
                {
                    smallSize += f.Size;
                    smallCount++;
                }
            }

            if (smallCount > 0)
            {
                tree.AddNode(parentNodeId, $"... ({smallCount} smaller files)", dirPath, StorageItemKind.SmallFiles, smallSize, smallCount, StorageCategoryHelper.CatOther, false, null);
            }
        }
        else
        {
            foreach (var f in filesList)
            {
                tree.AddNode(parentNodeId, f.Name, f.FullPath, StorageItemKind.File, f.Size, 1, f.Category, false, f.Modified);
            }
        }

        Interlocked.Add(ref totalFiles, dirAddedFiles);
        Interlocked.Add(ref totalBytes, dirAddedBytes);

        // Propagate size up to root
        tree.PropagateSize(parentNodeId, dirAddedBytes, dirAddedFiles);

        // Push subdirectories into BFS queue
        foreach (var sub in subDirsToQueue)
        {
            queue.Enqueue(sub);
        }
    }
}

