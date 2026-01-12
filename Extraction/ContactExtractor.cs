using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using DocumentExtractor.Core.Models;
using DocumentExtractor.Core.NER;
using DocumentExtractor.Core.Normalization; // Preserved for phone normalization

namespace DocumentExtractor.Core.Extraction
{
    public static class ContactExtractor
    {
        private static readonly string[] SectionHeaders = { 
            "experience", "education", "skills", "projects", "summary", 
            "objective", "profile", "contact", "personal", "hobbies",
            "languages", "achievements", "certifications", "training",
            // Added to fix regression
            "core competencies", "academic qualification", "academic qualifications", 
            "professional experience", "career profile", "declaration", "personal profile",
            "organizational experience", "quick learner", "contracts administration",
            "key result areas", "overall responsibilities", "responsibilities",
            "significant accomplishments", "accomplishments", "personal details", "personal vitae", "vitae",
            "academic details"
        };

        private static readonly string[] BusinessSuffixes = {
            "services", "solutions", "systems", "technologies", "consultancy", 
            "group", "limited", "pvt", "ltd", "corp", "inc", "pmc", "sas", "llc",
            "construction", "engineering", "management", "logistics", "industries",
            "international", "global", "enterprise", "ventures", "associates"
        };
        
        // Titles to strip for noise check, but valuable for scoring
        private static readonly string[] ProfessionalTitles = {
            "mr", "mrs", "ms", "miss", "dr", "er", "prof", "eng", "adv", "ar"
        };

        private static readonly string[] NoiseWords = { 
            "curriculum vitae", "resume", "cv", "position", "an overall", 
            "page", "date", "skype", "specialist", "years of",
            "total experience", "work experience", "current location", 
            "notice period", "overall experience", "profile summary",
            "senior", "junior", "lead", "manager", "director", "engineer", 
            "associate", "coordinator", "analyst", "execution", "planning", "design",
            "multiple", "autocad", "auto cad", "nagpur", "vidyanagar", "asst", "assistant", 
            "skills", "location", "address", "projects", "summary", "objective",
            // New additions from user feedback
            "professional profile", "quantity surveying", "professional synopsis", "cost monitoring",
            "fit-out", "discipline", "specialities", "softwares known", "personal skills",
            "office", "quantity surveyor", "procurement", "schedule", "competencies", "qualification",
            "nationality", "undergone training", "languages known", "languages",
            // Fix for Rohan Acharya (Marital Status being picked up)
            "marital status", "marrital status", "married", "unmarried", "single",
            "gender", "date of birth", "dob", "religion", "caste",
            // Fix for Location/City names being picked up (User reported "Hyd")
            "hyd", "hyderabad", "blore", "bangalore", "bengaluru", "mumbai", "bombay",
            "pune", "poona", "delhi", "new delhi", "noida", "gurgaon", "gurugram",
            "chennai", "madras", "kolkata", "calcutta", "ahmedabad", "surat", "jaipur",
            // Latest Fix: Country/Place noise
            "oman", "uae", "kuwait", "qatar", "bahrain", "saudi", "arabia",
            // Fix for "My Home" being split into "Home"
            "home"
        };

        private static readonly string[] SpecificCompanies = {
            "afcons", "arabtec", "flash", "gleeds", "hallmark", "hill", "hiranandani", 
            "itd", "jll", "kalpataru", "l&t", "level", "liquid", "lsr", "macdonald", 
            "mero", "mitsubishi", "msceb", "my home", "ncc", "arabian", "construction", 
            "project", "aecom", "hajiry", "wsp", "cbre", "e&y", "binladin", "atkins",
            "reliance", "infosys", "wipro", "hcl", "cognizant", "accenture", 
            "turner", "uflex", "shimizu", "terrazzo", "phoenix", "ramky", "self",
            "pmc", "sas", "services", "panchshil", "urbanrise", "sravanthi", "shimzu",
            "rainbow", "prg", "bscpl", "cccl", "gvpr", "homecrete", "suroj",
            "tata", "dawood", "equate"
        };
        
        // --- LOCATION EVIDENCE DATA (MANDATORY) ---
        // --- LOCATION EVIDENCE DATA (MANDATORY) ---
        private static readonly string[] MandatedCities = {
            // Tier 1
            "mysuru", "mysore", "hubli", "dharwad", "mangaluru", "mangalore", 
            "belagavi", "belgaum", "tumakuru", "shivamogga", "udupi", "kalaburagi",
            "bangalore", "bengaluru", "hyderabad", "mumbai", "pune", "delhi", "new delhi",
            "chennai", "kolkata", "noida", "gurgaon", "gurugram", "ahmedabad", "jaipur",
            // Tier 2 & 3 (Expanded)
            "coimbatore", "lucknow", "indore", "bhopal", "patna", "vadodara", "ghaziabad", "ludhiana",
            "agra", "nashik", "faridabad", "meerut", "rajkot", "kalyan", "vasai", "srinagar",
            "aurangabad", "dhanbad", "amritsar", "navi mumbai", "allahabad", "ranchi", "howrah",
            "jabalpur", "gwalior", "vijayawada", "jodhpur", "madurai", "raipur", "kota", "guwahati",
            "chandigarh", "solapur", "hubballi", "bareilly", "moradabad", "gurugram", "alandur",
            "jalandhar", "tiruchirappalli", "bhubaneswar", "salem", "mira", "bhayandar",
            "thiruvananthapuram", "bhiwandi", "saharanpur", "gorakhpur", "guntur", "bikaner",
            "amravati", "noida", "jamshedpur", "bhilai", "warangal", "cuttack", "firozabad",
            "kochi", "bhavnagar", "dehradun", "durgapur", "asansol", "nanded", "kolhapur",
            "ajmer", "gulbarga", "jamnagar", "ujjain", "loni", "siliguri", "jhansi", "ulhasnagar",
            "jammu", "sangli", "miraj", "mangalore", "erode", "belgaum", "ambattur", "tirunelveli",
            "malegaon", "gaya", "jalgaon", "udaipur", "maheshtala", "davanagere", "kozhikode",
            "akola", "kurnool", "rajpur", "sonarpur", "bokaro", "south dumdum", "bellary", "patiala",
            "gopalpur", "agartala", "bhagalpur", "muzaffarnagar", "bhatpara", "panihati", "latur",
            "dhule", "rohtak", "korba", "bhilwara", "berhampur", "muzaffarpur", "ahmednagar",
            "mathura", "kollam", "avadi", "kadapa", "kakinada", "kamarhati", "bilaspur", "shahjahanpur",
            "satara", "bijapur", "shimony", "hassan", "bidar", "hospet", "gadag", "roorkee",
            "haridwar", "rishikesh", "haldwani", "panipat", "karnal", "sonipat", "yamunanagar",
            "bhiwani", "panchkula", "ambala", "sirsa", "hisar", "shimla", "dharamshala", "solan",
            "mandi", "bilaspur", "chamba", "una", "kullu", "hamirpur", "nahan", "kangra",
            "manali", "dalhousie", "kasauli", "palampur", "paonta sahib", "sundarnagar", "baddi"
        };

        private static readonly string[] MandatedStates = {
            "karnataka", "maharashtra", "tamil nadu", "telangana", "kerala", "andhra pradesh",
            "gujarat", "rajasthan", "haryana", "punjab", "uttar pradesh", "west bengal", "bihar", "madhya pradesh"
        };

