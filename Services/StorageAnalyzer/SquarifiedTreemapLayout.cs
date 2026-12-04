using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace HyperLisUI.Services.StorageAnalyzer;

public class TreemapItem
{
    public int NodeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public long Size { get; set; }
    public bool IsDirectory { get; set; }
    public string Category { get; set; } = string.Empty;
    public Color Color { get; set; }
}

public class TreemapRect
{
    public int NodeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public long Size { get; set; }
    public bool IsDirectory { get; set; }
    public string FormattedSize => StorageNode.FormatBytes(Size);
    public Rect Bounds { get; set; }
    public Color Color { get; set; }
    public Brush BackgroundBrush => new SolidColorBrush(Color);
}

public static class SquarifiedTreemapLayout
{
    public static List<TreemapRect> Calculate(List<TreemapItem> items, Rect bounds, double minArea = 100.0)
    {
        var result = new List<TreemapRect>();
        if (items == null || items.Count == 0 || bounds.Width <= 2 || bounds.Height <= 2)
            return result;

        long totalSize = items.Sum(x => x.Size);
        if (totalSize <= 0)
            return result;

        double totalArea = bounds.Width * bounds.Height;
        var validItems = items.Where(x => x.Size > 0).OrderByDescending(x => x.Size).ToList();
        if (validItems.Count == 0) return result;

        var areas = validItems.Select(x => ((double)x.Size / totalSize) * totalArea).ToList();

        Squarify(validItems, areas, 0, bounds, result, minArea);
        return result;
    }

    private static void Squarify(List<TreemapItem> items, List<double> areas, int start, Rect rect, List<TreemapRect> result, double minArea)
    {
        if (start >= items.Count || rect.Width <= 1 || rect.Height <= 1)
            return;

        int count = items.Count;
        int i = start;

        while (i < count)
        {
            double shortSide = Math.Min(rect.Width, rect.Height);
            if (shortSide < 0.001) break;

            int j = i + 1;
            while (j < count && Worst(areas, i, j + 1, shortSide) <= Worst(areas, i, j, shortSide))
            {
                j++;
            }

            double rowSum = 0;
            for (int k = i; k < j; k++) rowSum += areas[k];

            if (rect.Width >= rect.Height)
            {
                // Vertical strip (column)
                double colWidth = Math.Min(rect.Width, rowSum / rect.Height);
                double currentY = rect.Y;
                for (int k = i; k < j; k++)
                {
                    double itemHeight = colWidth > 0.0001 ? areas[k] / colWidth : 0;
                    var itemBounds = new Rect(rect.X, currentY, Math.Max(0, colWidth), Math.Max(0, itemHeight));
                    if (itemBounds.Width * itemBounds.Height >= minArea || (j - i == 1))
                    {
                        result.Add(new TreemapRect
                        {
                            NodeId = items[k].NodeId,
                            Name = items[k].Name,
                            Size = items[k].Size,
                            IsDirectory = items[k].IsDirectory,
                            Bounds = itemBounds,
                            Color = items[k].Color
                        });
                    }
                    currentY += itemHeight;
                }
                rect = new Rect(rect.X + colWidth, rect.Y, Math.Max(0, rect.Width - colWidth), rect.Height);
            }
            else
            {
                // Horizontal strip (row)
                double rowHeight = Math.Min(rect.Height, rowSum / rect.Width);
                double currentX = rect.X;
                for (int k = i; k < j; k++)
                {
                    double itemWidth = rowHeight > 0.0001 ? areas[k] / rowHeight : 0;
                    var itemBounds = new Rect(currentX, rect.Y, Math.Max(0, itemWidth), Math.Max(0, rowHeight));
                    if (itemBounds.Width * itemBounds.Height >= minArea || (j - i == 1))
                    {
                        result.Add(new TreemapRect
                        {
                            NodeId = items[k].NodeId,
                            Name = items[k].Name,
                            Size = items[k].Size,
                            IsDirectory = items[k].IsDirectory,
                            Bounds = itemBounds,
                            Color = items[k].Color
                        });
                    }
                    currentX += itemWidth;
                }
                rect = new Rect(rect.X, rect.Y + rowHeight, rect.Width, Math.Max(0, rect.Height - rowHeight));
            }

            i = j;
        }
    }

    private static double Worst(List<double> areas, int start, int end, double side)
    {
        double sum = 0;
        double max = double.MinValue;
        double min = double.MaxValue;

        for (int i = start; i < end; i++)
        {
            double a = areas[i];
            sum += a;
            if (a > max) max = a;
            if (a < min) min = a;
        }

        if (sum <= 0 || min <= 0 || side <= 0) return double.MaxValue;

        double sideSq = side * side;
        double sumSq = sum * sum;

        return Math.Max((sideSq * max) / sumSq, sumSq / (sideSq * min));
    }
}

