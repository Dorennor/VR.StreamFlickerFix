namespace VR.StreamFlickerFix.Models
{
    internal record AppSettings
    {
        // Plain setters: with init, the JSON source generator replaces the default of a missing property with false.
        public bool FixEnabled { get; set; }

        public bool StartWithWindows { get; set; } = true;
    }
}