        // USER FIX: Address Context Keywords
        private static readonly string[] AddressContextKeywords = {
            "permanent address", "present address", "current address", 
            "current location", "location:", "place:", "based in", "address"
        };

        private static readonly string[] CountryDictionary = {
            "india", "ksa", "uae", "saudi", "oman", "kuwait", "qatar", "bahrain", "usa", "uk"
        };

        // Phase 2: Evidence Model
        private class EvidenceItem
        {
            public string Value { get; set; }
            public string SourceType { get; set; } // NER, REGEX, DICT, FILENAME
            public int BlockId { get; set; } // Line Index
            public float Confidence { get; set; }
        }

        private class LocationEvidence
        {
            public List<EvidenceItem> Cities { get; set; } = new List<EvidenceItem>();
            public List<EvidenceItem> States { get; set; } = new List<EvidenceItem>();
            public List<EvidenceItem> Pincodes { get; set; } = new List<EvidenceItem>();
            public List<EvidenceItem> ContextLines { get; set; } = new List<EvidenceItem>(); // New: Captures lines with strong address keywords
            public string? EmailTld { get; set; }
            public string PhoneHint { get; set; } = "UNKNOWN"; // INDIA_10_DIGIT, UNKNOWN
            public bool HasExplicit91 { get; set; }
        }

        private class CountryInference
        {
            public string CountryCode { get; set; } = "UNKNOWN";
            public bool IsIndian { get; set; }
            public int IndiaScore { get; set; }
        }

        public static ContactInfo Extract(string text, string sourceFile)
        {
            // 1. Extract Email (High Confidence Regex)
            var email = ExtractEmail(text);
            
            // 2. Run Heuristics (Rule-Based Name)
            string? ruleName = ExtractNameHeuristic(text);

            // 3. Run NER (ML-Based)
            string? nerName = null;
            string? nerEmail = null;
            List<string>? nerLocations = null;
            Dictionary<string, List<string>>? nerEntities = null;
            
            try 
            {
                using var ner = new NerEngine();
                nerEntities = ner.ExtractEntities(text);
                
                if (nerEntities.ContainsKey("Name"))
                {
                   nerName = nerEntities["Name"]
                        .Where(n => IsPossibleNameLine(n)) 
                        .OrderByDescending(n => n.Length)
                        .FirstOrDefault();
                }

                if (nerEntities.ContainsKey("Email Address"))
                {
                    nerEmail = nerEntities["Email Address"]
                        .OrderByDescending(e => e.Length)
                        .FirstOrDefault();
                     
                     // Clean NER Email
                    if (!string.IsNullOrEmpty(nerEmail))
                    {
                        var lines = nerEmail.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                        if (lines.Length > 0) nerEmail = lines[0].Trim().TrimEnd('.');
                    }
                }

                if (nerEntities.ContainsKey("Location"))
                {
                    nerLocations = nerEntities["Location"];
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"NER Extraction failed: {ex.Message}");
            }

            // 4. Hybrid Selection - Email
            if ((string.IsNullOrEmpty(email) || email == "Not Found") && !string.IsNullOrEmpty(nerEmail))
            {
                var cleanNerEmail = nerEmail.Replace(" ", "").Trim();
                if (cleanNerEmail.Contains("@") && cleanNerEmail.Length > 5)
                {
                    email = cleanNerEmail;
                }
            }
            
            var emailPrefix = (email != null && email != "Not Found") ? email.Split('@')[0].ToLower() : "";
            
            // 5. Extract Phone (Hybrid)
            string? nerPhone = null;
            if (nerEntities != null && nerEntities.ContainsKey("Phone"))
            {
                nerPhone = nerEntities["Phone"].FirstOrDefault();
            }
            var phone = ExtractPhone(text, nerPhone);

            // --- PHASE 4: EVIDENCE COLLECTION ---
            var evidence = CollectLocationEvidence(text, nerLocations, phone, email);
            
            // --- PHASE 5: COUNTRY INFERENCE ---
            var countryInfo = InferCountry(evidence, phone);

            // --- PHASE 6: ADDRESS PRESENTATION (BEST EFFORT) ---
            string address = ConstructBestEffortAddress(evidence);

            // 8. Hybrid Selection - Name
            string? bestName = ResolveNameConflict(ruleName, nerName, emailPrefix);
            
            if (string.IsNullOrEmpty(bestName) || bestName == "Not Found")
            {
                bestName = ExtractNameFromFileName(sourceFile, emailPrefix);
            }

            if ((string.IsNullOrEmpty(bestName) || bestName == "Not Found") && !string.IsNullOrEmpty(emailPrefix))
            {
                var cleanUser = Regex.Replace(emailPrefix, @"[\d]", ""); 
                if (cleanUser.Length > 3)
                {
                    bestName = ToTitleCase(cleanUser);
                }
            }

            // --- PHASE 7: LOCATION HINT (Added for UX) ---
            // --- PHASE 7: LOCATION HINT (Added for UX) ---
            string personalLocation = address; // Strict Evidence (Phase 6)
            string locationHint = address;     // Default to Strict
            string locationSource = "None";

            if (personalLocation != "Not Found")
            {
                locationSource = "Resume Body";
            }

            if (locationHint == "Not Found")
            {
                // Fallback: Filename Analysis
                var filenameCity = ExtractCityFromFileName(sourceFile);
                if (!string.IsNullOrEmpty(filenameCity))
                {
                    locationHint = filenameCity;
                    locationSource = "Filename";
                }
            }

            var contact = new ContactInfo
            {
                Name = ToTitleCase(bestName ?? "Not Found"),
                Email = email ?? "Not Found",
                Phone = phone,
                Address = address, // Legacy field
                PersonalLocation = personalLocation,
                LocationHint = locationHint,
                LocationSource = locationSource,
                SourceFile = sourceFile
            };

            // Phone Normalization using Inferred Country (Phase 5)
            // Use inferred country if known, otherwise fallback to IN or US
            string region = (countryInfo.CountryCode != "UNKNOWN") ? countryInfo.CountryCode : (countryInfo.IsIndian ? "IN" : "US");
            
            var normalized = PhoneNormalizer.Normalize(phone, region);
            if (normalized.IsValid)
            {
                contact.PhoneRaw = phone;
                contact.PhoneE164 = normalized.E164;
                contact.Country = normalized.CountryRegion; 
                contact.IsIndian = normalized.CountryRegion == "IN";
                contact.WhatsAppLink = normalized.WhatsAppLink;
            }
            else
            {
                // Baseline mapping if normalizer fails (trust the inference)
                contact.PhoneRaw = phone;
                contact.IsIndian = countryInfo.IsIndian;
                contact.Country = countryInfo.CountryCode;
            }

            return contact;
        }







/*
            // 0. Primary Source of Truth: ADDRESS
            if (!string.IsNullOrEmpty(address) && address != "Not Found")
            {
                var lowerAddr = address.ToLower();
                // Expanded Strong Indian Signals
                var indianAddr = new[] { 
                    "india", "bangalore", "bengaluru", "hyderabad", "mumbai", "delhi", "pune", "chennai", "kolkata", 
                    "noida", "gurgaon", "gurugram", "karnataka", "telangana", "maharashtra", "tamil nadu", "andhra",
                    "kerala", "mysore", "mangalore", "hubli", "visakhapatnam", "vijayawada", "ahmedabad", "jaipur"
                };
                if (indianAddr.Any(s => lowerAddr.Contains(s))) return "IN";

                // Indian Address Specifics (Rural/Formal)
                var indianTerms = new[] { "mandal", "taluk", "district", "dist.", "village", " p.o ", " s/o ", " d/o ", " w/o " };
                if (indianTerms.Any(s => lowerAddr.Contains(s))) return "IN";

                // Check Strong US Signals in Address
                var usAddr = new[] { "usa", "united states", "new york", "california", "texas", "washington", "chicago", "illinois", "fl" };
                if (usAddr.Any(s => lowerAddr.Contains(s))) return "US";
            }

            // 1. Strongest Signal: Email TLD
            if (!string.IsNullOrEmpty(email) && (email.EndsWith(".in") || email.EndsWith(".co.in") || email.EndsWith(".ac.in")))
            {
                return "IN";
            }

            // 2. Financial Context (Very Strong Indian Signal)
            var financialPatterns = new[] { 
                @"\bLPA\b", @"\bCTC\b", @"\bINR\b", @"\bRupees\b", @"\bRs\.?\b", @"\bLakhs?\b" 
            };
            foreach (var p in financialPatterns)
            {
                if (Regex.IsMatch(text, p, RegexOptions.IgnoreCase)) return "IN";
            }

            // 3. Phone Digit Pattern (Heuristic for Raw Numbers)
            // If phone starts with 6,7,8,9 and is 10 digits -> Likely Indian Mobile
            // (US numbers also are 10 digits but this adds to the score if ambiguous)
            bool isIndianMobileFormat = false;
            if (!string.IsNullOrEmpty(phone))
            {
                var cleanPhone = Regex.Replace(phone, @"[^\d]", "");
                if (cleanPhone.Length == 10 && Regex.IsMatch(cleanPhone, @"^[6789]"))
                {
                    isIndianMobileFormat = true;
                }
            }

            // 4. Language Signal
            var indianLanguages = new[] { 
                "Hindi", "Telugu", "Kannada", "Tamil", "Malayalam", "Marathi", "Gujarati", "Punjabi", "Bengali", "Urdu" 
            };
            foreach (var lang in indianLanguages)
            {
                if (Regex.IsMatch(text, $@"\b{lang}\b", RegexOptions.IgnoreCase)) return "IN";
            }

            // 5. Strong Signal: Keywords (Education/Location in body)
            var indianContextPatterns = new[] {
                @"\bIndia\b", @"\bBangalore\b", @"\bBengaluru\b", @"\bNew Delhi\b", @"\bDelhi\b", 
                @"\bMumbai\b", @"\bPune\b", @"\bHyderabad\b", @"\bChennai\b", @"\bKolkata\b", 
                @"\bNoida\b", @"\bGurgaon\b", @"\bGurugram\b", @"\bAhmedabad\b", @"\bJaipur\b",
                @"\bIIT\b", @"\bNIT\b", @"\bAnna University\b", @"\bVisvesvaraya\b", @"\bJNTU\b",
                @"\bMaharashtra\b", @"\bKarnataka\b", @"\bTamil Nadu\b", @"\bTelangana\b",
                @"\bAndhra\b", @"\bMysore\b", @"\bMangalore\b", @"\bHubli\b", @"\bVisakhapatnam\b"
            };

            int score = 0;
            foreach (var pattern in indianContextPatterns)
            {
                if (Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase))
                {
                    score++;
                }
            }

            // Scoring Logic
            if (score >= 1) return "IN";
            if (isIndianMobileFormat) return "IN"; 

            return null; 
        }
*/

