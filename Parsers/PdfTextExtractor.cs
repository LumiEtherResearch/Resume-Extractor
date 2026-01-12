using System.Text;
using UglyToad.PdfPig;

namespace DocumentExtractor.Core.Parsers
{
    public static class PdfTextExtractor
    {
        public static string ExtractText(string filePath)
        {
            var sb = new StringBuilder();

            using (var document = PdfDocument.Open(filePath))
            {
                foreach (var page in document.GetPages())
                {
                    sb.AppendLine(page.Text);

                    // Extract text from hyperlinks (crucial for "hidden" or icon-based emails)
                    foreach (var link in page.GetHyperlinks())
                    {
                        if (!string.IsNullOrEmpty(link.Uri))
                        {
                            // Append URIs so Regex can find "mailto:user@example.com"
                            sb.AppendLine(" " + link.Uri);
                        }
                    }
                }
            }

            return sb.ToString();
        }
    }
}
