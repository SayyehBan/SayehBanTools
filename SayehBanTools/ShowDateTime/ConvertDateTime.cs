using System.Globalization;
using System.Text;
namespace SayehBanTools.ShowDateTime;
/// <summary>
/// این کلاس برای تبدیل تاریخ به فارسی استفاده میشود
/// </summary>
public static class ConvertDateTime
{    /// <summary>
     /// کد مربوط به تاریخ به صورت ماه و روز
     /// </summary>
     /// <param name="_date"></param>
     /// <returns></returns>
    public static string miladi2shamsi(DateTime _date)
    {
        PersianCalendar pc = new PersianCalendar();

        StringBuilder sb = new StringBuilder();

        sb.Append(pc.GetYear(_date).ToString("0000"));

        sb.Append("/");

        sb.Append(pc.GetMonth(_date).ToString("00"));

        sb.Append("/");

        sb.Append(pc.GetDayOfMonth(_date).ToString("00"));

        sb.Append(" امروز :");

        //sb.Append(pc.GetDayOfWeek(_date).ToString());

        string s = pc.GetDayOfWeek(_date).ToString();

        switch (s.ToUpper())
        {

            case "SATURDAY":

                sb.Append(" شنبه");

                break;

            case "SUNDAY":

                sb.Append(" يكشنبه");

                break;

            case "MONDAY":

                sb.Append(" دوشنبه");

                break;
            case "TUESDAY":
                sb.Append(" سه شنبه");
                break;

            case "WEDNESDAY":
                sb.Append(" چهار شنبه");
                break;
            case "THURSDAY":
                sb.Append(" بنچ شنبه");
                break;
            case "FRIDAY":

                sb.Append(" جمعه");

                break;

        }

        return sb.ToString();
    }
    /// <summary>
    /// تبدیل تاریخ و زمان UTC به تاریخ و زمان کشور مورد نظر
    /// </summary>
    /// <param name="utcDateTime"></param>
    /// <returns></returns>
    public static DateTime ConvertToLocalDateTime(DateTime utcDateTime)
    {
        TimeZoneInfo localTimeZone = TimeZoneInfo.Local;
        DateTime localDateTime = TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, localTimeZone);
        return localDateTime;
    }
    /*
     طریقه استفاده از دستور بالا
    DateTimeConverter converter = new DateTimeConverter();
    DateTime localDateTime = converter.ConvertToLocalDateTime(DateTime.Parse("2023-12-12 12:05:44.650"));
    Console.WriteLine(localDateTime);
    Console.ReadLine();
     */
    /// <summary>
    /// تبدیل تاریخ میلادی به شمسی
    /// </summary>
    /// <param name="MiladiDate"></param>
    /// <returns></returns>
    public static string MiladiToShamsi(DateTime MiladiDate)
    {
        string shDate = string.Empty;
        System.Globalization.PersianCalendar perCal = new System.Globalization.PersianCalendar();

        shDate = perCal.GetYear(MiladiDate) + "/" + perCal.GetMonth(MiladiDate).ToString("00") + "/" + perCal.GetDayOfMonth(MiladiDate).ToString("00");
        //shDate = shDate + " " + MiladiDate.ToString("HH:mm:ss", System.Globalization.DateTimeFormatInfo.InvariantInfo);
        return shDate;

    }
    /// <summary>
    /// تبدیل تاریخ شمسی به میلادی
    /// </summary>
    /// <param name="ShDate"></param>
    /// <returns></returns>
    public static DateTime ShamsiToMiladi(string ShDate)
    {
        DateTime dt = default(DateTime);
        if (!string.IsNullOrEmpty(ShDate))
        {
            string[] DatePara = ShDate.Split('/');
            if (DatePara.Length == 3) // Ensure the split resulted in exactly 3 parts
            {
                System.Globalization.PersianCalendar perCal = new System.Globalization.PersianCalendar();
                dt = perCal.ToDateTime(
                    Convert.ToInt16(DatePara[0]),
                    Convert.ToInt16(DatePara[1]),
                    Convert.ToInt16(DatePara[2]),
                    20, 30, 15, 500,
                    System.Globalization.PersianCalendar.PersianEra
                );
            }
        }
        return dt;
    }

    // متد کمکی برای جلوگیری از تکرار کدهای تبدیل تاریخ
    public static string ConvertToPersianDateTimeUTC(DateTime dtValue,string TimeZone)
    {
        DateTime utcDate = DateTime.SpecifyKind(dtValue, DateTimeKind.Utc);
        DateTime iranTime;

        try
        {
            TimeZoneInfo iranTimeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZone);
            iranTime = TimeZoneInfo.ConvertTimeFromUtc(utcDate, iranTimeZone);
        }
        catch
        {
            iranTime = utcDate.AddHours(3.5);
        }

        PersianCalendar pc = new PersianCalendar();
        return $"{pc.GetYear(iranTime):0000}/{pc.GetMonth(iranTime):00}/{pc.GetDayOfMonth(iranTime):00} {iranTime:HH:mm:ss}";
    }
    // متد کمکی برای جلوگیری از تکرار کدهای تبدیل تاریخ
    public static string ConvertToPersianDateUTC(DateTime dtValue,string TimeZone)
    {
        DateTime utcDate = DateTime.SpecifyKind(dtValue, DateTimeKind.Utc);
        DateTime iranTime;

        try
        {
            TimeZoneInfo iranTimeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZone);
            iranTime = TimeZoneInfo.ConvertTimeFromUtc(utcDate, iranTimeZone);
        }
        catch
        {
            iranTime = utcDate.AddHours(3.5);
        }

        PersianCalendar pc = new PersianCalendar();
        return $"{pc.GetYear(iranTime):0000}/{pc.GetMonth(iranTime):00}/{pc.GetDayOfMonth(iranTime):00}";
    }
    public static string GetCurrentYearPersion()
    {
        System.Globalization.PersianCalendar pc = new System.Globalization.PersianCalendar();
        string currentPrefix = pc.GetYear(DateTime.Now).ToString();
        return currentPrefix;
    }
    public static string GetCurrentYearMonthPersion()
    {
        System.Globalization.PersianCalendar pc = new System.Globalization.PersianCalendar();
        string currentPrefix = pc.GetYear(DateTime.Now).ToString() + pc.GetMonth(DateTime.Now).ToString("00");
        return currentPrefix;
    }
    public static string GetCurrentFullPersion()
    {
        System.Globalization.PersianCalendar pc = new System.Globalization.PersianCalendar();
        string currentPrefix = pc.GetYear(DateTime.Now).ToString() +
                               pc.GetMonth(DateTime.Now).ToString("00") +
                               pc.GetDayOfMonth(DateTime.Now).ToString("00"); // این بخش اصلاح شد
        return currentPrefix;
    }
    private static readonly PersianCalendar PersianCal = new();
    // تبدیل تاریخ میلادی به شاهنشاهی 

    public static string MiladiToShamsiAndShahanshahi(DateTime miladiDate, int formatType = 1)
    {
        if (miladiDate < PersianCal.MinSupportedDateTime || miladiDate > PersianCal.MaxSupportedDateTime)
            throw new ArgumentOutOfRangeException(nameof(miladiDate), "تاریخ خارج از محدوده پشتیبانی تقویم شمسی است.");

        int jYear = PersianCal.GetYear(miladiDate);
        int jMonth = PersianCal.GetMonth(miladiDate);
        int jDay = PersianCal.GetDayOfMonth(miladiDate);
        int shahanshahiYear = jYear + 1180;

        string persianMonthName = jMonth switch
        {
            1 => "فروردین",
            2 => "اردیبهشت",
            3 => "خرداد",
            4 => "تیر",
            5 => "مرداد",
            6 => "شهریور",
            7 => "مهر",
            8 => "آبان",
            9 => "آذر",
            10 => "دی",
            11 => "بهمن",
            12 => "اسپند",
            _ => ""
        };

        string persianDayName = miladiDate.DayOfWeek switch
        {
            DayOfWeek.Saturday => "کیوان شید - شنبه",
            DayOfWeek.Sunday => "مهر شید - یکشنبه",
            DayOfWeek.Monday => "مه شید - دوشنبه",
            DayOfWeek.Tuesday => "بهرام شید - سه‌شنبه",
            DayOfWeek.Wednesday => "تیر شید - چهارشنبه",
            DayOfWeek.Thursday => "هرمز شید - پنج‌شنبه",
            DayOfWeek.Friday => "ناهشید شید یا آدینه - جمعه",
            _ => ""
        };

        return formatType switch
        {
            1 => $"{shahanshahiYear}/{jMonth:D2}/{jDay:D2}",
            2 => $"{shahanshahiYear}/{persianMonthName}/{jDay:D2}",
            3 => $"{shahanshahiYear}/{jMonth:D2}/{persianDayName}",
            4 => $"{shahanshahiYear}/{persianMonthName}/{persianDayName}",
            5 => $"{shahanshahiYear}/{persianDayName}/{persianMonthName}",
            _ => $"{shahanshahiYear}/{jMonth:D2}/{jDay:D2}"
        };
    }

    public static DateTime ShahanshahiToMiladi(string date)
    {
        if (string.IsNullOrWhiteSpace(date))
            throw new ArgumentException("تاریخ نمی‌تواند خالی باشد.", nameof(date));

        string[] parts = date.Trim().Split('/');
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out int shahanshahiYear) ||
            !int.TryParse(parts[1], out int shamsiMonth) ||
            !int.TryParse(parts[2], out int shamsiDay))
        {
            throw new ArgumentException("لطفاً تاریخ را با فرمت yyyy/MM/dd وارد کنید (مثلاً 2585/09/09).", nameof(date));
        }

        int shamsiYear = shahanshahiYear - 1180;
        if (shamsiYear < 1 || shamsiYear > 9378 || shamsiMonth < 1 || shamsiMonth > 12)
            throw new ArgumentOutOfRangeException(nameof(date), "سال یا ماه خارج از محدوده معتبر است.");

        int maxDaysInMonth = PersianCal.GetDaysInMonth(shamsiYear, shamsiMonth);
        if (shamsiDay < 1 || shamsiDay > maxDaysInMonth)
            throw new ArgumentOutOfRangeException(nameof(date), $"روز باید بین 1 تا {maxDaysInMonth} باشد.");

        return PersianCal.ToDateTime(shamsiYear, shamsiMonth, shamsiDay, 0, 0, 0, 0);
    }
}