        private static string ExtractAddress(string text)
        {
             return "Not Found";
        }
/*
                .Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .Where(l => l.Length > 5) 
                .ToList();

            // Broad List of Cities for India
            var indianCities = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                "Bangalore", "Bengaluru", "Hyderabad", "Mumbai", "Pune", "Delhi", "New Delhi", 
                "Chennai", "Kolkata", "Noida", "Gurgaon", "Gurugram", "Ahmedabad", "Jaipur", 
                "Mysore", "Mangalore", "Hubli", "Belgaum", "Coimbatore", "Visakhapatnam", 
                "Vijayawada", "Guntur", "Warangal", "Tirupati", "Nagpur", "Indore", "Bhopal",
                "Kerala", "Karnataka", "Tamil Nadu", "Telangana", "Andhra Pradesh", "Maharashtra",
                "Davangere", "Shimoga", "Tumkur" 
            };

            // Strategy 1: "Address" Header (High Confidence)
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (Regex.IsMatch(line, @"^(Permanent|Correspondence|Present|Current|Communication)?\s*Address\s*(?:[:\-]|$)", RegexOptions.IgnoreCase))
                {
                    var parts = line.Split(new[] { ':', '-' }, 2);
                    var addressParts = new List<string>();

                    // 1. Check content on the same line
                    if (parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]))
                    {
                        var inline = CleanAddressLine(parts[1].Trim());
                        if (IsValidAddressLine(inline)) addressParts.Add(inline.TrimEnd(',', ' ', '-'));
                    }

                    // 2. Check subsequent lines (Multi-line Address)
                    // We look ahead for continuation lines until we hit a stop signal
                    for (int k = 1; k <= 6; k++) 
                    {
                        if (i + k >= lines.Count) break;
                        var nextLine = lines[i + k].Trim();
                        var cleanNext = CleanAddressLine(nextLine);

                        if (string.IsNullOrWhiteSpace(cleanNext)) break; 
                        
                        // Stop if we hit another section
                        if (SectionHeaders.Any(h => cleanNext.StartsWith(h, StringComparison.OrdinalIgnoreCase))) break;
                        
                        // Stop if we hit Phone/Email indicators
                        if (Regex.IsMatch(cleanNext, @"^(Contact|Phone|Mobile|Email|Tel|Cel|Date\s*[:\-])", RegexOptions.IgnoreCase)) break;
                        
                        // Stop if line looks like a bullet point for something else (e.g. skills) if we already have some address
                        // (Optional refinement, skipping for now to be greedy)

                        if (IsValidAddressLine(cleanNext)) 
                        {
                            addressParts.Add(cleanNext.TrimEnd(',', ' ', '-'));
                        }
                    }

                    if (addressParts.Count > 0)
                    {
                        return string.Join(", ", addressParts);
                    }
                }
            }

            // Strategy 2: Pin Code Search (Footer Priority)
            var candidateLines = lines.Take(20).Concat(lines.TakeLast(20)).ToList();
            if (candidateLines.Count < lines.Count) candidateLines = lines; 

            foreach (var rawLine in candidateLines)
            {
                var line = CleanAddressLine(rawLine); // Clean first
                
                if (Regex.IsMatch(line, @"[6-9]\d{9}")) continue; // Skip phones

                var pinMatch = Regex.Match(line, @"(?<!\d)[1-9]\d{2}[\s-]?\d{3}(?!\d)");
                
                if (pinMatch.Success)
                {
                    bool hasCity = indianCities.Any(c => line.Contains(c, StringComparison.OrdinalIgnoreCase));
                    bool hasKeyword = Regex.IsMatch(line, @"\b(Road|Street|Main|Cross|Layout|Nagar|Colony|Apartment|Flat|House|No\.|#)\b", RegexOptions.IgnoreCase);

                    if ((hasCity || hasKeyword) && IsValidAddressLine(line))
                    {
                        return line; 
                    }
                }
            }

            // Strategy 3: City + Keyword Match
            foreach (var rawLine in lines)
            {
                if (rawLine.Length > 200) continue; 
                var line = CleanAddressLine(rawLine);

                bool hasCity = indianCities.Any(c => line.Contains(c, StringComparison.OrdinalIgnoreCase));
                if (hasCity)
                {
                    if (Regex.IsMatch(line, @"\b(Near|Opp|Behind|Beside|Road|St|Cross|Main|Layout|Nagar)\b", RegexOptions.IgnoreCase))
                    {
                        if (IsValidAddressLine(line)) return line;
                    }
                }
            }

            return "Not Found";
        }

        private static string? ExpandAddressFromNer(string text, List<string> nerLocations)
        {
            if (nerLocations == null || !nerLocations.Any()) return null;

            var lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(l => l.Trim())
                            .ToArray();

            string bestCandidate = null;
            int bestScore = -1;

            foreach (var loc in nerLocations.Distinct())
            {
                if (loc.Length < 3) continue; // Skip artifacts like "US" or "IN" if too short

                // Find all lines containing this location
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].Contains(loc, StringComparison.OrdinalIgnoreCase))
                    {
                        // Try to expand around this line (i)
                        var expanded = ExpandAroundLine(lines, i);
                        int score = ScoreAddress(expanded);

                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestCandidate = expanded;
                        }
                    }
                }
            }

            return bestCandidate;
        }

        private static string ExpandAroundLine(string[] lines, int index)
        {
            var parts = new List<string>();
            
            // 1. Scan Upwards (max 4 lines)
            for (int i = index - 1; i >= Math.Max(0, index - 4); i--)
            {
                var line = CleanAddressLine(lines[i]); // Reuse existing cleaner
                if (IsStopSignal(line)) break;
                if (IsValidAddressLine(line)) parts.Insert(0, line);
            }

            // 2. Add Current Line
            parts.Add(CleanAddressLine(lines[index]));

            // 3. Scan Downwards (max 4 lines)
            for (int i = index + 1; i < Math.Min(lines.Length, index + 4); i++)
            {
                var line = CleanAddressLine(lines[i]); // Reuse existing cleaner
                if (IsStopSignal(line)) break;
                if (IsValidAddressLine(line)) parts.Add(line);
            }
            
            // Cleanup: Trim commas
            return string.Join(", ", parts.Select(p => p.Trim(',', ' ', '-')));
        }

        private static bool IsStopSignal(string line)
        {
             if (string.IsNullOrWhiteSpace(line)) return true;
             // Stop at Section Headers
             if (SectionHeaders.Any(h => line.StartsWith(h, StringComparison.OrdinalIgnoreCase))) return true;
             // Stop at explicit Contact headers that aren't Address
             if (Regex.IsMatch(line, @"^(Phone|Mobile|Email|Tel|Cel|Date)\s*[:\-]", RegexOptions.IgnoreCase)) return true;
             return false;
        }

        private static int ScoreAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) return 0;
            int score = 0;
            // Reward length (but not too long)
            if (address.Length > 15) score += 5;
            if (address.Length > 30) score += 5;
            
            // Reward digits (House numbers, pincodes)
            if (address.Any(char.IsDigit)) score += 5;
            
            // Reward Pincode pattern
            if (Regex.IsMatch(address, @"\d{6}")) score += 10;
            
            // Reward keywords
            if (Regex.IsMatch(address, @"\b(Road|Street|Cross|Main|Layout|Nagar|Colony|Apartment|Flat|House|No\.|#|Near|Opp)\b", RegexOptions.IgnoreCase)) score += 5;

            return score;
        }

        private static string CleanAddressLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return "";

            // 1. Truncate "Declaration" (almost always garbage header)
            int declIndex = line.IndexOf("Declaration", StringComparison.OrdinalIgnoreCase);
            if (declIndex != -1) line = line.Substring(0, declIndex);

            // 2. Handle "Date:" / "Place:" 
            // - If at start (e.g. "Place: Bangalore"), remove label, keep text.
            // - If in middle (e.g. "Address: xyz   Place: abc"), truncate rest.
            var match = Regex.Match(line, @"\b(Date|Place)\s*[:\-]", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                if (match.Index == 0)
                {
                    // Start of line -> Remove label (keep "Bangalore")
                    line = line.Substring(match.Length);
                }
                else
                {
                    // Middle of line -> Truncate (keep "Address: xyz")
                    line = line.Substring(0, match.Index);
                }
            }

            return line.Trim();
        }

        private static bool IsValidAddressLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return false;
            // 1. Length Check
            if (line.Length < 5 || line.Length > 180) return false;
            
            // 2. Garbage Keyword Check (Already cleaned, but double check start)
            if (line.StartsWith("Resume", StringComparison.OrdinalIgnoreCase)) return false;
            if (line.StartsWith("Personal Details", StringComparison.OrdinalIgnoreCase)) return false;

            return true;
        }
*/

