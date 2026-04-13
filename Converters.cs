// MindPath.Mobile — Converters.cs
// Pasta: Converters/
// Todos os converters referenciados no PersonalityTestView.xaml

using System.Globalization;
using MindPath.Mobile.Models;
using Microsoft.Maui.Graphics;

namespace MindPath.Mobile.Converters;

// ──────────────────────────────────────────────────────────
// 1. TraitToColorConverter
// Retorna a cor do traço OCEAN atual
// Uso: Color="{Binding Trait, Converter={StaticResource TraitToColorConverter}}"
// ──────────────────────────────────────────────────────────
public class TraitToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var color = value is PersonalityTrait trait ? TraitColor(trait) : Color.FromArgb("#6B5CE7");

        // Se veio um ConverterParameter (opacidade), retorna cor com alpha
        if (parameter is string opacityStr && double.TryParse(opacityStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var opacity))
            return color.WithAlpha((float)opacity);

        return color;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();

    public static Color TraitColor(PersonalityTrait trait) => trait switch
    {
        PersonalityTrait.Openness           => Color.FromArgb("#6B5CE7"), // Violeta
        PersonalityTrait.Conscientiousness  => Color.FromArgb("#0EA5E9"), // Azul
        PersonalityTrait.Extraversion       => Color.FromArgb("#F59E0B"), // Âmbar
        PersonalityTrait.Agreeableness      => Color.FromArgb("#10B981"), // Verde
        PersonalityTrait.Neuroticism        => Color.FromArgb("#EF4444"), // Vermelho
        _                                   => Color.FromArgb("#6B5CE7")
    };
}

// ──────────────────────────────────────────────────────────
// 2. TraitToIconConverter
// Retorna o nome do ícone/emoji para cada traço OCEAN
// Uso: Source="{Binding Trait, Converter={StaticResource TraitToIconConverter}}"
// ──────────────────────────────────────────────────────────
public class TraitToIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not PersonalityTrait trait) return "icon_openness.png";

        return trait switch
        {
            PersonalityTrait.Openness           => "icon_openness.png",
            PersonalityTrait.Conscientiousness  => "icon_conscientiousness.png",
            PersonalityTrait.Extraversion       => "icon_extraversion.png",
            PersonalityTrait.Agreeableness      => "icon_agreeableness.png",
            PersonalityTrait.Neuroticism        => "icon_neuroticism.png",
            _                                   => "icon_openness.png"
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

// ──────────────────────────────────────────────────────────
// 3. TraitToDisplayNameConverter
// Retorna o nome em português de cada traço
// Uso: Text="{Binding Trait, Converter={StaticResource TraitToDisplayNameConverter}}"
// ──────────────────────────────────────────────────────────
public class TraitToDisplayNameConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not PersonalityTrait trait) return string.Empty;

        return trait switch
        {
            PersonalityTrait.Openness           => "Abertura",
            PersonalityTrait.Conscientiousness  => "Conscienciosidade",
            PersonalityTrait.Extraversion       => "Extroversão",
            PersonalityTrait.Agreeableness      => "Amabilidade",
            PersonalityTrait.Neuroticism        => "Neuroticismo",
            _                                   => string.Empty
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

// ──────────────────────────────────────────────────────────
// 4. ScoreToIsSelectedConverter
// Retorna true se o score do item Likert é igual ao selecionado
// Uso: IsVisible="{Binding Score, Converter={StaticResource ScoreToIsSelectedConverter},
//                  ConverterParameter={Binding SelectedAnswerScore}}"
// ──────────────────────────────────────────────────────────
public class ScoreToIsSelectedConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not int score) return false;

        // ConverterParameter pode vir como int ou int?
        var selected = parameter switch
        {
            int i     => (int?)i,
            int? ni   => ni,
            string s when int.TryParse(s, out var parsed) => (int?)parsed,
            _         => null
        };

        return selected.HasValue && selected.Value == score;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
