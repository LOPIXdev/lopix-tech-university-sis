using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Resources;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web;
using System.Web.Helpers;

namespace OBSbbs
{
    public static class Ui
    {
        internal const string CookieName = "LTU.Language";
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr");
        private static readonly ResourceManager Resources = new ResourceManager("OBSbbs.Localization.Strings", typeof(Ui).Assembly);
        private static readonly Lazy<Dictionary<string, string>> TurkishKeys = new Lazy<Dictionary<string, string>>(
            () => LocalizedEntries().Where(entry => !entry.Key.StartsWith("MessageFormat.", StringComparison.Ordinal) &&
                !entry.Key.StartsWith("Yeda", StringComparison.Ordinal) &&
                !entry.Key.StartsWith("Yaza", StringComparison.Ordinal) &&
                !entry.Key.StartsWith("Yora", StringComparison.Ordinal) &&
                !entry.Key.StartsWith("Activity.", StringComparison.Ordinal))
                .GroupBy(entry => entry.Value, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First().Key, StringComparer.Ordinal));
        private static readonly Lazy<MessagePattern[]> MessagePatterns = new Lazy<MessagePattern[]>(
            () => LocalizedEntries().Where(entry => entry.Key.StartsWith("MessageFormat.", StringComparison.Ordinal))
                .OrderByDescending(entry => entry.Value.Length)
                .Select(entry => new MessagePattern(entry.Key, entry.Value)).ToArray());

        public static string Language
        {
            get
            {
                var value = HttpContext.Current?.Request.Cookies[CookieName]?.Value;
                return IsSupported(value) ? value : "en";
            }
        }

        internal static bool IsSupported(string language)
        {
            return language == "en" || language == "tr";
        }

        // MVC supplies its own messages for failed type conversion and implicit validation.
        // Keep CurrentCulture and the application's academic formatting and parsing rules.
        internal static void ApplyFrameworkLanguage()
        {
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(Language == "tr" ? "tr-TR" : "en");
        }

        public static CultureInfo CalendarCulture => CultureInfo.GetCultureInfo(Language == "tr" ? "tr-TR" : "en-GB");

        public static string Text(string key)
        {
            return Text(key, Language);
        }

        internal static string Text(string key, string language)
        {
            return Resources.GetString(key, language == "tr" ? Turkish : CultureInfo.InvariantCulture) ?? key;
        }

        public static string Code(string prefix, string code, string fallback)
        {
            return Resources.GetString(prefix + code, Language == "tr" ? Turkish : CultureInfo.InvariantCulture) ?? fallback;
        }

        public static string Format(string key, params object[] values)
        {
            return string.Format(CultureInfo.CurrentCulture, Text(key), values);
        }

        // Use only for authored status labels or messages crossing a presentation boundary.
        public static string Label(string value)
        {
            string key;
            return Language == "en" && !string.IsNullOrEmpty(value) && TurkishKeys.Value.TryGetValue(value, out key) ? Text(key) : value;
        }

        public static string Message(string value)
        {
            var label = Label(value);
            if (Language == "tr" || string.IsNullOrEmpty(value) || label != value)
                return label;

            foreach (var pattern in MessagePatterns.Value)
            {
                var match = pattern.Template.Match(value);
                if (match.Success)
                {
                    return Regex.Replace(Text(pattern.Key), @"\{(\d+)(?::(label|message))?\}", token =>
                    {
                        var argument = match.Groups["arg" + token.Groups[1].Value].Value;
                        switch (token.Groups[2].Value)
                        {
                            case "label": return Label(argument);
                            case "message": return Message(argument);
                            default: return argument;
                        }
                    });
                }
            }

            return value;
        }

        public static string Activity(string code)
        {
            if (string.IsNullOrEmpty(code))
                return code;

            var key = "Activity." + code;
            return Resources.GetString(key, Language == "tr" ? Turkish : CultureInfo.InvariantCulture) ?? code;
        }

        public static string Schedule(string value)
        {
            if (Language == "tr" || string.IsNullOrEmpty(value))
                return value;

            // These summaries are generated from day labels and 24-hour times.
            return Regex.Replace(Label(value), @"(^|,\s+|\s+•\s+)(\p{L}+)(?= \d{2}:\d{2})",
                match => match.Groups[1].Value + Label(match.Groups[2].Value));
        }

        public static string Js(string key, string prefix = "", string suffix = "")
        {
            return HttpUtility.JavaScriptStringEncode(prefix + Text(key) + suffix, addDoubleQuotes: true);
        }

        public static string ScriptMessages(string prefix = "Script.")
        {
            string language = Language;
            return Json.Encode(LocalizedEntries().Where(entry => entry.Key.StartsWith(prefix, StringComparison.Ordinal))
                .ToDictionary(entry => entry.Key.Substring(prefix.Length), entry => Text(entry.Key, language)))
                .Replace("<", "\\u003c");
        }

        private static IEnumerable<KeyValuePair<string, string>> LocalizedEntries()
        {
            return Resources.GetResourceSet(Turkish, true, false).Cast<DictionaryEntry>()
                .Select(entry => new KeyValuePair<string, string>((string)entry.Key, (string)entry.Value));
        }

        private sealed class MessagePattern
        {
            public MessagePattern(string key, string template)
            {
                Key = key;
                var parts = Regex.Split(template, @"\{(\d+)\}");
                var pattern = string.Concat(parts.Select((part, index) => index % 2 == 0
                    ? Regex.Escape(part)
                    : "(?<arg" + part + ">.*?)"));
                Template = new Regex(@"\A" + pattern + @"\z", RegexOptions.Singleline, TimeSpan.FromMilliseconds(100));
            }

            public string Key { get; }
            public Regex Template { get; }
        }
    }
}
