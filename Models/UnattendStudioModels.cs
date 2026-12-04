using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace HyperLisUI.Models
{
    public class UnattendCategoryItem : INotifyPropertyChanged
    {
        private bool _isSelected;
        private string _countText = "Chưa thêm vào Workspace";

        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string IconResourceKey { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        public string CountText
        {
            get => _countText;
            set
            {
                if (_countText != value)
                {
                    _countText = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class UnattendFieldDefinition : INotifyPropertyChanged
    {
        private string _value = string.Empty;
        private bool _boolValue;

        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Hint { get; set; } = string.Empty;
        public string Type { get; set; } = "text"; // "text", "password", "select", "toggle", "textarea"
        public string Placeholder { get; set; } = string.Empty;
        public List<string> SelectOptions { get; set; } = new();
        public string VisibleWhenKey { get; set; } = string.Empty;
        public List<string> VisibleWhenValues { get; set; } = new();

        public string Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool BoolValue
        {
            get => _boolValue;
            set
            {
                if (_boolValue != value)
                {
                    _boolValue = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class UnattendChecklistOption : INotifyPropertyChanged
    {
        private bool _isChecked;

        public string Id { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsRecommended { get; set; }

        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (_isChecked != value)
                {
                    _isChecked = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class UnattendFeatureItem : INotifyPropertyChanged
    {
        private bool _isEnabled;
        private bool _isExpanded;
        private string _currentValue = string.Empty;
        private bool _boolValue;

        public string Id { get; set; } = string.Empty;
        public string CategoryId { get; set; } = string.Empty;
        public int OrderIndex { get; set; }
        public string DisplayIndex => OrderIndex.ToString("D2");
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public string Pass { get; set; } = string.Empty;
        public string Type { get; set; } = "text"; // "select", "text", "textarea", "toggle"
        public string EditorMode { get; set; } = "single"; // "single", "multi", "list", "checklist"
        public List<string> SelectOptions { get; set; } = new();
        public List<UnattendFieldDefinition> SubFields { get; set; } = new();
        public List<UnattendFieldDefinition> ListFieldSchemas { get; set; } = new();
        public List<Dictionary<string, string>> ListItems { get; set; } = new();
        public List<UnattendChecklistOption> ChecklistOptions { get; set; } = new();
        public string DefaultValue { get; set; } = string.Empty;
        public string Risk { get; set; } = string.Empty; // "danger", "warn", ""
        public string PreviewXml { get; set; } = string.Empty;

        public string GetSubValue(string key, string fallback = "")
        {
            var field = SubFields.Find(f => f.Key == key);
            return field != null ? field.Value : fallback;
        }

        public void SetSubValue(string key, string value)
        {
            var field = SubFields.Find(f => f.Key == key);
            if (field != null) field.Value = value;
        }

        public bool GetSubBool(string key, bool fallback = false)
        {
            var field = SubFields.Find(f => f.Key == key);
            return field != null ? field.BoolValue : fallback;
        }

        public void SetSubBool(string key, bool value)
        {
            var field = SubFields.Find(f => f.Key == key);
            if (field != null) field.BoolValue = value;
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                if (_isEnabled != value)
                {
                    _isEnabled = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded != value)
                {
                    _isExpanded = value;
                    OnPropertyChanged();
                }
            }
        }

        public string CurrentValue
        {
            get => _currentValue;
            set
            {
                if (_currentValue != value)
                {
                    _currentValue = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool BoolValue
        {
            get => _boolValue;
            set
            {
                if (_boolValue != value)
                {
                    _boolValue = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

