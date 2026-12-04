namespace HyperLisUI.Models
{
    public class ComboBoxItemModel
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;

        public override string ToString() => DisplayName;
    }
}

