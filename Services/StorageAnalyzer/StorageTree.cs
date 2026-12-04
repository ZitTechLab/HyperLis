using System;
using System.Collections.Generic;
using System.Linq;

namespace HyperLisUI.Services.StorageAnalyzer;

public class StorageTree
{
    private readonly List<StorageNode> _nodes = new(65536);
    private readonly object _lock = new();

    public int RootId { get; private set; } = -1;
    public string RootPath { get; private set; } = string.Empty;

    public long TotalAllocatedBytes
    {
        get
        {
            lock (_lock)
            {
                return (RootId >= 0 && RootId < _nodes.Count) ? _nodes[RootId].Size : 0;
            }
        }
    }

    public long TotalFileCount
    {
        get
        {
            lock (_lock)
            {
                return (RootId >= 0 && RootId < _nodes.Count) ? _nodes[RootId].FileCount : 0;
            }
        }
    }

    public long TotalFolderCount
    {
        get
        {
            lock (_lock)
            {
                return _nodes.Count(n => n.Kind == StorageItemKind.Dir);
            }
        }
    }

    public StorageTree(string rootPath, string rootName)
    {
        RootPath = rootPath;
        var root = new StorageNode
        {
            Id = 0,
            Name = rootName,
            FullPath = rootPath,
            Kind = StorageItemKind.Dir,
            ParentId = -1,
            Category = StorageCategoryHelper.CatSystem
        };
        _nodes.Add(root);
        RootId = 0;
    }

    public StorageNode? GetNode(int id)
    {
        lock (_lock)
        {
            if (id >= 0 && id < _nodes.Count)
                return _nodes[id];
            return null;
        }
    }

    public List<StorageNode> GetChildren(int parentId)
    {
        lock (_lock)
        {
            var result = new List<StorageNode>();
            if (parentId >= 0 && parentId < _nodes.Count)
            {
                var parent = _nodes[parentId];
                foreach (var childId in parent.ChildrenIds)
                {
                    if (childId >= 0 && childId < _nodes.Count)
                        result.Add(_nodes[childId]);
                }
            }
            return result;
        }
    }

    public List<StorageNode> GetPathAncestors(int nodeId)
    {
        lock (_lock)
        {
            var list = new List<StorageNode>();
            int current = nodeId;
            while (current >= 0 && current < _nodes.Count)
            {
                list.Add(_nodes[current]);
                current = _nodes[current].ParentId;
            }
            list.Reverse();
            return list;
        }
    }

    public int AddNode(int parentId, string name, string fullPath, StorageItemKind kind, long size, long fileCount, string category, bool isDenied = false, DateTime? modified = null)
    {
        lock (_lock)
        {
            int newId = _nodes.Count;
            var node = new StorageNode
            {
                Id = newId,
                Name = name,
                FullPath = fullPath,
                ParentId = parentId,
                Kind = kind,
                Size = size,
                FileCount = fileCount,
                Category = category,
                IsDenied = isDenied,
                LastModified = modified
            };
            _nodes.Add(node);

            if (parentId >= 0 && parentId < _nodes.Count)
            {
                _nodes[parentId].ChildrenIds.Add(newId);
            }

            return newId;
        }
    }

    public void PropagateSize(int nodeId, long deltaBytes, long deltaFiles)
    {
        if (deltaBytes == 0 && deltaFiles == 0) return;

        lock (_lock)
        {
            int current = nodeId;
            while (current >= 0 && current < _nodes.Count)
            {
                _nodes[current].Size += deltaBytes;
                _nodes[current].FileCount += deltaFiles;
                current = _nodes[current].ParentId;
            }
        }
    }

    public Dictionary<string, long> GetCategoryDistribution()
    {
        lock (_lock)
        {
            var dict = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase)
            {
                [StorageCategoryHelper.CatSystem] = 0,
                [StorageCategoryHelper.CatApps] = 0,
                [StorageCategoryHelper.CatMedia] = 0,
                [StorageCategoryHelper.CatArchives] = 0,
                [StorageCategoryHelper.CatDocuments] = 0,
                [StorageCategoryHelper.CatOther] = 0
            };

            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                if (n.Kind == StorageItemKind.File || n.Kind == StorageItemKind.SmallFiles)
                {
                    if (dict.ContainsKey(n.Category))
                        dict[n.Category] += n.Size;
                    else
                        dict[StorageCategoryHelper.CatOther] += n.Size;
                }
            }

            return dict;
        }
    }

    public List<StorageNode> GetLargestFolders(int maxCount = 5)
    {
        lock (_lock)
        {
            if (RootId < 0 || RootId >= _nodes.Count) return new();
            var root = _nodes[RootId];
            return root.ChildrenIds
                .Select(id => _nodes[id])
                .Where(n => n.Kind == StorageItemKind.Dir && n.Size > 0)
                .OrderByDescending(n => n.Size)
                .Take(maxCount)
                .ToList();
        }
    }

    public List<StorageNode> Search(string query, int maxResults = 100)
    {
        if (string.IsNullOrWhiteSpace(query)) return new();
        string q = query.Trim();

        lock (_lock)
        {
            return _nodes
                .Where(n => n.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(n => n.Size)
                .Take(maxResults)
                .ToList();
        }
    }

    public int TotalNodeCount
    {
        get
        {
            lock (_lock) { return _nodes.Count; }
        }
    }
}

