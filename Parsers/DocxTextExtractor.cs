using System.Text;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace DocumentExtractor.Core.Parsers
{
    public static class DocxTextExtractor
    {
        public static string ExtractText(string filePath)
        {
            var sb = new StringBuilder();

            try
            {
                using (var doc = WordprocessingDocument.Open(filePath, false))
                {
                    var mainPart = doc.MainDocumentPart;
                    if (mainPart == null) return string.Empty;

                    // 1. Headers (Critical: Names are often here in modern CVs)
                    foreach (var headerPart in mainPart.HeaderParts)
                    {
                        ExtractFromElement(headerPart.Header, sb);
                    }

                    // 2. Main Body (Content)
                    if (mainPart.Document != null)
                    {
                        ExtractFromElement(mainPart.Document.Body, sb);
                    }

                    // 3. Footers
                    foreach (var footerPart in mainPart.FooterParts)
                    {
                        ExtractFromElement(footerPart.Footer, sb);
                    }
                }
            }
            catch
            {
                // Fallback or ignore corrupted files
            }

            return sb.ToString();
        }

        private static void ExtractFromElement(OpenXmlElement element, StringBuilder sb)
        {
            if (element == null) return;

            // Iterate paragraphs to preserve line structure
            // This joins runs (e.g. "Fit-out" + " " + "projects") into one string "Fit-out projects"
            // This is crucial for noise filtering to work on the whole phrase
            foreach (var para in element.Descendants<Paragraph>())
            {
                var text = para.InnerText;
                if (!string.IsNullOrWhiteSpace(text))
                {
                    sb.AppendLine(text);
                }
            }
        }
    }
}
