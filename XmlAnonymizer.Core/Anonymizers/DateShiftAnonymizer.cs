using System.Globalization;

namespace XmlAnonymizer.Core.Anonymizers;

/// <summary>
/// Shifts dates by a fixed number of days.
/// </summary>
public class DateShiftAnonymizer : IAnonymizer
{
    private readonly int _dayOffset;
    private readonly string[] _formats;

    public DateShiftAnonymizer(int dayOffset, string[]? formats = null)
    {
        _dayOffset = dayOffset;
        _formats = formats ?? new[]
        {
            "yyyy-MM-dd",
            "yyyy-MM-ddTHH:mm:ss",
            "yyyy-MM-ddTHH:mm:ssZ",
            "yyyy-MM-ddTHH:mm:ss.fff",
            "yyyy-MM-ddTHH:mm:ss.fffZ",
            "MM/dd/yyyy",
            "dd/MM/yyyy"
        };
    }

    public string Anonymize(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return input;
        }

        // Try to parse the date
        foreach (var format in _formats)
        {
            if (DateTime.TryParseExact(input, format, CultureInfo.InvariantCulture, 
                DateTimeStyles.None, out var date))
            {
                var shifted = date.AddDays(_dayOffset);
                return shifted.ToString(format, CultureInfo.InvariantCulture);
            }
        }

        // If parsing fails, try a general parse
        if (DateTime.TryParse(input, CultureInfo.InvariantCulture, DateTimeStyles.None, out var generalDate))
        {
            var shifted = generalDate.AddDays(_dayOffset);
            return shifted.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        // If not a valid date, return unchanged
        return input;
    }
}



