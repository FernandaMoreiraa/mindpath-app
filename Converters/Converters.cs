// MindPath.Mobile — Converters.cs
// Value converters usados nas Views XAML

using System.Globalization;
using Microsoft.Maui.Controls;
using MindPath.Mobile.Models;

namespace MindPath.Mobile.Converters;

/// <summary>
/// Converte PersonalityTrait → cor correspondente (com alpha opcional via ConverterParameter).
/// Uso: Converter={StaticResource TraitToColorConverter}, ConverterParameter=0.15
/// </summary>
public sealed class TraitToColorConverter : IValueConverter
{
    private static readonly Dictionary<PersonalityTrait, Color> _map = new()
    {
        { PersonalityTrait.Openness,          Color.FromArgb("#6B5CE7") },
        { PersonalityTrait.Conscientiousness, Color.FromArgb("#0EA5E9") },
        { PersonalityTrait.Extraversion,      Color.FromArgb("#F59E0B") },
        { PersonalityTrait.Agreeableness,     Color.FromArgb("#10B981") },
        { PersonalityTrait.Neuroticism,       Color.FromArgb("#EF4444") },
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not PersonalityTrait trait)
            return Colors.Gray;

        var color = _map.GetValueOrDefault(trait, Colors.Gray);

        if (parameter is string alphaStr && double.TryParse(alphaStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double alpha))
            return color.WithAlpha((float)alpha);

        return color;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Converte PersonalityTrait → nome de exibição em português.
/// </summary>
public sealed class TraitToDisplayNameConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is PersonalityTrait trait ? trait switch
        {
            PersonalityTrait.Openness          => "Abertura",
            PersonalityTrait.Conscientiousness => "Conscienciosidade",
            PersonalityTrait.Extraversion      => "Extroversão",
            PersonalityTrait.Agreeableness     => "Amabilidade",
            PersonalityTrait.Neuroticism       => "Neuroticismo",
            _                                  => trait.ToString()
        } : string.Empty;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Converte PersonalityTrait → nome do ícone (arquivo em Resources/Images/).
/// </summary>
public sealed class TraitToIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is PersonalityTrait trait ? trait switch
        {
            PersonalityTrait.Openness          => "icon_openness.svg",
            PersonalityTrait.Conscientiousness => "icon_conscientiousness.svg",
            PersonalityTrait.Extraversion      => "icon_extraversion.svg",
            PersonalityTrait.Agreeableness     => "icon_agreeableness.svg",
            PersonalityTrait.Neuroticism       => "icon_neuroticism.svg",
            _                                  => "icon_default.svg"
        } : "icon_default.svg";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Retorna true quando o score da opção Likert bate com o SelectedAnswerScore.
/// ConverterParameter: o score selecionado atual (int?).
/// </summary>
public sealed class ScoreToIsSelectedConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not int score) return false;

        return parameter switch
        {
            int selected           => selected == score,
            string s when int.TryParse(s, out int parsed) => parsed == score,
            _ => false
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Converte double (0–100) → string formatada com símbolo de percentual.
/// Ex: 75.3 → "75%"
/// </summary>
public sealed class DoubleToPercentConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double d) return $"{d:F0}%";
        if (value is float  f) return $"{f:F0}%";
        return "–";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
