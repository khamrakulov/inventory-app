using System.Text.RegularExpressions;

namespace InventoryApp.Services
{
    public class CustomIdService : ICustomIdService
    {
        private static readonly Random _random = new();

        public string GenerateCustomId(string format, int inventoryId, int sequenceNumber)
        {
            var result = format;

            // Replace placeholders
            result = result.Replace("{sequence}", sequenceNumber.ToString());
            result = Regex.Replace(result, @"\{sequence:D(\d+)\}", match =>
            {
                var digits = int.Parse(match.Groups[1].Value);
                return sequenceNumber.ToString($"D{digits}");
            });

            result = result.Replace("{guid}", Guid.NewGuid().ToString());
            result = result.Replace("{datetime}", DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"));
            result = result.Replace("{date}", DateTime.UtcNow.ToString("yyyyMMdd"));
            result = result.Replace("{time}", DateTime.UtcNow.ToString("HHmmss"));

            result = result.Replace("{random6}", _random.Next(100000, 999999).ToString());
            result = result.Replace("{random9}", _random.Next(100000000, 999999999).ToString());
            result = result.Replace("{random20bit}", _random.Next(0, 1048576).ToString());
            result = result.Replace("{random32bit}", _random.Next().ToString());

            return result;
        }

        public bool ValidateCustomIdFormat(string format)
        {
            if (string.IsNullOrWhiteSpace(format))
                return false;

            // Check for valid placeholders
            var validPlaceholders = new[]
            {
                "{sequence}", "{guid}", "{datetime}", "{date}", "{time}",
                "{random6}", "{random9}", "{random20bit}", "{random32bit}"
            };

            var hasValidPlaceholder = validPlaceholders.Any(p => format.Contains(p)) ||
                                    Regex.IsMatch(format, @"\{sequence:D\d+\}");

            return hasValidPlaceholder && format.Length <= 100;
        }

        public string GetCustomIdPreview(string format)
        {
            return GenerateCustomId(format, 1, 42);
        }
    }
}
