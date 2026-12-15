using System;
using System.Collections.Generic;
using System.Text;

public class ScheduleData
{
	private const int DAYSOFWEEK_NUM = 7;

	public string ID { get; private set; }

	public int DayAvailableBits { get; private set; }

	public List<YearlyPeriod> PeriodsAvailable { get; private set; }

	public ScheduleData(string inID)
	{
		ID = inID;
		DayAvailableBits = 0;
		PeriodsAvailable = null;
	}

	public bool IsAvailable(long timeCurr)
	{
		if (PeriodsAvailable == null)
		{
			return true;
		}
		DateTime now = new DateTime(timeCurr);
		foreach (YearlyPeriod item in PeriodsAvailable)
		{
			if (item.Contains(now))
			{
				return true;
			}
		}
		return false;
	}

	public long GetTimeToUnlock(long timeCurr)
	{
		if (DayAvailableBits == 0)
		{
			return 0L;
		}
		DateTime dateTime = new DateTime(timeCurr, DateTimeKind.Utc);
		int dayOfWeek = (int)dateTime.DayOfWeek;
		if ((DayAvailableBits & (1 << dayOfWeek)) != 0)
		{
			return 0L;
		}
		int i;
		for (i = 1; (DayAvailableBits & (1 << (dayOfWeek + i) % 7)) == 0; i++)
		{
		}
		DateTime dateTime2 = dateTime.AddDays(i);
		return new DateTime(dateTime2.Year, dateTime2.Month, dateTime2.Day, 0, 0, 0, DateTimeKind.Utc).Ticks - timeCurr;
	}

	public long GetTimeToLock(long timeCurr)
	{
		if (DayAvailableBits == 0 || GetTimeToUnlock(timeCurr) != 0L)
		{
			return long.MaxValue;
		}
		DateTime dateTime = new DateTime(timeCurr, DateTimeKind.Utc);
		int dayOfWeek = (int)dateTime.DayOfWeek;
		int i;
		for (i = 1; (DayAvailableBits & (1 << (dayOfWeek + i) % 7)) != 0; i++)
		{
		}
		DateTime dateTime2 = dateTime.AddDays(i);
		DateTime dateTime3 = new DateTime(dateTime2.Year, dateTime2.Month, dateTime2.Day, 0, 0, 0, DateTimeKind.Utc);
		if (PeriodsAvailable != null)
		{
			foreach (YearlyPeriod item in PeriodsAvailable)
			{
				DateTime start;
				DateTime end;
				if (item.GetOccurrence(new DateTime(timeCurr), out start, out end) && end.Ticks < dateTime3.Ticks)
				{
					dateTime2 = new DateTime(end.Ticks, DateTimeKind.Utc);
					dateTime3 = new DateTime(dateTime2.Year, dateTime2.Month, dateTime2.Day, 0, 0, 0, DateTimeKind.Utc);
				}
			}
		}
		return dateTime3.Ticks - timeCurr;
	}

	public bool AddPeriod(string startDateString, string endDateString)
	{
		if (TryAddDayPeriod(startDateString, endDateString))
		{
			return true;
		}
		return TryAddDatePeriod(startDateString, endDateString);
	}

	private bool TryAddDayPeriod(string startDateString, string endDateString)
	{
		try
		{
			int num = (int)Enum.Parse(typeof(DayOfWeek), startDateString, true);
			int num2 = (int)Enum.Parse(typeof(DayOfWeek), endDateString, true);
			int num3 = num;
			do
			{
				DayAvailableBits |= 1 << num3;
				num3++;
				if (num3 >= 7)
				{
					num3 = 0;
				}
			}
			while (num3 != num2);
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private bool TryAddDatePeriod(string startDateString, string endDateString)
	{
		try
		{
			YearlyPeriod period = new YearlyPeriod(startDateString, endDateString);
			if (PeriodsAvailable == null)
			{
				PeriodsAvailable = new List<YearlyPeriod>();
			}
			PeriodsAvailable.Add(period);
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public override string ToString()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(string.Format("[ScheduleData: ID={0}", ID));
		foreach (YearlyPeriod item in PeriodsAvailable)
		{
			stringBuilder.AppendLine(item.ToString());
		}
		return stringBuilder.ToString();
	}
}
