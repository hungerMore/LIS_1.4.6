using System;
using System.Windows;

namespace IndustrialLocationSystem.Theme;

public enum ThemeType
{
    Default,
    Light,
    Dark,
}

public enum Language
{
    undefined,
    ch,
    en,
}

public class ILSTheme
{
    private static readonly ThemeText _text = new();
    private static readonly ThemeColor _color = new();

    public static void SetLanguage(Language lang) => _text.Language = lang;

    public static string? GetString(string key) => ThemeText.GetString(key);

    public static Language GetLanguage() => _text.Language;

    public static void SetTheme(ThemeType type)
    {
        _color.SetTheme(type);
    }

    public static ThemeType GetTheme() => _color.GetTheme();

    private class ThemeText
    {
        private Language _lang;

        public Language Language
        {
            get => _lang;
            set
            {
                if (_lang != value)
                {
                    _lang = value;
                    LoadStrings();
                }
            }
        }

        public ThemeText() { }

        private void LoadStrings()
        {
            try
            {
                var resource = new ResourceDictionary
                {
                    Source = new Uri($"Resources/{_lang}/strings.xaml", UriKind.RelativeOrAbsolute)
                };
                Application.Current.Resources.MergedDictionaries.Remove(resource);
                Application.Current.Resources.MergedDictionaries.Add(resource);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }

        public static string? GetString(string key) =>
            Application.Current.TryFindResource(key) as string;
    }

    private class ThemeColor
    {
        private ThemeType _type;

        public ThemeColor() { }

        public ThemeType GetTheme()
        {
            return _type;
        }

        public void SetTheme(ThemeType type)
        {
            if (_type != type)
            {
                _type = type;
                ChangeTheme();
            }
        }

        private void ChangeTheme()
        {
            var resource = new ResourceDictionary
            {
                Source = new Uri($"UI/Styles/{_type}Color.xaml", UriKind.RelativeOrAbsolute)
            };
            Application.Current.Resources.MergedDictionaries.Remove(resource);
            Application.Current.Resources.MergedDictionaries.Add(resource);
        }
    }
}
