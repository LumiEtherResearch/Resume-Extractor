namespace DocumentExtractor.Core.Models
{
    public class ContactInfo
    {
        // ✅ Existing fields — UNTOUCHED
        public string Name { get; set; } = "Not Found";
        public string Email { get; set; } = "Not Found";
        public string Phone { get; set; } = "Not Found";
        public string Address { get; set; } = "Not Found";
        public string SourceFile { get; set; } = string.Empty;

        // ✅ New fields — OPTIONAL, SAFE, NON-BREAKING
        public string PhoneRaw { get; set; } = "";
        public string PhoneE164 { get; set; } = "";
        public string Country { get; set; } = "";
        public bool IsIndian { get; set; } = false;
        public string WhatsAppLink { get; set; } = "";
        
        // ✅ New fields — OPTIONAL, SAFE, NON-BREAKING (Phase 2 Additions)
        public string PersonalLocation { get; set; } = "Not Found";
        public string LocationHint { get; set; } = "Not Found";
        public string LocationSource { get; set; } = "None"; // Resume Body, Filename, or None
    }
}
