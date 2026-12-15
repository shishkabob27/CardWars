using System;
using System.Globalization;

// A date range without a year that repeats every year. If the end is earlier in the
// year than the start ("01/12" -> "01/01"), the range runs into the next year.
// The start is inclusive, the end exclusive.
public class YearlyPeriod
{
	// Dates are stored in a leap year so that 29 February is valid.
	private const int REFERENCE_YEAR = 2000;

	// Utc kind if the blueprint gave a time zone, otherwise device local time.
	private DateTime start;

	private DateTime end;

	private bool EndsNextYear
	{
		get
		{
			return end < start;
		}
	}

	public TimeSpan Duration
	{
		get
		{
			return InYear(end, REFERENCE_YEAR + (EndsNextYear ? 1 : 0)) - InYear(start, REFERENCE_YEAR);
		}
	}

	// Accepts "dd/MM" (UTC) or "MM-dd", optionally with a time and offset: "MM-dd H:mm -7:00".
	// Throws FormatException for anything else, including dates with a year.
	public YearlyPeriod(string startString, string endString)
	{
		start = Parse(startString);
		end = Parse(endString);
		if (start == end)
		{
			throw new FormatException("Empty yearly period: " + startString + " -> " + endString);
		}
	}

	private static DateTime Parse(string text)
	{
		if (text.Contains("/"))
		{
			return DateTime.ParseExact(text + "/" + REFERENCE_YEAR, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
		}
		return DateTime.Parse(REFERENCE_YEAR + "-" + text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
	}

	// Local time of a reference date in the given year. Going through the previous day
	// turns 29 February into 1 March in non-leap years.
	private static DateTime InYear(DateTime date, int year)
	{
		DateTime result = date.AddDays(-1.0).AddYears(year - REFERENCE_YEAR).AddDays(1.0);
		return (result.Kind != DateTimeKind.Utc) ? result : result.ToLocalTime();
	}

	// Finds the occurrence containing now, or else the next one. Returns whether it contains now.
	public bool GetOccurrence(DateTime now, out DateTime occurrenceStart, out DateTime occurrenceEnd)
	{
		// Starts at last year for ranges that cross New Year.
		int year = now.Year - 1;
		do
		{
			occurrenceStart = InYear(start, year);
			occurrenceEnd = InYear(end, year + (EndsNextYear ? 1 : 0));
			year++;
		}
		while (occurrenceEnd <= now);
		return now >= occurrenceStart;
	}

	public bool Contains(DateTime now)
	{
		DateTime occurrenceStart;
		DateTime occurrenceEnd;
		return GetOccurrence(now, out occurrenceStart, out occurrenceEnd);
	}

	public void Move(TimeSpan startOffset, TimeSpan endOffset)
	{
		start += startOffset;
		end += endOffset;
	}

	public override string ToString()
	{
		return string.Format("[YearlyPeriod: {0:MM-dd HH:mm} -> {1:MM-dd HH:mm}]", start, end);
	}
}
