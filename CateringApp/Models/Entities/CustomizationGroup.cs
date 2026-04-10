namespace CateringApp.Models.Entities
{
    public class CustomizationGroup
    {
        public int Id { get; set; }
        public int MenuItemId { get; set; }
        public string GroupName { get; set; } = string.Empty; // "Soslar", "Ekstralar"
        public bool IsRequired { get; set; } = false;
        public bool IsMultiSelect { get; set; } = false;

        // Navigation
        public MenuItem MenuItem { get; set; } = null!;
        public ICollection<CustomizationOption> Options { get; set; } = new List<CustomizationOption>();
    }

    public class CustomizationOption
    {
        public int Id { get; set; }
        public int GroupId { get; set; }
        public string OptionName { get; set; } = string.Empty;
        public decimal PriceModifier { get; set; } = 0;
        public bool IsRemovable { get; set; } = false; // soğan çıkar vb.

        // Navigation
        public CustomizationGroup Group { get; set; } = null!;
    }
}