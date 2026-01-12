using PhoneNumbers;
using System.Text.RegularExpressions;

namespace DocumentExtractor.Core.Normalization
{
    public class PhoneNormalizationResult
    {
        public bool IsValid { get; set; }

        public string CountryCode { get; set; } = "";
        public string CountryRegion { get; set; } = "";   // IN, US, etc.
        public string E164 { get; set; } = "";

        public string WhatsAppNumber { get; set; } = "";
        public string WhatsAppLink { get; set; } = "";

        public string Reason { get; set; } = "";
    }

    public static class PhoneNormalizer
    {
        private static readonly PhoneNumberUtil PhoneUtil = PhoneNumberUtil.GetInstance();

        /// <summary>
        /// Normalizes a raw phone number using libphonenumber.
        /// Default region is US ("US") unless overridden.
        /// </summary>
        public static PhoneNormalizationResult Normalize(string? rawPhone, string defaultRegion = "US")
        {
            var result = new PhoneNormalizationResult();

            if (string.IsNullOrWhiteSpace(rawPhone))
            {
                result.Reason = "Empty phone";
                return result;
            }

            // Remove everything except digits and leading +
            rawPhone = Regex.Replace(rawPhone, @"(?!^\+)[^\d]", "");

            PhoneNumber phone;

            try
            {
                phone = PhoneUtil.Parse(rawPhone, defaultRegion);
            }
            catch
            {
                result.Reason = "Parsing failed";
                return result;
            }

            if (!PhoneUtil.IsValidNumber(phone))
            {
                result.Reason = "Invalid phone number";
                return result;
            }

            var region = PhoneUtil.GetRegionCodeForNumber(phone) ?? "";

            // Indian mobile validation (stricter)
            if (region == "IN" && !IsValidIndianMobile(phone))
            {
                result.Reason = "Invalid Indian mobile";
                return result;
            }

            result.CountryCode = phone.CountryCode.ToString();
            result.CountryRegion = region;
            result.E164 = PhoneUtil.Format(phone, PhoneNumberFormat.E164);

            result.WhatsAppNumber = result.E164.TrimStart('+');
            result.WhatsAppLink = $"https://wa.me/{result.WhatsAppNumber}";

            result.IsValid = true;
            return result;
        }

        /// <summary>
        /// Strict Indian mobile validation:
        /// - 10 digits
        /// - Starts with 6–9
        /// - Not all digits same
        /// </summary>
        private static bool IsValidIndianMobile(PhoneNumber phone)
        {
            var national = phone.NationalNumber.ToString();

            if (national.Length != 10)
                return false;

            if (national[0] < '6' || national[0] > '9')
                return false;

            // Reject 9999999999, 8888888888 etc.
            if (new string(national[0], national.Length) == national)
                return false;

            return true;
        }
    }
}
