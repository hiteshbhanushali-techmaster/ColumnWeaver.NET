using System;
using System.Globalization;

namespace ColumnWeaver.NET.Application.Functions
{
    /// <summary>
    /// Provides the 8 built-in deterministic standard functions registered in ColumnWeaver.NET V3.0.
    /// All formatting and parsing operations strictly adhere to <see cref="CultureInfo.InvariantCulture"/>.
    /// </summary>
    public static class StandardFunctionLibrary
    {
        /// <summary>
        /// Formats a <see cref="DateTime"/> or <see cref="DateTimeOffset"/> with the specified C# format string
        /// using <see cref="CultureInfo.InvariantCulture"/>. Returns an empty string if date is null.
        /// </summary>
        /// <param name="date">The date object (DateTime, DateTimeOffset, or parseable string).</param>
        /// <param name="format">The standard or custom format string.</param>
        /// <returns>The formatted date string, or empty string if date is null.</returns>
        public static string FormatDate(object? date, string format)
        {
            if (date == null || date is DBNull) return string.Empty;
            if (string.IsNullOrEmpty(format)) format = "G";

            if (date is DateTime dt)
                return dt.ToString(format, CultureInfo.InvariantCulture);

            if (date is DateTimeOffset dto)
                return dto.ToString(format, CultureInfo.InvariantCulture);

            if (date is string s)
            {
                if (string.IsNullOrWhiteSpace(s)) return string.Empty;
                if (DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDto))
                    return parsedDto.ToString(format, CultureInfo.InvariantCulture);
                if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDt))
                    return parsedDt.ToString(format, CultureInfo.InvariantCulture);
                return s;
            }

            return Convert.ToString(date, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        /// <summary>
        /// Adds a specified count of intervals to a date object.
        /// Supported intervals (case-insensitive): "Years", "Months", "Days", "Hours", "Minutes", "Seconds" (and singular forms).
        /// </summary>
        /// <param name="date">The date object (DateTime, DateTimeOffset, or parseable string).</param>
        /// <param name="interval">The interval unit.</param>
        /// <param name="count">The count of intervals to add (can be negative).</param>
        /// <returns>The updated date object or ISO-formatted string.</returns>
        /// <exception cref="ArgumentException">Thrown when interval unit is unrecognized or date string is invalid.</exception>
        public static object? DateAdd(object? date, string interval, int count)
        {
            if (date == null || date is DBNull) return null;
            if (string.IsNullOrWhiteSpace(interval))
                throw new ArgumentException("Interval cannot be null or empty.", nameof(interval));

            string unit = interval.Trim().ToLowerInvariant();

            if (date is DateTimeOffset dto)
            {
                return unit switch
                {
                    "years" or "year" => dto.AddYears(count),
                    "months" or "month" => dto.AddMonths(count),
                    "days" or "day" => dto.AddDays(count),
                    "hours" or "hour" => dto.AddHours(count),
                    "minutes" or "minute" => dto.AddMinutes(count),
                    "seconds" or "second" => dto.AddSeconds(count),
                    _ => throw new ArgumentException($"Invalid interval unit '{interval}'. Supported units: Years, Months, Days, Hours, Minutes, Seconds.", nameof(interval))
                };
            }

            if (date is DateTime dt)
            {
                return unit switch
                {
                    "years" or "year" => dt.AddYears(count),
                    "months" or "month" => dt.AddMonths(count),
                    "days" or "day" => dt.AddDays(count),
                    "hours" or "hour" => dt.AddHours(count),
                    "minutes" or "minute" => dt.AddMinutes(count),
                    "seconds" or "second" => dt.AddSeconds(count),
                    _ => throw new ArgumentException($"Invalid interval unit '{interval}'. Supported units: Years, Months, Days, Hours, Minutes, Seconds.", nameof(interval))
                };
            }

            if (date is string s)
            {
                if (DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDto))
                {
                    DateTimeOffset result = unit switch
                    {
                        "years" or "year" => parsedDto.AddYears(count),
                        "months" or "month" => parsedDto.AddMonths(count),
                        "days" or "day" => parsedDto.AddDays(count),
                        "hours" or "hour" => parsedDto.AddHours(count),
                        "minutes" or "minute" => parsedDto.AddMinutes(count),
                        "seconds" or "second" => parsedDto.AddSeconds(count),
                        _ => throw new ArgumentException($"Invalid interval unit '{interval}'. Supported units: Years, Months, Days, Hours, Minutes, Seconds.", nameof(interval))
                    };
                    return result.ToString("o", CultureInfo.InvariantCulture);
                }
                if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDt))
                {
                    DateTime result = unit switch
                    {
                        "years" or "year" => parsedDt.AddYears(count),
                        "months" or "month" => parsedDt.AddMonths(count),
                        "days" or "day" => parsedDt.AddDays(count),
                        "hours" or "hour" => parsedDt.AddHours(count),
                        "minutes" or "minute" => parsedDt.AddMinutes(count),
                        "seconds" or "second" => parsedDt.AddSeconds(count),
                        _ => throw new ArgumentException($"Invalid interval unit '{interval}'. Supported units: Years, Months, Days, Hours, Minutes, Seconds.", nameof(interval))
                    };
                    return result.ToString("o", CultureInfo.InvariantCulture);
                }
                throw new ArgumentException($"Cannot parse '{s}' as a valid DateTime or DateTimeOffset.", nameof(date));
            }

            throw new ArgumentException($"Unsupported date type: '{date.GetType().FullName}'.", nameof(date));
        }

        /// <summary>
        /// Computes the integer difference between two dates in the specified interval unit (end - start).
        /// Supported intervals (case-insensitive): "Years", "Months", "Days", "Hours", "Minutes", "Seconds" (and singular forms).
        /// <para>
        /// All inputs are normalized to UTC instants before calculation:
        /// <list type="bullet">
        ///   <item><see cref="DateTimeOffset"/> inputs represent precise instants in time and are converted to UTC.</item>
        ///   <item><see cref="DateTime"/> inputs with <see cref="DateTimeKind.Utc"/> are converted directly to UTC.</item>
        ///   <item><see cref="DateTime"/> inputs with <see cref="DateTimeKind.Local"/> use the system local timezone offset, then converted to UTC.</item>
        ///   <item><see cref="DateTime"/> inputs with <see cref="DateTimeKind.Unspecified"/> are treated as invariant instants (UTC with zero offset) for machine-independent consistency.</item>
        ///   <item>String inputs are parsed invariantly using ISO 8601 / roundtrip formats.</item>
        /// </list>
        /// </para>
        /// <para>
        /// Elapsed calculation units:
        /// <list type="bullet">
        ///   <item><b>Days</b>: Complete elapsed 24-hour periods, truncated toward zero (not calendar date subtraction).</item>
        ///   <item><b>Hours</b>: Complete elapsed hours, truncated toward zero.</item>
        ///   <item><b>Minutes</b>: Complete elapsed minutes, truncated toward zero.</item>
        ///   <item><b>Seconds</b>: Complete elapsed seconds, truncated toward zero.</item>
        ///   <item><b>Years</b>: Calendar-boundary year difference in UTC (end.Year - start.Year).</item>
        ///   <item><b>Months</b>: Calendar-boundary month difference in UTC ((end.Year - start.Year) * 12 + (end.Month - start.Month)).</item>
        /// </list>
        /// Negative intervals retain negative values.
        /// </para>
        /// </summary>
        /// <param name="interval">The interval unit.</param>
        /// <param name="start">The starting date object.</param>
        /// <param name="end">The ending date object.</param>
        /// <returns>The difference in integer units.</returns>
        /// <exception cref="ArgumentNullException">Thrown if start or end date is null.</exception>
        /// <exception cref="ArgumentException">Thrown if interval is unrecognized or dates are unparseable.</exception>
        public static long DateDiff(string interval, object? start, object? end)
        {
            if (string.IsNullOrWhiteSpace(interval))
                throw new ArgumentException("Interval cannot be null or empty.", nameof(interval));
            if (start == null || start is DBNull) throw new ArgumentNullException(nameof(start));
            if (end == null || end is DBNull) throw new ArgumentNullException(nameof(end));

            string unit = interval.Trim().ToLowerInvariant();

            DateTimeOffset startUtc = ToDateTimeOffset(start, nameof(start)).ToUniversalTime();
            DateTimeOffset endUtc = ToDateTimeOffset(end, nameof(end)).ToUniversalTime();
            TimeSpan duration = endUtc - startUtc;

            return unit switch
            {
                "years" or "year" => endUtc.Year - startUtc.Year,
                "months" or "month" => ((long)endUtc.Year - startUtc.Year) * 12 + (endUtc.Month - startUtc.Month),
                "days" or "day" => duration.Ticks / TimeSpan.TicksPerDay,
                "hours" or "hour" => duration.Ticks / TimeSpan.TicksPerHour,
                "minutes" or "minute" => duration.Ticks / TimeSpan.TicksPerMinute,
                "seconds" or "second" => duration.Ticks / TimeSpan.TicksPerSecond,
                _ => throw new ArgumentException($"Invalid interval unit '{interval}'. Supported units: Years, Months, Days, Hours, Minutes, Seconds.", nameof(interval))
            };
        }

        private static DateTimeOffset ToDateTimeOffset(object value, string paramName)
        {
            if (value is DateTimeOffset dto) return dto;
            if (value is DateTime dt)
            {
                return dt.Kind switch
                {
                    DateTimeKind.Utc => new DateTimeOffset(dt, TimeSpan.Zero),
                    DateTimeKind.Local => new DateTimeOffset(dt),
                    _ => new DateTimeOffset(dt, TimeSpan.Zero) // DateTimeKind.Unspecified treated as invariant instant (UTC)
                };
            }
            if (value is string s)
            {
                if (DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var pDto))
                    return pDto;
                if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var pDt))
                {
                    return pDt.Kind switch
                    {
                        DateTimeKind.Utc => new DateTimeOffset(pDt, TimeSpan.Zero),
                        DateTimeKind.Local => new DateTimeOffset(pDt),
                        _ => new DateTimeOffset(pDt, TimeSpan.Zero)
                    };
                }
            }
            throw new ArgumentException($"Cannot convert '{value}' to DateTimeOffset.", paramName);
        }

        /// <summary>
        /// Rounds a decimal value to the specified number of decimal places using <see cref="MidpointRounding.AwayFromZero"/>.
        /// </summary>
        /// <param name="value">The decimal value to round.</param>
        /// <param name="decimals">The number of decimal places (default 0).</param>
        /// <returns>The rounded decimal value.</returns>
        public static decimal Round(decimal value, int decimals = 0)
        {
            return Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Rounds a numeric object or string to the specified number of decimal places using <see cref="MidpointRounding.AwayFromZero"/>.
        /// </summary>
        /// <param name="value">The numeric value or parseable string.</param>
        /// <param name="decimals">The number of decimal places (default 0).</param>
        /// <returns>The rounded decimal value.</returns>
        public static decimal Round(object? value, int decimals = 0)
        {
            if (value == null || value is DBNull) return 0m;
            decimal d = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            return Math.Round(d, decimals, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Returns the smallest integral value that is greater than or equal to the specified decimal number.
        /// </summary>
        /// <param name="value">The decimal number.</param>
        /// <returns>The smallest integral value $\ge$ value.</returns>
        public static decimal Ceiling(decimal value)
        {
            return Math.Ceiling(value);
        }

        /// <summary>
        /// Returns the smallest integral value that is greater than or equal to the specified numeric value or string.
        /// </summary>
        /// <param name="value">The numeric value or parseable string.</param>
        /// <returns>The smallest integral value $\ge$ value.</returns>
        public static decimal Ceiling(object? value)
        {
            if (value == null || value is DBNull) return 0m;
            decimal d = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            return Math.Ceiling(d);
        }

        /// <summary>
        /// Returns the largest integral value that is less than or equal to the specified decimal number.
        /// </summary>
        /// <param name="value">The decimal number.</param>
        /// <returns>The largest integral value $\le$ value.</returns>
        public static decimal Floor(decimal value)
        {
            return Math.Floor(value);
        }

        /// <summary>
        /// Returns the largest integral value that is less than or equal to the specified numeric value or string.
        /// </summary>
        /// <param name="value">The numeric value or parseable string.</param>
        /// <returns>The largest integral value $\le$ value.</returns>
        public static decimal Floor(object? value)
        {
            if (value == null || value is DBNull) return 0m;
            decimal d = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            return Math.Floor(d);
        }

        /// <summary>
        /// Returns the first non-null, non-empty argument.
        /// Treats null, empty string (""), and DBNull as missing, but preserves non-empty whitespace.
        /// Returns <see cref="string.Empty"/> if all arguments are missing.
        /// </summary>
        /// <param name="values">The sequence of candidate values.</param>
        /// <returns>The first valid value, or empty string if all missing.</returns>
        public static string Coalesce(params object?[] values)
        {
            if (values == null || values.Length == 0) return string.Empty;

            foreach (var v in values)
            {
                if (v == null || v is DBNull) continue;
                if (v is string s)
                {
                    if (s.Length == 0) continue; // Empty string is missing
                    return s; // Preserves whitespace
                }
                string converted = Convert.ToString(v, CultureInfo.InvariantCulture) ?? string.Empty;
                if (converted.Length > 0) return converted;
            }

            return string.Empty;
        }

        /// <summary>
        /// Performs safe boundary-clamped substring extraction.
        /// Negative start indices are clamped to 0, excessive lengths are clamped to remaining length.
        /// Never throws <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        /// <param name="text">The source string.</param>
        /// <param name="startIndex">The 0-based starting index.</param>
        /// <param name="length">The character length to extract.</param>
        /// <returns>The extracted substring, or empty string if out of bounds.</returns>
        public static string Substring(string? text, int startIndex, int length)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            if (startIndex < 0) startIndex = 0;
            if (startIndex >= text!.Length) return string.Empty;
            if (length <= 0) return string.Empty;

            if (startIndex + length > text.Length)
            {
                length = text.Length - startIndex;
            }

            return text.Substring(startIndex, length);
        }
    }
}
