namespace tesseract_sharp.Core
{
    /// <summary>
    /// Heuristic document classifier based on keywords and extractors.
    /// </summary>
    public static class OcrClassifier
    {
        private static readonly string[] InvoiceKeywords =
        [
            "facture", "invoice", "tva", "ht", "ttc", "total", "siret", "mention"
        ];

        private static readonly string[] IdCardKeywords =
        [
            "republique", "francaise", "carte nationale", "identite", "passport", "passeport", "nationalite"
        ];

        private static readonly string[] RibKeywords =
        [
            "iban", "bic", "rib", "domiciliation", "code banque", "code guichet"
        ];

        /// <summary>
        /// Classifies already-recognized text.
        /// </summary>
        public static OcrClassification ClassifyText(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            string normalized = text.ToLowerInvariant();
            var signals = new List<string>();
            float invoice = ScoreKeywords(normalized, InvoiceKeywords, "keyword:invoice", signals);
            float idCard = ScoreKeywords(normalized, IdCardKeywords, "keyword:idcard", signals);
            float rib = ScoreKeywords(normalized, RibKeywords, "keyword:rib", signals);

            if (OcrExtractors.FindIbans(text).Count > 0)
            {
                rib += 0.35f;
                signals.Add("extractor:iban");
            }

            if (OcrExtractors.FindSirets(text).Count > 0)
            {
                invoice += 0.25f;
                signals.Add("extractor:siret");
            }

            if (OcrExtractors.FindVatNumbers(text).Count > 0)
            {
                invoice += 0.2f;
                signals.Add("extractor:vat");
            }

            if (OcrExtractors.FindAmounts(text).Count > 0)
            {
                invoice += 0.1f;
                signals.Add("extractor:amount");
            }

            var scores = new (OcrDocumentKind Kind, float Score)[]
            {
                (OcrDocumentKind.Invoice, invoice),
                (OcrDocumentKind.IdCard, idCard),
                (OcrDocumentKind.Rib, rib)
            };

            (OcrDocumentKind Kind, float Score) best = scores.OrderByDescending(s => s.Score).First();
            if (best.Score < 0.2f)
            {
                return new OcrClassification
                {
                    Kind = string.IsNullOrWhiteSpace(text) ? OcrDocumentKind.Unknown : OcrDocumentKind.Generic,
                    Confidence = string.IsNullOrWhiteSpace(text) ? 0f : 0.3f,
                    Signals = signals
                };
            }

            float confidence = Math.Clamp(best.Score, 0f, 1f);
            return new OcrClassification
            {
                Kind = best.Kind,
                Confidence = confidence,
                Signals = signals
            };
        }

        private static float ScoreKeywords(string text, string[] keywords, string signalPrefix, List<string> signals)
        {
            float score = 0f;
            foreach (string keyword in keywords)
            {
                if (text.Contains(keyword, StringComparison.Ordinal))
                {
                    score += 0.15f;
                    signals.Add($"{signalPrefix}:{keyword}");
                }
            }

            return score;
        }
    }
}