        private static string CleanAddressLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return "";

            // 1. Truncate "Declaration" (almost always garbage header)
            int declIndex = line.IndexOf("Declaration", StringComparison.OrdinalIgnoreCase);
            if (declIndex != -1) line = line.Substring(0, declIndex);

            // 2. Handle "Date:" / "Place:" 
            // - If at start (e.g. "Place: Bangalore"), remove label, keep text.
            // - If in middle (e.g. "Address: xyz   Place: abc"), truncate rest.
            var match = Regex.Match(line, @"\b(Date|Place)\s*[:\-]", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                if (match.Index == 0)
                {
                    // Start of line -> Remove label (keep "Bangalore")
                    line = line.Substring(match.Length);
                }
                else
                {
                    // Middle of line -> Truncate (keep "Address: xyz")
                    line = line.Substring(0, match.Index);
                }
            }

            return line.Trim();
        }

        private static bool IsValidAddressLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return false;
            // 1. Length Check
            if (line.Length < 5 || line.Length > 180) return false;
            
            // 2. Garbage Keyword Check (Already cleaned, but double check start)
            if (line.StartsWith("Resume", StringComparison.OrdinalIgnoreCase)) return false;
            if (line.StartsWith("Personal Details", StringComparison.OrdinalIgnoreCase)) return false;

