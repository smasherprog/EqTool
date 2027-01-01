namespace EQTool.Models
{
    // The colors a user picked for one spell's rows in the Triggers window, as "#AARRGGBB".
    // A null color means the default is used. Spells with both colors at their defaults aren't saved.
    public class SpellColorOverride
    {
        public string SpellName { get; set; }
        public string BarColor { get; set; }
        public string TextColor { get; set; }
    }
}
