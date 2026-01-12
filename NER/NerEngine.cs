using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DocumentExtractor.Core.NER
{
    public class NerEngine : IDisposable
    {
        private readonly BertTokenizer _tokenizer;
        private readonly OnnxNerSession _session;
        private readonly string[] _labels = {
            "O", "B-College Name", "I-College Name", "B-Companies worked at", "I-Companies worked at",
            "B-Degree", "I-Degree", "B-Designation", "I-Designation", "B-Email Address",
            "I-Email Address", "B-Graduation Year", "I-Graduation Year", "B-Location", "I-Location",
            "B-Name", "I-Name", "B-Phone", "I-Phone", "B-Skills", "I-Skills",
            "B-UNKNOWN", "I-UNKNOWN", "B-Years of Experience", "I-Years of Experience"
        };

        public NerEngine()
        {
            var vocabPath = Path.Combine(AppContext.BaseDirectory, "Models", "vocab.txt");
            _tokenizer = new BertTokenizer(vocabPath);
            _session = new OnnxNerSession();
        }

        public Dictionary<string, List<string>> ExtractEntities(string text)
        {
            var (inputIds, attentionMask, tokenTypeIds) = _tokenizer.Encode(text);
            var logits = _session.Run(inputIds, attentionMask, tokenTypeIds);

            var entities = new Dictionary<string, List<string>>();
            string currentEntity = "";
            string currentLabel = "";

            // Skip [CLS] at index 0 and [SEP] at the end
            for (int i = 1; i < inputIds.Length - 1; i++)
            {
                int bestLabelIdx = 0;
                float maxLogit = float.MinValue;
                for (int k = 0; k < _labels.Length; k++)
                {
                    if (logits[0, i, k] > maxLogit)
                    {
                        maxLogit = logits[0, i, k];
                        bestLabelIdx = k;
                    }
                }

                string label = _labels[bestLabelIdx];
                string token = _tokenizer.IdToToken((int)inputIds[i]);

                if (label.StartsWith("B-"))
                {
                    if (!string.IsNullOrEmpty(currentEntity))
                    {
                        AddEntity(entities, currentLabel, currentEntity.Trim());
                    }
                    currentLabel = label.Substring(2);
                    currentEntity = CleanToken(token);
                }
                else if (label.StartsWith("I-") && label.Substring(2) == currentLabel)
                {
                    currentEntity += CleanToken(token, isSubword: token.StartsWith("##"));
                }
                else
                {
                    if (!string.IsNullOrEmpty(currentEntity))
                    {
                        AddEntity(entities, currentLabel, currentEntity.Trim());
                        currentEntity = "";
                        currentLabel = "";
                    }
                }
            }

            if (!string.IsNullOrEmpty(currentEntity))
            {
                AddEntity(entities, currentLabel, currentEntity.Trim());
            }

            return entities;
        }

        private void AddEntity(Dictionary<string, List<string>> entities, string label, string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;

            // Clean up common artifacts from tokenization
            value = value.Replace(" ##", "").Replace("##", "").Trim();
            
            // Basic validation: Names and other entities should be at least 2 characters
            if (value.Length < 2) return;

            if (!entities.ContainsKey(label))
            {
                entities[label] = new List<string>();
            }
            
            if (!entities[label].Contains(value))
            {
                entities[label].Add(value);
            }
        }

        private string CleanToken(string token, bool isSubword = false)
        {
            if (isSubword)
            {
                return token.Substring(2);
            }
            
            // If it's punctuation, don't add a space before it
            if (token.Length == 1 && char.IsPunctuation(token[0]))
            {
                return token;
            }

            // Special case for common resume symbols and initials
            if (token == "@" || token == "." || token == "+" || token == "-" || token == "/")
            {
                return token;
            }

            return " " + token;
        }

        public void Dispose()
        {
            _session.Dispose();
        }
    }
}
