using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace DocumentExtractor.Core.NER
{
    public class BertTokenizer
    {
        private readonly Dictionary<string, int> _vocabulary;
        private readonly Dictionary<int, string> _idToToken;
        private const string UnknownToken = "[UNK]";
        private const string ClassificationToken = "[CLS]";
        private const string SeparationToken = "[SEP]";
        private const string MaskToken = "[MASK]";

        public BertTokenizer(string vocabPath)
        {
            if (!File.Exists(vocabPath))
                throw new FileNotFoundException("Vocabulary file not found", vocabPath);

            _vocabulary = new Dictionary<string, int>();
            _idToToken = new Dictionary<int, string>();

            var lines = File.ReadAllLines(vocabPath);
            for (int i = 0; i < lines.Length; i++)
            {
                var token = lines[i];
                _vocabulary[token] = i;
                _idToToken[i] = token;
            }
        }

        public (long[] inputIds, long[] attentionMask, long[] tokenTypeIds) Encode(string text, int maxSequenceLength = 512)
        {
            var tokens = Tokenize(text);
            
            // Add [CLS] and [SEP]
            var bertTokens = new List<string> { ClassificationToken };
            bertTokens.AddRange(tokens.Take(maxSequenceLength - 2));
            bertTokens.Add(SeparationToken);

            var inputIds = bertTokens.Select(t => (long)(_vocabulary.ContainsKey(t) ? _vocabulary[t] : _vocabulary[UnknownToken])).ToArray();
            var attentionMask = Enumerable.Repeat(1L, inputIds.Length).ToArray();
            var tokenTypeIds = Enumerable.Repeat(0L, inputIds.Length).ToArray();

            // Padding is handled by the caller or by creating a DenseTensor with the desired shape
            return (inputIds, attentionMask, tokenTypeIds);
        }

        public List<string> Tokenize(string text)
        {
            var tokens = new List<string>();
            foreach (var word in BasicTokenize(text))
            {
                tokens.AddRange(WordPieceTokenize(word));
            }
            return tokens;
        }

        private IEnumerable<string> BasicTokenize(string text)
        {
            text = text.ToLowerInvariant();
            var result = new List<string>();
            var currentToken = new StringBuilder();

            foreach (var c in text)
            {
                if (char.IsWhiteSpace(c))
                {
                    if (currentToken.Length > 0)
                    {
                        result.Add(currentToken.ToString());
                        currentToken.Clear();
                    }
                }
                else if (IsPunctuation(c))
                {
                    if (currentToken.Length > 0)
                    {
                        result.Add(currentToken.ToString());
                        currentToken.Clear();
                    }
                    result.Add(c.ToString());
                }
                else
                {
                    currentToken.Append(c);
                }
            }

            if (currentToken.Length > 0)
            {
                result.Add(currentToken.ToString());
            }

            return result;
        }

        private IEnumerable<string> WordPieceTokenize(string word)
        {
            if (string.IsNullOrEmpty(word)) return new[] { "" };

            var result = new List<string>();
            int start = 0;
            while (start < word.Length)
            {
                int end = word.Length;
                string curSubword = null;
                while (start < end)
                {
                    var substr = word.Substring(start, end - start);
                    if (start > 0) substr = "##" + substr;
                    if (_vocabulary.ContainsKey(substr))
                    {
                        curSubword = substr;
                        break;
                    }
                    end--;
                }

                if (curSubword == null)
                {
                    return new[] { UnknownToken };
                }

                result.Add(curSubword);
                start = end;
            }

            return result;
        }

        private bool IsPunctuation(char c)
        {
            if (char.IsPunctuation(c)) return true;
            var category = char.GetUnicodeCategory(c);
            return category == System.Globalization.UnicodeCategory.OtherPunctuation ||
                   category == System.Globalization.UnicodeCategory.ConnectorPunctuation ||
                   category == System.Globalization.UnicodeCategory.DashPunctuation ||
                   category == System.Globalization.UnicodeCategory.InitialQuotePunctuation ||
                   category == System.Globalization.UnicodeCategory.FinalQuotePunctuation;
        }

        public string IdToToken(int id)
        {
            return _idToToken.ContainsKey(id) ? _idToToken[id] : UnknownToken;
        }
    }
}