            return true;
        }

        private static string? ExtractCityFromFileName(string filename)
        {
            if (string.IsNullOrWhiteSpace(filename)) return null;

            // Remove extension
            var name = System.IO.Path.GetFileNameWithoutExtension(filename);
            
            // Normalize separators
            var clean = name.Replace("_", " ").Replace("-", " ").ToLower();

            // Check against MandatedCities (Dictionary)
            foreach (var city in MandatedCities)
            {
                // Check for whole word match in filename
                if (Regex.IsMatch(clean, $@"\b{city}\b"))
                {
                    return ToTitleCase(city);
                }
            }

            // Check Abbreviations
            foreach (var kvp in FilenameAbbreviations)
            {
                if (Regex.IsMatch(clean, $@"\b{kvp.Key}\b"))
                {
                    return ToTitleCase(kvp.Value);
                }
            }

            return null;
        }

        private static readonly Dictionary<string, string> FilenameAbbreviations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "hyd", "Hyderabad" },
            { "blore", "Bangalore" },
            { "blr", "Bangalore" },
            { "bengaluru", "Bangalore" }, // Normalize
            { "ggn", "Gurgaon" },
            { "ncr", "Delhi" },
            { "del", "Delhi" },
            { "mum", "Mumbai" },
            { "bom", "Mumbai" },
            { "kol", "Kolkata" },
            { "bbsr", "Bhubaneswar" },
            { "tvm", "Thiruvananthapuram" },
            { "vizag", "Visakhapatnam" },
            { "cok", "Kochi" }
        };

        private static bool IsPossibleNameLine(string line)
        {
            // Reject if contains digits (Indian names rarely have digits)
            if (line.Any(char.IsDigit)) return false;

            // Reject emails
            if (line.Contains("@")) return false;

            // Reject lines with Ampersand (&) - Names don't have & (e.g. "Skills & Tactics")
            if (line.Contains("&")) return false;
            
            // Reject lines ending in colon (Header:)
            if (line.Trim().EndsWith(":")) return false;
            
            // Reject common section headers
            if (SectionHeaders.Any(h => line.Equals(h, StringComparison.OrdinalIgnoreCase))) return false;

            // Reject if overly long
            if (line.Length > 50) return false;
            
            // Reject likely addresses
            var lower = line.ToLower();
            if (lower.Contains("near ") || lower.Contains("road") || lower.Contains("street") || lower.Contains("layout")) return false;

            // Reject job titles / noise words
            if (NoiseWords.Any(w => lower.Contains(w.ToLower()))) return false;
            if (BusinessSuffixes.Any(s => lower.Contains(s))) return false;
            
            // Smarter Company Check (Word Boundary)
            // Rejects "Tata Projects" but allows "Sagar Tata" (if 'tata' was in list, but we removed it)
            // Still checks for strict matches of other companies
            if (SpecificCompanies.Any(c => lower == c || lower.StartsWith(c + " ") || lower.EndsWith(" " + c) || lower.Contains(" " + c + " "))) 
                return false;

            return true;
        }

        private static string? ResolveNameConflict(string? ruleName, string? nerName, string? emailPrefix)
        {
            // Normalize
            if (string.IsNullOrWhiteSpace(ruleName)) ruleName = null;
            if (string.IsNullOrWhiteSpace(nerName)) nerName = null;

            // Case 1: Agreement (High Confidence)
            if (ruleName != null && nerName != null)
            {
                // Fuzzy match: if one contains the other
                if (ruleName.IndexOf(nerName, StringComparison.OrdinalIgnoreCase) >= 0 || 
                    nerName.IndexOf(ruleName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    // Return the longer one (more complete)
                    return ruleName.Length > nerName.Length ? ruleName : nerName;
                }
            }

            // Case 2: One is missing
            if (ruleName == null && nerName != null) return nerName;
            if (nerName == null && ruleName != null) return ruleName;
            if (ruleName == null && nerName == null) return null;

            // Case 3: Conflict - Voting Logic
            
            // A. Email Match Vote
            if (!string.IsNullOrEmpty(emailPrefix) && ruleName != null && nerName != null)
            {
                // strict check on first word/name part
                string ruleFirst = ruleName.Split(' ')[0].ToLower();
                string nerFirst = nerName.Split(' ')[0].ToLower();
                
                bool ruleMatches = emailPrefix.Contains(ruleFirst) || ruleFirst.Contains(emailPrefix);
                bool nerMatches = emailPrefix.Contains(nerFirst) || nerFirst.Contains(emailPrefix);

                if (ruleMatches && !nerMatches) return ruleName;
                if (nerMatches && !ruleMatches) return nerName;
            }

            // B. Noise / Sanity Check
            // NER is better at knowing "What is a person", Rules are better at "Where is the name"
            // If Rules picked a known noise word that wasn't filtered, trust NER
            // B. Noise / Sanity Check
            // If Rules picked noise, try NER. If NER picked noise, try Rules.
            // Also check SpecificCompanies (e.g. "BSCPL", "Tata") to prevent Company names as Candidates
            if (ruleName != null && (NoiseWords.Any(nw => ruleName.ToLower().Contains(nw)) || SpecificCompanies.Any(sc => ruleName.ToLower().Contains(sc)))) return nerName;
            if (nerName != null && (NoiseWords.Any(nw => nerName.ToLower().Contains(nw)) || SpecificCompanies.Any(sc => nerName.ToLower().Contains(sc)))) return ruleName;
            
            // C. Length Check
            // If NER name is very short (e.g. "Arun") and Rules name is "Arun Kumar", trust Rules
            if (nerName != null && ruleName != null && nerName.Length < 4 && ruleName.Length > nerName.Length) return ruleName;

            // D. Default Trust
            // If we are here, we have two valid-looking but different names. 
            // NER is generally more distinct for separating Names from Titles.
            return nerName; 
        }

        private static LocationEvidence CollectLocationEvidence(string text, List<string>? nerLocations, string? phone, string? email)
        {
            var evidence = new LocationEvidence();
            if (string.IsNullOrWhiteSpace(text)) return evidence;

            var lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(l => l.Trim())
                            .ToArray();

            // 1. NER Evidence (Mapped to BlockId)
            if (nerLocations != null)
            {
                foreach (var loc in nerLocations)
                {
                    // Find which line contains this location (Best-effort mapping)
                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (lines[i].Contains(loc, StringComparison.OrdinalIgnoreCase))
                        {
                            evidence.Cities.Add(new EvidenceItem 
                            { 
                                Value = ToTitleCase(loc), 
                                SourceType = "NER", 
                                BlockId = i, 
                                Confidence = 0.9f 
                            });
                            // Don't break, might appear multiple times
                        }
                    }
                }
            }

            // 2. Scan Text for Signals (Dictionaries + PIN)
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                if (line.Length > 200) continue; // Skip huge lines

                // A. PIN Code Regex (\b[1-9][0-9]{2}\s?[0-9]{3}\b)
                // India specific: 6 digits, allows optional space (e.g. 560 038)
                var pinMatch = Regex.Match(line, @"\b[1-9][0-9]{2}\s?[0-9]{3}\b");
                if (pinMatch.Success)
                {
                    evidence.Pincodes.Add(new EvidenceItem 
                    { 
                        Value = pinMatch.Value, 
                        SourceType = "REGEX", 
                        BlockId = i, 
                        Confidence = 0.95f 
                    });
                }

                    // B. City Dictionary (Mandatory)
                    foreach (var city in MandatedCities)
                    {
                        // Strict word boundary check
                        if (Regex.IsMatch(line, $@"\b{city}\b", RegexOptions.IgnoreCase))
                        {
                            evidence.Cities.Add(new EvidenceItem 
                            { 
                                Value = ToTitleCase(city), 
                                SourceType = "DICT", 
                                BlockId = i, 
                                Confidence = 0.7f 
                            });
                        }
                    }

                // C. State Dictionary (Mandatory)
                foreach (var state in MandatedStates)
                {
                    if (Regex.IsMatch(line, $@"\b{state}\b", RegexOptions.IgnoreCase))
                    {
                        evidence.States.Add(new EvidenceItem 
                        { 
                            Value = ToTitleCase(state), 
                            SourceType = "DICT", 
                            BlockId = i, 
                            Confidence = 0.85f 
                        });
                    }
                }

                // D. Address Keywords (Context) - Restore lost Strategy 3 logic
                if (Regex.IsMatch(line, @"\b(Road|Street|St|Cross|Main|Layout|Nagar|Colony|Apartment|Flat|House|No\.|#|Near|Opp|Behind|Beside)\b", RegexOptions.IgnoreCase))
                {
                    // Only add if it looks like a valid address line (spam filter)
                    if (IsValidAddressLine(line))
                    {
                        evidence.ContextLines.Add(new EvidenceItem 
                        { 
                            Value = CleanAddressLine(line), 
                            SourceType = "KEYWORD", 
                            BlockId = i, 
                            Confidence = 0.6f 
                        });
                    }
                }

                // E. Explicit Address Context Rule (User Fix)
                // "Accept address only when explicitly declared... AND contains at least one location signal"
                foreach (var kw in AddressContextKeywords)
                {
                    if (line.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        // 1. Strip the keyword
                        var cleanLine = Regex.Replace(line, Regex.Escape(kw), "", RegexOptions.IgnoreCase).Trim();
                        cleanLine = CleanAddressLine(cleanLine); // Standard cleanup
                        
                         if (string.IsNullOrWhiteSpace(cleanLine) || cleanLine.Length < 3) continue;

                        // 2. Check Signals
                        bool hasSignal = false;

                        // Signal 1: City (Dict or NER)
                        if (MandatedCities.Any(c => Regex.IsMatch(cleanLine, $@"\b{c}\b", RegexOptions.IgnoreCase))) hasSignal = true;
                        if (!hasSignal && nerLocations != null && nerLocations.Any(n => cleanLine.Contains(n, StringComparison.OrdinalIgnoreCase))) hasSignal = true;

                        // Signal 2: State
                        if (!hasSignal && MandatedStates.Any(s => Regex.IsMatch(cleanLine, $@"\b{s}\b", RegexOptions.IgnoreCase))) hasSignal = true;

                        // Signal 3: Country
                        if (!hasSignal && CountryDictionary.Any(c => Regex.IsMatch(cleanLine, $@"\b{c}\b", RegexOptions.IgnoreCase))) hasSignal = true;

                        // Signal 4: PIN / ZIP
                        if (!hasSignal && Regex.IsMatch(cleanLine, @"\b[1-9][0-9]{2}\s?[0-9]{3}\b")) hasSignal = true;

                        if (hasSignal)
                        {
                            // 3. Final Clean: strip leading punctuation (:, -, etc)
                            cleanLine = cleanLine.TrimStart(':', '-', ' ', '\t').Trim();

                            evidence.ContextLines.Add(new EvidenceItem 
                            { 
                                Value = cleanLine, 
                                SourceType = "ExplicitContext", 
                                BlockId = i, 
                                Confidence = 0.95f // High confidence because explicit label
                            });
                             break; // Found matching keyword, added evidence, stop checking other keywords for this line
                        }
                    }
                }
            }

            // 3. Explicit Country Detection (Add to evidence for inference)
            foreach (var country in CountryDictionary)
            {
                if (Regex.IsMatch(text, $@"\b{country}\b", RegexOptions.IgnoreCase))
                {
                    // Find block
                    var lines_temp = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < lines_temp.Length; i++)
                    {
                        if (Regex.IsMatch(lines_temp[i], $@"\b{country}\b", RegexOptions.IgnoreCase))
                        {
                            evidence.States.Add(new EvidenceItem // Abuse States for country words for now or add a new field
                            { 
                                Value = country.ToUpper(), 
                                SourceType = "COUNTRY_WORD", 
                                BlockId = i, 
                                Confidence = 0.9f 
                            });
                        }
                    }
                }
            }

            // 3. Email TLD
            if (!string.IsNullOrEmpty(email))
            {
                var parts = email.Split('.');
                if (parts.Length > 1)
                {
                    evidence.EmailTld = "." + parts.Last().ToLower();
                }
            }

            // 4. Phone Hint
            if (!string.IsNullOrEmpty(phone))
            {
                 var cleanPhone = Regex.Replace(phone, @"[^\d]", "");
                 // Check for 10-digit Indian pattern (start with 6-9)
                 // Also supports 11 (0+...) and 12 (91+...)
                 if ((cleanPhone.Length == 10 && Regex.IsMatch(cleanPhone, @"^[6-9]")) ||
                     (cleanPhone.Length == 11 && Regex.IsMatch(cleanPhone, @"^0[6-9]")) ||
                     (cleanPhone.Length == 12 && Regex.IsMatch(cleanPhone, @"^91[6-9]")))
                 {
                     evidence.PhoneHint = "INDIA_10_DIGIT";
                 }
                 
                 // Check for Explicit +91
                 if (phone.Contains("+91") || phone.StartsWith("91"))
                 {
                     evidence.HasExplicit91 = true;
                 }
            }

            return evidence;
        }

        private static CountryInference InferCountry(LocationEvidence evidence, string phone)
        {
            // NEW PRIORITY RULE (LOCK THIS)
            // 1. Explicit phone country code (+91, +966, etc.)
            // 2. Indian mobile number pattern (10 digits, starts 6-9)
            // 3. Personal Location (resume body ONLY)
            // 4. Else -> UNKNOWN

            string bestCountry = "UNKNOWN";
            int indiaScore = 0;

            // --- PRIORITY 1: Explicit Phone Country Code ---
            if (!string.IsNullOrEmpty(phone) && phone.StartsWith("+"))
            {
                if (phone.StartsWith("+91")) { bestCountry = "IN"; indiaScore = 100; }
                else if (phone.StartsWith("+966")) bestCountry = "SA";
                else if (phone.StartsWith("+968")) bestCountry = "OM";
                else if (phone.StartsWith("+971")) bestCountry = "AE";
                else if (phone.StartsWith("+965")) bestCountry = "KW";
                else if (phone.StartsWith("+974")) bestCountry = "QA";
                else if (phone.StartsWith("+973")) bestCountry = "BH";
                else if (phone.StartsWith("+1")) bestCountry = "US";
                else if (phone.StartsWith("+44")) bestCountry = "GB";
                
                if (bestCountry != "UNKNOWN")
                {
                    return new CountryInference { CountryCode = bestCountry, IsIndian = bestCountry == "IN", IndiaScore = indiaScore };
                }
            }

            // --- PRIORITY 2: Indian Mobile Pattern (The Fix) ---
            var digits = Regex.Replace(phone ?? "", @"[^\d]", "");
            if (digits.Length == 10 && Regex.IsMatch(digits, @"^[6789]"))
            {
                return new CountryInference { CountryCode = "IN", IsIndian = true, IndiaScore = 100 };
            }

            // --- PRIORITY 3: Personal Location (Resume Body ONLY) ---
            // SIGNAL: Country Words (KSA, UAE, India)
            var countryWords = evidence.States.Where(s => s.SourceType == "COUNTRY_WORD").ToList();
            if (countryWords.Any())
            {
                var topCountry = countryWords.First().Value;
                if (topCountry == "INDIA") { bestCountry = "IN"; indiaScore += 50; }
                else if (topCountry == "KSA" || topCountry == "SAUDI") bestCountry = "SA";
                else if (topCountry == "UAE") bestCountry = "AE";
                else if (topCountry == "OMAN") bestCountry = "OM";
                else if (topCountry == "KUWAIT") bestCountry = "KW";
                else if (topCountry == "QATAR") bestCountry = "QA";
                else if (topCountry == "BAHRAIN") bestCountry = "BH";
                else if (topCountry == "USA") bestCountry = "US";
                else if (topCountry == "UK") bestCountry = "GB";
            }

            // Indian PIN Code (+30)
            if (evidence.Pincodes.Any()) indiaScore += 30;

            // Indian State (+50)
            if (evidence.States.Any(s => s.SourceType == "DICT")) indiaScore += 50;

            // Indian City (+20)
            if (evidence.Cities.Any()) indiaScore += 20;

            // Email .in (+10)
            if (evidence.EmailTld == ".in" || evidence.EmailTld == ".co.in") indiaScore += 10;

            if (indiaScore >= 50) 
            {
                bestCountry = "IN";
            }

            return new CountryInference
            {
                IndiaScore = indiaScore,
                IsIndian = bestCountry == "IN",
                CountryCode = bestCountry
            };
        }

        private static string ConstructBestEffortAddress(LocationEvidence evidence)
        {
            // PHASE 6: Block Selection Priority
            // GROUP BY BLOCK ID
            // 1. PIN Block
            // 2. City + State Block
            // 3. City Block
            // 4. Context Block (Fallover)
            
            // Group by BlockId
            var blocks = new Dictionary<int, (List<string> Cities, List<string> States, List<string> Pins, List<string> Contexts)>();
            
            void AddToBlock(EvidenceItem item, string type)
            {
                if (!blocks.ContainsKey(item.BlockId)) 
                    blocks[item.BlockId] = (new List<string>(), new List<string>(), new List<string>(), new List<string>());
                
                var b = blocks[item.BlockId];
                if (type == "CITY") b.Cities.Add(item.Value);
                if (type == "STATE") b.States.Add(item.Value);
                if (type == "PIN") b.Pins.Add(item.Value);
                if (type == "CTX") b.Contexts.Add(item.Value);
            }

            foreach (var c in evidence.Cities) AddToBlock(c, "CITY");
            foreach (var s in evidence.States) AddToBlock(s, "STATE");
            foreach (var p in evidence.Pincodes) AddToBlock(p, "PIN");
            foreach (var ctx in evidence.ContextLines) AddToBlock(ctx, "CTX");

            // 1. Find Block with PIN
            var pinBlock = blocks.Values.FirstOrDefault(b => b.Pins.Any());
            if (pinBlock.Pins != null && pinBlock.Pins.Any())
            {
                // If we have a comprehensive context line in this block, use it!
                if (pinBlock.Contexts.Any()) 
                    return pinBlock.Contexts.OrderByDescending(c => c.Length).First();

                var parts = new List<string>();
                if (pinBlock.Cities.Any()) parts.Add(pinBlock.Cities.First());
                if (pinBlock.States.Any()) parts.Add(pinBlock.States.First());
                parts.Add(pinBlock.Pins.First());
                return string.Join(", ", parts);
            }

            // 2. Find Block with City AND State
            var cityStateBlock = blocks.Values.FirstOrDefault(b => b.Cities.Any() && b.States.Any());
            if (cityStateBlock.Cities != null && cityStateBlock.Cities.Any())
            {
                if (cityStateBlock.Contexts.Any()) 
                    return cityStateBlock.Contexts.OrderByDescending(c => c.Length).First();

                return $"{cityStateBlock.Cities.First()}, {cityStateBlock.States.First()}";
            }

            // 3. Find Block with City
            var cityBlock = blocks.Values.FirstOrDefault(b => b.Cities.Any());
            if (cityBlock.Cities != null && cityBlock.Cities.Any())
            {
                 // Check if we have a state from *another* block? 
                 // NO. The user plan said "Cross-block merges -> Forbidden".
                 // BUT, if we have a City in block X and State in block Y...
                 // The rules said: "City + State ONLY IF same block".
                 // So we return City only.
                 if (cityBlock.Contexts.Any()) 
                    return cityBlock.Contexts.OrderByDescending(c => c.Length).First();
                 
                 return cityBlock.Cities.First();
            }

            // 4. Find Block with Strong Context (Keyword) - Fix for "Not Found" regression
            var contextBlock = blocks.Values.FirstOrDefault(b => b.Contexts.Any());
            if (contextBlock.Contexts != null && contextBlock.Contexts.Any())
            {
                return contextBlock.Contexts.OrderByDescending(c => c.Length).First();
            }

            return "Not Found";
        }
        private static string? ExtractNameHeuristic(string resumeText)
        {
            if (string.IsNullOrWhiteSpace(resumeText)) return null;

            var lines = resumeText
                .Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Take(500) // Deep scan to find names in appended headers/textboxes
                .ToList();

            string? bestCandidate = null;
            int bestScore = 0;

            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];

                // Handle "Name:" prefix common in some resumes
                if (line.StartsWith("Name:", StringComparison.OrdinalIgnoreCase) || 
                    line.StartsWith("Name :-", StringComparison.OrdinalIgnoreCase))
                {
                    var colIndex = line.IndexOf(':');
                    if (colIndex != -1)
                    {
                        line = line.Substring(colIndex + 1).Trim();
                    }
                }

                if (!IsPossibleNameLine(line))
                    continue;

                int score = ScoreNameLine(line, i);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestCandidate = line;
                }
            }
            
            // If highly confident, clean and return
            if (bestScore >= 5) 
            {
                return NormalizeName(bestCandidate);
            }

            return null;
        }

        private static int ScoreNameLine(string line, int lineIndex)
        {
            int score = 0;
            // Handle all whitespace including NBSP
            var words = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries); 

            // Ideal name length: 2-4 words
            if (words.Length >= 2 && words.Length <= 4)
                score += 3;
            else if (words.Length == 1)
                score -= 1; // Penalty for single word lines unless very strong otherwise

            // Boost uppercase names (very common in resumes)
            bool isAllUpper = words.All(w => w.All(c => !char.IsLetter(c) || char.IsUpper(c)));
            if (isAllUpper && line.Length > 3)
                score += 3;

            // Boost Title Case
            if (!isAllUpper && words.All(w => w.Length > 0 && char.IsUpper(w[0])))
                score += 2;

            // Boost Initials (K. S., S. Mani, etc.)
            // Checks for single letter followed by dot, or just single letter if part of name
            int initialsCount = words.Count(w => w.Length == 1 || (w.Length == 2 && w.EndsWith(".")));
            if (initialsCount > 0)
                score += 2;

            // Penalize punctuation overload
            if (line.Count(c => char.IsPunctuation(c) && c != '.') > 1) 
                score -= 2;

            // Early lines are more important (Position bias)
            score += Math.Max(0, 5 - lineIndex);
            
            // Title Bonus (Mr. Ms. Er.)
            if (ProfessionalTitles.Any(t => line.StartsWith(t, StringComparison.OrdinalIgnoreCase)))
                score += 2;

            return score;
        }

        private static string? NormalizeName(string? rawName)
        {
            if (string.IsNullOrEmpty(rawName)) return rawName;

            // Remove titles
            foreach (var title in ProfessionalTitles)
            {
                // Regex to remove title at start of string or word boundary
                rawName = Regex.Replace(rawName, $@"\b{title}\.?\s+", "", RegexOptions.IgnoreCase);
            }
            
            // Remove common separators like pipes or excessive dots at end
            rawName = rawName.Trim('.', ',', '-', '|', ' ');
            
            // Normalize casing
            var words = rawName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
            {
                var w = words[i];
                // Keep initials Upper (e.g. "S.")
                if (w.Length <= 2 && w.Any(char.IsUpper)) 
                {
                    words[i] = w.ToUpper();
                }
                else
                {
                    // Title Case others
                    words[i] = char.ToUpper(w[0]) + w.Substring(1).ToLower();
                }
            }

            return string.Join(" ", words);
        }

        private static string ExtractNameFromFileName(string fileName, string emailPrefix)
        {
            var namePart = System.IO.Path.GetFileNameWithoutExtension(fileName);
            var noise = new[] { "resume", "cv", "update", "exp", "yrs", "profile" };
            
            var parts = namePart.Split(
                new[] { '-', '_', ' ', '.' },
                StringSplitOptions.RemoveEmptyEntries);

            string? bestCandidate = null;

            foreach (var rawP in parts)
            {
                // Fix: Remove possessives ("Karthik's") and digits within the part ("Mahadevaswamyhs142025")
                // Only strips digits if the part isn't almost entirely digits (to avoid leaving an empty string)
                var p = Regex.Replace(rawP, @"[''’]s?$", "", RegexOptions.IgnoreCase); // Remove trailing 's or '
                p = Regex.Replace(p, @"[\(\)\[\]]", ""); // Remove brackets

                // If part has digits mixed with letters (e.g. "User123"), strip the digits
                // But don't strip if it's purely digits (it will be caught by char.IsDigit check anyway)
                if (p.Any(char.IsLetter) && p.Any(char.IsDigit))
                {
                    p = Regex.Replace(p, @"[\d]", "");
                }

                var lowerP = p.ToLower();
                
                if (p.Any(char.IsDigit)) continue; // Double check (should be clean now)
                if (p.Length < 3) continue;
                if (noise.Any(n => lowerP.Contains(n))) continue;
                
                // Comprehensive Noise Check (Companies + Business Suffixes + Resume Noise)
                if (SpecificCompanies.Contains(lowerP)) continue;
                if (BusinessSuffixes.Contains(lowerP)) continue; 
                if (NoiseWords.Contains(lowerP)) continue;
                
                // IMPROVED LOGIC: Check strict rules
                if (!IsPossibleNameLine(p)) continue;

                // Priority: Matches email? -> RETURN IMMEDIATELY
                if (!string.IsNullOrEmpty(emailPrefix) && emailPrefix.Contains(lowerP))
                    return ToTitleCase(p);
                
                // Keep the first valid candidate found, but continue searching for a better (email) match
                if (bestCandidate == null)
                    bestCandidate = ToTitleCase(p);
            }
            
            return bestCandidate ?? "Not Found";
        }

        private static string ExtractEmail(string text)
        {
            var match = Regex.Match(
                text,
                @"[a-zA-Z0-9._%+-]+\s*@\s*[a-zA-Z0-9.-]+\s*\.\s*[a-zA-Z]{2,}",
                RegexOptions.IgnoreCase);
            
            if (!match.Success) return "Not Found";

            string val = match.Value.Replace(" ", "");
            
            // 1. Remove Newlines/Garbage at end
            if (val.Contains("\n") || val.Contains("\r"))
            {
                var split = val.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                if (split.Length > 0) val = split[0];
            }

            // 2. Handle Embedded Phone Numbers & Merged TLDs
            if (val.Contains("@"))
            {
                var parts = val.Split('@');
                if (parts.Length == 2)
                {
                    string local = parts[0];
                    string domain = parts[1];

                    // Strip embedded phone from local part (e.g. "India8431003677manoj")
                    var phoneMatch = Regex.Match(local, @"\d{10,}");
                    if (phoneMatch.Success)
                    {
                        // Safely take substring after the phone number
                        int cleanStart = phoneMatch.Index + phoneMatch.Length;
                        if (cleanStart < local.Length)
                        {
                            local = local.Substring(cleanStart);
                        }
                    }

                    // Fix merged TLD (e.g. "gmail.comLin")
                    // Cut at first Uppercase letter after the last dot
                    int lastDot = domain.LastIndexOf('.');
                    if (lastDot != -1 && lastDot < domain.Length - 1)
                    {
                        // Check chars after dot
                        for (int i = lastDot + 1; i < domain.Length; i++)
                        {
                            if (char.IsUpper(domain[i]))
                            {
                                domain = domain.Substring(0, i);
                                break;
                            }
                        }
                    }
                    
                    val = local + "@" + domain;
                }
            }

            return val;
        }

        private static string ExtractPhone(string text, string? nerPhone = null)
        {
            // PHASE 2 (PERMISSIVECandidate extraction)
            // Regex: Optional +, 00 or ( at start, then digits mixes with separators
            var matches = Regex.Matches(text, @"(?:\+|00|\()?[\d][\d\s\-\(\)\.]{7,25}");
            
            string? bestCandidate = null;

            foreach (Match m in matches)
            {
                var raw = m.Value.Trim();
                
                // PHASE 3 (NORMALIZATION)
                string normalized;
                // Detection for (CC) pattern - often used for country codes
                // Also check if ( is at the start
                var matchParens = Regex.Match(raw, @"^\((\d{1,4})\)");
                if (matchParens.Success)
                {
                    normalized = "+" + matchParens.Groups[1].Value + Regex.Replace(raw.Substring(matchParens.Length), @"[^\d]", "");
                }
                else
                {
                    normalized = Regex.Replace(raw, @"(?!^\+)[^\d]", "");
                    if (normalized.StartsWith("00")) normalized = "+" + normalized.Substring(2);
                }

                // PHASE 4 (VALIDATION)
                var digitsOnly = Regex.Replace(normalized, @"[^\d]", "");
                if (digitsOnly.Length < 8 || digitsOnly.Length > 15) continue;

                // Garbage check: Rejects repeated digits like 999999999
                if (new string(digitsOnly[0], digitsOnly.Length) == digitsOnly) continue;
                
                // Date check: Rejects YYYY-MM-DD or DD-MM-YYYY mistaken as phone
                if (Regex.IsMatch(raw, @"\d{4}[-/]\d{2}[-/]\d{2}") || Regex.IsMatch(raw, @"\d{2}[-/]\d{2}[-/]\d{4}")) continue;

                // Preference: If it has an explicit +, trust it immediately
                if (normalized.StartsWith("+")) return normalized;

                // Otherwise, keep the first valid one we find
                if (bestCandidate == null) bestCandidate = normalized;
            }

            if (bestCandidate != null) return bestCandidate;

            // Fallback to NER if provided
            if (!string.IsNullOrEmpty(nerPhone))
            {
                var cleanNer = CleanPhone(nerPhone);
                if (cleanNer.Length >= 10 && cleanNer.Length <= 13 && cleanNer.All(char.IsDigit))
                {
                    return cleanNer;
                }
            }

            return "Not Found";
        }

        private static string CleanPhone(string? phone)
        {
             if (string.IsNullOrEmpty(phone)) return "";
             return Regex.Replace(phone, @"[^\d]", ""); // Remove all non-digits
        }

        private static string ToTitleCase(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            return string.Join(" ",
                input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                     .Select(w => w.Length > 0 ? char.ToUpper(w[0]) + w.Substring(1).ToLower() : w));
        }
    }
}
